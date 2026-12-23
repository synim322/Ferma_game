using System;
using System.IO;
using UnityEngine;

// Each original score has two performances with separate keys, bass and drums.
// Each word in a row follows the same melodic contour, independently of the text.
public static class PopBand {
    const int Rate=24000, Loop=10*Rate;
    static readonly double[] Starts={.012,.91,1.81,2.70,5.01,5.91,6.81,7.53};
    static readonly AudioClip[] vocals=new AudioClip[4];
    static readonly AudioClip[] studioVocals=new AudioClip[4];
    static AudioClip keys,rhythm;
    static int cachedTempo,cachedBeat;
    static readonly float[][] band=new float[2][];
    public static readonly string[] Names={"Свой бит","Манго","Полночь","Искры"};
    public static bool Enabled(Verse verse)=>verse!=null && verse.beat>=1 && verse.beat<=3;
    public static bool Standalone(Verse verse)=>Enabled(verse) && !verse.layerBeat;
    public static bool Arranged(IslandRoom.Song song)=>song.soundVersion>=1 && Enabled(song.verse);
    public static int Bars(Verse lead,Verse guest=null)=>Enabled(lead) || lead?.HasChorus==true || guest?.HasChorus==true?16:4;
    public static int Bars(IslandRoom.Song song)=>song.soundVersion>=1?Bars(song.verse,song.harmony):4;
    public static int WordAt(double position){
        double t=position%16*60/96;
        int i=0;
        while(i+1<Starts.Length && Starts[i+1]<=t)i++;
        return i;
    }
    static AudioClip Bank(string name,int channels,int frames,int rate=Rate){
        var clip=Resources.Load<AudioClip>("Island/"+name);
        if(!clip || clip.frequency!=rate || clip.channels!=channels || clip.samples!=frames)
            throw new InvalidDataException("Invalid studio bank: "+name);
        return clip;
    }

