using UnityEngine;
using UnityEngine.InputSystem;

public sealed partial class IslandRoom {
    public static int PlotCount=>IslandLand.Count;
    readonly int[] plots=new int[PlotCount];
    public int LandLimit=>LegacyGarden?IslandLand.LegacyCount:PlotCount;
    public int PlotAt(int slot)=>plots[slot];
    // Crop IDs 21..24 and 69..72 surround the newer four-orientation furniture.
    public const int Cottage=10, Brook=11, Bridge=12;
    public const int Fence=13, Arch=14, Well=15, Mill=16, Speaker=17, Gramophone=18, StageKit=19, Stool=20;
    public const int Birdbath=30, Chimes=31, Hive=32, Daisies=33, Beacon=34, Mailbox=35, StudioKit=36;
    public static bool IsCrop(int v)=>v>=21 && v<=24 || v>=69 && v<=72 || v>=77 && v<=80;
    public static int CropValue(int kind)=>kind<4?21+kind:kind<8?69+kind-4:77+kind-8;
    public static int CropKind(int v)=>v<69?v-21:v<77?v-69+4:v-77+8;
    public static int SeedRecipe(int kind)=>kind<4?5+kind:kind<8?21+kind-4:26+kind-8;
    public static int Recipe(int v)=>v==0?-1:v>=81?Birdbath+(v-81)/4:IsCrop(v)?SeedRecipe(CropKind(v)):
        v>=73?Chest:(v-1)/4+(v>=25?4:0);
    public static bool Flat(int kind)=>kind==4 || kind==Brook || kind==Bridge;
    public static int FurnitureValue(int kind,int turn)=>kind>=Birdbath?81+4*(kind-Birdbath)+turn:
        kind==Chest?73+turn:1+4*(kind>=Cottage?kind-4:kind)+turn;
    public static (int wood,int stone) Cost(int kind)=>kind switch {
        0=>(6,3),1=>(3,0),2=>(1,2),3=>(1,1),
        4=>(1,0), Cottage=>(10,6), Brook=>(0,2), Bridge=>(4,2),
        Fence=>(1,0), Arch=>(4,1), Well=>(2,5), Mill=>(8,5),
        Speaker=>(3,2), Gramophone=>(3,3), StageKit=>(8,4), Stool=>(2,0), Chest=>(6,2),
        Birdbath=>(1,4), Chimes=>(3,1), Hive=>(5,1), Daisies=>(2,1), Beacon=>(3,3), Mailbox=>(4,2), _=>(0,0)
    };
    const int MaxPlotValue=108;
    static bool ValidPlot(int v)=>v>=0 && v<=MaxPlotValue;
    public bool CanBuild=>Host && Connected && !protectFiles;
    public static readonly int[] DecorRecipes={0,1,2,3,Fence,Arch,Well,Mill,Speaker,Gramophone,StageKit,Stool,
        Birdbath,Chimes,Hive,Daisies,Beacon,Mailbox};
    public static bool IsDecor(int kind)=>kind>=0 && kind<=3 || kind>=Fence && kind<=Stool || kind==Chest ||
        kind>=Birdbath && kind<=Mailbox;
    static int DecorSlot(int kind)=>kind==Chest?ChestItem:DecorOffset+System.Array.IndexOf(DecorRecipes,kind);
    public int InBag(int kind)=>IsDecor(kind)?bank[DecorSlot(kind)]:0;
    public bool CraftDecor(int kind){
        if(kind==Chest && HasChest)return false;
        if(!CanBuild || !IsDecor(kind) || !HasBench || InBag(kind)>=99)return false;
        var cost=Cost(kind);
        if(Wood<cost.wood || Stone<cost.stone)return false;
        if(remoteClient){Act(CraftObject+kind);return true;}
        if(!CloseTo(BenchPoint,0,2.7f))return false;
        bank[0]-=cost.wood;bank[1]-=cost.stone;
        bank[DecorSlot(kind)]++;
        Save();
        if(!SaveFailed)return true;
        bank[0]+=cost.wood;bank[1]+=cost.stone;
        bank[DecorSlot(kind)]--;
        return false;
    }
    public bool Build(int slot,int value,int source=-1){
        if(!CanBuild || slot<0 || slot>=LandLimit || slot==BenchSlot || !ValidPlot(value) ||
            IsCrop(value) || IsCrop(plots[slot]) || source< -1 || source>=LandLimit ||
            (plots[slot]!=0 && source!=slot && value!=0))return false;
        int kind=Recipe(value);
        if(source<0 && (kind==Cottage || kind==StudioKit && (!StudioUnlocked || StudioCell>=0)))return false;
        if(value==0 && Recipe(plots[slot])==StudioKit)return false;
        if(value!=0 && !Flat(kind) && OccupiedByPerson(slot))return false;
        if(source>=0 && (value==0 || Recipe(plots[source])!=kind))return false;
        int item=value==0?Recipe(plots[slot]):kind;
        bool decor=IsDecor(item);
        (int wood,int stone) cost=decor?default:Cost(item);
        int sign=source>=0?0:value==0?1:-1;
        if(decor && sign<0 && InBag(item)==0)return false;
        if(Wood+sign*cost.wood<0 || Stone+sign*cost.stone<0)return false;
        // The server repeats all occupancy, item, budget and uniqueness checks.
        if(remoteClient){
            Act(SetObject+slot+MaxPlots*(source+1+(MaxPlots+1)*value));
            return true;
        }
        if(decor)bank[DecorSlot(item)]+=sign;
        bank[0]+=sign*cost.wood;
        bank[1]+=sign*cost.stone;
        int old=plots[slot],picked=source<0?0:plots[source];
        if(source>=0)plots[source]=0;
        plots[slot]=value;
        Save();
        if(!SaveFailed){layoutRevision++;return true;}
        if(decor)bank[DecorSlot(item)]-=sign;
        bank[0]-=sign*cost.wood;
        bank[1]-=sign*cost.stone;
        plots[slot]=old;
        if(source>=0)plots[source]=picked;
        return false;
    }
}

