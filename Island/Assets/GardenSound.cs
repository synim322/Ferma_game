using UnityEngine;
using System;
public sealed class GardenSound {
    const int Rate=48000;
    readonly AudioClip[,] parts=new AudioClip[12,4];
    public int Solo {get; private set;}=-1;
    public int Muted {get; private set;}
    const int VoiceCount=IslandRoom.BaseGroups+IslandRoom.Groups;
    readonly AudioSource[,] voices=new AudioSource[VoiceCount,2];
    readonly AudioSource preview,pickup;
    public readonly VocalPlayer Vocals,Partner;
    readonly VocalPlayer band;
    bool pop;
    int bandTempo,bandParts=-1,score;
    bool standalone;
    float TrackLevel=>mixLevel*beatGain*(standalone?0:pop?.74f:1);
    public void SetArrangement(Verse verse=null){
        bool enabled=PopBand.Enabled(verse);
        bool only=PopBand.Standalone(verse);
        int bpm=clock.Tempo;
        int parts=enabled && !only?PopBand.Parts(clock):0;
        if(enabled==pop && (!enabled || bpm==bandTempo && parts==bandParts && score==verse.beat && only==standalone))return;
        if(enabled){
            score=verse.beat;
            band.SetBand(PopBand.Live(bpm,parts,score),bpm);
            bandTempo=bpm;bandParts=parts;
        }else band.Clear();
        pop=enabled;standalone=only;
        ApplyLevel();
    }
    float beatGain=1;
    public void BeatLevel(int db){
        beatGain=StudioRender.Gain(db);
        ApplyLevel();
    }
    public void StopPreview(){pickup.Stop();preview.Stop();preview.clip=null;previewStart=0;}
    float mixLevel=1;
    public bool Walking {get;set;}
    public bool Broadcast {get;set;}
    public bool Faded=>mixLevel==0;
    double previewStart;
    public bool Auditioning=>AudioSettings.dspTime<previewStart || preview.isPlaying;
    int scheduled=-1;
    public bool Paused {get;private set;}
    IslandRoom clock;
    readonly int[,] rates=new int[12,4];
    double frozen;
    bool seek;
    public double Position=>Paused?frozen:clock.Beat;
    // Sample the audible bar, including pending edits only once they take effect.
    public float PlantPulse(int row,double beat){
        if(Paused || Walking || beat<0 || (Solo>=0?Solo!=row:(Muted&(1<<row))!=0))return 0;
        int bar=(int)(beat/4),step=(int)(beat*4)%16;
        int hits=0;
        for(int k=0;k<5;k++)hits|=clock.BarSteps(row*5+k,bar);
        float amount=(hits&(1<<step))!=0?1-(float)(beat*4%1):0;
        if(row<IslandRoom.Lanes && (clock.Current&(1<<(4*row+bar%4)))!=0)
            amount=Mathf.Max(amount,1-(float)(beat%1));
        return amount*amount;
    }
    public int BarIndex=>(int)(Position/4)%4;
    void Clear(){
        Vocals.Stop();
        Partner.Stop();
        band.Stop();
        foreach(var voice in voices)voice.Stop();
        scheduled=-1;
    }
    public void LeaveIsland(){
        Walking=false;
        Clear();
        pickup.Stop();
        preview.Stop();
        previewStart=0;
        Paused=seek=false;
        mixLevel=1;
        Vocals.SetLevel(1);
        Partner.SetLevel(1);
        SetArrangement();
        beatGain=1;
        foreach(var voice in voices)voice.volume=1;
    }
    public void Toggle(IslandRoom room){
        pickup.Stop();
        preview.Stop();
        previewStart=0;
        if(!Paused){
            frozen=Position;
            Paused=true;
            Clear();
        }else{
            room.ResumeSolo(frozen);
            Paused=false; seek=true;
        }
    }
    public GardenSound(GameObject owner,IslandRoom room){
        clock=room;
        Vocals=new VocalPlayer(owner);
        Partner=new VocalPlayer(owner);
        band=new VocalPlayer(owner);
        preview=owner.AddComponent<AudioSource>();
        pickup=owner.AddComponent<AudioSource>();
        pickup.playOnAwake=false;
        for(int i=0;i<VoiceCount;i++)
            for(int j=0;j<2;j++) voices[i,j]=owner.AddComponent<AudioSource>();
    }
    AudioClip Part(int voice,int bar,int bpm){
        var old=parts[voice,bar];
        int key=pop?-bpm:bpm;
        if(old && rates[voice,bar]==key)return old;
        if(old)UnityEngine.Object.Destroy(old,6);
        rates[voice,bar]=key;
        return parts[voice,bar]=Make(voice>=10?voice-5:voice%5,bar,voice>=5,bpm,pop);
    }
    public void Preview(AudioClip clip,AudioClip lead=null,float gain=0)=>Audition(clip,.8f,lead,gain);
    void Audition(AudioClip clip,float volume,AudioClip lead=null,float gain=0){
        pickup.Stop();
        preview.Stop();
        preview.clip=clip;
        preview.volume=volume;
        // Leave the transport running so a local audition cannot shift shared beats.
        previewStart=AudioSettings.dspTime+(Paused || mixLevel==0 ? .01 : .045);
        if(lead){
            pickup.clip=lead;
            pickup.volume=gain;
            pickup.PlayScheduled(previewStart);
            previewStart+=lead.length;
        }
        preview.PlayScheduled(previewStart);
    }
    public static float MixLevel(float level,bool audition,float delta){
        return Mathf.MoveTowards(level,audition ? 0 : 1,delta/(audition ? .035f : .18f));
    }
    void UpdateMix(){
        bool audition=Auditioning || Walking || Broadcast;
        float level=MixLevel(mixLevel,audition,Time.unscaledDeltaTime);
        if(level==mixLevel)return;
        mixLevel=level;
        ApplyLevel();
    }
    void ApplyLevel(){
        Vocals.SetLevel(mixLevel);
        Partner.SetLevel(mixLevel);
        band.SetLevel(Solo<0?mixLevel*beatGain:0);
        for(int i=0;i<VoiceCount;i++)for(int j=0;j<2;j++)
            voices[i,j].volume=TrackLevel*(i>=7?gridGain[j]:1);
    }
    public void Hear(int i,int pattern,int bar=0){
        Audition(Part(i>=5?i+5:IslandRoom.Voice(pattern,i),bar,clock.Tempo),.83f);
    }
    public void Listen(int row,bool solo){
        preview.Stop();
        previewStart=0;
        if(solo) Solo=Solo==row?-1:row;
        else {Solo=-1; Muted^=1<<row;}
        ApplyLevel();
        for(int i=0;i<IslandRoom.Groups;i++)
            for(int j=0;j<2;j++){
                bool mute=Solo>=0?Solo!=i:(Muted&(1<<i))!=0;
                voices[i+7,j].mute=mute;
                if(i<7)voices[i,j].mute=mute;
            }
    }
    public void Update(IslandRoom room){
        clock=room;
        UpdateMix();
        if(Paused)return;
        double now=IslandRoom.Now;
        int target=(int)(room.BeatAt(now)/4)+1;
        double wait=room.BarTime(target)-now;
        if(seek){
            seek=false;
            if(wait>.05)PlayBar(room.Current,target-1,AudioSettings.dspTime+.025,now-room.BarTime(target-1)+.025);
        }
        if(target==scheduled || wait>.43)return;
        scheduled=target;
        PlayBar(target>=room.At?room.Next:room.Current,target,AudioSettings.dspTime+wait,0);
    }
    void PlayBar(int mask,int target,double start,double elapsed){
        if(clock.HomeReady)Vocals.PlayBar(target,start,elapsed,clock.TempoAtBar(target));
        if(clock.HomeReady)Partner.PlayBar(target,start,elapsed,clock.TempoAtBar(target));
        if(pop)band.PlayBar(target,start,elapsed,clock.TempoAtBar(target));
        PlayGrid(target,start,elapsed);
        for(int i=0;i<7;i++){
            int bit=i<5?4*i+target%4:20+i;
            if((mask&(1<<bit))==0) continue;
            var v=voices[i,target%2]; v.clip=Part(i>=5?i+5:IslandRoom.Voice(mask,i),target%4,clock.TempoAtBar(target));
            v.timeSamples=(int)(elapsed*Rate);
            v.PlayScheduled(start);
            if(Application.isEditor || Debug.isDebugBuild) Debug.Log($"BAR {target} voice {i} mask {mask}");
        }
    }
    readonly float[] gridGain={1,1},peaks=new float[IslandRoom.Groups];
    readonly AudioClip[] loops=new AudioClip[IslandRoom.Groups];
    readonly int[] gridTempo=new int[IslandRoom.Groups],cached=new int[IslandRoom.PadCount];
    readonly int[] gridMix=new int[IslandRoom.Groups];
    static readonly float[] Pan={0,-.45f,.45f,-.85f,.85f};
    readonly int[] gridTone=new int[IslandRoom.Groups];
    void PlayGrid(int bar,double start,double elapsed){
        int bpm=clock.TempoAtBar(bar);
        float sum=0;
        for(int group=0;group<IslandRoom.Groups;group++){
            int mix=clock.MixSettings(group);
            int tone=clock.Tone(group);
            bool changed=bpm!=gridTempo[group] || gridMix[group]!=mix || gridTone[group]!=tone,active=false;
            for(int k=0;k<5;k++){
                int id=group*5+k,bits=clock.BarSteps(id,bar);
                changed|=bits!=cached[id];active|=bits!=0;
                cached[id]=bits;
            }
            if(changed){
                if(loops[group])UnityEngine.Object.Destroy(loops[group],6);
                gridTempo[group]=bpm;
                gridMix[group]=mix;
                gridTone[group]=tone;
                loops[group]=active?RenderGrid(group,cached,bpm,out peaks[group],mix,tone):null;
            }
            if(!active)continue;
            sum+=peaks[group];
            var source=voices[group+7,bar%2];
            source.panStereo=Pan[mix&7];
            source.clip=loops[group];source.timeSamples=(int)(elapsed*Rate);
            source.PlayScheduled(start);
        }
        float headroom=((bar>=clock.At?clock.Next:clock.Current)&0x60fffff)==0?.93f:.25f;
        gridGain[bar%2]=headroom/Math.Max(headroom,sum);
        for(int i=7;i<VoiceCount;i++)voices[i,bar%2].volume=TrackLevel*gridGain[bar%2];
    }
    public static AudioClip RenderGrid(int group,int[] masks,int bpm,out float peak,int mix=0,int tone=0){
        var data=GridSamples(group,masks,bpm,out peak,mix,tone);
        var clip=AudioClip.Create("Harvest " +group,data.Length,1,Rate,false);
        clip.SetData(data,0);return clip;
    }
    public static float GridPan(int mix)=>Pan[mix&7];
    public static float[] GridSamples(int group,int[] masks,int bpm,out float peak,int mix,int tone=0){
        int size=(int)Math.Round(Rate*240.0/bpm);
        var data=new float[size];
        for(int k=0;k<5;k++){
            int bits=masks[group*5+k];
            if(bits==0)continue;
            var pad=FieldSounds.Pad(group,k,tone);
            for(int j=0;j<16;j++){
                if((bits&(1<<j))==0)continue;
                int offset=j*size/16+(j%2)*((mix>>3)&7)*size/192;
                for(int n=0;n<pad.Length;n++)data[(offset+n)%size]+=.48f*pad[n];
            }
        }
        int echo=(mix>>6)&7;
        if(echo>0){
            int delay=size*3/16;
            var dry=(float[])data.Clone();
            for(int i=0;i<size;i++)data[(i+delay)%size]+=dry[i]*echo*.115f;
        }
        peak=0;
        foreach(float sample in data)peak=Math.Max(peak,Math.Abs(sample));
        if(peak>1){
            for(int i=0;i<size;i++)data[i]/=peak;
            peak=1;
        }
        return data;
    }
    public static AudioClip Make(int row,int bar,bool alt,int bpm=IslandRoom.DefaultTempo,bool pop=false){
        var samples=PartSamples(row,bar,alt,bpm,pop);
        var c=AudioClip.Create($"Garden {row}-{bar}",samples.Length,1,Rate,false);
        c.SetData(samples,0); return c;
    }
    public static float[] PartSamples(int row,int bar,bool alt,int bpm,bool pop=false){
        double beatSamples=Rate*60.0/bpm;
        var samples=new float[(int)Math.Round(4*beatSamples)];
        var rng=new System.Random(879+bar);
        double root=pop?new[]{130.81,146.83,130.81,174.61}[bar]:new[]{146.83,116.54,174.61,130.81}[bar];
        void Note(double beat,double f,double length,double volume,int mode){
            int offset=(int)(beat*beatSamples);
            length*=IslandRoom.DefaultTempo/(double)bpm;
            int key=row==0 && mode==1?2:row==2 && mode==1?1:0;
            var pad=FieldSounds.Pad(row,key);
            double reference=row switch{1=>65.4075,2=>784.89,3=>261.63,4=>784.89,5=>217.15,6=>523.26,_=>51};
            double speed=mode==1?1:f/reference;
            for(int j=0;j<Rate*length && offset+j<samples.Length;j++){
                double t=(double)j/Rate, p=2*Math.PI*f*t;
                double wave=mode switch{
                    0=>Math.Sin(p+13*(1-Math.Exp(-44*t))),
                    1=>rng.NextDouble()*2-1,
                    // Keep the fundamental and expose the pitch on smaller speakers.
                    2=>Math.Sin(p)+.58*Math.Sin(2*p)+.40*Math.Sin(3*p)
                        +.26*Math.Sin(4*p)+.16*Math.Sin(5*p)+.11*Math.Sin(6*p),
                    _=>Math.Sin(p+.62*Math.Sin(2*p)*Math.Exp(-7*t))+.13*Math.Sin(3.01*p)
                };
                double env=mode==2
                    ? Math.Min(1,t*70)*Math.Exp(-1.35*t/length)*Math.Min(1,(length-t)*45)
                    : Math.Min(1,t*(mode<2?1500:115))*Math.Exp(-4*t/length);
                double index=j*speed;
                int n=(int)index;
                double sample=n+1<pad.Length?pad[n]+(pad[n+1]-pad[n])*(index-n):0;
                double weight=mode==2?.18:.52;
                double voice=wave*env*(1-weight)+sample*1.6*weight*Math.Min(1,(length-t)*70);
                samples[offset+j]+=(float)(volume*voice*Math.Min(1,(samples.Length-offset-j)/700.0));
            }
        }
        if(row==5){
            foreach(double b in new[]{.38,.88,1.43,2.38,3.15,3.68}){
                Note(b,b<1.4?218:293,.16,.115,0);
                Note(b,0,.047,.045,1);
            }
        }else if(row==6){
            double[] chimes={3,4,6,8,6,4};
            for(int i=0;i<6;i++){
                double beat=.29+i*.625;
                Note(beat,root*chimes[i],.67,.074,3);
                Note(beat+.31,root*chimes[i],.35,.025,3);
            }
        }else if(row==0){
            foreach(double b in alt?new[]{0,.75,2,2.75,3.5}:new[]{0,1.75,2.5}) Note(b,51,.42,.36,0);
            foreach(double b in new[]{1.02,3.02}) Note(b,0,.19,.24,1);
        }else if(row==1){
            double bass=root/2;
            if(alt){
                Note(.10,bass,.68,.235,2); Note(1.25,bass*2,.27,.19,2);
                Note(1.85,bass*1.5,.39,.21,2); Note(2.60,bass,.54,.24,2);
                Note(3.55,bass*2,.28,.18,2);
            }else{
                Note(.10,bass,1.04,.245,2); Note(1.85,bass*1.5,.43,.21,2);
                Note(2.60,bass,.87,.24,2);
            }
        }else if(row==2){
            for(int k=0;k<8;k++) Note(k*.5+(alt && k%2==1?.15:.05),0,alt?.15:.08,k%2==0?.055:.12,1);
            Note(.55,880,.48,.06,3); Note(3.55,1174.66,.35,.055,3);
        }else if(row==4){
            double[] bells=alt?new[]{6.0,4,3,4,6,8}:new[]{4.0,6,8,6};
            for(int i=0;i<bells.Length;i++) Note((alt?.625:.875)*i+.18,root*bells[i],.78,.106,3);
        }else{
            if(alt){
                double[] steps={2,3,4,3,2,3,4,6};
                for(int n=0;n<8;n++) Note(n*.5,root*steps[n],.64,.15,3);
            }else foreach(double b in new[]{0,2.55}){
                Note(b,root*2,1.5,.112,3); Note(b+.04,root*(bar==(pop?1:0)?2.3784:2.5198),1.4,.09,3);
                Note(b+.08,root*3,1.5,.09,3);
            }
        }
        return samples;
    }
}
