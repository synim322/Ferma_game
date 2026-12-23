using UnityEngine;
using UnityEngine.InputSystem;
using System;

public partial class Garden {
    int recording=-1;
    float recordTime;
    bool libraryPads=true;
    int SourceIndex=>near>=7?near-2:near==2?2:-1;
    bool NewSound=>SourceIndex>=0 && !room.Complete(SourceIndex);
    string RecorderPrompt(){
        if(farmHint!=null)return farmHint;
        if(recording>=0)return "E   Идёт запись…";
        if(NewSound)return "E   Удерживай для записи   ·   "+(near>=7?Track[near-7]:room.LegacyGarden?titles[near]:"Шорох");

        return Prompt();
    }
    void RecordInput(Keyboard k){
        bool active=!studio && !map && !inventory && near>=0 && room.Connected && k!=null;
        if(!active || !k.eKey.isPressed || recording!=near || !NewSound){
            recordTime=0;recording=-1;
        }
        if(!active)return;
        if(k.eKey.wasPressedThisFrame){
            if(!NewSound){Interact();return;}
            recording=near;
            PreviewPad(room.NextFruit(SourceIndex));
        }
        if(recording>=0)AdvanceRecording(Time.deltaTime);
    }
    void AdvanceRecording(float seconds){
        recordTime+=seconds;
        if(recordTime<1)return;
        recording=-1;recordTime=0;
        padGroup=SourceIndex;
        if(padGroup<0)return;
        room.Act(padGroup==2?IslandRoom.Collect+2:IslandRoom.Discover+padGroup-5);
        notice="Запись готова   ·   I → Звуки";
        messageTime=Time.time+2.5f;
    }
    readonly AudioClip[,,] bank=new AudioClip[IslandRoom.Groups,5,IslandRoom.ToneCount];
    string GroupName(int i)=>i<5?sources[i]:i<7?Track[i-5]:IslandRoom.Species[i-7+4];
    void Pads(float x,float y){
        for(int i=0;i<IslandRoom.Groups;i++){
            float top=y+70+i*29;
            Label(new Rect(x+8,top,160,26),GroupName(i),15,room.Owns(i*5)?paper:secondary);
            for(int j=0;j<5;j++){
                bool open=room.Owns(i*5+j);
                Rect r=new Rect(x+166+j*103,top,96,26);
                Fill(r,open?colors[i%5]:new Color(.2f,.22f,.34f));
                if(Label(r,open?FieldSounds.PadName(i,j,room.Tone(i)):"·",i>=7?13:15,open?ink:paper,open)){
                    PreviewPad(i*5+j);
                }
            }
        }
        Label(new Rect(x,y+509,700,40),"Сыграй отдельные звуки. Партии для общей песни доступны на пульте.",16,paper);
    }
}

