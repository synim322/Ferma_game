using UnityEngine;
using System;
public sealed class GardenSound {
    const int Rate=48000;
    readonly AudioClip[,] parts=new AudioClip[12,4];
    public int Solo {get; private set;}=-1;
    public int Muted {get; private set;}
    readonly AudioSource[,] voices=new AudioSource[7,2];
    readonly AudioSource preview;
    int scheduled=-1;
    public GardenSound(GameObject owner){
        preview=owner.AddComponent<AudioSource>();
        for(int i=0;i<7;i++){
            for(int j=0;j<2;j++) voices[i,j]=owner.AddComponent<AudioSource>();
            for(int bar=0;bar<4;bar++){
                if(i>=5){parts[i+5,bar]=Make(i,bar,false);continue;}
                parts[i,bar]=Make(i,bar,false);
                parts[i+5,bar]=Make(i,bar,true);
            }
        }
    }
    public void Hear(int i,int pattern,int bar=0){
        preview.Stop();
        preview.clip=parts[i>=5?i+5:IslandRoom.Voice(pattern,i),bar];
        preview.volume=.83f;
        preview.Play();
    }
    public void Listen(int row,bool solo){
        preview.Stop();
        if(solo) Solo=Solo==row?-1:row;
        else {Solo=-1; Muted^=1<<row;}
        for(int i=0;i<7;i++)
            for(int j=0;j<2;j++)
                voices[i,j].mute=Solo>=0?Solo!=i:(Muted&(1<<i))!=0;
    }
    public void Update(IslandRoom room){
        double now=IslandRoom.Now;
        int target=IslandRoom.Tick+1;
        double wait=target*IslandRoom.Bar-now;
        if(target==scheduled || wait>.43 || wait<.035) return;
        scheduled=target;
        int mask=target>=room.At?room.Next:room.Current;
        double start=AudioSettings.dspTime+wait;
        for(int i=0;i<7;i++){
            int bit=i<5?4*i+target%4:20+i;
            if((mask&(1<<bit))==0) continue;
            var v=voices[i,target%2]; v.clip=parts[i>=5?i+5:IslandRoom.Voice(mask,i),target%4]; v.PlayScheduled(start);
            if(Application.isEditor || Debug.isDebugBuild) Debug.Log($"BAR {target} voice {i} mask {mask}");
        }
    }
    public static AudioClip Make(int row,int bar,bool alt){
        var samples=new float[120000];
        var rng=new System.Random(879+bar);
        double root=new[]{146.83,116.54,174.61,130.81}[bar];
        void Note(double beat,double f,double length,double volume,int mode){
            int offset=(int)(beat*30000);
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
                samples[offset+j]+=(float)(volume*wave*env*Math.Min(1,(samples.Length-offset-j)/700.0));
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
                Note(b,root*2,1.5,.112,3); Note(b+.04,root*(bar==0?2.3784:2.5198),1.4,.09,3);
                Note(b+.08,root*3,1.5,.09,3);
            }
        }
        var c=AudioClip.Create($"Garden {row}-{bar}",samples.Length,1,Rate,false);
        c.SetData(samples,0); return c;
    }
}
