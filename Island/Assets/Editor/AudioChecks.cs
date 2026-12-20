using UnityEngine;
using System;

public static class AudioChecks {
    public static void Run(){
        if(IslandRoom.Unpack(983040)!=0 || IslandRoom.Pack(0,15)!=983040)
            throw new Exception("Legacy save failed");
        if(IslandRoom.Unpack(2294001)!=2097393 || IslandRoom.Inventory(983040)!=15)
            throw new Exception("Legacy collection failed");
        float peak=0;
        for(int bar=0;bar<4;bar++){
            float[][] clips=new float[12][];
            for(int i=0;i<12;i++){
                var c=GardenSound.Make(i>=10?i-5:i%5,bar,i>=5);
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
        Debug.Log($"MIX peak={peak:F4}");
        if(peak>=1) throw new Exception("Clipping");
        for(int i=0;i<2048;i++){
            int pattern=(i<<16)|0xabcd;
            long saved=IslandRoom.Pack(pattern,127);
            if(IslandRoom.Unpack(saved)!=pattern || IslandRoom.Inventory(saved)!=127) throw new Exception("Save roundtrip");
        }
    }
}
