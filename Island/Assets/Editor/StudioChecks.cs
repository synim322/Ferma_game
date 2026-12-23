using System;
using System.IO;
using System.Threading;
using UnityEngine;
using Op=IslandRoom.Operation;
using Outcome=IslandRoom.Outcome;

public static class StudioChecks {
    static void Check(bool ok,string detail){
        if(!ok)throw new Exception("Studio check: "+detail);
    }
    static string Artist()=>Guid.NewGuid().ToString("N");
    static void CheckSound(){
        foreach(string name in new[]{"ReefSinger","LycheeSinger","BasaltSinger"}){
            var model=Resources.Load<GameObject>("Coast/"+name);
            Check(model && model.GetComponentInChildren<MeshRenderer>(),name);
        }
        var v=new Verse{notes="01234012",mode=Verse.Singer};
        float[] previous=null;
        for(int i=0;i<4;i++){
            v.singer=i;
            var data=StudioRender.Voice(v,120);
            Check(data.Length==384000 && Array.Exists(data,x=>Math.Abs(x)>.01f),"audible voice "+i);
            if(previous!=null){
                float diff=0;
                for(int j=0;j<data.Length;j+=13)diff+=Math.Abs(data[j]-previous[j]);
                Check(diff>1,"different voice "+i);
            }
            previous=data;
        }
        var wave=new float[8000*8];wave[800]=.5f;
        var source=VocalTake.Create(wave,8000);
        string file=null;
        try{
            v.take=VocalTake.Save(source);
            file=Path.Combine(Application.persistentDataPath,"Takes",v.take+".wav");
            Check(v.PublicPart().take=="","disabled take privacy");
            v.mode=Verse.Mic;v.bpm=120;v.shift=-50;
            var played=StudioRender.Voice(v,120);
            Check(Math.Abs(played[2400]-.5f)<.001f && played[4800]==0,"wav roundtrip and shift");
        }finally{
            UnityEngine.Object.DestroyImmediate(source);
            if(file!=null)File.Delete(file);
        }
        Debug.Log("SINGER AND WAV PASS");
    }
    static void CheckRoom(string file){
        string a=Artist(),b=Artist();
        var v=new Verse{mode=Verse.Singer,notes="01234012",singer=2,beatDb=-5,voiceDb=2,pan=-1,shift=30};
        using(var room=new IslandRoom(true,file)){
            room.SeedStudioCheck();
            Check(room.SaveSong(0,"Облака",v),"save studio mix");
            room.Submit(Op.Solo,a,"Лето",v,"Облака");
            Check(room.Result==Outcome.Released && room.Coins==8,"single without duplicate reward");
            room.Submit(Op.Solo,a,"Лето",v,"Другое имя");
            Check(room.Result==Outcome.Duplicate,"renamed single");
            var song=room.Catalog[0];
            var data=StudioRender.Master(song.song);
            Check(data.Length==960000 && !Array.Exists(data,n=>float.IsNaN(n) || Math.Abs(n)>.891f),"master length/peak");
            Check(Array.Exists(data,n=>Math.Abs(n)>.05f),"nonempty master");
            room.Submit(Op.StartPlay,b,"Луна",null,song.id);
            room.Submit(Op.FinishPlay,b,"Луна",null,song.id);
            Check(room.Result==Outcome.Unavailable && song.audience==0,"skipped listen");
            using var guest=new IslandRoom(true);
            void Sync(Func<bool> done,string context){
                double limit=IslandRoom.Now+4;
                do{
                    guest.Update(Vector3.one,0);room.Update(Vector3.zero,0);
                    if(guest.Together && room.Together && !guest.Sending && guest.StudioStamp==room.StudioStamp && done())return;
                    Thread.Sleep(8);
                }while(IslandRoom.Now<limit);
                throw new Exception(context+" "+room.Result+" / "+guest.Result);
            }
            Sync(()=>guest.Catalog.Count==1 && guest.HomeReady,"release sync");
            room.Submit(Op.Share,a,"Лето",v);
            Sync(()=>guest.FriendPart.Active,"shared voice");
            v.singer=3;
            guest.Submit(Op.Share,b,"Луна",v);
            Sync(()=>room.PairReady,"join");
            room.Submit(Op.Propose,a,"Лето",null,"Общий трек");
            Sync(()=>guest.Proposal=="Общий трек","propose");
            room.SetTempo(120);
            Sync(()=>string.IsNullOrEmpty(guest.Proposal),"cancel after tempo change");
            guest.Submit(Op.Approve,b,"Луна",null,"Общий трек");
            Sync(()=>guest.Result==Outcome.Changed,"stale approval");
            room.Submit(Op.Propose,a,"Лето",null,"Общий трек");
            Sync(()=>guest.Proposal=="Общий трек","propose again");
            guest.Submit(Op.Approve,b,"Луна",null,"Общий трек");
            Sync(()=>guest.Catalog.Count==2 && !guest.PairReady,"approval");
            Check(room.Coins==8 && room.Catalog[1].song.harmony.singer==3,"duet reward");
        }
        using(var loaded=new IslandRoom(true,file)){
            Check(!loaded.SaveFailed && loaded.HomeReady && loaded.Catalog.Count==2,"valid saved home and catalog");
            Check(loaded.Catalog[1].Duo && loaded.Catalog[0].song.verse.beatDb==-5 &&
                loaded.Songs[0].verse.pan==-1 && loaded.Catalog[1].song.harmony.shift==30,"release reload");
            Check(loaded.CanSing(1) && loaded.CanSing(2) && loaded.CanSing(3),"singers after reload");
        }
        IslandRoom.LegacyStudioFixture(file+".json");
        using(var old=new IslandRoom(true,file)){
            Check(!old.FromBackup && !old.SaveFailed && old.HomeReady && old.SongTotal==1 &&
                old.Coins==8 && old.Catalog.Count==0 && !old.KnowsSinger(0),"format 7 migration");
            old.Update(Vector3.zero,0);
            Check(old.SingerSeconds>0 || old.SingerWaiting,"first scroll on old island");
        }
        Debug.Log("RELEASE AND DUET PASS");
    }
    public static void Run(){
        string file=Path.Combine(Application.temporaryCachePath,"studio-"+Artist());
        try{CheckSound();CheckRoom(file);PopChecks.CheckRoom(file+"-beats");}
        finally{
            foreach(string path in new[]{file,file+"-beats"})
                foreach(string suffix in new[]{".json",".json.bak",".json.tmp"})File.Delete(path+suffix);
        }
    }
    public static void Build(){Run();IslandBuild.BuildExisting();}

