using System;
using UnityEngine;

// A verse is an independent layer. It never changes the pad grid, effects or rewards.
[Serializable]
public sealed class Verse {
    public const int Singer=1,Mic=2,Length=8,Options=5;
    public string notes="",chorus="",take="";
    public bool customText,showLyrics,layerBeat;
    public int beat;
    public string[] lyrics={"","","",""};
    public int mode,bpm;
    public int singer,voiceDb,beatDb,pan,shift;
    public int chorusSinger,backingSinger;
    public bool HasChorus=>mode==Singer && chorus?.Length==Length;
    public bool Trio=>singer>=1 && singer<=3 && chorusSinger>=1 && chorusSinger<=3 &&
        backingSinger>=1 && backingSinger<=3 && singer!=chorusSinger && singer!=backingSinger && chorusSinger!=backingSinger;
    public bool GroupActive=>HasChorus && Trio;
    static string Phrase(string words){
        if(words==null || words.Length>Length)return "";
        foreach(char c in words)if(c<'0' || c>='0'+Options)return "";
        return words;
    }
    public Verse Copy(){
        var v=(Verse)MemberwiseClone();
        v.singer=Mathf.Clamp(singer,0,3);
        v.beat=Mathf.Clamp(beat,0,3);
        v.voiceDb=Mathf.Clamp(voiceDb,-18,6);
        v.beatDb=Mathf.Clamp(beatDb,-18,0);
        v.pan=Mathf.Clamp(pan,-4,4);
        v.shift=Mathf.Clamp(shift,-150,150);
        v.lyrics=lyrics?.Length==4?(string[])lyrics.Clone():new string[4];
        for(int i=0;i<4;i++)if(v.lyrics[i]==null || v.lyrics[i].Length>32)v.lyrics[i]="";
        v.notes=Phrase(notes);
        v.chorus=Phrase(chorus);
        if(!Trio)v.chorusSinger=v.backingSinger=0;
        if(!Guid.TryParseExact(v.take,"N",out _) || !IslandRoom.ValidTempo(v.bpm))v.take="";
        if(!(v.mode==Singer && v.notes.Length==Length || v.mode==Mic && v.take.Length>0))v.mode=0;
        return v;
    }
    // Sharing is opt-in. Never include a disabled mic take or an unused text draft.
    public Verse PublicPart(){
        var v=Copy();
        if(v.mode!=Mic){v.take="";v.bpm=0;}
        if(v.mode!=Singer){v.singer=0;v.notes="";}
        if(!v.HasChorus)v.chorus="";
        if(!v.GroupActive)v.chorusSinger=v.backingSinger=0;
        if(!v.customText || !v.showLyrics)v.lyrics=new[]{"","","",""};
        return v;
    }
}

public sealed class VocalPlayer {
    // Separate sources for adjacent bars so the next bar can be queued in advance.
    readonly AudioSource[] takes=new AudioSource[2];
    AudioClip microphone;
    float gain,level=1;
    int originalTempo;
    public bool Active=>microphone!=null;

    public VocalPlayer(GameObject owner){
        AudioSource Source(){
            var source=owner.AddComponent<AudioSource>();
            source.playOnAwake=false;
            source.spatialBlend=0;
            return source;
        }
        for(int i=0;i<takes.Length;i++)takes[i]=Source();
        SetLevel(1);
    }
    public void SetLevel(float level){
        this.level=level;
        foreach(var s in takes)s.volume=gain*level;
    }
    public void Stop(){
        foreach(var s in takes)s.Stop();
    }
    public void Clear(){
        Stop();
        foreach(var s in takes)s.clip=null;
        if(microphone)UnityEngine.Object.Destroy(microphone);
        microphone=null;
    }
    public void Set(Verse verse,int bpm,AudioClip take=null,bool chorus=false){
        Clear();
        if(verse==null || verse.mode==0)return;
        microphone=VocalTake.Create(StudioRender.Voice(verse,bpm,take,StudioRender.CurrentSound,chorus),StudioRender.Rate);
        originalTempo=bpm;
        Balance(verse);
    }
    public void Balance(Verse verse){
        gain=Mathf.Min(1,StudioRender.Gain(verse.voiceDb)*(verse.mode==Verse.Singer?.87f:.58f));
        foreach(var s in takes)s.panStereo=verse.pan*.2f;
        SetLevel(level);
    }
    public void SetBand(AudioClip clip,int bpm){
        Clear();
        microphone=clip;originalTempo=bpm;gain=1;
        SetLevel(level);
    }
    static void Queue(AudioSource s,AudioClip clip,double when,double offset,float pitch,double duration){
        int frame=(int)Math.Round(offset*clip.frequency);
        if(frame<0 || frame>=clip.samples || duration<.005)return;
        s.Stop();
        s.clip=clip;
        s.pitch=pitch;
        s.timeSamples=frame;
        s.PlayScheduled(when);
        s.SetScheduledEndTime(when+duration);
    }
    public void PlayBar(int bar,double start,double elapsed,int bpm){
        if(!Active || bar<0)return;
        double span=240.0/bpm;
        if(microphone){
            float rate=(float)bpm/originalTempo;
            double offset=bar%4*240.0/originalTempo+elapsed*rate;
            Queue(takes[bar%2],microphone,start,offset,rate,span-elapsed);
            return;
        }
    }
}
