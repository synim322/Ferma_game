using UnityEngine;
using UnityEngine.InputSystem;

public partial class Garden {
    static readonly string[] BagTabs={"Декор","Саженцы","Инструменты","Звуки","Урожай"};
    int bagTab,heldTool=-1,benchPage;
    bool showHistory;
    Texture2D bagIcons,workshopIcons;
    int decorPage;
    static int SeedIcon(int i)=>i<8?12+i:30+i-8;
    static int DecorIcon(int i)=>i<12?i:24+i-12;
    Transform handElbow,handShoulder;
    readonly Transform[] carried=new Transform[2];

    void OpenBag(int tab){
        if(building)ToggleBuild();
        if(islandPanel!=Panel.None)Back();
        EndOrbit();
        studio=album=history=map=false;
        inventory=true;
        bagTab=tab;
    }
    void Equip(int tool){
        if(tool>=0 && !room.Tool(tool))return;
        heldTool=tool;
        if(tool>=0 && !carried[tool]){
            var root=heroes[MySlot];
            if(!handElbow)foreach(var bone in performers[MySlot].GetComponentsInChildren<Transform>(true)){
                if(bone.name=="ElbowR")handElbow=bone;
                if(bone.name=="ArmR")handShoulder=bone;
            }
            carried[tool]=FurniturePart(root,tool==0?"Hoe":"Can");
            carried[tool].localScale=Vector3.one*.81f;
        }
    }
    void UpdateHand(){
        if(heldTool>=0 && !room.Tool(heldTool))heldTool=-1;
        for(int i=0;i<carried.Length;i++){
            var model=carried[i];
            if(!model)continue;
            bool show=i==heldTool && !InMenu && !building && !insideCabin;
            if(model.gameObject.activeSelf!=show)model.gameObject.SetActive(show);
            if(!show)continue;
            var root=heroes[MySlot];
            Vector3 grip=new(.46f,.51f,.12f);
            if(handElbow && handShoulder){
                var elbow=root.InverseTransformPoint(handElbow.position);
                var upper=root.InverseTransformPoint(handShoulder.position);
                grip=elbow+(elbow-upper)*.75f+Vector3.forward*.09f;
                grip.x=Mathf.Sign(elbow.x)*.51f;
            }
            model.localRotation=Quaternion.Euler(0,90,0);
            model.localPosition=grip+Vector3.down*(i==0?.23f:.44f);
        }
    }
    void ToolKeys(Keyboard k){
        if(k==null || PanelOpen)return;
        int tool=k.digit1Key.wasPressedThisFrame?0:k.digit2Key.wasPressedThisFrame?1:-1;
        if(tool<0)return;
        if(room.Tool(tool))Equip(heldTool==tool?-1:tool);
        else{notice="Сначала создай инструмент на верстаке";messageTime=Time.time+2;}
    }
    void PlaceFromBag(int kind){
        if(!CanPlace)return;
        inventory=false;
        recipe=kind;
        buildPage=BuildPageFor(kind);
        if(Sowing)Equip(0);
        ToggleBuild();
    }
    void ItemIcon(Rect rect,int id){
        if(id>=24){
            if(!workshopIcons)workshopIcons=Resources.Load<Texture2D>("Coast/WorkshopIcons");
            id-=24;
            if(workshopIcons)GUI.DrawTextureWithTexCoords(rect,workshopIcons,new Rect((id%4)*.25f,(3-id/4)*.25f,.25f,.25f));
            return;
        }
        if(!bagIcons)bagIcons=Resources.Load<Texture2D>("Coast/Backpack");
        if(bagIcons)GUI.DrawTextureWithTexCoords(rect,bagIcons,new Rect((id%6)/6f,(3-id/6)/4f,1f/6,.25f));
    }
    string DecorName(int kind)=>kind==IslandRoom.Chest?"Сундук":RecipeNames[System.Array.IndexOf(Catalog,kind)];

