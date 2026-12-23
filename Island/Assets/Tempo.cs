using System;

// Musical time is measured in quarter notes. The anchor is a bar boundary in
// the shared Windows clock. Two rates preserve phase across a pending change.
public sealed partial class IslandRoom {
    public const int DefaultTempo=96, MinTempo=60, MaxTempo=180;
    int priorTempo=DefaultTempo,nextTempo=DefaultTempo,anchorBar;
    double anchorTime;
    public static bool ValidTempo(int bpm)=>bpm>=MinTempo && bpm<=MaxTempo;
    public int Tempo=>Now<anchorTime?priorTempo:nextTempo;
    public int RequestedTempo=>deferredTempo!=0?deferredTempo:nextTempo;
    int deferredTempo;
    public double BeatAt(double time)=>4.0*anchorBar+(time-anchorTime)*(time<anchorTime?priorTempo:nextTempo)/60.0;
    public double Beat=>BeatAt(Now);
    public double BarTime(int bar)=>anchorTime+(bar-anchorBar)*240.0/TempoAtBar(bar);
    public int TempoAtBar(int bar)=>bar<anchorBar?priorTempo:nextTempo;
    int NextEditBar=>(int)(BeatAt(Now+.65)/4)+1;
    public void SetTempo(int bpm){
        if(!ValidTempo(bpm) || !Connected)return;
        if(LocalAuthority)RequestTempo(bpm);
        else pending.Enqueue((End+bpm,Revision));
    }
    void RequestTempo(int bpm){
        if(!ValidTempo(bpm) || bpm==RequestedTempo)return;
        if(anchorTime>Now && anchorTime-Now<.65){
            deferredTempo=bpm;
        }else{
            int bar=NextEditBar;
            double when=BarTime(bar);
            priorTempo=Tempo;
            anchorTime=when;anchorBar=bar;nextTempo=bpm;
            deferredTempo=0;
        }
        Save();
    }
    void CommitDeferred(){
        if(deferredTempo==0 || Now<anchorTime)return;
        int bpm=deferredTempo;deferredTempo=0;
        RequestTempo(bpm);
    }
    // A personal pause may move the clock only while this process owns an empty room.
    public void ResumeSolo(double beat){
        if(!LocalAuthority || Server || Together)return;
        int old=(int)(Beat/4);
        anchorBar=(int)(beat/4);
        if(At>old)At=Math.Max(anchorBar+1,At-old+anchorBar);
        else At=anchorBar;
        nextTempo=priorTempo=RequestedTempo;deferredTempo=0;
        anchorTime=Now-(beat-anchorBar*4.0)*60/nextTempo;
    }
    void LoadTempo(int bpm){
        nextTempo=priorTempo=ValidTempo(bpm)?bpm:DefaultTempo;
        anchorBar=deferredTempo=0;anchorTime=0;
    }
    public void StartSolo(int bpm){
        if(!LocalAuthority || Server || Together || !ValidTempo(bpm))return;
        LoadTempo(bpm);Save();
    }
}
