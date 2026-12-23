using UnityEngine;
using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;

// Local two-process experiment. Both clients share Windows' monotonic clock.
public sealed partial class IslandRoom : IDisposable {
    [DllImport("kernel32.dll")] static extern bool QueryPerformanceCounter(out long count);
    [DllImport("kernel32.dll")] static extern bool QueryPerformanceFrequency(out long frequency);
    static readonly double Frequency=ReadFrequency();
    static double ReadFrequency(){QueryPerformanceFrequency(out long f); return f;}
    public static double Now {get {QueryPerformanceCounter(out long n); return n/Frequency;}}
    int Tick=>(int)(Beat/4);
    public bool Host {get;}
    public bool Together => LocalAuthority?players[1].Online:Connected && otherOnline;
    public bool Connected=>readOnly || LocalAuthority || Now-lastSeen<1.5;
    public bool LocalAuthority=>Host && !remoteClient && !readOnly;
    public bool Server {get;}
    readonly bool remoteClient;
    bool otherOnline;
    readonly int port;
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
    public int ReadyAt {get=>Math.Max(0,crops[4]);private set=>crops[4]=value;}
    public const int Store=37, Swap=39;
    public readonly int[] Tapes={-1,-1};
    public int Remaining=>Math.Max(0,ReadyAt-(int)DateTimeOffset.UtcNow.ToUnixTimeSeconds());
    readonly bool testing;
    readonly System.Collections.Generic.Queue<(int key,int revision)> pending=new();
    readonly UdpClient udp;
    IPEndPoint peer;
    double lastSeen=-100, send;
    int request, edit=-1, editRevision;
    string file;
    readonly string testRoot;
    public int Look,OtherLook;
    public void OpenIsland(Guid id){
        if(!LocalAuthority || Server || (testing && !persistTest) || Together || id==Guid.Empty)return;
        SwitchIsland(persistTest?testRoot+"."+id.ToString("N"):Path.Combine(Application.persistentDataPath,id.ToString("N")));
    }
    public void OpenOriginalIsland(){
        if(!LocalAuthority || Server || Together || testing && !persistTest)return;
        SwitchIsland(persistTest?testRoot:Path.Combine(Application.persistentDataPath,"loop.txt"));
    }
    void SwitchIsland(string path){
        file=path;
        Current=Next=At=Revision=Collected=ReadyAt=0;
        Tapes[0]=Tapes[1]=-1;
        undoMask[0]=undoMask[1]=0;
        versions.Clear();
        LoadTempo(DefaultTempo);
        SaveFailed=FromBackup=protectFiles=false;
        Load();
    }
    readonly bool persistTest;
    public IslandRoom(bool test,string testFile=null,bool server=false,bool join=false) {
        testing=test;ResetFarm();
        testRoot=testFile;
        persistTest=test && testFile!=null;
        Server=server; remoteClient=join;
        port=server || join?(test?39848:39845):(test?39843:39841);
        var endpoint=new IPEndPoint(IPAddress.Loopback,port);
        file=persistTest?testFile:Path.Combine(Application.persistentDataPath,test?"check.txt":server?"server.txt":"loop.txt");
        // A normal launch is always a personal island. UDP belongs to the old test harness.
        if(!test && !join && !server){Host=true;Load();return;}
        if(join){
            peer=endpoint;
            try { udp=Bind(port+1); Host=true; }
            catch(SocketException e) when(e.SocketErrorCode==SocketError.AddressAlreadyInUse){udp=Bind(port+2);}
            return;
        }
        try { udp=Bind(port); Host=true; }
        catch(SocketException e) when(!server && e.SocketErrorCode==SocketError.AddressAlreadyInUse) {
            udp=Bind(port+1);
            peer=endpoint;
        }
        if(Host){
            if(test && !persistTest)Record(-1,-1);
            else Load();
        }
    }
    void LoadLegacy(){
        if(File.Exists(file) && long.TryParse(File.ReadAllText(file),out long saved)){
            Current=Next=Unpack(saved); Collected=Inventory(saved);
            if(File.Exists(file+".garden") && int.TryParse(File.ReadAllText(file+".garden"),out int at)) ReadyAt=at;
            if(File.Exists(file+".tapes")){
                var lines=File.ReadAllLines(file+".tapes");
                for(int i=0;i<Math.Min(2,lines.Length);i++)
                    if(int.TryParse(lines[i],out int bits) && bits>=0 && bits<(1<<27)) Tapes[i]=bits;
            }
        }
    }
    public const int Undo=45;
    const int Place=46, Move=Place+Collect;
    // One command per gesture. The host checks both cells before moving a beat.
    public static int Drop(int source,int target){
        if(target<0 || target>=Collect)return -1;
        if(source==-1)return Place+target;
        if(source<0 || source>=Collect || source/4!=target/4)return -1;
        return Move+source*4+target%4;
    }
    readonly int[] undoMask=new int[2];
    readonly int session=Guid.NewGuid().GetHashCode();