    // Waveform-similarity overlap-add. Change tempo without transposing the
    // singer. All channels use the same splice points to keep their phase.
    internal static float[] FitVoice(float[] source,int bpm)=>Fit(source,1,bpm,StudioRender.Rate);
    static float[] Fit(float[] source,int channels,int bpm,int rate=Rate){
        int frames=(int)Math.Round(rate*960.0/bpm),inputFrames=source.Length/channels;
        if(frames==inputFrames)return source;
        var output=new float[frames*channels];
        int scale=rate/Rate,hop=480*scale,search=124*scale;
        for(int at=0;at<frames;at+=hop){
            int ideal=Math.Min(inputFrames-2*hop,(int)((long)at*inputFrames/frames));
            int best=ideal;
            if(at>0 && ideal>search){
                double score=double.NegativeInfinity;
                int begin=ideal-search,end=Math.Min(ideal+search,inputFrames-2*hop);
                // The first pass finds the right period. The second aligns the waveform.
                for(int pass=0;pass<2;pass++){
                    int stride=pass==0?6:1;
                    for(int p=begin;p<=end;p+=stride){
                        double cross=0,power=1e-8;
                        for(int j=0;j<hop && j+at<frames;j+=6*scale){
                            float a=output[(j+at)*channels],b=source[(j+p)*channels];
                            cross+=a*b;
                            power+=a*a+b*b;
                        }
                        double fit=cross/power-.00018*Math.Abs(p-ideal)/scale;
                        if(fit>score){best=p;score=fit;}
                    }
                    begin=Math.Max(0,best-5);end=Math.Min(inputFrames-2*hop,best+5);
                }
            }
            int size=Math.Min(2*hop,frames-at);
            for(int j=0;j<size;j++){
                float w=at==0 || j>=hop?1:j/(float)hop;
                w=w*w*(3-2*w);
                int dst=(at+j)*channels,src=(best+j)*channels;
                for(int c=0;c<channels;c++)output[dst+c]+=(source[src+c]-output[dst+c])*w;
            }
        }
        return output;
    }
    static float[] ToMixRate(float[] input,int channels,int bpm){
        int size=(int)Math.Round(StudioRender.Rate*960.0/bpm);
        var data=new float[size*channels];
        for(int n=0;n<size;n++){
            int i=Math.Min(n/2*channels,input.Length-channels),next=Math.Min(i+channels,input.Length-channels);
            for(int c=0;c<channels;c++)data[n*channels+c]=(n&1)==0?input[i+c]:(input[i+c]+input[next+c])*.5f;
        }
        return data;
    }
    public static float[] Sing(string notes,int singer,int bpm,int version){
        bool studio=version>=2;
        int rate=studio?StudioRender.Rate:Rate,slot=rate*3/2;
        var banks=studio?studioVocals:vocals;
        if(!banks[singer])banks[singer]=Bank((studio?"StudioVoice":"Sung")+singer,1,slot*40,rate);
        var source=new float[rate*10];
        var word=new float[slot];
        for(int i=0;i<8;i++){
            int index=5*i+notes[i]-'0';
            if(!banks[singer].GetData(word,index*slot))throw new InvalidDataException("Missing vocal syllable");
            int start=(int)(Starts[i]*rate);
            for(int n=0;n<slot;n++)source[start+n]+=word[n];
        }
        if(studio)return VocalMix.Sung(FitVoice(source,bpm),singer);
        var mono=ToMixRate(Fit(source,1,bpm),1,bpm);
        // Keep the attacks clear. Only the tails get a short, tempo-locked return.
        int tap=mono.Length*(singer==1?3:2)/64;
        float echo=singer==1?.175f:.096f;
        for(int n=0;n<mono.Length;n++){
            if(n>=tap)mono[n]+=echo*mono[n-tap];
            if(n>=1392)mono[n]+=.074f*mono[n-1392];
            if(singer==2 && n>=882)mono[n]+=.135f*mono[n-882];
        }
        return mono;
    }
    static float[] Band(int bpm,int beat,int section){
        if(cachedTempo!=bpm || cachedBeat!=beat){
            cachedTempo=bpm;cachedBeat=beat;band[0]=band[1]=null;
        }
        if(band[section]!=null)return band[section];
        if(!keys)keys=Bank("JamKeys",2,Loop*6);
        if(!rhythm)rhythm=Bank("JamRhythm",2,Loop*6);
        var hi=new float[Loop*2];
        var low=new float[Loop*2];
        int offset=((beat-1)*2+section)*Loop;
        if(!keys.GetData(hi,offset) || !rhythm.GetData(low,offset))
            throw new InvalidDataException("Missing studio instruments");
        var stems=new float[Loop*4];
        for(int i=0;i<Loop;i++){
            stems[i*4]=hi[i*2];stems[i*4+1]=hi[i*2+1];
            stems[i*4+2]=low[i*2];stems[i*4+3]=low[i*2+1];
        }
        return band[section]=ToMixRate(Fit(stems,4,bpm),4,bpm);
    }
    static int Parts(int pattern,Func<int,int> pad){
        int mask=0;
        for(int row=0;row<2;row++){
            bool active=(pattern&(15<<(row*4)))!=0;
            for(int k=0;k<5;k++)active|=pad(row*5+k)!=0;
            if(active)mask|=1<<row;
        }
        return mask;
    }
    public static int Parts(IslandRoom room)=>Parts(room.Next,room.StepMask);
    // Drop backing bass and drums when the player supplies those parts.
    static float Rhythm(float[] kit,int i,int mask,float drums,float bass)=>
        ((mask&1)==0?kit[i+3]*drums:0)+((mask&2)==0?kit[i+2]*bass:0);

    public static AudioClip Live(int bpm,int mask,int beat){
        float[] stems=Band(bpm,beat,1);
        var data=new float[stems.Length/2];
        for(int i=0,j=0;i<stems.Length;i+=4,j+=2){
            float body=Rhythm(stems,i,mask,.68f,.57f);
            data[j]=stems[i]*.62f+body;data[j+1]=stems[i+1]*.62f+body;
        }
        var clip=AudioClip.Create(Names[beat],data.Length/2,2,StudioRender.Rate,false);
        clip.SetData(data,0);return clip;
    }