    void Backpack(float w,float h){
        float x=w*.5f-484,y=h*.5f-300;
        for(int i=0;i<BagTabs.Length;i++)
            if(MenuButton(new Rect(x+4+i*194,y,184,42),BagTabs[i],bagTab==i))bagTab=i;
        if(bagTab==3){Collection(w,h);return;}
        Fill(new Rect(x,y+54,968,535),ink);
        if(bagTab==4){HarvestBook(x,y);return;}
        Caption(new Rect(x+26,y+63,325,48),"Рюкзак острова",23,paper);
        Label(new Rect(x+380,y+63,562,48),$"Дерево  {room.Wood}     ·     Камень  {room.Stone}     ·     Монеты  {room.Coins}",17,amber);
        if(bagTab==0 && MenuButton(new Rect(x+205,y+70,167,36),decorPage==0?"Помощники  ›":"‹  Мебель"))decorPage=1-decorPage;
        if(bagTab==1 && MenuButton(new Rect(x+205,y+70,167,36),"Заказать  ·  O")){
            inventory=false;islandPanel=Panel.Shop;shopPage=0;return;
        }
        int first=bagTab==0?12*decorPage:0;
        int count=bagTab==0?Mathf.Min(first+12,IslandRoom.DecorRecipes.Length):bagTab==1?IslandRoom.SpeciesCount:2;
        for(int i=first;i<count;i++){
            bool decor=bagTab==0,seed=bagTab==1;
            int kind=decor?IslandRoom.DecorRecipes[i]:seed?IslandRoom.SeedRecipe(i):i;
            int amount=decor?room.InBag(kind):seed?room.Stock(i):room.Tool(i)?1:0;
            string title=decor?DecorName(kind):seed?IslandRoom.Species[i]:IslandRoom.Tools[i].name;
            bool selected=bagTab==2 && heldTool==i;
            bool enabled=amount>0 && (decor?room.CanBuild:seed?CanPlace && room.Tool(0):true);
            string action=decor?"Поставить":seed?"Сажать":selected?"Убрать":"Взять";
            if(amount==0)action=seed?"В магазине":"На верстаке";
            else if(decor && !room.CanBuild)action="У хозяина";
            else if(seed && !room.Tool(0))action="Нужна мотыга";
            var card=new Rect(x+22+(i%4)*233,y+120+((i-first)/4)*126,225,117);
            Round(card,selected?panel:trackBed,14);
            if(enabled && Over(card))Round(card,new Color(1,1,1,.08f),14);
            ItemIcon(new Rect(card.x+6,card.y+16,82,82),decor?DecorIcon(i):seed?SeedIcon(i):20+i);
            Caption(new Rect(card.x+92,card.y+6,131,32),title,15,paper);
            string detail=seed?$"Ур. {IslandRoom.Level(i)}    × {amount}":bagTab==2?(selected?"В руках":"Клавиша "+(i+1)):"× "+amount;
            Caption(new Rect(card.x+92,card.y+37,126,27),detail,16,amount>0?amber:secondary);
            var button=new Rect(card.x+89,card.y+70,128,36);
            Round(button,enabled?amber:blackout,10);
            Label(button,action,15,enabled?ink:secondary);
            if(enabled && Hit(card)){
                if(bagTab==2){Equip(selected?-1:i);inventory=false;}
                else PlaceFromBag(kind);
                return;
            }
        }
        if(bagTab==2){
            var chest=new Rect(x+488,y+120,451,117);
            Round(chest,trackBed,14);
            ItemIcon(new Rect(chest.x+8,chest.y+7,105,105),23);
            Caption(new Rect(chest.x+124,chest.y+8,302,42),"Сундук острова",18,paper);
            if(room.InBag(IslandRoom.Chest)>0){
                if(MenuButton(new Rect(chest.x+122,chest.y+56,305,44),"Поставить",true,room.CanBuild)){
                    PlaceFromBag(IslandRoom.Chest);return;
                }
            }else Caption(new Rect(chest.x+124,chest.y+56,316,44),room.HasChest?"На острове   ·   E рядом с сундуком":"Создай на верстаке   ·   6 дерева, 2 камня",14,secondary);
            Caption(new Rect(x+30,y+280,860,43),"1    Мотыга   ·   Возьми мотыгу и нажми B, чтобы сразу выбрать саженец.",17,paper);
            Caption(new Rect(x+30,y+328,860,43),"2    Лейка   ·   Подойди к сухой грядке и нажми E.",17,paper);
            Caption(new Rect(x+30,y+376,860,43),"Нажми клавишу выбранного инструмента ещё раз, чтобы убрать его.",16,secondary);
        }
        string hint=bagTab==0?"Создавай декор на верстаке. В режиме B нажми ПКМ на предмете, чтобы убрать его в рюкзак.":
            bagTab==1?"ПКМ на сухой грядке возвращает саженец. После полива он вернётся при сборе урожая.":
            "Создай инструменты на верстаке. Они доступны обоим игрокам и не изнашиваются.";
        Label(new Rect(x+24,y+510,920,52),hint,16,secondary);
    }

    void HarvestBook(float x,float y){
        Caption(new Rect(x+26,y+63,260,44),"Урожай острова",23,paper);
        if(MenuButton(new Rect(x+310,y+60,161,36),"В рюкзаке",!showHistory))showHistory=false;
        if(MenuButton(new Rect(x+482,y+60,161,36),"За всё время",showHistory))showHistory=true;
        Caption(new Rect(x+26,y+104,260,50),"Вид и время роста",16,secondary);
        const float col=133;
        for(int grade=0;grade<IslandRoom.GradeCount;grade++){
            float left=x+286+col*grade;
            Label(new Rect(left,y+99,col,28),IslandRoom.Grades[grade],grade==4?12:14,GradeInk[grade]);
            Label(new Rect(left,y+125,col,27),IslandRoom.Chances[grade]+"%",16,GradeInk[grade]);
        }
        int total=0;
        for(int kind=0;kind<IslandRoom.SpeciesCount;kind++){
            float top=y+154+kind*32;
            Round(new Rect(x+16,top,936,30),kind%2==0?trackBed:panel,8);
            ItemIcon(new Rect(x+22,top,30,30),SeedIcon(kind));
            Caption(new Rect(x+56,top,124,30),IslandRoom.Species[kind],14,paper);
            int minutes=IslandRoom.GrowSeconds(kind,IslandRoom.Native(kind))/60;
            Caption(new Rect(x+180,top,115,30),$"Ур. {IslandRoom.Level(kind)}  ·  {minutes}/{2*minutes} мин",12,secondary);
            for(int grade=0;grade<IslandRoom.GradeCount;grade++){
                int n=showHistory?room.Harvested(kind,grade):room.Produce(kind,grade);
                total+=n;
                Label(new Rect(x+286+col*grade,top,col,30),n==0?"—":n.ToString(),16,n==0?secondary:GradeInk[grade]);
            }
        }
        Label(new Rect(x+654,y+62,300,42),(showHistory?"Собрано":"Доступно для треков")+"   ·   "+total,17,amber);
        Label(new Rect(x+20,y+538,928,37),showHistory?"Время в родном биоме / в остальных. Учтены все собранные плоды.":
            "Новый трек расходует по плоду каждого вида в песне. Сначала обычные. Ценные плоды можно убрать в сундук.",15,secondary);
    }
}
