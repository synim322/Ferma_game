using System;
using System.IO;
using UnityEngine;

// The same vocal samples feed the live transport and the stereo master.
// Release playback never edits the shared grid or changes the room clock.
public static class StudioRender {
    public const int Rate=48000;
    public const int CurrentSound=2;
    static readonly float[] Melody={1.10f,1.05f,1.19f,1.06f,1.12f,1.19f,1.12f,1.00f};
    static readonly float[] Pitch={1,1.34f,1.11f,.74f};
    static float[] words;
    static int wordRate;
    public static float Gain(int db)=>Mathf.Pow(10,db*.05f);
    static int Frames(int bpm)=>(int)Math.Round(Rate*960.0/bpm);
    static float Sample(float[] data,double pos){
        int i=(int)pos;
        if(i>=data.Length-1)return 0;
        return data[i]+(data[i+1]-data[i])*(float)(pos-i);
    }
    static float[] Samples(AudioClip clip){
        if(!clip || clip.channels!=1)throw new InvalidDataException("Нет монофайла голоса.");
        var data=new float[clip.samples];
        if(!clip.GetData(data,0))throw new InvalidDataException("Не прочитан файл голоса.");
        return data;
    }
    public static float[] Voice(Verse v,int bpm,AudioClip take=null,int soundVersion=1,bool chorus=false){
        bool legacy=soundVersion==0;
        bool sung=v.mode==Verse.Singer && !legacy;
        if(sung && chorus && v.HasChorus){
            var hook=Chorus(v,bpm,soundVersion,out var harmony);
            if(harmony!=null)for(int n=0;n<hook.Length;n++)hook[n]+=harmony[n];
            return hook;
        }
        var data=sung?PopBand.Sing(v.notes,v.singer,bpm,soundVersion):null;
        if(v.mode==Verse.Mic){
            bool opened=!take;
            if(opened)take=VocalTake.Read(v.take,v.bpm);
            try{
                var pcm=Samples(take);
                if(soundVersion>=2)data=VocalMix.Microphone(pcm,take.frequency,bpm);
                else{
                    data=new float[Frames(bpm)];
                    double step=(double)pcm.Length/data.Length;
                    for(int n=0;n<data.Length;n++)data[n]=Sample(pcm,step*n);
                }
            }finally{
                if(opened){
                    if(Application.isPlaying)UnityEngine.Object.Destroy(take);
                    else UnityEngine.Object.DestroyImmediate(take);
                }
            }
        }else if(v.mode==Verse.Singer && legacy){
            data=new float[Frames(bpm)];
            if(words==null){
                var bank=Resources.Load<AudioClip>("Island/DenisWords");
                words=Samples(bank);wordRate=bank.frequency;
            }
            for(int i=0;i<Verse.Length;i++){
                int word=i*Verse.Options+v.notes[i]-'0';
                int start=i*data.Length/8,span=(i+1)*data.Length/8-start;
                double pitch=Pitch[v.singer]*Melody[i];
                double step=pitch*wordRate/Rate;
                double p=0;
                float low=0;
                for(int j=0;j<span && p<wordRate*.968;j++){
                    float a=Sample(words,word*wordRate+p);
                    if(v.singer==3){
                        low+=.17f*(a-low);
                        a=(low+.38f*a)/(1+.65f*Math.Abs(low));
                    }
                    float fade=Math.Min(1,Math.Min(span-j,(float)((wordRate*.968-p)/step))/280);
                    data[start+j]=a*fade;
                    // Lychee bends the pitch throughout each syllable.
                    p+=v.singer==2?step*(1+.045*Math.Sin(j*2*Math.PI*5.8/Rate)):step;
                }
            }
            if(v.singer==1){
                int delay=Rate*93/1000;
                for(int n=data.Length-1;n>=delay;n--)data[n]+=.26f*data[n-delay];
            }
        }
        return Shift(data??new float[Frames(bpm)],v.shift);
    }
    // Both the four-bar monitor and the finished mix use these same performances.
    public static float[] Chorus(Verse v,int bpm,int soundVersion,out float[] harmony){
        harmony=null;
        var lead=Shift(PopBand.Sing(v.chorus,v.GroupActive?v.chorusSinger:v.singer,bpm,soundVersion),v.shift);
        if(v.GroupActive){
            // Each singer's bank already has a distinct melody. Let the lead consonants through first.
            harmony=Shift(PopBand.Sing(v.chorus,v.backingSinger,bpm,soundVersion),v.shift+22);
            for(int i=0;i<lead.Length;i++){
                lead[i]*=.91f;
                harmony[i]*=i<lead.Length/2?.40f:.52f;
            }
        }
        return lead;
    }
    static float[] Shift(float[] data,int ms){
        if(ms!=0){
            int offset=(data.Length+ms*(Rate/1000))%data.Length;
            Array.Reverse(data);
            Array.Reverse(data,0,offset);
            Array.Reverse(data,offset,data.Length-offset);
        }
        return data;
    }
    public static float[] Master(IslandRoom.Song song){
        int frames=Frames(song.bpm);
        var stereo=new float[frames*2];
        void Mix(float[] mono,int bar,float gain,float pan=0){
            int start=bar*frames/4;
            int count=Math.Min(mono.Length,frames-start);
            float left=gain*Math.Min(1,1-pan),right=gain*Math.Min(1,1+pan);
            for(int i=0,n=start*2;i<count;i++,n+=2){
                stereo[n]+=mono[i]*left;
                stereo[n+1]+=mono[i]*right;
            }
        }
        float level=Gain(song.verse?.beatDb??0);
        bool pop=PopBand.Arranged(song);
        for(int bar=0;bar<4;bar++)for(int row=0;row<7;row++){
            int bit=row<5?4*row+bar:20+row;
            if((song.pattern&(1<<bit))==0)continue;
            bool alt=row>=5 || IslandRoom.Voice(song.pattern,row)>=5;
            Mix(GardenSound.PartSamples(row,bar,alt,song.bpm,pop),bar,level);
        }
        var grid=new float[IslandRoom.Groups][];
        float sum=0;
        for(int group=0;group<grid.Length;group++){
            bool active=false;
            for(int k=0;k<5;k++)active|=song.steps[group*5+k]!=0;
            if(!active)continue;
            grid[group]=GardenSound.GridSamples(group,song.steps,song.bpm,out float peak,song.mix[group],song.Tone(group));
            sum+=peak;
        }
        float headroom=(song.pattern&0x60fffff)==0?.93f:.25f;
        for(int i=0;i<grid.Length;i++)if(grid[i]!=null)
            for(int bar=0;bar<4;bar++)Mix(grid[i],bar,level*headroom/Math.Max(headroom,sum),GardenSound.GridPan(song.mix[i]));
        void Overdub(Verse v){
            if(v==null || v.mode==0)return;
            float gain=song.soundVersion==0?.48f:v.mode==Verse.Singer?.87f:.58f;
            Mix(Voice(v,song.bpm,soundVersion:song.soundVersion),0,gain*Gain(v.voiceDb),v.pan*.2f);
        }
        if(PopBand.Bars(song)==16)stereo=PopBand.Arrange(song,stereo);
        else{Overdub(song.verse);Overdub(song.harmony);}
        // Gently compress short drum peaks before peak normalization.
        if(song.soundVersion>=1)for(int i=0;i<stereo.Length;i++){
            float v=stereo[i],over=Math.Abs(v)-.46f;
            if(over>0)stereo[i]=Math.Sign(v)*(.46f+over/(1+over*2.7f));
        }
        float top=0;
        foreach(float a in stereo)top=Math.Max(top,Math.Abs(a));
        float normalize=Math.Min(2,.89f/Math.Max(top,.0001f));
        for(int i=0;i<stereo.Length;i++)stereo[i]*=normalize;
        return stereo;
    }
}