    public bool CanUndo=>Connected && undoMask[Host?0:1]!=0;
    void Change(int key,int author=0) {
        if(key>=Forage){FarmAction(key,author);return;}
        if(key==Sow)key=Seed+4;
        if(key>=Seed){GrowOrEdit(key);return;}
        if(key>=Collect && key<Style){Gather(key-Collect);return;}
        if(key==Harvest){Gather(4);return;}
        if(key==Discover || key==Discover+1){Gather(5+key-Discover);return;}
        int before=Next;
        if(key==Undo){
            if(undoMask[author]==0)return;
            Next^=undoMask[author];
            At=NextEditBar;
        }else if(key>=Place && key<Seed){
            int source=(key-Move)/4;
            int target=key<Move?key-Place:source/4*4+(key-Move)%4;
            if((Collected&(1<<(target/4)))==0 || (Next&(1<<target))!=0)return;
            if(key>=Move){
                if((Next&(1<<source))==0)return;
                Next&=~(1<<source);
            }
            Next|=1<<target;
            At=NextEditBar;
        }else if(key==Layer || key==Layer+1){
            if((Collected&(1<<(5+key-Layer)))==0)return;
            Next^=1<<(25+key-Layer);
            At=NextEditBar;
        }else if(key==Store || key==Store+1){
            Tapes[key-Store]=Next;
            Array.Copy(tones,tapeTones[key-Store],Groups);
            Array.Copy(steps,tapeSteps[key-Store],PadCount);
        }else if(key==Swap || key==Swap+1){
            int index=key-Swap;
            if(Tapes[index]<0)return;
            (Next,Tapes[index])=(Tapes[index],Next);
            for(int i=0;i<Groups;i++)(tones[i],tapeTones[index][i])=(tapeTones[index][i],tones[i]);
            for(int i=0;i<PadCount;i++)(steps[i],tapeSteps[index][i])=(tapeSteps[index][i],steps[i]);
            At=NextEditBar;
        }else if(key>=Sow || key<0)return;
        else {
            int row=key<Collect?key/4:key%Lanes;
            if((Collected&(1<<row))==0)return;
            if(key<Collect) Next^=1<<key;
            else if(key<Fill) Next^=1<<(20+row);
            else {
                int lane=15<<(row*4);
                Next=(Next&lane)==lane?Next&~lane:Next|lane;
            }
            At=NextEditBar;
        }
        int changed=before^Next;
        if(key==Swap || key==Swap+1)undoMask[0]=undoMask[1]=0;
        else if(changed!=0){
            // A conflicting edit invalidates the entire gesture, including both ends of a move.
            if((undoMask[1-author]&changed)!=0)undoMask[1-author]=0;
            undoMask[author]=key==Undo?0:changed;
        }
        Revision++;
        if(changed!=0)Record(author,key);
        Save();
    }
    public void Act(int key){
        if(readOnly || key<0 || key>=End)return;
        if(LocalAuthority) Change(key);
        else if(Connected) pending.Enqueue((key,Revision));
    }
    static UdpClient Bind(int number){
        var socket=new UdpClient(AddressFamily.InterNetwork);
        try{
            socket.ExclusiveAddressUse=true;
            socket.Client.Bind(new IPEndPoint(IPAddress.Loopback,number));
            return socket;
        }catch{socket.Dispose();throw;}
    }
    sealed class Player {
        public int studioVersion,studioAck;
        public Outcome outcome;
        public int session,sequence,ack,x,z,mood,look;
        public double seen=-100;
        public bool Online=>Now-seen<1.5;
    }
    readonly Player[] players={new(),new()};
    int remoteSession, sequence, received;
    const int CommandTag=8401, StateTag=8402;
    const int VersionSize=5;
    static int Header=>27+PlotCount*2+5+2*Groups+2*PadCount+BankSize+WorkerSlots+4;
    public bool Occupied=>players[0].Online || players[1].Online;
    public void Update(Vector3 pos,int mood){
        if(readOnly)return;
        if(LocalAuthority)CommitDeferred();
        if(Tick>=At){Current=Next;Array.Copy(steps,playing,PadCount);}
        if(!LocalAuthority && !Connected){pending.Clear();edit=-1;}
        if(LocalAuthority && !Server){
            players[0].x=(int)(pos.x*100);players[0].z=(int)(pos.z*100);
            players[0].mood=mood;players[0].seen=Now;players[0].look=Look;
        }
        if(LocalAuthority){WalkGuide();WorkTick();CheckStudio();}
        if(udp==null)return;
        try{
            for(int i=0;i<32 && udp.Available>0;i++){
                IPEndPoint from=null;
                var bytes=udp.Receive(ref from);
                if(!IPAddress.IsLoopback(from.Address) || bytes.Length%4!=0 ||
                    bytes.Length<40 || bytes.Length>64000)continue;
                var a=new int[bytes.Length/4];Buffer.BlockCopy(bytes,0,a,0,bytes.Length);
                if(LocalAuthority){
                    int slot=Server?from.Port-port-1:1;
                    if(slot<0 || slot>1 || (!Server && from.Port!=port+1))continue;
                    ReceiveCommand(slot,a);
                }else if(from.Port==port){
                    if(a[0]==StudioTag)ReceiveStudio(a);
                    else if(a.Length<=Header+Capacity*VersionSize)ReceiveState(a);
                }
            }
            if(Now<send)return;
            send=Now+.04;
            if(LocalAuthority){
                for(int i=Server?0:1;i<2;i++)
                    if(players[i].Online)SendState(i);
            }else{
                if(Connected && edit<0 && pending.Count>0){
                    (edit,editRevision)=pending.Dequeue();request++;
                }
                var command=new[]{CommandTag,session,Connected?remoteSession:0,++sequence,request,edit,
                    (int)(pos.x*100),(int)(pos.z*100),mood,editRevision,Look,StudioStamp,studioRequest};
                Send(peer,studioPending==null?command:WithJson(command,studioPending));
            }
        }catch(SocketException e) when(e.SocketErrorCode==SocketError.ConnectionReset ||
                                      e.SocketErrorCode==SocketError.ConnectionRefused){
            if(!LocalAuthority){lastSeen=-100;send=Now+.25;}
        }
    }
    void ReceiveCommand(int slot,int[] a){
        if(a.Length<13 || a.Length>1024 || a[0]!=CommandTag || (a[2]!=0 && a[2]!=session && a[5]>=0))return;
        var p=players[slot];
        if(p.session!=a[1]){
            if(a[2]!=0)return;
            RemovePart(slot);
            players[slot]=p=new Player{session=a[1]};
            undoMask[slot]=0;
        }
        if(a[3]<=p.sequence)return;
        p.sequence=a[3];p.seen=Now;
        p.studioVersion=a[11];
        if(a[2]==session && a.Length>13 && a[12]>p.studioAck){
            p.studioAck=a[12];
            p.outcome=Execute(slot,Decode<Request>(a,13));
        }
        p.x=a[6];p.z=a[7];p.mood=a[8];
        p.look=Math.Max(0,a[10]);
        if(!Server)OtherLook=p.look;
        if(!Server){Other=new Vector3(p.x/100f,0,p.z/100f);OtherMood=p.mood;}
        if(a[2]!=session || a[4]<=p.ack || a[5]<0)return;
        p.ack=a[4];
        if(a[5]<End)Change(a[5],slot);
        else if(a[5]<=End+MaxTempo)RequestTempo(a[5]-End);
        else if(slot==0 && a[9]==Revision)Restore(a[5]-End-MaxTempo-1);
    }
    void Send(IPEndPoint destination,int[] a){
        byte[] bytes=new byte[a.Length*4];Buffer.BlockCopy(a,0,bytes,0,bytes.Length);
        udp.Send(bytes,bytes.Length,destination);
    }
    void SendState(int slot){
        var p=players[slot];var other=players[1-slot];
        long timeBits=BitConverter.DoubleToInt64Bits(anchorTime);
        int[] state={StateTag,session,p.session,++sequence,p.ack,undoMask[slot]!=0?1:0,
            Current,Next,At,Collected,Revision,ReadyAt,Tapes[0],Tapes[1],
            SaveFailed?1:FromBackup?2:0,other.Online?1:0,other.x,other.z,other.mood,slot,other.look,
            priorTempo,nextTempo,anchorBar,(int)timeBits,(int)(timeBits>>32),deferredTempo};
        Array.Resize(ref state,Header+(slot==0?versions.Count*VersionSize:0));
        Array.Copy(plots,0,state,27,PlotCount);
        TransferGarden(state,false);
        state[Header-2]=p.studioAck;state[Header-1]=(int)p.outcome;
        if(slot==0){
            int k=Header;
            foreach(var v in versions){
                state[k++]=v.revision;state[k++]=v.pattern;state[k++]=v.author;
                state[k++]=v.command;state[k++]=(int)v.time;
            }
        }
        var destination=new IPEndPoint(IPAddress.Loopback,port+(Server?slot+1:1));
        Send(destination,state);
        if(p.studioVersion!=StudioStamp)SendStudio(p,destination);
    }
    void ReceiveState(int[] a){
        if(a.Length<Header || a[0]!=StateTag || a[2]!=session || a[19]!=(Host?0:1) ||
            (a.Length-Header)%VersionSize!=0 || (Host && a.Length==Header))return;
        if(!ValidTempo(a[21]) || !ValidTempo(a[22]) || (a[26]!=0 && !ValidTempo(a[26])))return;
        bool restart=remoteSession!=a[1];
        if(restart){
            remoteSession=a[1];received=0;edit=-1;request=0;pending.Clear();
            ResetStudio();StudioStamp=0;studioRequest=0;studioPending=null;
        }
        if(a[3]<=received)return;
        bool moved=false;
        for(int i=0;i<PlotCount;i++){
            if(!ValidPlot(a[27+i]))return;
            moved|=a[27+i]!=plots[i];
        }
        if(moved)layoutRevision++;
        Array.Copy(a,27,plots,0,PlotCount);
        received=a[3];lastSeen=Now;
        if(a[4]==request)edit=-1;
        if(studioPending!=null && a[Header-2]==studioRequest){
            studioPending=null;
            Result=(Outcome)a[Header-1];
        }
        undoMask[a[19]]=a[5]==1?1:0;
        if(Host && (restart || Revision!=a[10] || versions.Count==0)){
            versions.Clear();
            for(int k=Header;k<a.Length;k+=VersionSize)
                versions.Add(new Version{revision=a[k],pattern=a[k+1],author=a[k+2],command=a[k+3],time=(uint)a[k+4]});
        }
        Current=a[6];Next=a[7];At=a[8];Collected=a[9];Revision=a[10];ReadyAt=a[11];
        Tapes[0]=a[12];Tapes[1]=a[13];SaveFailed=a[14]==1;FromBackup=a[14]==2;
        otherOnline=a[15]==1;Other=new Vector3(a[16]/100f,0,a[17]/100f);OtherMood=a[18];
        OtherLook=Math.Max(0,a[20]);
        priorTempo=a[21];nextTempo=a[22];anchorBar=a[23];
        anchorTime=BitConverter.Int64BitsToDouble((long)a[25]<<32 | (uint)a[24]);
        deferredTempo=a[26];
        TransferGarden(a,true);
    }
    public void Dispose()=>udp?.Close();
}