public static class FieldSounds {
    public static readonly string[,] Names={
        {"Бочка","Щелчок","Хлопок","Том","Шейкер"},
        {"Саб","Бархат","Пружина","Дерево","Гул"},
        {"Капля","Плеск","Роса","Ливень","Волна"},
        {"Клавиша","Струна","Щипок","Аккорд","Флейта"},
        {"Звон","Ветер","Искра","Куранты","Стекло"},
        {"Конга","Бонго","Обод","Клавес","Тумба"},
        {"Луч","Лёд","Эхо","Сияние","Комета"},
        {"Дудка ре","Дудка фа","Дудка соль","Дудка ля","Дудка до"},
        {"Рожок ре","Рожок фа","Рожок соль","Рожок ля","Рожок до"},
        {"Звон ре","Звон фа","Звон соль","Звон ля","Звон до"},
        {"Бум","Тук","Кок","Так","Щелчок"},
        {"Песок","Зёрна","Шорох","Дождик","Взмах"},
        {"Язычок ре","Язычок фа","Язычок соль","Язычок ля","Язычок до"},
        {"Чаша ре","Чаша фа","Чаша соль","Чаша ля","Чаша до"},
        {"Луна ре","Луна фа","Луна соль","Луна ля","Луна до"}
    };
    const int rate=48000;
    public static readonly string[] Timbres={"Оригинал","Искры","Перекличка","Бархат","Созвездие"};
    static readonly float[][] pads=new float[IslandRoom.PadCount*IslandRoom.ToneCount][];
    public static string ToneName(int row,int tone)=>tone!=IslandRoom.TourTone?Timbres[tone]:
        row==0?"Морские барабаны":row==3?"Кото":"Неоновый синт";
    static readonly float[] WorldScale={293.665f,349.228f,392f,440f,523.251f};
    static readonly string[] SeaDrums={"Прилив","Отлив","Ракушка","Брызги","Прибой"};
    static readonly string[] Notes={"ре","фа","соль","ля","до"};
    public static string PadName(int group,int key,int grade)=>grade!=IslandRoom.TourTone?Names[group,key]:
        group==0?SeaDrums[key]:(group==3?"Кото ":"Синт ")+Notes[key];
    static float[] TourSamples(int group,int key){
        var result=new float[rate];
        var rng=new System.Random(group*17+key);
        double f=WorldScale[key],w=2*Math.PI*f;
        double noise=0;
        for(int i=0;i<result.Length;i++){
            double t=i/(double)rate,a=t*w;
            double random=2*rng.NextDouble()-1;
            noise+=.38*(random-noise);
            double sample;
            if(group==0){
                // Falling drum head pitch, shell resonance and a splash of filtered noise.
                double phase=a*(.32+.035*key)+4*(1-Math.Exp(-60*t));
                sample=(.69*Math.Sin(phase)+.21*Math.Sin(phase*1.52))*Math.Exp(-(9+key)*t)
                    +(.27+.1*key)*noise*Math.Exp(-26*t);
            }else if(group==3){
                // Stiff plucked string with a short plectrum click and a beating overtone.
                double p=a+1.3*(1-Math.Exp(-50*t));
                sample=.51*Math.Sin(p)*Math.Exp(-4*t)+.18*Math.Sin(p*2.006)*Math.Exp(-7*t)
                    +.14*Math.Sin(p*3.017)*Math.Exp(-9*t)+.34*noise*Math.Exp(-110*t);
            }else{
                double p=a*.5;
                sample=(.42*Math.Sin(p+1.75*Math.Sin(a)*Math.Exp(-6*t))+
                    .24*Math.Sin(1.007*p)+.14*Math.Sin(3*p))*Math.Exp(-3.7*t);
            }
            result[i]=(float)(sample*Math.Min(1,t*(group==4?90:850))*Math.Min(1,(rate-1-i)/1400.0));
        }
        return result;
    }
    public static float[] Pad(int group,int key,int grade=0){
        if(!IslandRoom.ValidTone(group,grade))grade=0;
        int index=group*5+key+grade*IslandRoom.PadCount;
        if(pads[index]!=null)return pads[index];
        if(grade==IslandRoom.TourTone)return pads[index]=TourSamples(group,key);
        if(grade!=0)return pads[index]=Variation(Pad(group,key),grade);
        if(group>=11)return pads[index]=Bloom(group,key);
        bool extra=group>=IslandRoom.BaseGroups;
        var source=Resources.Load<AudioClip>(extra?"Island/EnsemblePads":"Island/GardenPads");
        int offset=extra?index-35:index;
        var data=new float[rate];
        if(!source || source.channels!=1 || source.frequency!=rate || source.samples!=rate*(extra?20:35) ||
            !source.GetData(data,offset*rate))throw new InvalidOperationException("Missing or invalid 48 kHz mono sound bank for group "+group);
        return pads[index]=data;
    }
    // Same one-second mono format and D minor pentatonic scale as the island pads.
    static float[] Bloom(int group,int key){
        double hz=new[]{293.665,349.228,391.995,440,523.251}[key];
        var noise=new System.Random(704+key);
        var data=new float[rate];
        double last=0;
        for(int i=0;i<rate;i++){
            double t=i/(double)rate,p=2*Math.PI*hz*t;
            double value;
            if(group==11){
                double n=noise.NextDouble()-.5;
                value=(n-last)*Math.Exp(-t*(24-key*4))*(.74+.26*Math.Cos((110+key*19)*t));
                last=n;
            }else if(group==12){
                value=.55*Math.Sin(p)*Math.Exp(-6*t)+.29*Math.Sin(3.08*p)*Math.Exp(-24*t);
            }else if(group==13){
                value=(.52*Math.Sin(p+.8*Math.Sin(p*2)*Math.Exp(-6*t))+.18*Math.Sin(p*2.013))*Math.Exp(-3.8*t);
            }else{
                value=(.42*Math.Sin(p*.5+.14*Math.Sin(t*30))+.27*Math.Sin(.503*p)+.12*Math.Sin(p*1.5))
                    *Math.Min(1,t*17)*Math.Exp(-3*t);
            }
            data[i]=(float)(value*Math.Min(1,t*600)*Math.Min(1,(1-t)*25));
        }
        return data;
    }
    static float[] Variation(float[] source,int grade){
        // Keep the original attack. A new layer follows the pitch and texture of this plant.
        var result=new float[source.Length];
        float Note(double frame){
            if(frame<0 || frame>=source.Length-1)return 0;
            int n=(int)frame;
            return source[n]+(source[n+1]-source[n])*(float)(frame-n);
        }
        for(int i=0;i<result.Length;i++){
            float layer=grade switch {
                1=>Note((i-rate*.018)*2),
                2=>.64f*Note(i-rate*.124)+.36f*Note((i-rate*.248)*1.5),
                3=>Note(i*.5f),
                _=>.45f*Note((i-rate*.045)*1.5)+.35f*Note((i-rate*.108)*2)+.2f*Note((i-rate*.18)*3)
            };
            result[i]=(.63f*source[i]+.37f*layer)*Math.Min(1f,(result.Length-1-i)/(rate*.018f));
        }
        return result;
    }
    public static AudioClip Create(int group,int key,int grade=0){
        var data=Pad(group,key,grade);
        var clip=AudioClip.Create(PadName(group,key,grade),data.Length,1,rate,false);
        clip.SetData(data,0);return clip;
    }
}
