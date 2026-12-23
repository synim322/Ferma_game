using System;
using System.IO;
using System.Threading;
using UnityEngine;
using UnityEditor;

public static class RoomChecks {
    static void Check(bool ok,string name){
        if(!ok)throw new Exception("Room check failed: "+name);
    }
    static void Sync(IslandRoom host,IslandRoom guest,Func<bool> done,string name){
        double end=IslandRoom.Now+5;
        do{
            guest.Update(Vector3.zero,0);
            host.Update(Vector3.one,0);
            if(host.Together && guest.Together && host.Revision==guest.Revision &&
               host.Next==guest.Next && host.Collected==guest.Collected && done())return;
            Thread.Sleep(5);
        }while(IslandRoom.Now<end);
        throw new Exception("Room timeout: "+name);
    }
    public static void CheckAndBuild(){ CheckArrival();Run();CheckNursery();CheckServer();CheckModels();MusicianImport.Check();StudioChecks.Build(); }
    public static void CheckRefillAndBuild(){
        string file=Path.Combine(Application.temporaryCachePath,"refill-"+Guid.NewGuid());
        try{
            using(var h=new IslandRoom(true,file)){
                for(int n=0;n<IslandLand.Nodes.Length;n++){
                    h.Update(IslandLand.Nodes[n],0);
                    h.Act(IslandRoom.Forage+n);
                    Check(!h.Available(n),"gather all nodes");
                }
            }
            using(var h=new IslandRoom(true,file))Check(!h.Available(0),"deadline survives exit");
            double closed=IslandRoom.Now;
            CheckAndBuild();
            double remaining=closed+IslandRoom.RefillSeconds+.25-IslandRoom.Now;
            if(remaining>0)Thread.Sleep((int)(remaining*1000));
            using(var h=new IslandRoom(true,file)){
                for(int n=0;n<IslandLand.Nodes.Length;n++)Check(h.Available(n),"offline renewal");
                int wood=h.Wood;
                h.Update(IslandLand.Nodes[0],0);h.Act(IslandRoom.Forage);
                Check(!h.Available(0) && h.Wood==wood+5,"second harvest");
            }
            Debug.Log("REAL TIME REFILL PASS nodes="+IslandLand.Nodes.Length);
        }finally{File.Delete(file+".json");File.Delete(file+".json.bak");}
    }
    [MenuItem("Island/Check nursery")]
    public static void CheckNursery(){
        string file=Path.Combine(Application.temporaryCachePath,"nursery-"+Guid.NewGuid());
        int[] land={-1,-1,-1,-1};
        int[] odds=new int[IslandRoom.GradeCount];
        for(int roll=0;roll<100;roll++)odds[IslandRoom.GradeForRoll(roll)]++;
        Check(odds[0]==80 && odds[4]==1 && odds[1]==12 && odds[2]==5 && odds[3]==2,"harvest odds");
        int[] rolled=new int[4];
        for(int i=0;i<IslandRoom.PlotCount;i++){
            Vector3 p=IslandLand.Point(i);
            Check(IslandLand.Index(p)==i,"grid round trip");
            if(p.magnitude>7)land[IslandLand.Biome(p)]=i;
        }
        Check(Array.TrueForAll(land,i=>i>=0),"four biomes");
        try{
            using(var h=new IslandRoom(true,file)){
                h.Update(new Vector3(0,0,-29),0);
                Check(h.CheckTour(),"guide tour");
                h.Update(Vector3.zero,0);
                h.Act(IslandRoom.Craft);
                h.Act(IslandRoom.Forage);
                Check(!h.Tool(0) && h.Wood==0,"range");
                for(int i=0;i<2;i++){
                    h.Update(IslandLand.Nodes[i],0);
                    h.Act(IslandRoom.Forage+i);h.Act(IslandRoom.Forage+i);
                }
                h.Act(IslandRoom.Order);
                Check(h.Wood==5 && h.Stone==4 && h.Coins==0 && h.Stock(0)==0,"no foraging income");
                Check(!h.CraftDecor(2) && !h.Build(1,9),"bench required");
                Check(!h.HasBench && !h.LegacyGarden,"empty island");
                Check(!h.Build(1,25) && !h.Build(1,77),"cottage price and bounds");
                Check(h.Build(1,33) && h.Wood==1 && h.Stone==2,"bridge materials");
                Check(h.Build(2,36,1) && h.PlotAt(1)==0 && h.PlotAt(2)==36 &&
                    h.Wood==1 && h.Stone==2 && !h.Build(3,29,2),"rotate and move bridge only");
                Check(h.Build(2,0) && h.Build(1,29) && h.Stone==2 && h.Build(1,0) &&
                    h.Wood==5 && h.Stone==4,"brook and bridge refunds");
                h.Act(IslandRoom.SetBench+24);
                Check(h.BenchSlot==24 && !h.Build(24,5),"bench occupies tile");
                h.Update(h.BenchPoint,0);
                h.Act(IslandRoom.Craft);h.Act(IslandRoom.Craft);h.Act(IslandRoom.Craft+1);
                Check(h.Tool(0) && h.Tool(1) && h.Stone==0 && h.Wood==0,"two recipes");
                h.Update(h.Guide,0);
                h.Act(IslandRoom.Claim+1);
                Check(h.Coins==0,"unaccepted");
                for(int i=1;i>=0;i--){
                    h.Act(IslandRoom.Accept+i);h.Act(IslandRoom.Claim+i);h.Act(IslandRoom.Claim+i);
                }
                Check(h.Coins==11,"reward only once");
                h.Act(IslandRoom.Collect+2);h.Act(IslandRoom.Collect+2);
                h.Act(IslandRoom.Accept+4);h.Act(IslandRoom.Claim+4);
                h.Act(IslandRoom.Step+10*16);
                Check(h.SaveSong(1,"Rain") && h.Coins==27 && h.SaveSong(2,"Rain again") && h.Coins==27,"music income once");
                for(int n=2;n<4;n++){
                    h.Update(IslandLand.Nodes[n],0);
                    h.Act(IslandRoom.Forage+n);
                }
                Check(!h.CraftDecor(2),"craft only at bench");
                h.Update(h.BenchPoint,0);
                Check(h.CraftDecor(2) && h.InBag(2)==1 && h.Wood==4 && h.Stone==2,"lamp in bag");
                foreach(int i in land){
                    Check(h.Build(i,9) && h.InBag(2)==0 && h.Build(i,0) && h.InBag(2)==1 && h.Wood==4,"return decor");
                    int kind=IslandLand.Biome(IslandLand.Point(i));
                    h.Act(IslandRoom.Order+kind);
                    h.Act(IslandRoom.PlantKey(i,kind));
                    h.Act(IslandRoom.PackSeed+i);
                    Check(h.Stock(kind)==1 && h.PlotAt(i)==0,"return dry seedling");
                    h.Act(IslandRoom.PlantKey(i,kind));
                    Check(h.Duration(i)==IslandRoom.GrowSeconds(kind,kind) && IslandRoom.GrowSeconds(kind,(kind+1)%4)==2*h.Duration(i),"native growth");
                    Check(h.Dry(i) && h.Stock(kind)==0 && !h.Build(i,0),"plant");
                }
                h.Act(IslandRoom.Order+3);
                Check(h.Coins==4 && h.Stock(3)==0,"insufficient funds");
                foreach(int i in land){
                    h.Update(IslandLand.Point(i),0);
                    h.Act(IslandRoom.Pick+i);
                    Check(h.Dry(i),"dry plant");
                    h.Act(IslandRoom.Irrigate+i);
                    rolled[IslandLand.Biome(IslandLand.Point(i))]=h.Grade(i);
                }
            }
            using(var h=new IslandRoom(true,file))
            using(var g=new IslandRoom(true)){
                Sync(h,g,()=>g.Tool(1) && g.Paid(1) && g.FieldSeconds(land[0])==0,"shared tools and growth");
                Check(!g.Dry(land[0]) && g.PlotAt(land[0])==21,"guest crop");
                for(int n=0;n<4;n++)Check(h.Grade(land[n])==rolled[n] && g.Grade(land[n])==rolled[n],"grade on reload and guest");
                foreach(int i in land){
                    h.Update(IslandLand.Point(i),0);
                    h.Act(IslandRoom.Pick+i);h.Act(IslandRoom.Pick+i);
                }
                Sync(h,g,()=>g.Regions==4 && g.Coins==4 && g.InBag(2)==1 && g.Stock(0)==1 &&
                    g.Owns(0) && g.Owns(5) && g.Owns(15) && g.Owns(20),"harvest returns seed and sound");
                for(int n=0;n<4;n++)Check(g.Harvested(n,rolled[n])==1,"grade in harvest book");
                h.Update(h.Guide,0);
                for(int n=2;n<=3;n++){h.Act(IslandRoom.Accept+n);h.Act(IslandRoom.Claim+n);}
                Check(h.Coins==28,"harvest quests");
                for(int n=0;n<4;n++){
                    h.Act(IslandRoom.Order+4+n);
                    h.Act(IslandRoom.PlantKey(land[n],4+n));
                    h.Update(IslandLand.Point(land[n]),0);
                    h.Act(IslandRoom.Irrigate+land[n]);
                }
                Sync(h,g,()=>Array.TrueForAll(land,i=>g.FieldSeconds(i)==0 && !g.Dry(i) && g.PlotAt(i)>=69),"ensemble growth");
                for(int n=0;n<4;n++){
                    h.Update(IslandLand.Point(land[n]),0);
                    h.Act(IslandRoom.Pick+land[n]);
                    int id=35+5*n;
                    Check(h.Owns(id),"ensemble instrument");
                    h.Act(IslandRoom.Step+id*16+n);
                }
                Sync(h,g,()=>g.Done(11) && g.Done(5) && g.Done(6) && g.StepMask(50)==8,"ensemble progress");
                h.Update(h.Guide,0);
                h.Act(IslandRoom.Accept+11);
                h.Act(IslandRoom.Claim+11);
                h.Act(IslandRoom.Claim+11);
                Check(h.Paid(11) && h.Coins==22,"ensemble reward once");
                h.Update(IslandLand.Nodes[4],0);h.Act(IslandRoom.Forage+4);
                h.Update(h.BenchPoint,0);
                Check(h.CraftDecor(IslandRoom.Chest) && !h.CraftDecor(IslandRoom.Chest) &&
                    h.Build(2,IslandRoom.FurnitureValue(IslandRoom.Chest,0)),"one crafted chest");
                int fruit=4*IslandRoom.GradeCount;
                while(fruit<5*IslandRoom.GradeCount && h.Pocket(fruit)==0)fruit++;
                Check(fruit<5*IslandRoom.GradeCount,"fresh reed");
                h.Act(IslandRoom.TransferKey(fruit,false,false));
                Check(h.Stored(fruit)==0,"chest distance");
                h.Update(IslandLand.Point(2),0);
                h.Act(IslandRoom.TransferKey(fruit,false,false));
                Check(h.Stored(fruit)==1 && h.FruitTotal(4)==0 && !h.SaveSong(0,"Ensemble") &&
                    h.FruitTotal(5)==1 && h.Coins==22,"protected ingredients and atomic refusal");
                h.Act(IslandRoom.TransferKey(fruit,true,true));
                h.Act(IslandRoom.TransferKey(IslandRoom.SeedStart,false,false));
                Check(h.Build(2,0) && h.Build(3,76) && h.Stored(IslandRoom.SeedStart)==1,"carry filled chest");
                Check(h.SaveSong(0,"Ensemble") && h.Coins==30 && h.FruitTotal(4)==0 && h.FruitTotal(7)==0,"consume each plant");
            }
            using(var h=new IslandRoom(true,file)){
                Check(h.Owns(50) && h.Paid(11) && h.StepMask(50)==8,"ensemble reload");
                Check(h.ChestCell==3 && h.Stored(IslandRoom.SeedStart)==1 && h.FruitTotal(4)==0,"storage reload");
                Check(h.SaveSong(3,"Encore") && h.Coins==30 && h.InBag(2)==1,"income and inventory survive reload");
                h.Act(IslandRoom.Erase+50);h.OpenSong(0);
                Check(h.StepMask(50)==8,"ensemble album");
            }
            // Version 0.11 stored only the initial 7 by 7 meadow.
            var old=File.ReadAllText(file+".json").Replace("\"format\":8","\"format\":1");
            var tiles=new int[49];tiles[48]=5;
            old=System.Text.RegularExpressions.Regex.Replace(old,"\"plots\":\\[[^\\]]*\\]","\"plots\":["+string.Join(",",tiles)+"]");
            File.WriteAllText(file+".json",old);
            using(var h=new IslandRoom(true,file)){
                Check(h.LegacyGarden && h.PlotAt(48)==5,"legacy meadow");
                h.OpenIsland(Guid.NewGuid());
                Check(!h.LegacyGarden && !h.HasBench && h.PlotAt(48)==0,"clean new game");
            }
            Debug.Log("NURSERY PASS plots="+IslandRoom.PlotCount);
        }finally{File.Delete(file+".json");File.Delete(file+".json.bak");}
    }
    [MenuItem("Island/Check arrival")]
    public static void CheckArrival(){
        var pet=new Vector3(-4.1f,0,-1.25f);
        var p=pet+Vector3.right*.89f;
        for(int i=0;i<600;i++){
            pet.y=Mathf.Abs(Mathf.Sin(i*.2f))*.49f;
            p=Garden.Ground(Garden.Outside(p-Vector3.right*.06f,pet,.88f));
            Check(p.y>=0 && p.x>=-3.221f,"Mochi ground");
        }
        Check(Garden.Ground(new Vector3(1,-40,-3)).y>=0,"ground recovery");
        for(int i=0;i<13;i++)Check(Garden.Cycle(Garden.Cycle(0,i,-1),i,1)==0,"wardrobe");
        for(int i=0;i<IslandRoom.Groups;i++)for(int j=0;j<5;j++){
            var clip=FieldSounds.Create(i,j);
            var data=new float[clip.samples];clip.GetData(data,0);
            float peak=0;
            foreach(float v in data)peak=Math.Max(peak,Math.Abs(v));
            Check(peak>.02f && peak<1,"pad "+clip.name);
            UnityEngine.Object.DestroyImmediate(clip);
        }
        Debug.Log("GROUND AND "+IslandRoom.PadCount+" PADS PASS");
    }
    [MenuItem("Island/Check coast models")]
    public static void CheckModels(){
        Check(Resources.Load<Texture2D>("Coast/BiomeWash"),"biome texture");
        Check(Resources.Load<Texture2D>("Coast/WorkshopIcons"),"workshop icons");
        foreach(string id in new[]{"DriftStump","Quartz","FourWinds","Pip","PipHand","PipBoot","CraftBench","Timber","Pebbles","Hoe","Can","BeatBloom","BassCap","ChimeTree","BellBush","SakuraLand","QuietTrail","SeedBed","NewLeaves","SoundFruit","TeaHouse","PetalBench","PeachLamp","BloomPot","CedarWalk",
            "CocoPalm","AmethystTree","CloudCherry","ChorusBells","DuneFan","PrismFern","PinkSorrel","DaisyPatch",
            "SwiftWing","SwiftBody","ButterWing","RippleBrook","ArchedBridge","SongCottage",
            "ReedFlute","SunHorn","GlassLavender","DrumSquash","PicketFence","RoseGate","StoneWell","WindTower",
            "MillSails","BeatCabinet","Gramophone","JamStage","VelvetStool","SongChest",
            "Blanket","LaptopDesk","Nearfields","WideDisplay","SoundCard","StudioCabin",
            "Subwoofer","StudioTower","RackPreamp","LumberStack","BirdBath","ReedChime",
            "HoneyHive","DaisyBox","GlowPost","PostBox","PoppyShaker","MintKeys","EchoLotus",
            "MoonVine","DripSprite","BeeSprite","OwlSprite","RecipeScroll"}){
            var model=Resources.Load<GameObject>("Coast/"+id);
            Check(model!=null,id);
            var mesh=model.GetComponentInChildren<MeshRenderer>();
            Check(mesh && mesh.sharedMaterials.Length>=(id=="SwiftWing"?1:2),id+" palette");
            foreach(var m in mesh.sharedMaterials)Check(m && m.name.StartsWith("Tint_"),id+" tint");
        }
        for(int z=0;z>=-27;z--)Check(Math.Abs(Garden.Ground(new Vector3(0,0,z)).z-z)<.001f,"meadow access");
        foreach(var id in new[]{"SunsetCongas","PrismChoir","LagoonPalm","AmethystBank"}){
            var model=Resources.Load<GameObject>("Coast/"+id);
            Check(model!=null,id);
            var instance=UnityEngine.Object.Instantiate(model);
            try{
                var renderer=instance.GetComponentInChildren<MeshRenderer>();
                Debug.Log($"MODEL {id} bounds={renderer.bounds} colors={renderer.sharedMaterials.Length}");
                float height=id=="SunsetCongas"?1.46f:id=="PrismChoir"?2.56f:id=="AmethystBank"?1.72f:3.85f;
                Check(Math.Abs(renderer.bounds.min.y)<.08 && Math.Abs(renderer.bounds.size.y-height)<.35,id+" scale");
                foreach(var m in renderer.sharedMaterials)
                    Check(m && m.name.StartsWith("Tint_") && ColorUtility.TryParseHtmlString("#"+m.name.Substring(5),out _),id+" material "+m);
            }finally{UnityEngine.Object.DestroyImmediate(instance);}
        }
    }
    [MenuItem("Island/Check dedicated server")]
    public static void CheckServer(){
        IslandRoom first=null,second=null;
        using var server=new IslandRoom(true,server:true);
        void Wait(Func<bool> done,string name){
            double until=IslandRoom.Now+5;
            do{
                first?.Update(Vector3.left,1);second.Update(Vector3.right,0);
                server.Update(Vector3.zero,0);
                if(done())return;
                Thread.Sleep(5);
            }while(IslandRoom.Now<until);
            throw new Exception("Server timeout: "+name);
        }
        try{
            first=new IslandRoom(true,join:true);second=new IslandRoom(true,join:true);
            first.Look=12345;second.Look=23456;
            Wait(()=>first.Together && second.Together && second.OtherMood==1 && first.OtherLook==23456 && second.OtherLook==12345,"join");
            for(int i=0;i<2;i++){
                server.Act(IslandRoom.Seed+i);server.Act(IslandRoom.Water+i);
            }
            Wait(()=>server.Seconds(0)==0 && server.Seconds(1)==0,"water");
            first.Act(IslandRoom.Collect);second.Act(IslandRoom.Collect+1);
            first.Act(0);second.Act(4);
            Wait(()=>first.Next==17 && second.Next==17 && first.CanUndo && second.CanUndo,"concurrent edits");
            int revision=first.Revision;
            first.Dispose();first=null;
            Wait(()=>second.Connected && !second.Together,"stay online");
            second.Act(5);
            Wait(()=>second.Next==49,"edit alone");
            first=new IslandRoom(true,join:true);
            Wait(()=>first.Together && first.Next==49 && !first.CanUndo && first.History.Count==4,"return");
            first.Restore(revision);
            Wait(()=>second.Next==17 && first.Next==17 && !second.CanUndo,"remote restore");
            second.SetTempo(137);
            Wait(()=>first.RequestedTempo==137 && second.RequestedTempo==137,"tempo request");
            Wait(()=>first.Tempo==137 && second.Tempo==137 && server.Tempo==137,"tempo switch");
            double sample=IslandRoom.Now;
            Check(Math.Abs(first.BeatAt(sample)-second.BeatAt(sample))<.00001,"shared tempo");
            int bar=(int)(server.Beat/4);
            Check(Math.Abs(first.BarTime(bar+1)-second.BarTime(bar)-240.0/137)<.00001,"bar duration");
            Debug.Log("TEMPO SYNC PASS 137 BPM");
            Debug.Log("DEDICATED CHECKS PASS");
        }finally{first?.Dispose();second?.Dispose();}
    }
    [MenuItem("Island/Check room")]
    public static void Run(){
        string file=Path.Combine(Application.temporaryCachePath,"room-"+Guid.NewGuid());
        IslandRoom host=null, guest=null;
        try{
            host=new IslandRoom(true,file);
            guest=new IslandRoom(true);
            Check(host.Host && !guest.Host,"roles");
            Sync(host,guest,()=>true,"join");
            Check(!guest.Build(2,1) && !host.Build(IslandRoom.PlotCount,4) && !host.Build(0,21),"build permissions");
            Check(!host.Build(0,17),"timber required");
            host.Update(IslandLand.Nodes[0],0);host.Act(IslandRoom.Forage);
            Check(host.Build(0,17) && host.Wood==4 && host.Build(0,0) && host.Wood==5,"remove");
            for(int n=1;n<3;n++){host.Update(IslandLand.Nodes[n],0);host.Act(IslandRoom.Forage+n);}
            host.Act(IslandRoom.SetBench+24);host.Update(host.BenchPoint,0);
            Check(host.CraftDecor(0) && host.Build(2,1) && !host.Build(2,5) && host.Build(2,3,2) &&
                host.Build(48,3,2) && host.InBag(0)==0,"move and turn");
            Sync(host,guest,()=>guest.PlotAt(48)==3 && guest.PlotAt(2)==0,"shared meadow");
            host.Act(IslandRoom.Drop(-1,0));
            Check(host.Next==0,"locked");
            host.Act(IslandRoom.Collect);
            Check(host.Collected==0,"empty bed");
            host.Act(IslandRoom.Seed);host.Act(IslandRoom.Collect);
            Check(host.Stage(0)==-1 && !host.Owns(0),"needs watering");
            host.Act(IslandRoom.Water);guest.Act(IslandRoom.Seed+1);guest.Act(IslandRoom.Water+1);
            Sync(host,guest,()=>host.Stage(1)>0 && host.Seconds(0)==0 && host.Seconds(1)==0,"growth");
            host.Act(IslandRoom.Collect);
            guest.Act(IslandRoom.Collect+1);
            Sync(host,guest,()=>guest.Collected==3,"collect");
            Check(host.Owns(0) && !host.Owns(2),"one sound per fruit");
            host.Act(IslandRoom.Step+32);Check(host.StepMask(2)==0,"locked fruit");
            host.Act(IslandRoom.Seed);host.Act(IslandRoom.Water);
            Sync(host,guest,()=>host.Seconds(0)==0,"regrow");
            host.Act(IslandRoom.Collect);
            host.Act(IslandRoom.Step);
            guest.Act(IslandRoom.Step+32);
            Sync(host,guest,()=>guest.Owns(2) && guest.StepMask(0)==1 && guest.StepMask(2)==1,"layer fruits");
            Check(host.SaveSong(2,"Два плода") && host.FruitTotal(0)==1,"one fruit for two sounds");
            host.Act(IslandRoom.Erase+2);host.OpenSong(2);
            Check(host.StepMask(2)==1,"grid album");
            Debug.Log("CROPS AND LAYERED SOUNDS PASS");
            host.Act(IslandRoom.Drop(-1,0));
            guest.Act(IslandRoom.Fill+1);
            Sync(host,guest,()=>guest.Next==241,"simultaneous");
            Check(!guest.SaveSong(0,"Гость") && !host.SaveSong(0,"  "),"album validation");
            Check(host.SaveSong(0," Рассвет ") && host.SaveSong(5,"Вечер"),"save songs");
            guest.Act(IslandRoom.Drop(0,1));
            Sync(host,guest,()=>host.Next==242 && guest.CanUndo,"move");
            Check(!host.CanUndo,"conflict");
            int revision=host.Revision;
            host.Act(IslandRoom.Drop(1,4));
            host.Act(IslandRoom.Drop(4,5));
            host.Act(IslandRoom.Drop(0,2));
            Check(host.Revision==revision,"invalid drops");
            host.Act(IslandRoom.Style+1);
            guest.Act(IslandRoom.Undo);
            Sync(host,guest,()=>guest.Next==(241|(1<<21)) && !guest.CanUndo,"independent undo");
            host.Act(IslandRoom.Undo);
            host.Act(IslandRoom.Store);
            host.Act(IslandRoom.Sow);host.Act(IslandRoom.Water+4);
            guest.Dispose();
            host.Act(2);
            guest=new IslandRoom(true);
            Sync(host,guest,()=>guest.Next==245 && !guest.CanUndo,"guest rejoin");
            guest.Act(3);
            Sync(host,guest,()=>host.Next==253,"post join");
            int saved=host.Revision, count=host.History.Count;
            host.Dispose();
            guest.Act(0);
            guest.Update(Vector3.zero,0);
            Thread.Sleep(1600);
            guest.Update(Vector3.zero,0);
            Check(!guest.Together,"disconnect");
            host=new IslandRoom(true,file);
            Check(host.Revision==saved && host.Next==253 && host.History.Count==count,"restart");
            Check(host.PlotAt(48)==3,"build restart");
            Check(host.StepMask(2)==1 && host.SongTotal==3 && host.Songs[0].title=="Рассвет" && host.Songs[5].pattern==241,"album restart");
            Sync(host,guest,()=>guest.ReadyAt>0 && guest.Tapes[0]==241 && guest.Current==253,"host rejoin");
            host.Restore(revision);
            Sync(host,guest,()=>guest.Next==242 && guest.Revision==saved+1 && guest.Current==242,"restore at bar");
            Check(host.Tapes[0]==241 && host.Collected==3,"preserve island");
            host.SetTempo(137);
            bool affordable=host.TrackCost(out string missing);
            Check(!affordable,"missing ingredients: "+missing);
            Check(host.Songs[1]==null,"unused album slot after reload");
            Check(!host.SaveSong(1,"Сад"),"missing fruit");
            Check(host.Songs[1]==null,"unused slot after rejected song");
            for(int row=0;row<2;row++){
                host.Act(IslandRoom.Seed+row);host.Act(IslandRoom.Water+row);
            }
            Sync(host,guest,()=>host.Seconds(0)==0 && host.Seconds(1)==0,"regrow for next song");
            host.Act(IslandRoom.Collect);host.Act(IslandRoom.Collect+1);
            Check(host.SaveSong(1,"Сад"),"second tempo");
            host.OpenSong(0);
            Sync(host,guest,()=>guest.Next==241 && guest.RequestedTempo==96,"open song");
            host.OpenSong(1);
            Sync(host,guest,()=>guest.Next==242 && guest.RequestedTempo==137 && guest.Tapes[0]==241,"restore song tempo");
            guest.Act(0);
            Sync(host,guest,()=>guest.Next==243,"edit after restart");
            for(int i=0;i<35;i++)host.Act(0);
            Check(host.History.Count==32 && !host.SaveFailed,"history cap");
            saved=host.Revision;
            host.Dispose();
            File.WriteAllText(file+".json","{}");
            host=new IslandRoom(true,file);
            Check(host.FromBackup && host.Revision==saved-1 && host.Next==243,"backup");
            host.Act(0);
            host.Dispose();
            host=new IslandRoom(true,file);
            Check(!host.FromBackup && host.Revision==saved && host.Next==242,"repair");
            Check(host.SongTotal==4 && host.Songs[1].bpm==137,"album backup");
            host.OpenIsland(Guid.NewGuid());
            Check(host.PlotAt(48)==0,"separate plots");
            Check(host.SongTotal==0 && !host.SaveSong(0,"Пусто"),"island separation");
            Debug.Log("ROOM CHECKS PASS");
        }finally{
            host?.Dispose();guest?.Dispose();
            foreach(string suffix in new[]{".json",".json.bak",".json.tmp"})File.Delete(file+suffix);
        }
    }
}
