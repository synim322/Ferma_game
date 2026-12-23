using System.Collections.Generic;
using UnityEngine;

public partial class Garden {
    // Numbered takes share a name, e.g. Board0…Board3. Choose without
    // replacement against the previous take, independently of gameplay RNG.
    sealed class Takes {
        public readonly List<AudioClip> clips=new();
        int previous=-1;
        public AudioClip Next(System.Random rng){
            int i=rng.Next(clips.Count-(previous<0?0:1));
            if(previous>=0 && i>=previous)i++;
            previous=i;
            return clips[i];
        }
    }
    readonly Dictionary<string,Takes> foley=new();
    readonly System.Random soundRandom=new();
    readonly AudioSource[] effects=new AudioSource[8];
    readonly float[] stepTravel=new float[2];
    static readonly string[] footMaterial={"Sand","Gravel","Grass","Straw"};
    static readonly string[] supplySound={"Timber","Pebble","Stump","Quartz"};
    float fxLevel,airLevel,nextBird;
    AudioSource breeze;
    float Vary(float low,float high)=>Mathf.Lerp(low,high,(float)soundRandom.NextDouble());
    void SetupFoley(){
        fxLevel=Mathf.Clamp01(PlayerPrefs.GetFloat("IslandEffects",1));
        airLevel=Mathf.Clamp01(PlayerPrefs.GetFloat("IslandAmbience",1));
        foreach(var clip in Resources.LoadAll<AudioClip>("Island/Foley")){
            string key=clip.name.TrimEnd('0','1','2','3');
            if(!foley.TryGetValue(key,out var takes))foley[key]=takes=new Takes();
            takes.clips.Add(clip);
        }
        for(int i=0;i<effects.Length;i++)effects[i]=IslandSource();
        breeze=IslandSource();
        breeze.clip=Take("Breeze");
        breeze.loop=true;breeze.volume=0;
        nextBird=Time.unscaledTime+Vary(4,9);
    }
    AudioClip Take(string key){
        if(!foley.TryGetValue(key,out var takes))return null;
        return takes.clips.Count==1?takes.clips[0]:takes.Next(soundRandom);
    }
    bool QuietWorld=>test || studio || inventory || sound.Paused || sound.Broadcast || recording>=0 ||
        sound.Auditioning || (SongPresent && !(sound.Walking && sound.Faded));
    void Foley(string key,float gain=.22f,float pan=0,float pitch=1,bool ambient=false){
        if(InMenu || QuietWorld)return;
        float level=ambient?airLevel:fxLevel;
        if(level<=0)return;
        foreach(var source in effects){
            if(source.isPlaying)continue;
            source.clip=Take(key);
            if(!source.clip)return;
            source.panStereo=pan;
            source.pitch=pitch*Vary(.95f,1.05f);
            source.volume=gain*level*level*Vary(.88f,1);
            source.Play();
            return;
        }
    }
    void StopEffects(){
        foreach(var source in effects)if(source.isPlaying)source.Stop();
        if(cues.isPlaying)cues.Stop();
    }
    string Footing(Vector3 p){
        int id=IslandLand.Index(p);
        if(id>=0 && id<room.LandLimit){
            if(IslandRoom.IsCrop(shown[id]))return "Soil";
            int kind=IslandRoom.Recipe(shown[id]);
            if(kind==4 || (kind==IslandRoom.Bridge || kind==IslandRoom.StageKit) && FloorHeight(p)>.05f)return "Board";
        }
        if(room.LegacyGarden){
            if(p.y>.15f)return "Gravel";
            if(p.y>.05f)return "Board";
            if(Mathf.Abs(p.z+7.7f)<4.8f && Mathf.Abs(p.x)<.94f)return "Soil";
        }
        return footMaterial[IslandLand.Biome(p)];
    }
    void Footfall(int slot,Vector3 from,Vector3 to,Vector3 listener){
        Vector3 delta=to-from;delta.y=0;
        float moved=delta.magnitude;
        if(moved>2.5f || PanelOpen || QuietWorld){stepTravel[slot]=0;return;}
        if(moved<.002f)return;
        bool run=moved>Time.deltaTime*4.65f;
        float length=run?1.39f:1.04f;
        stepTravel[slot]+=moved;
        if(stepTravel[slot]<length)return;
        stepTravel[slot]%=length;
        float gain=run?.145f:.105f,pan=0;
        if(slot!=MySlot){
            Vector3 offset=to-listener;
            gain*=.62f*Mathf.Clamp01(1-offset.magnitude/11);
            if(gain<.006f)return;
            pan=.78f*Vector3.Dot(view.transform.right,offset.normalized);
        }
        Foley(Footing(to),gain,pan,run?1.07f:1);
    }
    void WildLife(Vector3 p){
        if(Time.unscaledTime<nextBird)return;
        nextBird=Time.unscaledTime+Vary(10,24);
        if(PanelOpen)return;
        int biome=IslandLand.Biome(p);
        float pan=Vary(-.77f,.77f);
        if(biome==1)Foley("Quartz",.043f,pan,.78f,true);
        else Foley("Bird",.072f,pan,biome==0?.74f:1,true);
    }
}
