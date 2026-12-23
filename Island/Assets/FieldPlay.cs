using UnityEngine;
using UnityEngine.InputSystem;

public partial class Garden {
    readonly Transform[] supplies=new Transform[IslandLand.Nodes.Length];
    readonly Transform[] benchTools=new Transform[2];
    string farmHint;
    Transform bench;
    void SpawnFarm(Transform meadow){
        bench=FurniturePart(meadow,"CraftBench");
        bench.gameObject.SetActive(false);
        benchTools[0]=FurniturePart(bench,"Hoe");
        benchTools[0].localPosition=new(.32f,.92f,.23f);
        benchTools[1]=FurniturePart(bench,"Can");
        benchTools[1].localPosition=new(-.51f,.92f,.04f);
        for(int i=0;i<supplies.Length;i++){
            supplies[i]=FurniturePart(meadow,(i%4) switch {0=>"Timber",1=>"Pebbles",2=>"DriftStump",_=>"Quartz"});
            supplies[i].position=IslandLand.Nodes[i];
            supplies[i].rotation=Quaternion.Euler(0,27+i*47,0);
        }
        SpawnGuide();
        pip.gameObject.SetActive(false);
    }
    readonly float[] plantPulse=new float[IslandRoom.SpeciesCount];
    static readonly string[] FruitColors={"FF9C44","42C5FF","BF76FF","FFE042","FF4D94"};
    static readonly Color[] GradeInk={new(.93f,.96f,.86f),new(.39f,.85f,1),new(.85f,.68f,1),new(1,.82f,.34f),new(1,.55f,.76f)};
    void ShowFruit(Transform fruit,bool ripe,int grade){
        if(fruit.gameObject.activeSelf!=ripe)fruit.gameObject.SetActive(ripe);
        if(!ripe)return;
        // Change shared fruit materials only on ripening or a different island load.
        float scale=1.01f+.075f*grade;
        if(Mathf.Approximately(fruit.localScale.x,scale))return;
        fruit.localScale=Vector3.one*scale;
        var skin=Tint(FruitColors[grade]);
        var stem=Tint("4FA969");
        foreach(var renderer in fruit.GetComponentsInChildren<MeshRenderer>()){
            var mats=renderer.sharedMaterials;
            for(int j=0;j<mats.Length;j++)if(mats[j]!=stem)mats[j]=skin;
            renderer.sharedMaterials=mats;
        }
    }
    void GrowField(int i){
        var root=placed[i];
        bool dry=room.Dry(i);
        int seconds=room.FieldSeconds(i);
        root.GetChild(1).gameObject.SetActive(dry);
        var crop=root.GetChild(2);
        crop.gameObject.SetActive(!dry);
        float size=Mathf.Lerp(.21f,1,1-seconds/(float)room.Duration(i));
        float bounce=plantPulse[IslandRoom.CropKind(shown[i])];
        crop.localScale=new Vector3(1-.04f*bounce,1+.12f*bounce,1-.04f*bounce)*size;
        ShowFruit(root.GetChild(3),!dry && seconds==0,room.Grade(i));
    }
    void FarmTick(Vector3 p,ref Keyboard k){
        ShowHelpers();
        UpdateScenery();
        bench.gameObject.SetActive(room.HasBench);
        if(room.HasBench)bench.position=room.BenchPoint;
        pip.gameObject.SetActive(true);
        AnimateGuide(p);
        for(int i=0;i<2;i++)benchTools[i].gameObject.SetActive(room.Tool(i) && heldTool!=i);
        farmHint=null;
        float range=2.1f;
        int action=-1;
        if(room.LegacyGarden && near>=0){
            var original=near<4?spots[near]:near==4?plot:near==5?desk:near==6?pet:relics[near-7];
            range=Mathf.Min(range,Vector3.Distance(p,original.position));
        }
        void Test(Vector3 pos,int key){
            float d=Vector3.Distance(p,pos);
            if(d>=range)return;
            range=d;action=key;
        }
        for(int i=0;i<supplies.Length;i++){
            bool active=room.Available(i);
            supplies[i].gameObject.SetActive(active);
            if(active)Test(supplies[i].position,IslandRoom.Forage+i);
        }
        if(room.HasBench)Test(room.BenchPoint,0);
        Test(pip.position,1);
        int chest=room.ChestCell;
        if(chest>=0)Test(PlotPosition(chest),2);
        int studioCell=room.StudioCell;
        if(studioCell>=0)Test(PlotPosition(studioCell),3);
        for(int i=0;i<shown.Length;i++)if(IslandRoom.IsCrop(shown[i]))
            Test(PlotPosition(i),(room.Dry(i)?IslandRoom.Irrigate:IslandRoom.Pick)+i);
        if(Visiting || action<0 || PanelOpen || !room.Connected)return;
        bool use=k!=null && k.eKey.wasPressedThisFrame;
        k=null;
        if(action==3){
            if(room.HomeReady){
                farmHint="E   Войти в дом   ·   Запись и декор     /     O   Заказы";
                if(use)EnterCabin();
                return;
            }
            farmHint="E   Пульт     /     T   Почта ноутбука     /     O   Заказы";
            if(use){studio=true;sequencer=true;}
            return;
        }
        if(action==2){
            farmHint="E   Открыть сундук";
            if(use){islandPanel=Panel.Storage;Foley("Timber");}
            return;
        }
        if(action<=1){
            farmHint=action==0?"E   Открыть верстак":"E   Поговорить с Плюшем";
            if(use){
                islandPanel=action==0?Panel.Bench:Panel.Jobs;
                Foley(action==0?"Timber":"Pip");
            }
            return;
        }
        if(action<IslandRoom.Craft){
            farmHint="E   Собрать   ·   "+((action-IslandRoom.Forage)%2==0?"Дерево   ×5":"Камень   ×4");
            if(use){
                room.Act(action);Foley(supplySound[(action-IslandRoom.Forage)%4]);
                notice=((action-IslandRoom.Forage)%2==0?"Дерево  +5":"Камень  +4")+"    ·    Новый запас через "+IslandRoom.RefillSeconds/60+" мин";
                messageTime=Time.time+2.6f;
            }
            return;
        }
        bool water=action<IslandRoom.Pick;
        int id=action-(water?IslandRoom.Irrigate:IslandRoom.Pick);
        int kind=IslandRoom.CropKind(shown[id]), row=IslandRoom.Rows[kind];
        int seconds=room.FieldSeconds(id);
        string name=IslandRoom.Species[kind]+"   ·   Ур. "+IslandRoom.Level(kind);
        int quality=room.Grade(id);
        string grade=IslandRoom.Grades[quality];
        farmHint=water?(!room.Tool(1)?"Нужна лейка   ·   ":heldTool==1?"E   Полить   ·   ":"2   Взять лейку   ·   ")+name:
            seconds>0?name+"   ·   "+IslandRoom.GrowTime(seconds):"E   Собрать   ·   "+name+"   ·   "+grade;
        if(!use)return;
        if(seconds>0 || water && (!room.Tool(1) || heldTool!=1)){Foley("Blocked",.14f);return;}
        int fruit=room.NextFruit(row);
        bool full=room.Stock(kind)>=99;
        room.Act(action);
        if(water)Foley("Pour");
        else{
            PreviewPad(fruit<0?row*5:fruit,true,quality);padGroup=row;
            string sound=quality>0?"   ·   Тембр «"+FieldSounds.Timbres[quality]+"»":fruit<0?"":"   ·   "+FieldSounds.Names[row,fruit%5];
            notice=grade+" урожай   ·   "+IslandRoom.Species[kind]+" +1"+sound+"   ·   "+(full?"Запас саженцев полон":"Саженец +1");
            messageTime=Time.time+3;
        }
    }
}
