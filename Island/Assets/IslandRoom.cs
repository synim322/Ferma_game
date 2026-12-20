using UnityEngine;
using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;

// Local two-process experiment. Both clients share Windows' monotonic clock.
public sealed class IslandRoom : IDisposable {
    [DllImport("kernel32.dll")] static extern bool QueryPerformanceCounter(out long count);
    [DllImport("kernel32.dll")] static extern bool QueryPerformanceFrequency(out long frequency);
    static readonly double Frequency=ReadFrequency();
    static double ReadFrequency(){QueryPerformanceFrequency(out long f); return f;}
    public static double Now {get {QueryPerformanceCounter(out long n); return n/Frequency;}}
    public const double Bar = 2.5;
    public static int Tick => (int)(Now/Bar);
    public bool Host {get;}
    public bool Together => Now-lastSeen<1.5;
    public Vector3 Other;
    public int OtherMood;
    public int Current, Next, At, Collected;
    public int Revision;
    // Keep the low 24 bits of the original save layout intact.
    public const int Lanes=5, Collect=20, Style=25, Fill=30, Sow=35, Harvest=36;
    public static int Voice(int pattern,int row)=>row+Lanes*((pattern>>(20+row))&1);
    public const int Discover=41, Layer=43;
    public static long Pack(int pattern,int collected){
        uint original=(uint)((pattern&65535)|((collected&15)<<16)|(pattern&0xF00000)
            |((pattern&0xF0000)<<8)|((pattern&0x1000000)<<4)|((collected&16)<<25));
        return original|((long)(pattern&0x6000000)<<5)|((long)(collected&96)<<27);
    }
    public static int Unpack(long raw){
        int saved=(int)(raw&0x3fffffff);
        return (int)((raw>>5)&0x6000000)|(saved&65535)|(saved&0xF00000)|((saved>>8)&0xF0000)|((saved>>4)&0x1000000);
    }
    public static int Inventory(long raw)=>(int)(((raw>>27)&96)|((raw>>16)&15)|((raw>>25)&16));
    public int ReadyAt {get;private set;}
    public const int Store=37, Swap=39;
    public readonly int[] Tapes={-1,-1};
    public int Remaining=>Math.Max(0,ReadyAt-(int)DateTimeOffset.UtcNow.ToUnixTimeSeconds());
    readonly bool testing;
    readonly System.Collections.Generic.Queue<int> pending=new();
    readonly UdpClient udp;
    IPEndPoint peer;
    double lastSeen=-100, send;
    int request, ack, edit=-1;
    readonly string file;
    public IslandRoom(bool test) {
        testing=test;
        int port=test?39843:39841;
        var endpoint=new IPEndPoint(IPAddress.Loopback,port);
        file=Path.Combine(Application.persistentDataPath,test?"check.txt":"loop.txt");
        try { udp=new UdpClient(endpoint); Host=true; }
        catch(SocketException) {
            udp=new UdpClient(new IPEndPoint(IPAddress.Loopback,port+1));
            peer=endpoint;
        }
        if(Host && !test && File.Exists(file) && long.TryParse(File.ReadAllText(file),out long saved)){
            Current=Next=Unpack(saved); Collected=Inventory(saved);
            if(File.Exists(file+".garden") && int.TryParse(File.ReadAllText(file+".garden"),out int at)) ReadyAt=at;
            if(File.Exists(file+".tapes")){
                var lines=File.ReadAllLines(file+".tapes");
                for(int i=0;i<Math.Min(2,lines.Length);i++)
                    if(int.TryParse(lines[i],out int bits) && bits>=0 && bits<(1<<27)) Tapes[i]=bits;
            }
        }
    }
    void Save(){
        File.WriteAllText(file,Pack(Next,Collected).ToString());
        File.WriteAllText(file+".garden",ReadyAt.ToString());
        File.WriteAllLines(file+".tapes",Array.ConvertAll(Tapes,value=>value.ToString()));
    }
    void Change(int key) {
        if(key==Discover || key==Discover+1){
            Collected|=1<<(5+key-Discover);
        }else if(key==Layer || key==Layer+1){
            if((Collected&(1<<(5+key-Layer)))==0)return;
            Next^=1<<(25+key-Layer);
            At=(int)((Now+.65)/Bar)+1;
        }else if(key==Store || key==Store+1){
            Tapes[key-Store]=Next;
        }else if(key==Swap || key==Swap+1){
            int index=key-Swap;
            if(Tapes[index]<0)return;
            (Next,Tapes[index])=(Tapes[index],Next);
            At=(int)((Now+.65)/Bar)+1;
        }else if(key==Sow && ReadyAt==0) ReadyAt=(int)DateTimeOffset.UtcNow.ToUnixTimeSeconds()+(testing?2:24);
        else if(key==Harvest && ReadyAt>0 && Remaining==0){
            ReadyAt=0; Collected|=16;
        }
        else if(key>=Sow || key<0 || key==Collect+4) return;
        else if(key>=Collect && key<Style) Collected|=1<<(key-Collect);
        else {
            int row=key<Collect?key/4:key%Lanes;
            if((Collected&(1<<row))==0)return;
            if(key<Collect) Next^=1<<key;
            else if(key<Fill) Next^=1<<(20+row);
            else {
                int lane=15<<(row*4);
                Next=(Next&lane)==lane?Next&~lane:Next|lane;
            }
            At=(int)((Now+.65)/Bar)+1;
        }
        Revision++; Save();
    }
    public void Act(int key){
        if(Host) Change(key);
        else if(Together) pending.Enqueue(key);
    }
    public void Update(Vector3 pos,int mood){
        if(Tick>=At) Current=Next;
        try { Exchange(pos,mood); }
        catch(SocketException e) when(e.SocketErrorCode==SocketError.ConnectionReset ||
                                      e.SocketErrorCode==SocketError.ConnectionRefused){
            // Windows reports ICMP unreachable on the next UDP receive after a peer exits.
            lastSeen=-100;
            if(Host) peer=null;
            else send=Now+.25;
        }
    }
    void Exchange(Vector3 pos,int mood){
        for(int i=0;i<32 && udp.Available>0;i++){
            IPEndPoint from=null;
            var bytes=udp.Receive(ref from);
            if(bytes.Length!=56 || !IPAddress.IsLoopback(from.Address)) continue;
            var a=new int[14]; Buffer.BlockCopy(bytes,0,a,0,56);
            if(a[0]!=(Host?2:1)) continue;
            peer=from; lastSeen=Now;
            Other=new Vector3(a[1]/100f,0,a[2]/100f); OtherMood=a[3];
            if(Host){
                if(a[5]<0) ack=a[4];
                else if(a[4]!=ack && a[5]<=Layer+1){ Change(a[5]); ack=a[4]; }
            }else{
                if(a[4]==request) edit=-1;
                Current=a[6]; Next=a[7]; At=a[8]; Collected=a[9]; Revision=a[10]; ReadyAt=a[11];
                Tapes[0]=a[12]; Tapes[1]=a[13];
            }
        }
        if(!Host && Together && edit<0 && pending.Count>0){edit=pending.Dequeue();request++;}
        if(peer==null || Now<send) return;
        send=Now+.04;
        int[] state={Host?1:2,(int)(pos.x*100),(int)(pos.z*100),mood,Host?ack:request,edit,Current,Next,At,Collected,Revision,ReadyAt,Tapes[0],Tapes[1]};
        var data=new byte[56]; Buffer.BlockCopy(state,0,data,0,56);
        udp.Send(data,data.Length,peer);
    }
    public void Dispose()=>udp.Close();
}
