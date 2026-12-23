using UnityEngine;
using System;

public static class AudioChecks {
    public static void Run(){
        foreach(string id in Garden.IslandClips){
            var sample=Resources.Load<AudioClip>("Island/"+id);
            if(!sample || sample.frequency!=48000 || sample.samples<=0)throw new Exception("Island sound "+id);
            float[] data=new float[sample.samples*sample.channels];
            if(!sample.GetData(data,0))throw new Exception("Unreadable "+id);
            float top=0;
            foreach(float a in data)top=Math.Max(top,Math.Abs(a));
            if(!(top>.02f && top<1))throw new Exception("Peak "+id);
        }
        for(int i=0;i<32;i++)
            if(Garden.AllowBackdrop(i&1,(i&2)<<24,(i&4)!=0,(i&8)!=0,(i&16)!=0)!=(i==0))
                throw new Exception("Background mix "+i);
        Debug.Log("ISLAND AUDIO PASS");
        var masks=new int[IslandRoom.PadCount];
        masks[0]=1;masks[2]=1;
        var layered=GardenSound.RenderGrid(0,masks,96,out float layerPeak);
        float[] layer=new float[layered.samples];
        if(!layered.GetData(layer,0) || layerPeak<=0)throw new Exception("Grid render");
        for(int i=0;i<48000;i++){
            float expected=.48f*(FieldSounds.Pad(0,0)[i]+FieldSounds.Pad(0,2)[i]);
            if(Math.Abs(layer[i]-expected)>.0001f)throw new Exception("Layer changed sound");
        }
        UnityEngine.Object.DestroyImmediate(layered);
        Debug.Log("KICK AND CLAP SUM PASS");
        float level=GardenSound.MixLevel(1,true,.04f);
        if(level!=0 || GardenSound.MixLevel(level,true,1)!=0)throw new Exception("Audition overlap");
        level=GardenSound.MixLevel(level,false,.09f);
        if(Mathf.Abs(level-.5f)>.001f || GardenSound.MixLevel(level,true,.04f)!=0 ||
           GardenSound.MixLevel(level,false,.2f)!=1)throw new Exception("Audition recovery");
        foreach(string name in new[]{"Harvest","Plant","Select","Shore","Unlock"}){
            var clip=UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/"+name+".wav");
            if(!clip || clip.samples<=0 || clip.frequency!=48000)throw new Exception("Invalid clip "+name);
        }
        if(IslandRoom.Unpack(983040)!=0 || IslandRoom.Pack(0,15)!=983040)
            throw new Exception("Legacy save failed");
        if(IslandRoom.Unpack(2294001)!=2097393 || IslandRoom.Inventory(983040)!=15)
            throw new Exception("Legacy collection failed");
        foreach(int bpm in new[]{60,96,137,180})CheckTempo(bpm);
    }
    static void CheckTempo(int bpm){
        float peak=0;
        for(int bar=0;bar<4;bar++){
            float[][] clips=new float[12][];
            for(int i=0;i<12;i++){
                var c=GardenSound.Make(i>=10?i-5:i%5,bar,i>=5,bpm);
                if(c.samples!=(int)Math.Round(48000.0*240/bpm))throw new Exception("Tempo duration");
                var data=clips[i]=new float[c.samples];
                if(!c.GetData(data,0)) throw new Exception("Missing samples");
                UnityEngine.Object.DestroyImmediate(c);
                if(i>=10 || i%5!=1) continue;
                double energy=0,upper=0,low=0;
                foreach(float sample in data){
                    low+=.018*(sample-low);
                    energy+=sample*sample;
                    upper+=(sample-low)*(sample-low);
                }
                double rms=Math.Sqrt(energy/data.Length), high=Math.Sqrt(upper/data.Length);
                Debug.Log($"BASS bar={bar} alt={i>=5} rms={rms:F4} highpass={high:F4}");
                if(rms<.065 || high<.035)throw new Exception("Bass too quiet");
            }
            for(int n=0;n<clips[0].Length;n++){
                float min=0,max=0;
                for(int r=0;r<5;r++){
                    float a=clips[r][n],b=clips[r+5][n];
                    min+=Math.Min(0,Math.Min(a,b)); max+=Math.Max(0,Math.Max(a,b));
                }
                for(int layer=10;layer<12;layer++){
                    min+=Math.Min(0,clips[layer][n]);max+=Math.Max(0,clips[layer][n]);
                }
                peak=Math.Max(peak,Math.Max(-min,max));
            }
        }
        Debug.Log($"MIX peak={peak:F4} bpm={bpm}");
        if(peak>=1) throw new Exception("Clipping");
        for(int i=0;i<2048;i++){
            int pattern=(i<<16)|0xabcd;
            long saved=IslandRoom.Pack(pattern,127);
            if(IslandRoom.Unpack(saved)!=pattern || IslandRoom.Inventory(saved)!=127) throw new Exception("Save roundtrip");
        }
    }
}
