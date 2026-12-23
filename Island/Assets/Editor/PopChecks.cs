using System;
using System.IO;
using UnityEngine;
using Op=IslandRoom.Operation;
using Result=IslandRoom.Outcome;

public static class PopChecks {
    static void Check(bool ok,string name){
        if(!ok)throw new Exception("Studio beats: "+name);
    }
    public static void CheckRoom(string file){
        string id=Guid.NewGuid().ToString("N");
        using(var room=new IslandRoom(true,file)){
            room.SeedStudioCheck(false);
            var v=new Verse{beat=1,layerBeat=true};
            Check(!room.HasMusic && room.TrackCost(out _,v),"empty desk");
            Check(room.SaveSong(0,"Манго",v) && PopBand.Standalone(room.Songs[0].verse),"instrumental album");
            room.Submit(Op.Solo,id,"Маяк",v,"Манго");
            Check(room.Result==Result.Released,"instrumental release");
            room.Submit(Op.Solo,id,"Маяк",v,"Новое имя");
            Check(room.Result==Result.Duplicate,"renamed preset");
            v.beat=2;
            room.Submit(Op.Solo,id,"Маяк",v,"Полночь");
            Check(room.Result==Result.Released && room.Coins==0,"distinct beats and reward");
        }
        using(var room=new IslandRoom(true,file)){
            Check(room.Catalog.Count==2 && room.Catalog[1].song.verse.beat==2 &&
                PopBand.Bars(room.Songs[0])==16,"saved preset");
        }
        Debug.Log("BEAT ALBUM AND RELEASE PASS");
    }
    static void Export(string title,float[] stereo){
        string dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Art/Audio/Preview"));
        Directory.CreateDirectory(dir);
        using var output=new BinaryWriter(File.Create(Path.Combine(dir,title+".wav")));
        int rate=StudioRender.Rate,bytes=stereo.Length*2;
        output.Write(0x46464952);output.Write(36+bytes);output.Write(0x45564157);
        output.Write(0x20746d66);output.Write(16);output.Write((short)1);output.Write((short)2);
        output.Write(rate);output.Write(4*rate);output.Write((short)4);output.Write((short)16);
        output.Write(0x61746164);output.Write(bytes);
        foreach(var sample in stereo)output.Write((short)(sample*32767));
    }
    [UnityEditor.MenuItem("Island/Record studio trio")]
    public static void RecordTrio(){
        // Вечер прячет лунный свет / Море шепчет мне ответ
        // Остров ловит первый рассвет / Солнце шлёт нам привет
        var vocals=new Verse{
            beat=1,mode=Verse.Singer,showLyrics=true,notes="43300301",chorus="20423010",
            singer=1,chorusSinger=2,backingSinger=3
        };
        var song=new IslandRoom.Song{
            title="Первый рассвет 0.18.1",bpm=96,soundVersion=StudioRender.CurrentSound,verse=vocals.PublicPart(),
            steps=new int[IslandRoom.PadCount],mix=new int[IslandRoom.Groups]
        };
        Export(song.title,StudioRender.Master(song));
        Debug.Log("Studio trio exported: "+song.title);
    }
    [UnityEditor.MenuItem("Island/Preview studio beats")]
    public static void Render(){
        using var room=new IslandRoom(true);
        room.SeedStudioCheck();
        float[] last=null;
        foreach(int beat in new[]{1,2,3,1}){
            bool sing=last!=null && beat==1;
            var verse=new Verse{beat=beat,mode=sing?Verse.Singer:0,notes="00000000"};
            var song=room.Cut(PopBand.Names[beat]+(sing?" с вокалом":""),verse);
            Check(room.HasMusic && song.pattern==0 && Array.TrueForAll(song.steps,x=>x==0),"isolated arrangement");
            float[] audio=StudioRender.Master(song);
            Check(audio.Length==StudioRender.Rate*2*40,"16 bars at 96 BPM");
            float peak=0,difference=0;
            for(int i=0;i<audio.Length;i++){
                peak=Math.Max(peak,Math.Abs(audio[i]));
                if(last!=null)difference+=Math.Abs(audio[i]-last[i]);
            }
            Check(peak>.25f && peak<.891f && (last==null || difference>1000),"audio "+song.title);
            Export(song.title,audio);
            last=audio;
        }
        foreach(int bpm in new[]{60,137,180}){
            var song=room.Cut("",new Verse{beat=3,mode=Verse.Singer,notes="01234012",layerBeat=true});
            song.bpm=bpm;
            var data=StudioRender.Master(song);
            Check(Math.Abs(data.Length-2*StudioRender.Rate*3840.0/bpm)<=4,"tempo "+bpm);
        }
        Debug.Log("BEAT MASTERS PASS");
    }
    public static void VerifyAndBuild(){
        Render();
        RoomChecks.CheckAndBuild();
    }
}