    // Audition the actual game renderer without a profile, microphone or saved takes.
    [UnityEditor.MenuItem("Island/Preview studio voices")]
    public static void Preview(){
        var song=new IslandRoom.Song{bpm=96,pattern=0x40cff,
            steps=new int[IslandRoom.PadCount],mix=new int[IslandRoom.Groups]};
        song.steps[2]=0x4444;
        var path=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Art/Audio/Singers017.wav"));
        using var output=new BinaryWriter(File.Create(path));
        int rate=StudioRender.Rate,bytes=rate*20*4;
        output.Write(0x46464952);output.Write(36+bytes);output.Write(0x45564157);
        output.Write(0x20746d66);output.Write(16);output.Write((short)1);output.Write((short)2);
        output.Write(rate);output.Write(4*rate);output.Write((short)4);output.Write((short)16);
        output.Write(0x61746164);output.Write(bytes);
        float[] Part(int singer,string notes){
            song.verse=new Verse{notes=notes,mode=Verse.Singer,singer=singer,beatDb=-3,voiceDb=2};
            return StudioRender.Master(song);
        }
        var reef=Part(1,"43300010");
        var lychee=Part(2,"43300010");
        var basalt=Part(3,"20404301");
        song.harmony=new Verse{mode=Verse.Singer,singer=1,notes="20404301",pan=2,voiceDb=-3};
        var pair=Part(3,"20404301");
        int halfway=reef.Length/2;
        foreach(var data in new[]{reef,lychee,basalt,pair}){
            int start=data==lychee || data==pair?halfway:0;
            for(int j=0;j<halfway;j++){
                float fade=Math.Min(1,Math.Min(j,halfway-1-j)/640f);
                output.Write((short)(data[j+start]*fade*32767));
            }
        }
    }
    public static void VerifyBuildAndPreview(){
        Preview();
        RoomChecks.CheckAndBuild();
    }
}