public partial class Garden {
    static readonly Vector3 Lagoon=new(0,0,-17);
    static readonly string[] Recipes={"TeaHouse","PetalBench","PeachLamp","BloomPot","CedarWalk"};
    static readonly string[] RecipeNames={"Беседка","Скамейка","Фонарь","Кашпо","Настил","Студия","Ручей","Мостик",
        "Забор","Арка","Колодец","Мельница","Колонка","Патефон","Сцена","Табурет",
        "Купальня","Перезвон","Улей","Ромашки","Маячок","Почтовый ящик"};
    static readonly int[] Catalog={0,1,2,3,4,IslandRoom.StudioKit,IslandRoom.Brook,IslandRoom.Bridge,
        IslandRoom.Fence,IslandRoom.Arch,IslandRoom.Well,IslandRoom.Mill,IslandRoom.Speaker,IslandRoom.Gramophone,IslandRoom.StageKit,IslandRoom.Stool,
        IslandRoom.Birdbath,IslandRoom.Chimes,IslandRoom.Hive,IslandRoom.Daisies,IslandRoom.Beacon,IslandRoom.Mailbox};
    static readonly string[] SpiritDecor={"BirdBath","ReedChime","HoneyHive","DaisyBox","GlowPost","PostBox"};
    static readonly string[] FestivalModels={"PicketFence","RoseGate","StoneWell","WindTower","BeatCabinet","Gramophone","JamStage","VelvetStool"};
    static readonly string[] CropModels={"BeatBloom","BassCap","ChimeTree","BellBush","ReedFlute","SunHorn","GlassLavender","DrumSquash",
        "PoppyShaker","MintKeys","EchoLotus","MoonVine"};
    static readonly float[] Footprints={1.18f,1.08f,.65f,.91f,0};
    readonly Transform[] placed=new Transform[IslandRoom.PlotCount];
    readonly int[] shown=new int[IslandRoom.PlotCount];
    bool building,walkFog;
    int recipe,rotationIndex,picked=-1,hoverPlot=-1,ghostKind=-1;
    Transform ghost;
    string buildTip="";
    static Vector3 PlotPosition(int i)=>IslandLand.Point(i);
    Vector3 buildCentre;
    float zoom;
    bool Sowing=>recipe>=5 && recipe<9 || recipe>=21 && recipe<=24 || recipe>=26 && recipe<=29;
    static int SeedIndex(int kind)=>kind<9?kind-5:kind<25?kind-21+4:kind-26+8;
    int SelectedSeed=>SeedIndex(recipe);
    static int BuildPageFor(int kind)=>kind>=IslandRoom.Birdbath && kind<=IslandRoom.Mailbox?2:
        kind>=IslandRoom.Fence && kind<=IslandRoom.Stool?1:0;
    int buildPage;
    bool CanTurn=>!Sowing && recipe!=9;
    bool CanPlace=>room.Connected && !room.Server;
    Transform Furniture(int kind,bool preview){
        var root=new GameObject(kind switch {
            IslandRoom.StudioKit=>"Studio",
            >=IslandRoom.Birdbath and <=IslandRoom.Mailbox=>SpiritDecor[kind-IslandRoom.Birdbath],
            IslandRoom.Chest=>"SongChest",
            IslandRoom.Cottage=>"SongCottage",IslandRoom.Brook=>"RippleBrook",
            IslandRoom.Bridge=>"ArchedBridge",9=>"Bench",>=13 and <=20=>FestivalModels[kind-13],>=5=>"Field",_=>Recipes[kind]
        }).transform;
        if(kind==IslandRoom.StudioKit)StudioModel(root);
        else if(kind==IslandRoom.Chest || kind>=IslandRoom.Fence && kind<=IslandRoom.Stool || kind>=IslandRoom.Birdbath){
            Model(root,root.name,Vector3.zero,1);
            if(kind==IslandRoom.Mill){
                var axle=new GameObject("Axle").transform;
                axle.SetParent(root,false);
                axle.localPosition=new Vector3(0,1.58f,.81f);
                Model(axle,"MillSails",Vector3.zero,1);
            }
        }else if(kind==IslandRoom.Brook || kind==IslandRoom.Bridge){
            Model(root,"RippleBrook",Vector3.zero,1);
            if(kind==IslandRoom.Bridge)Model(root,"ArchedBridge",Vector3.zero,1);
        }else if(kind==IslandRoom.Cottage)Model(root,"SongCottage",Vector3.zero,1);
        else if(kind==9)Model(root,"CraftBench",Vector3.zero,1);
        else if(kind>=5){
            Model(root,"SeedBed",Vector3.zero,1);
            if(preview)Model(root,"NewLeaves",Vector3.zero,1);
            else{
                FurniturePart(root,"NewLeaves");
                FurniturePart(root,CropModels[SeedIndex(kind)]);
                FurniturePart(root,"SoundFruit");
            }
        }else Model(root,Recipes[kind],Vector3.zero,1);
        if(!preview && !IslandRoom.Flat(kind))cover.AddRange(root.GetComponentsInChildren<Renderer>(true));
        return root;
    }
    void RefreshBuildings(){
        double beat=sound.Position;
        int state=room.Gear(0)+4*room.Gear(1)+16*room.Gear(2)+(room.HomeReady?128:room.BuildingHome?64:0);
        if(state!=studioAppearance){
            studioAppearance=state;ghostKind=-1;
            int cell=room.StudioCell;
            if(cell>=0)shown[cell]=-1;
        }
        for(int i=0;i<plantPulse.Length;i++)plantPulse[i]=sound.PlantPulse(IslandRoom.Rows[i],beat);
        for(int i=0;i<placed.Length;i++){
            int value=room.PlotAt(i);
            bool crop=IslandRoom.IsCrop(value);
            if(crop && shown[i]==value){GrowField(i);continue;}
            if(shown[i]==value){
                if(value!=0){
                    int kind=IslandRoom.Recipe(value);
                    if(kind==IslandRoom.Mill)placed[i].GetChild(1).localRotation=Quaternion.Euler(0,0,islandTime*28);
                    if(kind==IslandRoom.Speaker){
                        float hit=SongPresent && !sound.Paused && !sound.Walking?Mathf.Pow(1-(float)(beat%1),3):0;
                        placed[i].localScale=new Vector3(1+.045f*hit,1+.07f*hit,1);
                    }
                }
                continue;
            }
            if(placed[i]){
                foreach(var r in placed[i].GetComponentsInChildren<Renderer>(true))cover.Remove(r);
                Destroy(placed[i].gameObject);
                placed[i]=null;
            }
            shown[i]=value;
            if(value==0)continue;
            placed[i]=Furniture(IslandRoom.Recipe(value),false);
            placed[i].SetPositionAndRotation(PlotPosition(i),Quaternion.Euler(0,crop?0:90*((value-1)%4),0));
            if(crop)GrowField(i);
        }
    }
    Vector3 WalkPlots(Vector3 p){

        for(int i=0;i<shown.Length;i++){
            if(shown[i]==0 || IslandRoom.IsCrop(shown[i]))continue;
            int kind=IslandRoom.Recipe(shown[i]);
            if(kind==IslandRoom.Cottage || kind==IslandRoom.StudioKit){p=Outside(p,PlotPosition(i),1.31f);continue;}
            if(IslandRoom.Flat(kind))continue;
            var centre=PlotPosition(i);
            if(kind==IslandRoom.Arch || kind==IslandRoom.StageKit){
                var span=placed[i].right*.925f;
                p=Outside(Outside(p,centre-span,.37f),centre+span,.37f);
            }else if(kind==1 || kind==IslandRoom.Fence){
                var axis=(shown[i]-1)%2==0?Vector3.right:Vector3.forward;
                float half=kind==1?.72f:1.04f;
                centre+=axis*Mathf.Clamp(Vector3.Dot(p-centre,axis),-half,half);
                p=Outside(p,centre,kind==1?.59f:.39f);
            }else if(kind>=IslandRoom.Well){
                float radius=kind switch {IslandRoom.Mill=>1.07f,IslandRoom.Well=>1.02f,IslandRoom.Stool=>.64f,IslandRoom.Chest=>.94f,_=>.79f};
                p=Outside(p,centre,radius);
            }else p=Outside(p,centre,Footprints[kind]);
        }
        return p;
    }
    float FloorHeight(Vector3 p){
        int id=IslandLand.Index(p);
        if(id<0)return p.y;
        int kind=IslandRoom.Recipe(shown[id]);
        if(kind==4)return Mathf.Max(.074f,p.y);
        if(kind==IslandRoom.StageKit && (p-PlotPosition(id)).sqrMagnitude<1.17f)return Mathf.Max(p.y,.213f);
        if(kind!=IslandRoom.Brook && kind!=IslandRoom.Bridge)return p.y;
        var d=p-PlotPosition(id);
        bool rotated=(shown[id]-1)%2!=0;
        float along=rotated?d.x:d.z,across=rotated?d.z:d.x;
        if(kind==IslandRoom.Bridge && Mathf.Abs(across)<.72f)
            return Mathf.Max(p.y,.313f-.16f*along*along);
        return Mathf.Abs(along)<.68f?Mathf.Max(p.y,.035f):p.y;
    }
    void ToggleBuild(bool fromWalk=false){
        if(fromWalk && !building && heldTool==0 && room.Tool(0)){
            if(!Sowing || room.Stock(SelectedSeed)==0){
                recipe=IslandRoom.SeedRecipe(0);
                for(int i=0;i<IslandRoom.SpeciesCount;i++){
                    if(room.Stock(i)==0)continue;
                    recipe=IslandRoom.SeedRecipe(i);break;
                }
            }
        }
        building=!building;
        studio=map=inventory=album=history=false;
        picked=hoverPlot=-1;buildTip="";
        view.orthographic=building;
        if(building){walkFog=RenderSettings.fog;RenderSettings.fog=false;}
        else RenderSettings.fog=walkFog;
        if(ghost)ghost.gameObject.SetActive(false);
        if(building){
            EndOrbit();
            buildCentre=heroes[MySlot].position;buildCentre.y=0;zoom=12;
            if(!Sowing && !room.HasBench && recipe!=IslandRoom.StudioKit)recipe=9;
            else if(!room.CanBuild && !Sowing)recipe=5;
            foreach(var r in cover)if(r)r.forceRenderingOff=false;
            BuildCamera();
        }
    }
    void BuildCamera(){
        view.orthographicSize=Mathf.Max(zoom,10/view.aspect);
        var rot=Quaternion.Euler(65,0,0);
        view.transform.SetPositionAndRotation(buildCentre-rot*Vector3.forward*60,rot);
    }
    int PlotUnderMouse(Vector2 point){
        float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
        if(point.y<104*scale || point.y>Screen.height-80*scale)return -1;
        if(point.y<135*scale && Mathf.Abs(point.x-(Screen.width*.5f-490*scale))<91*scale)return -1;
        if(point.y<135*scale && Mathf.Abs(point.x-Screen.width*.5f)<204*scale && picked<0)return -1;
        var ray=view.ScreenPointToRay(point);
        if(!new Plane(Vector3.up,0).Raycast(ray,out var distance))return -1;
        int id=IslandLand.Index(ray.GetPoint(distance));
        return id<room.LandLimit?id:-1;
    }
    bool Blocked(int i){
        if(i==room.BenchSlot)return true;
        if(IslandRoom.Flat(recipe))return false;
        var pos=PlotPosition(i);
        return Vector3.Distance(pos,room.Guide)<1.3f || Vector3.Distance(pos,heroes[MySlot].position)<1.42f ||
            room.Together && Vector3.Distance(pos,room.Other)<1.42f;
    }
    void RotateBuild(){rotationIndex=(rotationIndex+1)%4;Cue("Turn");}
    void BuildInput(Keyboard k){
        var m=Mouse.current;
        if(k!=null){
            if(k.rKey.wasPressedThisFrame && CanTurn)RotateBuild();
            var dir=new Vector3((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),0,(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0));
            buildCentre=Shore(buildCentre+dir.normalized*Time.deltaTime*zoom);
        }
        if(m!=null)zoom=Mathf.Clamp(zoom-Mathf.Clamp(m.scroll.y.ReadValue(),-1,1)*2,7,36);
        BuildCamera();
        hoverPlot=m!=null && Application.isFocused?PlotUnderMouse(m.position.ReadValue()):-1;
        if(ghostKind!=recipe){
            if(ghost)Destroy(ghost.gameObject);
            ghost=Furniture(recipe,true);ghostKind=recipe;
        }
        int i=hoverPlot;
        bool ready=picked>=0 || (Sowing?room.Tool(0) && room.Stock(SelectedSeed)>0:
            !IslandRoom.IsDecor(recipe) || room.InBag(recipe)>0);
        if(recipe==IslandRoom.StudioKit && picked<0)ready=room.StudioUnlocked && room.StudioCell<0;
        ghost.gameObject.SetActive(ready && i>=0 && shown[i]==0 && !Blocked(i));
        if(i<0)return;
        ghost.SetPositionAndRotation(PlotPosition(i)+Vector3.up*.12f,Quaternion.Euler(0,CanTurn?rotationIndex*90:0,0));
        bool remove=m.rightButton.wasPressedThisFrame;
        if(!remove && !m.leftButton.wasPressedThisFrame)return;
        buildTip="";
        void Reject(string reason){buildTip=reason;Foley("Blocked",.14f);}
        if(remove && picked>=0){picked=-1;return;}
        if(i==room.BenchSlot){recipe=9;picked=-1;Cue("Lift");return;}
        if(IslandRoom.IsCrop(shown[i])){
            if(!remove){Reject(room.Dry(i)?"ПКМ   ·   Вернуть саженец в рюкзак":"Здесь растёт растение");return;}
            if(!room.Dry(i)){Reject("После полива дождись урожая");return;}
            int seed=IslandRoom.CropKind(shown[i]);
            if(room.Stock(seed)>=99){Reject("В рюкзаке уже 99 саженцев этого вида");return;}
            room.Act(IslandRoom.PackSeed+i);
            buildTip=IslandRoom.Species[seed]+"   ·   Возврат в рюкзак";
            Cue("Lift");RefreshBuildings();return;
        }
        if(!room.CanBuild && (remove || shown[i]>0))return;
        if(remove && shown[i]==0)return;
        if(remove && IslandRoom.Recipe(shown[i])==IslandRoom.StudioKit){Reject("Студию можно перенести левой кнопкой");return;}
        if(!remove && shown[i]!=0 && i!=picked){
            picked=i;recipe=IslandRoom.Recipe(shown[i]);rotationIndex=(shown[i]-1)%4;
            buildPage=BuildPageFor(recipe);
            Cue("Lift");return;
        }
        if(!remove && recipe==IslandRoom.StudioKit && !ready){
            Reject(room.StudioUnlocked?"Студия уже стоит. Нажми на неё, чтобы перенести":"Плюш   ·   Задание «Под одеялом»");return;
        }
        if(!remove && Blocked(i)){Reject("Место занято");return;}
        if(recipe==9 && !remove){
            if(!room.HasBench && (room.Wood<2 || room.Stone<1)){Reject("Верстак   ·   2 дерева и 1 камень");return;}
            room.Act(IslandRoom.SetBench+i);Foley("Timber");return;
        }
        if(Sowing && !remove){
            if(!room.Tool(0)){Reject("Нужна мотыга");return;}
            if(room.Stock(SelectedSeed)==0){Reject("Нет саженцев   ·   Магазин O");return;}
            Equip(0);
            room.Act(IslandRoom.PlantKey(i,SelectedSeed));
            Foley("Dig");RefreshBuildings();ghost.gameObject.SetActive(false);return;
        }
        var cost=IslandRoom.Cost(recipe);
        bool decor=IslandRoom.IsDecor(recipe);
        if(!remove && picked<0 && decor && room.InBag(recipe)==0){
            Reject("Нет в рюкзаке   ·   Создай предмет на верстаке");return;
        }
        if(!remove && picked<0 && !decor && (room.Wood<cost.wood || room.Stone<cost.stone)){
            Reject($"Не хватает ресурсов   ·   Дерево {cost.wood}   Камень {cost.stone}");return;
        }
        if(!room.Build(i,remove?0:IslandRoom.FurnitureValue(recipe,rotationIndex),picked)){
            Reject("Не удалось сохранить постройку");return;
        }
        if(remove){
            int stored=IslandRoom.Recipe(shown[i]);
            if(IslandRoom.IsDecor(stored))buildTip=DecorName(stored)+"   ·   В рюкзаке ×"+room.InBag(stored);
            Cue("Lift");
        }
        else if(recipe==0 || recipe==IslandRoom.Cottage)Cue("Build");
        else Foley(recipe switch {2=>"Quartz",3=>"Pebble",_=>"Timber"});
        picked=-1;RefreshBuildings();ghost.gameObject.SetActive(false);
    }
    void BuildPanel(float w,float h,float scale){
        for(int i=0;i<room.LandLimit;i++){
            var p=view.WorldToScreenPoint(PlotPosition(i))/scale;
            Color c=picked==i?amber:hoverPlot==i?Blocked(i)?colors[0]:paper:new Color(1,1,.87f,.52f);
            float size=Screen.height/view.orthographicSize/scale*1.14f;
            if(i==hoverPlot || i==picked)
                GUI.DrawTexture(new Rect(p.x-size/2,h-p.y-size*.45f,size,size*.9f),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,c,3,14);
            else if(shown[i]==0)Fill(new Rect(p.x-5,h-p.y-5,10,10),c);
        }
        Fill(new Rect(20,12,w-40,60),ink);
        Caption(new Rect(44,14,310,56),IslandLand.Names[IslandLand.Biome(buildCentre)],21,paper);
        Label(new Rect(330,14,w-650,56),buildTip!=""?buildTip:picked<0?"WASD   обзор   ·   Колесо   масштаб   ·   Дерево  "+room.Wood+"   Камень  "+room.Stone+"":"Выбери новое место   ·   ПКМ   отменить",17,paper);
        if(MenuButton(new Rect(w-256,20,218,44),"Готово   ·   B",true)){ToggleBuild();return;}
        float x=w/2-590;
        Fill(new Rect(x,h-90,1180,78),ink);
        if(MenuButton(new Rect(x+12,h-76,177,50),Sowing?"Строительство":"Саженцы",true)){
            recipe=Sowing?9:5;picked=-1;buildTip="";
        }
        int page=Sowing?SelectedSeed/4:buildPage;
        if(MenuButton(new Rect(x+12,h-135,177,40),(Sowing?"Сад  ":"Декор  ")+(page+1)+" / 3  ›")){
            page=(page+1)%3;
            if(Sowing)recipe=IslandRoom.SeedRecipe(page*4);
            else {buildPage=page;recipe=Catalog[8*page];}
            picked=-1;buildTip="";
        }
        int count=Sowing?4:Mathf.Min(8,Catalog.Length-page*8);
        float width=762f/count;
        for(int i=0;i<count;i++){
            int entry=i+page*(Sowing?4:8);
            int kind=Sowing?IslandRoom.SeedRecipe(entry):Catalog[entry];
            string title=Sowing?IslandRoom.Species[entry]+"  ×"+room.Stock(entry):kind==IslandRoom.Mailbox?"Почта":RecipeNames[entry];
            if(MenuButton(new Rect(x+198+width*i,h-76,width-6,50),title,recipe==kind,Sowing || room.CanBuild)){
                recipe=kind;picked=-1;buildTip="";
            }
        }
        if(!Sowing && MenuButton(new Rect(x+961,h-76,110,50),"Верстак",recipe==9)){
            recipe=9;picked=-1;buildTip="";
        }
        if(Sowing){
            var location=hoverPlot>=0?PlotPosition(hoverPlot):buildCentre;
            int kind=SelectedSeed,biome=IslandLand.Biome(location);
            var duration=new Rect(w/2-204,h-133,408,38);
            Fill(duration,ink);
            Label(duration,$"Ур. {IslandRoom.Level(kind)}   ·   {IslandLand.Names[biome]}   ·   {IslandRoom.GrowSeconds(kind,biome)/60} мин",16,amber);
            if(MenuButton(new Rect(x+961,h-76,206,50),"Магазин   O")){ToggleBuild();islandPanel=Panel.Shop;}
        }else{
            if(CanTurn && MenuButton(new Rect(x+1077,h-76,91,50),"R  "+rotationIndex*90+"°"))RotateBuild();
            var cost=recipe==9 && !room.HasBench?(wood:2,stone:1):IslandRoom.Cost(recipe);
            if(picked<0 && recipe==IslandRoom.StudioKit){
                var stock=new Rect(w/2-204,h-133,408,38);
                Fill(stock,ink);
                Label(stock,!room.StudioUnlocked?"Плюш  ·  Задание «Под одеялом»":room.StudioCell<0?
                    "Выбери место для навеса":"Нажми на студию для переноса",16,amber);
            }else if(picked<0 && IslandRoom.IsDecor(recipe)){
                var stock=new Rect(w/2-204,h-133,408,38);
                Fill(stock,ink);
                Label(stock,room.InBag(recipe)>0?$"{DecorName(recipe)}   ·   В рюкзаке ×{room.InBag(recipe)}":
                    "Нет в рюкзаке   ·   Изготовь на верстаке",16,amber);
            }else if(picked<0 && cost.wood+cost.stone>0){
                var price=new Rect(w/2-160,h-133,320,38);
                Fill(price,ink);
                Label(price,$"Цена   ·   Дерево {cost.wood}   Камень {cost.stone}",16,amber);
            }
        }
    }
}
