using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public partial class Garden {
    public static readonly string[] IslandClips={"Lagoon","SakuraTitle","Water","Shore","Key","Button","Build","Turn","Step","Lift","Plant","Harvest","Unlock"};
    readonly Dictionary<string,AudioClip> islandBank=new();
    AudioSource theme,surf,cues;
    float quietUntil,lastKey;
    bool islandMusic=true;
    bool SongPresent=>room.HasMusic || room.PlayingSteps || (room.Current&0x60fffff)!=0;
    AudioSource IslandSource(){
        var s=gameObject.AddComponent<AudioSource>();
        s.playOnAwake=false;s.spatialBlend=0;
        return s;
    }
    void SetupIslandAudio(){
        foreach(string id in IslandClips)islandBank[id]=Resources.Load<AudioClip>("Island/"+id);
        AudioSource Loop(string id){
            var s=IslandSource();s.loop=true;s.volume=0;s.clip=islandBank[id];
            return s;
        }
        SetupFoley();
        cues=IslandSource();
        theme=Loop("Lagoon");surf=Loop("Shore");
        islandMusic=PlayerPrefs.GetInt("IslandMusic",1)!=0;
    }
    void Cue(string id,float volume=.24f){
        if(!cues || test || (!InMenu && QuietWorld))return;
        if(id=="Button" || id=="Key"){
            if(Time.unscaledTime-lastKey<.06f)return;
            lastKey=Time.unscaledTime;
            volume=InMenu?Mathf.Min(volume,intro.Level*.25f):volume;
        }
        cues.PlayOneShot(islandBank[id],volume*fxLevel*fxLevel);
    }
    public static bool AllowBackdrop(int current,int next,bool composing,bool preview,bool paused)=>
        ((current|next)&0x60fffff)==0 && !composing && !preview && !paused;
    void IslandMix(){
        if(test)return;
        bool preview=sound.Auditioning || recording>=0 || sound.Broadcast;
        if(insideCabin || studio || inventory || sound.Paused || !SongPresent)sound.Walking=false;
        bool free=sound.Walking?sound.Faded && !preview:
            !insideCabin && !sound.Vocals.Active && !PopBand.Enabled(profile?.verse) && !room.HasSteps && !room.PlayingSteps && AllowBackdrop(room.Current,room.Next,studio || inventory,preview,sound.Paused);
        if(!free){
            quietUntil=Time.unscaledTime+1.25f;
            StopEffects();
        }
        bool audible=free && Time.unscaledTime>quietUntil;
        void Fade(AudioSource s,float target,float seconds){
            if(!s.clip)return;
            if(!audible)target=0;
            if(target>0 && !s.isPlaying)s.Play();
            float down=preview || SongPresent?.025f:.15f;
            s.volume=Mathf.MoveTowards(s.volume,target,Time.unscaledDeltaTime*.26f/(target>0?seconds:down));
            if(s.volume==0 && s.isPlaying)s.Stop();
        }
        Fade(theme,islandMusic || sound.Walking?.235f:0,1.3f);
        var p=heroes[MySlot].position;
        float coast=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.46f,.96f,CoastFraction(p)));
        Fade(surf,Mathf.Lerp(.035f,.138f,coast)*airLevel*airLevel,.85f);
        Fade(breeze,Mathf.Lerp(.085f,.046f,coast)*windSway*airLevel*airLevel,1.6f);
        if(audible)WildLife(p);
    }
    void KeyFeedback(){
        if(!InMenu)return;
        var k=Keyboard.current;
        if(k!=null && k.anyKey.wasPressedThisFrame && Application.isFocused &&
            !k.eKey.wasPressedThisFrame && !k.pKey.wasPressedThisFrame && !k.rKey.wasPressedThisFrame)
            Cue("Key",.1f);
    }
}
