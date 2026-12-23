using System;
using System.Net;
using System.Text;
using UnityEngine;

// Loopback only. These small messages contain approved arrangements and take IDs.
// The shared Takes directory holds the WAV. No microphone stream crosses the socket.
public sealed partial class IslandRoom {
    const int StudioTag=8403;
    int studioRequest;
    byte[] studioPending;
    void QueueStudio(Request r){
        if(Sending && r.action!=Operation.Withdraw){Result=Outcome.Unavailable;return;}
        studioRequest++;
        studioPending=Encoding.UTF8.GetBytes(JsonUtility.ToJson(r));
    }
    static int[] WithJson(int[] header,byte[] json){
        int offset=header.Length;
        Array.Resize(ref header,offset+(json.Length+3)/4);
        Buffer.BlockCopy(json,0,header,offset*4,json.Length);
        return header;
    }
    static T Decode<T>(int[] packet,int offset) where T:class{
        var raw=new byte[(packet.Length-offset)*4];
        Buffer.BlockCopy(packet,4*offset,raw,0,raw.Length);
        try{return JsonUtility.FromJson<T>(Encoding.UTF8.GetString(raw).TrimEnd('\0'));}
        catch(ArgumentException){return null;}
    }
    void SendStudio(Player p,IPEndPoint destination){
        var json=Encoding.UTF8.GetBytes(JsonUtility.ToJson(press));
        Send(destination,WithJson(new[]{StudioTag,session,p.session,StudioStamp},json));
    }
    void ReceiveStudio(int[] a){
        if(a[1]!=remoteSession || a[2]!=session || a[3]<=StudioStamp)return;
        var state=Decode<Studio>(a,4);
        if(state?.parts?.Length!=2 || state.catalog==null || state.catalog.Count>ReleaseLimit ||
            Array.Exists(state.parts,p=>p==null || p.Active && p.verse==null))return;
        foreach(var part in state.parts)if(part.Active)part.verse=part.verse.PublicPart();
        foreach(var release in state.catalog){
            var s=release?.song;
            if(s==null || !ValidTempo(s.bpm) || s.steps?.Length!=PadCount || s.mix?.Length!=Groups ||
                !Array.TrueForAll(s.mix,x=>x>=0 && x<512 && (x&7)<=4))return;
            s.verse=s.verse?.PublicPart();
            s.harmony=release.Duo?s.harmony?.PublicPart():null;
        }
        press=state;
        StudioStamp=a[3];
    }
}
