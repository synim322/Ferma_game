using UnityEngine;

// A separate four-channel instrument for the title screen. No room edits.
public sealed class TitleLoop {
    public int Tempo {get;private set;}=IslandRoom.DefaultTempo;
    double StepSeconds=>15.0/Tempo;
    public void SetTempo(int bpm){
        if(!IslandRoom.ValidTempo(bpm) || bpm==Tempo)return;
        double position=(AudioSettings.dspTime-origin)/StepSeconds;
        Tempo=bpm;
        melody.pitch=bpm/96f;
        if(Playing)origin=AudioSettings.dspTime-position*StepSeconds;
    }
    static readonly int[] starter={0x0481,0x1010,0x4444,0x0401};
    readonly int[] pattern=(int[])starter.Clone();
    readonly AudioSource[,] voices=new AudioSource[4,4];
    readonly AudioSource melody;
    bool edited;
    public bool ThemePlaying=>melody.isPlaying;
    readonly AudioClip[] hits=new AudioClip[4];
    readonly bool[] muted=new bool[4];
    readonly float[] gains={.76f,.41f,.34f,.48f};
    readonly float[] notes={1,.7937f,1.1892f,.8909f};
    double origin;
    int next,held;
    public bool Playing {get;private set;}
    public float Level {get;private set;}=.45f;
    int Pulse=>Playing?Mathf.Max(0,(int)((AudioSettings.dspTime-origin)/StepSeconds)):held;
    public int Step=>Pulse%16;
    public int Measure=>Pulse/16%4;
    public bool On(int channel,int step)=>(pattern[channel]&(1<<step))!=0;
    public bool Muted(int channel)=>muted[channel];
    public TitleLoop(GameObject owner){
        melody=owner.AddComponent<AudioSource>();
        melody.playOnAwake=false;melody.loop=true;
        melody.clip=Resources.Load<AudioClip>("Island/SakuraTitle");
        hits[0]=FieldSounds.Create(0,0);hits[1]=FieldSounds.Create(0,2);
        hits[2]=FieldSounds.Create(0,4);hits[3]=FieldSounds.Create(3,3);
        for(int i=0;i<4;i++)for(int j=0;j<4;j++){
            var source=voices[i,j]=owner.AddComponent<AudioSource>();
            source.playOnAwake=false;source.clip=hits[i];source.priority=150;
        }
        Volume(Level);
        Toggle();
    }
    public void Volume(float value){
        Level=Mathf.Clamp01(value);
        melody.volume=edited?0:.52f*Level;
        for(int i=0;i<4;i++)for(int j=0;j<4;j++)voices[i,j].volume=Level*gains[i];
    }
    public void Mute(int row){
        edited=true;Volume(Level);
        muted[row]=!muted[row];
        for(int i=0;i<4;i++)voices[row,i].mute=muted[row];
    }
    public void Flip(int row,int column){
        edited=true;Volume(Level);
        pattern[row]^=1<<column;
        if(!Playing && On(row,column))voices[row,0].Play();
    }
    public void Reset(){
        for(int i=0;i<4;i++){pattern[i]=starter[i];if(muted[i])Mute(i);}
        edited=false;Volume(Level);
    }
    public void Stop(){
        Playing=false;held=0;melody.Stop();
        foreach(var voice in voices)voice.Stop();
    }
    public void Toggle(){
        if(Playing){
            int resume=Pulse%64;
            Stop();held=resume;
        }else{
            melody.timeSamples=(int)((long)(held%64)*melody.clip.samples/64);
            melody.PlayScheduled(AudioSettings.dspTime+.065);
            next=held;origin=AudioSettings.dspTime+.065-next*StepSeconds;
            Playing=true;
        }
    }
    public void Update(){
        if(!Playing)return;
        double now=AudioSettings.dspTime;
        if(origin+next*StepSeconds<now)next=(int)System.Math.Ceiling((now-origin)/StepSeconds);
        double start=origin+next*StepSeconds;
        if(start-now>System.Math.Min(.075,StepSeconds*.85))return;
        for(int i=0;i<4;i++){
            if(!On(i,next%16))continue;
            var source=voices[i,next%4];
            if(i==3)source.pitch=notes[(next/16)%4];
            source.PlayScheduled(start);
        }
        next++;
    }
}
