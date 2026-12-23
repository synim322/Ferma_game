using System;
using UnityEngine;

public sealed partial class IslandRoom {
    public const int SpeciesCount=12, JobCount=16, StudioJob=12;
    public static readonly string[] Species={"Ритм-цветок","Басовый гриб","Дерево клавиш","Колокольчики",
        "Тростник","Подсолнух","Лаванда","Тыквы-бонго","Мак-маракас","Мята-калимба","Лотос эха","Лунная лоза"};
    public static readonly int[] Rows={0,1,3,4,7,8,9,10,11,12,13,14}, Prices={4,6,8,5,6,8,7,5,4,6,8,10};
    public static readonly (string name,int wood,int stone)[] Tools={
        ("Мотыга",2,1),("Лейка",1,2)
    };
    public static readonly (string name,string text,int reward)[] Jobs={
        ("Дары острова","Собрать 3 дерева и 3 камня",5),
        ("Мастерская","Создать мотыгу и лейку",6),
        ("Живая нота","Собрать плод с новой грядки",8),
        ("Голоса берегов","Вырастить урожай в разных биомах",16),
        ("Голос природы","Записать два звука диктофоном",8),
        ("Первый такт","Заполнить четыре разных шага на пульте",9),
        ("Трио","Соединить три группы звуков в «Моём бите»",12),
        ("Полная гамма","Собрать все пять звуков одного растения",15),
        ("По тропинке","Проложить три клетки настила",7),
        ("Водный сад","Поставить колодец и участок ручья",10),
        ("Летняя сцена","Построить сцену и поставить колонку",14),
        ("Новый ансамбль","Собрать по звуку с четырёх новых растений",20),
        ("Под одеялом","Собрать урожай и отметить 4 шага в «Моём бите»",10),
        ("Первый заказ","Поставить навес и улучшить любой прибор через O",8),
        ("Добрые соседи","Прочитать свиток и призвать помощника",12),
        ("Новоселье","Завершить строительство дома-студии",20)
    };
    public const int Forage=Erase+PadCount, Craft=Forage+24, Order=Craft+2, Accept=Order+SpeciesCount, Claim=Accept+JobCount,
        Plant=Claim+JobCount, Irrigate=Plant+SpeciesCount*MaxPlots, Pick=Irrigate+MaxPlots, SetBench=Pick+MaxPlots,
        PackSeed=SetBench+MaxPlots, TransferItem=PackSeed+MaxPlots, Upgrade=TransferItem+4*StorageCount,
        BuildHome=Upgrade+3, ReadScroll=BuildHome+1, Mix=ReadScroll+1;
    public const int ReadSinger=Mix+Groups*6;
    const int CraftObject=ReadSinger+1, SetObject=CraftObject+Mailbox+1;
    public const int End=SetObject+(MaxPlotValue+1)*MaxPlots*(MaxPlots+1);
    public static int PlantKey(int cell,int kind)=>Plant+SpeciesCount*cell+kind;
    const int MaxPlots=640;
    // Keep 0..43 fixed. Draft migrates the old decor, harvest and chest ranges.
    const int DecorOffset=48, HarvestOffset=DecorOffset+18, GradeOffset=HarvestOffset+FruitSlots;
    // Per-species harvest totals, followed by one grade per tile and five old garden beds.
    static int ProduceOffset=>GradeOffset+PlotCount+5;
    static int ChestItem=>ProduceOffset+SpeciesCount*GradeCount;
    static int Expansion=>ChestItem+1+StorageCount;
    static int BankSize=>Expansion+ExpansionSize;
    public int BenchSlot=>bank[38]-1;
    public bool LegacyGarden=>bank[39]==1;
    public Vector3 BenchPoint=>BenchSlot>=0?IslandLand.Point(BenchSlot):IslandLand.Bench;
    public bool HasBench=>BenchSlot>=0 || LegacyGarden;
    readonly int[] bank=new int[BankSize], ready=new int[PlotCount];
    public int Wood=>bank[0];
    public int Stone=>bank[1];
    public int Coins=>bank[2];
    public bool Tool(int i)=>(bank[3]&(1<<i))!=0;
    public bool Accepted(int i)=>(bank[4]&(1<<i))!=0;
    public bool Paid(int i)=>(bank[5]&(1<<i))!=0;
    static int StockSlot(int i)=>i<4?10+i:40+i-4;
    public int Stock(int i)=>bank[StockSlot(i)];
    // Persist absolute UTC deadlines, including time spent outside the game.
    public const int RefillSeconds=5*60;
    public bool Available(int i)=>bank[14+i]<=UnixNow;
    public int FieldSeconds(int i)=>Math.Max(0,ready[i]-UnixNow);
    public bool Dry(int i)=>ready[i]==-1;
    static readonly int[] Levels={1,3,4,2,2,4,3,1,1,2,3,4};
    static readonly int[] LevelMinutes={5,8,12,15};
    public static int Level(int kind)=>Levels[kind];
    public static int GrowSeconds(int kind,int biome)=>LevelMinutes[Level(kind)-1]*(biome==Native(kind)?60:120);
    public int Duration(int i)=>GrowSeconds(CropKind(plots[i]),IslandLand.Biome(IslandLand.Point(i)));
    public static int LegacyDuration(int row){
        int kind=Array.IndexOf(Rows,row);
        return GrowSeconds(kind,Native(kind));
    }
    public static string GrowTime(int seconds)=>$"{seconds/60}:{seconds%60:00}";
    public static int Native(int kind)=>kind switch {0 or 4 or 10=>0,1 or 6 or 11=>1,2 or 7 or 8=>2,_=>3};
    public const int GradeCount=5;
    public static readonly int[] Chances={80,12,5,2,1};
    public static readonly string[] Grades={"Обычный","Редкий","Эпический","Легендарный","Суперлегендарный"};
    readonly System.Random harvestRandom=new();
    public static int GradeForRoll(int roll){
        if(roll<0 || roll>=100)throw new ArgumentOutOfRangeException(nameof(roll));
        for(int i=0;i<GradeCount;i++){
            if(roll<Chances[i])return i;
            roll-=Chances[i];
        }
        throw new InvalidOperationException("Harvest chances must sum to 100");
    }
    // Only the authority chooses the grade, once at watering. It is revealed when ripe.
    void RollGrade(int i)=>bank[GradeOffset+i]=GradeForRoll(harvestRandom.Next(100));
    public int Grade(int i)=>bank[GradeOffset+i];
    static int HarvestSlot(int kind,int grade)=>HarvestOffset+kind*GradeCount+grade;
    public int Harvested(int kind,int grade)=>bank[HarvestSlot(kind,grade)];
    void KeepHarvest(int i,int kind){
        // Unlock every grade, even after all five notes have been collected.
        // Do not change the timbre of a part already in the arrangement.
        int row=Rows[kind];
        if(Grade(i)>0 && Harvested(kind,Grade(i))==0){
            bool empty=true;
            for(int k=0;k<5;k++)empty&=steps[row*5+k]==0;
            if(empty)tones[row]=Grade(i);
        }
        bank[HarvestSlot(kind,Grade(i))]++;
        bank[ProduceSlot(kind,Grade(i))]++;
        bank[GradeOffset+i]=0;
    }
    public int Regions {
        get{int count=0;for(int i=0;i<4;i++)count+=(bank[9]>>i)&1;return count;}
    }
    static int CountBits(int mask){
        int n=0;
        while(mask!=0){mask&=mask-1;n++;}
        return n;
    }
    int Built(int kind){
        int n=0;
        foreach(int value in plots)if(Recipe(value)==kind)n++;
        return n;
    }
    int MusicProgress(bool groups){
        int active=0,mask=0;
        for(int row=0;row<Groups;row++){
            int hits=0;
            for(int k=0;k<5;k++)hits|=steps[row*5+k];
            if(hits!=0)active++;
            mask|=hits;
        }
        return groups?active:CountBits(mask);
    }
    int CollectionProgress(bool ensemble){
        int n=0;
        foreach(int row in Rows){
            if(ensemble){if(row>=BaseGroups && owned[row]!=0)n++;}
            else n=Math.Max(n,CountBits(owned[row]));
        }
        return n;
    }
    static readonly int[] Targets={3,2,1,4,2,4,3,5,3,2,2,4,5,1,1,1};
    int Score(int i)=>i switch {
        0=>Math.Min(bank[6],bank[7]),1=>CountBits(bank[3]),2=>bank[8],3=>Regions,
        4=>CountBits(owned[2])+CountBits(owned[5])+CountBits(owned[6]),
        5=>MusicProgress(false),6=>MusicProgress(true),7=>CollectionProgress(false),
        8=>Built(4),9=>Math.Min(1,Built(Well))+Math.Min(1,Built(Brook)+Built(Bridge)),
        10=>Math.Min(1,Built(StageKit))+Math.Min(1,Built(Speaker)),11=>CollectionProgress(true),
        StudioJob=>Math.Min(1,bank[8])+Math.Min(4,MusicProgress(false)),
        13=>StudioCell>=0 && GearTotal>3?1:0,14=>HelperTotal>0?1:0,15=>HomeReady?1:0,_=>0
    };
    public string Progress(int i)=>Paid(i)?"Готово":i==StudioJob?$"Плод {Math.Min(1,bank[8])}/1  ·  Бит {Math.Min(4,MusicProgress(false))}/4":
        i==0?$"{Math.Min(bank[6],3)}/3  ·  {Math.Min(bank[7],3)}/3":
        Math.Min(Score(i),Targets[i])+" / "+Targets[i];
    public bool Done(int i)=>Paid(i) || Score(i)>=Targets[i];
    void ResetFarm(){
        Array.Clear(bank,0,BankSize);
        Array.Clear(ready,0,PlotCount);
        ResetGuide();
        ResetExpansion();
    }
    static bool ValidFarm(int[] b,int[] times,int[] layout){
        if(b?.Length!=BankSize || times?.Length!=PlotCount || layout?.Length!=PlotCount ||
            !Array.TrueForAll(b,v=>v>=0) || b[3]>3 || b[4]>=(1<<JobCount) || (b[5]&~b[4])!=0 || b[9]>15 || b[38]>PlotCount || b[39]>1 || b[38]>0 && layout[b[38]-1]!=0)return false;
        for(int i=0;i<SpeciesCount;i++)if(b[StockSlot(i)]>99)return false;
        for(int i=GradeOffset;i<ProduceOffset;i++)if(b[i]>=GradeCount)return false;
        int chests=b[ChestItem];
        foreach(int tile in layout)if(Recipe(tile)==Chest)chests++;
        if(chests>1 || !ValidExpansion(b,layout))return false;
        for(int i=0;i<PlotCount;i++)
            if(!ValidPlot(layout[i]) || times[i]<-1 || IsCrop(layout[i])!=(times[i]!=0) ||
                times[i]<=0 && b[GradeOffset+i]!=0)return false;
        return true;
    }
    bool CloseTo(Vector3 p,int who,float distance){
        var player=players[who];
        var delta=new Vector3(player.x*.01f,0,player.z*.01f)-p;
        return player.Online && delta.sqrMagnitude<=distance*distance;
    }
    bool OccupiedByPerson(int id){
        var p=IslandLand.Point(id);
        return CloseTo(p,0,1.42f) || CloseTo(p,1,1.42f) || (p-Guide).sqrMagnitude<1.6f;
    }
    void FarmAction(int key,int who){
        if(protectFiles)return;
        if(key>=CraftObject){
            if(!Server || who!=0)return;
            if(key<SetObject)CraftDecor(key-CraftObject);
            else{
                int cmd=key-SetObject;
                Build(cmd%MaxPlots,cmd/MaxPlots/(MaxPlots+1),cmd/MaxPlots%(MaxPlots+1)-1);
            }
            return;
        }
        if(key>=Upgrade){ExpansionAction(key,who);return;}
        if(key<Craft){
            int i=key-Forage;
            if(!Available(i) || !CloseTo(IslandLand.Nodes[i],who,2.4f))return;
            int amount=i%2==0?5:4;bank[i%2]+=amount;bank[6+i%2]+=amount;
            bank[14+i]=UnixNow+RefillSeconds;
        }else if(key<Order){
            int i=key-Craft;
            var t=Tools[i];
            if(Tool(i) || Wood<t.wood || Stone<t.stone || !HasBench || !CloseTo(BenchPoint,who,2.7f))return;
            bank[0]-=t.wood;bank[1]-=t.stone;bank[3]|=1<<i;
        }else if(key<Accept){
            int i=key-Order;
            if(Coins<Prices[i] || Stock(i)>=99)return;
            bank[2]-=Prices[i];bank[StockSlot(i)]++;
        }else if(key<Plant){
            int i=(key-Accept)%JobCount;
            if(!CloseTo(Guide,who,3))return;
            if(key<Claim){
                if(Accepted(i))return;
                bank[4]|=1<<i;
            }else{
                if(!Accepted(i) || Paid(i) || !Done(i))return;
                bank[5]|=1<<i;bank[2]+=Jobs[i].reward;
            }
        }else if(key<Irrigate){
            int i=(key-Plant)/SpeciesCount,kind=(key-Plant)%SpeciesCount;
            if(i>=LandLimit || i==BenchSlot || plots[i]!=0 || !Tool(0) || Stock(kind)==0 || OccupiedByPerson(i))return;
            layoutRevision++;bank[StockSlot(kind)]--;plots[i]=CropValue(kind);ready[i]=-1;
        }else if(key>=TransferItem){
            MoveGoods(key-TransferItem,who);
            return;
        }else if(key>=PackSeed){
            int i=key-PackSeed;
            if(i>=LandLimit || !IsCrop(plots[i]) || !Dry(i))return;
            int kind=CropKind(plots[i]);
            if(Stock(kind)>=99)return;
            bank[StockSlot(kind)]++;
            plots[i]=ready[i]=0;layoutRevision++;
        }else if(key>=SetBench){
            int i=key-SetBench;
            if(i>=LandLimit || plots[i]!=0 || OccupiedByPerson(i) || i==BenchSlot)return;
            if(!HasBench){
                if(Wood<2 || Stone<1)return;
                bank[0]-=2;bank[1]--;
            }
            layoutRevision++;bank[38]=i+1;
        }else{
            int i=key>=Pick?key-Pick:key-Irrigate;
            if(i>=LandLimit || !IsCrop(plots[i]) || !CloseTo(IslandLand.Point(i),who,2.5f))return;
            if(key<Pick){
                if(!Tool(1) || !Dry(i))return;
                RollGrade(i);
                ready[i]=UnixNow+(testing?2:Duration(i));
            }else{
                if(Dry(i) || FieldSeconds(i)>0)return;
                CollectField(i);
            }
        }
        Revision++;Save();
    }
    void CollectField(int i){
        int kind=CropKind(plots[i]);
        KeepHarvest(i,kind);
        Grant(Rows[kind]);
        if(Stock(kind)<99)bank[StockSlot(kind)]++;
        bank[8]++;bank[9]|=1<<IslandLand.Biome(IslandLand.Point(i));
        layoutRevision++;plots[i]=ready[i]=0;
    }
}
