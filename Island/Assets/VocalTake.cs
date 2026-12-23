using System;
using System.IO;
using UnityEngine;

// The only persistent recording is the mono PCM WAV explicitly kept by the player.
// Titles and device names are never used as file paths.
public static class VocalTake {
    const int MaxRate=96000;
    static string Folder=>Path.Combine(Application.persistentDataPath,"Takes");
    static string Filename(string id)=>Path.Combine(Folder,Guid.ParseExact(id,"N").ToString("N")+".wav");
    static int Frames(int rate,int bpm)=>(int)Math.Round(rate*960.0/bpm);
    public static bool Exists(string id,int bpm){
        if(!Guid.TryParseExact(id,"N",out _) || !IslandRoom.ValidTempo(bpm))return false;
        try{ReadPcm(id,bpm,out _);return true;}
        catch(Exception e) when(e is IOException || e is UnauthorizedAccessException || e is InvalidDataException){return false;}
    }

    public static AudioClip Create(float[] samples,int rate){
        var clip=AudioClip.Create("Вокал",samples.Length,1,rate,false);
        clip.SetData(samples,0);
        return clip;
    }
    public static string Save(AudioClip clip){
        string id=Guid.NewGuid().ToString("N");
        var samples=new float[clip.samples];
        if(!clip.GetData(samples,0))throw new IOException();
        int bytes=samples.Length*2;
        Directory.CreateDirectory(Folder);
        using var output=new BinaryWriter(File.Open(Filename(id),FileMode.CreateNew,FileAccess.Write));
        output.Write(0x46464952);output.Write(36+bytes); // RIFF
        output.Write(0x45564157);output.Write(0x20746d66); // WAVE fmt
        output.Write(16);output.Write((short)1);output.Write((short)1);
        output.Write(clip.frequency);output.Write(clip.frequency*2);
        output.Write((short)2);output.Write((short)16);
        output.Write(0x61746164);output.Write(bytes);
        foreach(float value in samples)output.Write((short)(Mathf.Clamp(value,-1,1)*32767));
        return id;
    }
    public static AudioClip Read(string id,int bpm){
        var samples=ReadPcm(id,bpm,out int rate);
        return Create(samples,rate);
    }
    static float[] ReadPcm(string id,int bpm,out int rate){
        using var input=new BinaryReader(File.OpenRead(Filename(id)));
        if(input.ReadInt32()!=0x46464952 || input.ReadInt32()!=input.BaseStream.Length-8 ||
            input.ReadInt32()!=0x45564157 || input.ReadInt32()!=0x20746d66 || input.ReadInt32()!=16 ||
            input.ReadInt16()!=1 || input.ReadInt16()!=1)throw new InvalidDataException();
        rate=input.ReadInt32();
        if(rate<8000 || rate>MaxRate || input.ReadInt32()!=2*rate || input.ReadInt16()!=2 ||
            input.ReadInt16()!=16 || input.ReadInt32()!=0x61746164)throw new InvalidDataException();
        int count=Frames(rate,bpm);
        if(input.ReadInt32()!=2*count || input.BaseStream.Length!=44+2*count)throw new InvalidDataException();
        var samples=new float[count];
        for(int i=0;i<count;i++)samples[i]=input.ReadInt16()/32768f;
        return samples;
    }

    public sealed class Capture {
        readonly string device;
        readonly AudioClip source;
        readonly double armed;
        readonly float[] meter;
        int first=-1;
        public int Tempo {get;}
        public double StartBeat {get;private set;}
        public float Level {get;private set;}
        public bool Ready=>first>=0;
        public Capture(string name,int bpm){
            device=name;
            Tempo=bpm;
            Microphone.GetDeviceCaps(name,out int min,out int max);
            int rate=max==0?44100:Mathf.Clamp(44100,min,max);
            if(rate<8000 || rate>MaxRate)throw new InvalidOperationException();
            source=Microphone.Start(name,false,40,rate);
            if(!source)throw new InvalidOperationException();
            armed=Time.realtimeSinceStartupAsDouble;
            meter=new float[source.channels*512];
        }
        public void Close(){
            try{Microphone.End(device);}
            catch(Exception e) when(e is UnityException || e is ArgumentException){Debug.LogWarning(e.Message);}
            finally{UnityEngine.Object.Destroy(source);}
        }
        public AudioClip Poll(IslandRoom clock){
            int pos=Microphone.GetPosition(device);
            if(pos<=0 && !Ready && Time.realtimeSinceStartupAsDouble-armed<4)return null;
            if(pos<=0 || !Microphone.IsRecording(device))throw new InvalidOperationException();
            if(!Ready){
                // Sample zero of the saved take is beat one of the next phrase.
                double beat=clock.Beat;
                StartBeat=16*Math.Ceiling((beat+2)/16);
                first=pos+(int)Math.Round((StartBeat-beat)*60/Tempo*source.frequency);
            }
            if(pos>=512 && source.GetData(meter,pos-512)){
                Level=0;
                foreach(float v in meter)Level=Mathf.Max(Level,Mathf.Abs(v));
            }
            int count=Frames(source.frequency,Tempo);
            if(pos<first+count)return null;
            var raw=new float[count*source.channels];
            if(!source.GetData(raw,first))throw new InvalidOperationException();
            var mono=new float[count];
            float peak=0;
            for(int i=0;i<count;i++){
                for(int c=0;c<source.channels;c++)mono[i]+=raw[i*source.channels+c]/source.channels;
                peak=Mathf.Max(peak,Mathf.Abs(mono[i]));
            }
            if(peak<.0005f)throw new InvalidDataException("Нет сигнала. Проверь микрофон.");
            float gain=Mathf.Min(8,.85f/peak);
            for(int i=0;i<count;i++)mono[i]*=gain*Mathf.Clamp01(Mathf.Min(i,count-1-i)/(source.frequency*.006f));
            return Create(mono,source.frequency);
        }
    }
}
