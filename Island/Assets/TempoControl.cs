using UnityEngine;

public partial class Garden {
    int stagedBpm,dragOrigin,taps;
    float commitAt,lastTap,tapStart;
    Vector2 dragStart;
    bool tempoDrag,dragMoved,menuOverride;
    const int TempoWidth=184;
    int DisplayTempo=>stagedBpm!=0?stagedBpm:InMenu?intro.Tempo:room.RequestedTempo;
    void ChooseTempo(int value){
        int bpm=Mathf.Clamp(value,IslandRoom.MinTempo,IslandRoom.MaxTempo);
        if(InMenu){
            intro.SetTempo(bpm);menuOverride=true;
            if(!room.LocalAuthority && room.Connected){stagedBpm=bpm;commitAt=Time.unscaledTime+.18f;}
        }else if(room.Connected){
            stagedBpm=bpm;commitAt=Time.unscaledTime+.18f;
        }
    }
    void SendTempo(){
        if(stagedBpm==0 || tempoDrag || Time.unscaledTime<commitAt)return;
        room.SetTempo(stagedBpm);stagedBpm=0;
    }
    void TapTempo(){
        float now=Time.unscaledTime;
        if(taps==0 || now-lastTap>1.12f || now-lastTap<.24f || taps>=8){
            tapStart=now;taps=1;
        }else{
            taps++;
            ChooseTempo(Mathf.RoundToInt((taps-1)*60f/(now-tapStart)));
        }
        lastTap=now;
    }
    void TempoControl(Rect r){
        var e=Event.current;
        var minus=new Rect(r.x,r.y,34,r.height);
        var plus=new Rect(r.xMax-34,r.y,34,r.height);
        var middle=new Rect(r.x+36,r.y,r.width-72,r.height);
        bool enabled=InMenu || room.Connected;
        if(enabled && Over(r) && e.type==EventType.ScrollWheel){
            ChooseTempo(DisplayTempo-(int)Mathf.Sign(e.delta.y));e.Use();
        }
        if(enabled && e.type==EventType.MouseDown && e.button==0 && Over(middle)){
            tempoDrag=true;dragMoved=false;dragStart=e.mousePosition;dragOrigin=DisplayTempo;e.Use();
        }
        if(tempoDrag && e.type==EventType.MouseDrag){
            Vector2 d=e.mousePosition-dragStart;
            if(d.sqrMagnitude>9)dragMoved=true;
            if(dragMoved)ChooseTempo(dragOrigin+Mathf.RoundToInt((d.x-d.y)/2));
            e.Use();
        }
        if(tempoDrag && e.rawType==EventType.MouseUp){
            tempoDrag=false;
            if(!dragMoved && Over(middle))TapTempo();
            if(e.type!=EventType.Used)e.Use();
        }
        int bpm=DisplayTempo;
        Fill(minus,Over(minus)?secondary:trackBed);Fill(plus,Over(plus)?secondary:trackBed);
        Label(minus,"−",22,paper);Label(plus,"+",22,paper);
        if(Hit(minus) && enabled)ChooseTempo(bpm-1);
        if(Hit(plus) && enabled)ChooseTempo(bpm+1);
        Fill(middle,blackout);
        bool pending=!InMenu && room.Tempo!=bpm;
        Label(middle,bpm+" BPM",16,pending?colors[2]:amber);
        Fill(new Rect(middle.x,middle.yMax-3,middle.width*Mathf.InverseLerp(IslandRoom.MinTempo,IslandRoom.MaxTempo,bpm),3),amber);
        if(!Over(r) && !tempoDrag)return;
        Rect help=new Rect(r.center.x-207,r.yMax+4,414,30);
        Fill(help,blackout);
        Label(help,Time.unscaledTime-lastTap<1.12f && taps>0?"Настучи темп   /   "+taps+" из 8":
            pending?"Новый темп вступит на границе такта":"Тяни вверх или вправо, крути колесо или настучи ритм",14,paper);
    }
}
