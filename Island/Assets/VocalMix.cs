using System;

// Keep the dry take on disk. Live monitoring and full songs share this 48 kHz path.
internal static class VocalMix {
    const int Rate=StudioRender.Rate;

    public static float[] Microphone(float[] pcm,int rate,int bpm){
        // First convert the device clock, then fit the performance to the song
        // using waveform overlap. Changing BPM must not transpose a human voice.
        if(rate!=Rate)pcm=Resample(pcm,rate);
        float low=0,body=0,air=0,power=0,sibilance=0,gain=1;
        for(int i=0;i<pcm.Length;i++){
            float input=pcm[i];
            low+=.0094f*(input-low);                 // 72 Hz rumble filter
            float dry=input-low;
            body+=.135f*(dry-body);
            air+=.56f*(dry-air);
            float hiss=dry-air;
            sibilance+=.005f*(hiss*hiss-sibilance);
            float deEss=Math.Clamp((sibilance-.001f)*96,0,.65f);
            float voice=dry+.14f*(air-body)-deEss*hiss;
            float square=voice*voice;
            power+=(square>power?.004f:.00024f)*(square-power);
            // Modest make-up gain for quiet words, unity in pauses.
            float target=1+Math.Min(.36f,power*1600);
            if(power>.0324f)target*=MathF.Sqrt(.0648f/(power+.0324f));
            gain+=(target<gain?.008f:.00032f)*(target-gain);
            pcm[i]=Limit(voice*gain);
        }
        return PopBand.FitVoice(pcm,bpm);
    }

    static float[] Resample(float[] pcm,int rate){
        var result=new float[(int)Math.Round((double)pcm.Length*Rate/rate)];
        double step=(double)rate/Rate;
        // Windowed sinc suppresses aliasing from high-rate audio interfaces.
        double cutoff=Math.Min(1,1/step);
        const int radius=12,phases=256;
        var table=new float[phases*2*radius];
        for(int p=0;p<phases;p++){
            double sum=0;
            int row=p*2*radius;
            for(int j=0;j<2*radius;j++){
                double t=j-radius+1-(double)p/phases,x=Math.PI*t*cutoff;
                double w=(x==0?1:Math.Sin(x)/x)*(.5+.5*Math.Cos(Math.PI*t/radius));
                table[row+j]=(float)w;sum+=w;
            }
            for(int j=0;j<2*radius;j++)table[row+j]/=(float)sum;
        }
        for(int i=0;i<result.Length;i++){
            double at=i*step;
            int start=(int)at-radius+1,row=(int)((at-(int)at)*phases)*2*radius;
            float sample=0;
            for(int j=Math.Max(0,-start);j<Math.Min(2*radius,pcm.Length-start);j++)
                sample+=pcm[start+j]*table[row+j];
            result[i]=sample;
        }
        return result;
    }

    static float Limit(float value){
        float over=Math.Abs(value)-.72f;
        return over<=0?value:Math.Sign(value)*(.72f+over/(1+over*4));
    }

    public static float[] Sung(float[] data,int singer){
        // Damped early reflections and a tempo-locked repeat. Keep the
        // consonants out of the feedback path and the dry attacks up front.
        int tap=data.Length*(singer==1?3:2)/64;
        var space=new float[tap];
        float echo=singer==1?.153f:singer==3?.066f:.089f;
        float damped=0,bass=0,power=0,gain=1;
        for(int i=0;i<data.Length;i++){
            float x=data[i],square=x*x;
            power+=(square>power?.0026f:.00019f)*(square-power);
            float target=1.062f-Math.Min(.24f,Math.Max(0,power-.046f)*2.1f);
            gain+=(target<gain?.005f:.00022f)*(target-gain);
            x*=gain;
            int n=i%tap;
            float repeat=space[n];
            float early=.069f*space[(n+tap-1392)%tap]+.045f*space[(n+tap-2137)%tap];
            if(singer==2)early+=.082f*space[(n+tap-882)%tap];
            bass+=.022f*(x-bass);
            damped+=.43f*(x-bass+repeat*.19f-damped);
            space[n]=damped;
            data[i]=Limit(x+early+echo*repeat);
        }
        return data;
    }
}