    // A two-bar pickup, verse, instrumental answer, chorus, last line and outro.
    static readonly int[] SourceBar={0,1, 0,1,2,3, 2,3, 0,1,2,3, 2,3, 0,1};
    public enum Section { Intro,Verse,Break,Chorus,Answer,Outro }
    public static bool Alternating(IslandRoom.Song song)=>song.harmony!=null && song.harmony.mode!=0 &&
        (song.verse.HasChorus || song.harmony.HasChorus);
    public static Section SectionAt(int bar,bool alternate){
        if(alternate)return bar<8?Section.Verse:Section.Chorus;
        return bar<2?Section.Intro:bar<6?Section.Verse:bar<8?Section.Break:
            bar<12?Section.Chorus:bar<14?Section.Answer:Section.Outro;
    }
    public static int PhraseBar(int bar,bool alternate)=>alternate?bar%4:SourceBar[bar];
    public static float[] Arrange(IslandRoom.Song song,float[] beat){
        int loop=beat.Length/2,bpm=song.bpm;
        bool preset=Enabled(song.verse),standalone=Standalone(song.verse);
        int mask=standalone?0:Parts(song.pattern,index=>song.steps[index]);
        float level=StudioRender.Gain(song.verse.beatDb);
        var vocal=StudioRender.Voice(song.verse,bpm,soundVersion:song.soundVersion);
        bool duo=song.harmony!=null && song.harmony.mode!=0;
        var other=duo?StudioRender.Voice(song.harmony,bpm,soundVersion:song.soundVersion):null;
        float[] support=null,otherSupport=null;
        var hookVoice=song.verse.HasChorus?StudioRender.Chorus(song.verse,bpm,song.soundVersion,out support):vocal;
        bool alternate=Alternating(song);
        var otherHook=duo && song.harmony.HasChorus?StudioRender.Chorus(song.harmony,bpm,song.soundVersion,out otherSupport):other;
        var verse=preset?Band(bpm,song.verse.beat,0):null;
        var chorus=preset?Band(bpm,song.verse.beat,1):null;
        var mix=new float[beat.Length*4];
        float vocalEnvelope=0;
        for(int bar=0;bar<16;bar++){
            int start=bar*loop/4,stop=(bar+1)*loop/4;
            // In a two-section duet each player gets a full verse and a full chorus.
            int from=PhraseBar(bar,alternate)*loop/4;
            var section=SectionAt(bar,alternate);
            bool line=section==Section.Verse,hook=section==Section.Chorus,answer=section==Section.Answer;
            var first=hook || answer?hookVoice:vocal;
            var second=hook || answer?otherHook:other;
            var kit=line?verse:chorus;
            float body=bar==0?.08f:bar==1?.44f:bar>=14?.28f:line?.52f:.72f;
            float keysGain=line?.58f:hook?.6f:answer?.44f:.83f;
            float beatGain=standalone?0:bar==0?.22f:bar==15?.24f:.74f;
            if(!preset)beatGain=1;
            float lead=(line?1:hook?(duo?.74f:1):answer?(duo?0:.8f):0)*StudioRender.Gain(song.verse.voiceDb);
            float backing=duo?(hook?.74f:answer?1:0)*StudioRender.Gain(song.harmony.voiceDb):0;
            if(alternate){
                bool guest=bar%8>=4;
                lead=guest?0:StudioRender.Gain(song.verse.voiceDb);
                backing=guest?StudioRender.Gain(song.harmony.voiceDb):0;
            }
            var harmony=hook || answer?(backing>0?otherSupport:support):null;
            float harmonyGain=backing>0?backing:lead;
            if(answer && harmony!=null){lead*=.40f;harmonyGain*=2;}
            float pan1=song.verse.pan*.2f,pan2=duo?song.harmony.pan*.2f:0;
            if(duo && pan1==0 && pan2==0){pan1=-.18f;pan2=.18f;}
            float harmonyPan=(backing>0?pan2:pan1)*.7f+.27f;
            for(int i=start;i<stop;i++){
                int n=Math.Min(from+i-start,loop-1);
                int k=n*4;
                float rhythm=preset?Rhythm(kit,k,mask,body,body*.87f)*level:0;
                float a=first[n]*lead,b=duo?second[n]*backing:0;
                float h=harmony!=null?harmony[n]*harmonyGain:0;
                float activity=Math.Min(1,Math.Abs(a)+Math.Abs(b)+Math.Abs(h));
                if(song.soundVersion>=2){
                    // Follow phrases instead of modulating the keys at vocal frequencies.
                    vocalEnvelope+=(activity>vocalEnvelope?.003f:.00021f)*(activity-vocalEnvelope);
                    activity=Math.Min(1,1.56f*vocalEnvelope);
                }
                float duck=1-.18f*activity;
                float fade=Math.Min(1,Math.Min(i/750f,(loop*4-1-i)/(.35f*loop)));
                for(int c=0;c<2;c++){
                    int index=i*2+c;
                    int sign=c==0?-1:1;
                    float dry=a*Math.Min(1,1+pan1*sign)+b*Math.Min(1,1+pan2*sign);
                    dry+=h*Math.Min(1,1+harmonyPan*sign);
                    float value=beat[2*n+c]*beatGain+rhythm+(preset?kit[k+c]*keysGain*level*duck:0);
                    mix[index]=fade*(value+dry*.93f);
                }
            }
        }
        return mix;
    }
}
