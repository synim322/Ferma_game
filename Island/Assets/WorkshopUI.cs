using UnityEngine;

public partial class Garden {
    int studioAppearance=-1;
    readonly Transform[] workers=new Transform[IslandRoom.WorkerSlots];
    static readonly string[] MobModels={"DripSprite","BeeSprite","OwlSprite"};
    static readonly string[] Duties={"Поливает сухие грядки при наличии лейки","Собирает спелые плоды и возвращает саженцы",
        "Приносит по 2 дерева или камня из ближайших запасов"};
    Transform scrollModel;
    bool singerMail;
    static readonly string[] SingerModels={"ReefSinger","LycheeSinger","BasaltSinger"};
    static readonly string[] Timbres={"Высокий голос с коротким эхом","Певучий голос с вибрато","Низкий голос с хрипотцой"};
    readonly Transform[] singers=new Transform[3];
    Texture2D singerIcons;
    void SingerIcon(Rect r,int index){
        if(!singerIcons)singerIcons=Resources.Load<Texture2D>("Coast/SingerIcons");
        if(singerIcons)GUI.DrawTextureWithTexCoords(r,singerIcons,new Rect(index/3f,0,1/3f,1));
    }

    void StudioModel(Transform root){
        Model(root,room.HomeReady?"StudioCabin":"Blanket",Vector3.zero,1);
        StudioEquipment(root);
        if(room.BuildingHome)Model(root,"LumberStack",Vector3.zero,1);
    }
    void StudioEquipment(Transform root){
        Model(root,"LaptopDesk",Vector3.zero,1);
        if(room.Gear(0)>=2)Model(root,"Nearfields",Vector3.zero,1);
        if(room.Gear(1)>=2)Model(root,"WideDisplay",Vector3.zero,1);
        if(room.Gear(2)>=2)Model(root,"SoundCard",Vector3.zero,1);
        if(room.Gear(0)==3)Model(root,"Subwoofer",Vector3.zero,1);
        if(room.Gear(1)==3)Model(root,"StudioTower",Vector3.zero,1);
        if(room.Gear(2)==3)Model(root,"RackPreamp",Vector3.zero,1);
    }
    void ShowHelpers(){
        for(int i=0;i<3;i++){
            int cell=room.SingerNest(i);
            if(cell<0){
                if(singers[i])singers[i].gameObject.SetActive(false);
                continue;
            }
            if(!singers[i])singers[i]=FurniturePart(transform,SingerModels[i]);
            Transform actor=singers[i];
            actor.gameObject.SetActive(true);
            float phase=(float)(room.Beat%4)*Mathf.PI*2+i;
            var mid=(PlotPosition(cell)+PlotPosition(room.SingerMate(i)))*.5f;
            actor.position=mid+Vector3.up*(.44f+Mathf.Abs(Mathf.Sin(phase*.5f))*.22f);
            Vector3 look=heroes[MySlot].position-mid;look.y=0;
            if(look.sqrMagnitude>.01f)actor.rotation=Quaternion.LookRotation(look)*Quaternion.Euler(0,0,9*Mathf.Sin(phase*.5f));
        }
        if(room.HasMail && !scrollModel)scrollModel=FurniturePart(pip,"RecipeScroll");
        if(scrollModel){
            scrollModel.gameObject.SetActive(room.HasMail);
            scrollModel.localPosition=Vector3.up*(1.9f+.075f*Mathf.Sin(Time.unscaledTime*2));
            scrollModel.localRotation=Quaternion.Euler(0,35*Time.unscaledTime,12);
        }
        for(int i=0;i<workers.Length;i++){
            int cell=room.Anchor(i);
            if(cell<0){
                if(workers[i])workers[i].gameObject.SetActive(false);
                continue;
            }
            if(!workers[i])workers[i]=FurniturePart(transform,MobModels[IslandRoom.Role(i)]);
            Transform actor=workers[i];
            actor.gameObject.SetActive(true);
            bool tired=room.Resting(i);
            float t=Time.unscaledTime*(tired?.7f:1.55f)+i*2.39f;
            Vector3 mid=(PlotPosition(cell)+PlotPosition(room.Partner(i)))*.5f;
            float radius=tired?.07f:.55f;
            var point=mid+new Vector3(Mathf.Cos(t)*radius,(tired?.56f:1.34f)+Mathf.Sin(t*2)*.12f,Mathf.Sin(t)*radius);
            Vector3 dir=heroes[MySlot].position-point;dir.y=0;
            if(room.Flight(i,out var destination,out float phase)){
                float travel=Mathf.SmoothStep(0,1,1-Mathf.Abs(phase*2-1));
                point=Vector3.Lerp(point,destination+Vector3.up*.83f,travel);
                point.y+=Mathf.Sin(travel*Mathf.PI)*1.25f;
                dir=Vector3.Lerp(destination-mid,mid-destination,Mathf.SmoothStep(0,1,(phase-.42f)/.16f));
                tired=false;
            }
            if(dir.sqrMagnitude>.01f)actor.rotation=Quaternion.LookRotation(dir)*Quaternion.Euler(tired?24:0,0,tired?32:Mathf.Sin(t)*9);
            actor.position=point;
        }
    }
    string StudioTitle()=>room.HomeReady?"Домашняя студия":room.BuildingHome?
        "Стройка  "+IslandRoom.TimeLeft(room.HomeSeconds):room.GearTotal==6?"Студия под навесом II":"Студия под одеялом I";
    void StudioShop(float x,float y){
        bool can=room.CanBuild && room.Connected;
        if(!room.StudioUnlocked){
            ItemIcon(new Rect(x+56,y+156,278,278),37);
            Caption(new Rect(x+354,y+176,532,54),"Под одеялом",28,paper);
            Caption(new Rect(x+354,y+242,540,36),"Плюш выдаёт первый комплект во вкладке «Студия».",18,amber);
            Caption(new Rect(x+354,y+281,540,36),"Собери урожай и отметь 4 разных шага в «Моём бите».",17,paper);
            Caption(new Rect(x+354,y+320,540,36),"Награда — навес, ноутбук, микрофон и наушники.",17,paper);
            Caption(new Rect(x+354,y+384,540,38),"Забери комплект у Плюша и выбери место в режиме B.",16,secondary);
            return;
        }
        int cell=room.StudioCell;
        ItemIcon(new Rect(x+29,y+120,59,59),room.HomeReady?38:37);
        Caption(new Rect(x+102,y+126,502,45),StudioTitle(),21,amber);
        if(cell<0){
            if(MenuButton(new Rect(x+621,y+128,276,42),"Установить навес   ·   B",true,can)){
                Back();PlaceFromBag(IslandRoom.StudioKit);return;
            }
        }else if(MenuButton(new Rect(x+621,y+128,276,42),"Открыть «Мой бит»")){
            Back();studio=sequencer=true;return;
        }
        for(int i=0;i<3;i++){
            int level=room.Gear(i);
            float top=y+181+i*81;
            Rect card=new(x+24,top,884,74);
            Fill(card,trackBed);Stripe(card,colors[i]);
            string device=IslandRoom.Devices[i,level-1];
            if(level<3)device+="   →   "+IslandRoom.Devices[i,level];
            Caption(new Rect(x+47,top+3,640,36),device,18,paper);
            Caption(new Rect(x+47,top+37,640,30),$"Ур. {level}   ·   "+IslandRoom.Effects[i]+
                (level==1?"   /   Откроется в «Моём бите»":level==2?"   /   2 настройки":"   /   4 настройки"),15,secondary);
            string action=level==3?"Максимум":!room.CanOrder(i)?"Нужен дом":!can?"У хозяина":"Заказать   ·   "+room.Price(i);
            if(MenuButton(new Rect(x+693,top+13,197,48),action,true,can && room.CanOrder(i) && room.Coins>=room.Price(i))){
                room.Act(IslandRoom.Upgrade+i);Foley("Parcel");
            }
        }
        ItemIcon(new Rect(x+26,y+432,94,94),38);
        string title=room.HomeReady?"Дом готов   ·   Доступен III уровень техники":
            room.BuildingHome?"Осталось   "+IslandRoom.TimeLeft(room.HomeSeconds):
            $"Дом-студия   ·   Дерево {room.Wood}/{IslandRoom.HomeWood}    Камень {room.Stone}/{IslandRoom.HomeStone}    ·    {IslandRoom.BuildMinutes} мин";
        Caption(new Rect(x+132,y+434,562,40),title,18,paper);
        Caption(new Rect(x+132,y+473,565,42),room.SaveFailed?"Не удалось сохранить остров. Заказ не подтверждён.":
            room.HomeReady?"E у дома — войти. Внутри — декор, текст и микрофон.":
            room.BuildingHome?"Дом достроится и при закрытой игре.":cell<0?"Установи навес на острове.":
            "Улучши три прибора до II уровня. Дом займёт место навеса.",16,room.SaveFailed?amber:secondary);
        if(!room.HomeReady && !room.BuildingHome &&
            MenuButton(new Rect(x+693,y+451,197,52),"Построить дом",true,can && room.CanStartHome &&
                room.Wood>=IslandRoom.HomeWood && room.Stone>=IslandRoom.HomeStone)){
            room.Act(IslandRoom.BuildHome);Foley("Timber");
        }
    }
    void ScrollBook(float x,float y){
        ItemIcon(new Rect(x+34,y+124,68,68),39);
        bool due=singerMail?room.SingerWaiting:room.ScrollWaiting;
        string title=singerMail?(!room.HomeReady?"Нужна домашняя студия":due?"Свиток вокалиста":
            room.SingerSeconds==0?"Все голоса открыты":"Свиток через  "+IslandRoom.TimeLeft(room.SingerSeconds)):
            due?(room.ScrollContent==3?"Свиток отдыха":"Новый свиток"):"Свиток через  "+IslandRoom.TimeLeft(room.ScrollSeconds);
        Caption(new Rect(x+116,y+126,344,33),title,18,amber);
        string toggle=singerMail?"Помощники"+(room.ScrollWaiting?"  !":""):"Вокалисты"+(room.SingerWaiting?"  !":"");
        if(MenuButton(new Rect(x+472,y+124,208,40),toggle+"   ›")){singerMail=!singerMail;return;}
        Caption(new Rect(x+116,y+159,772,31),"Поставь пару на соседние клетки, можно по диагонали. Каждой паре нужен свой декор.",15,paper);
        if(due && MenuButton(new Rect(x+696,y+124,196,40),!singerMail && room.ScrollContent==3?"Восстановить силы":"Прочитать",true,room.Connected)){
            room.Act(singerMail?IslandRoom.ReadSinger:IslandRoom.ReadScroll);Foley("Parcel");
        }
        for(int i=0;i<3;i++){
            float top=y+201+i*98;
            Rect r=new(x+24,top,884,91);
            Fill(r,trackBed);Stripe(r,colors[i]);
            if(singerMail){
                if(!room.KnowsSinger(i)){Label(r,"Рецепт вокалиста   ·   Жди свиток от Плюша",17,secondary);continue;}
                string pair=DecorName(IslandRoom.VocalDecor[i,0])+" + "+DecorName(IslandRoom.VocalDecor[i,1]);
                SingerIcon(new Rect(x+37,top+4,82,82),i);
                Caption(new Rect(x+130,top+9,476,35),IslandRoom.Singers[i]+"   ·   "+pair,20,paper);
                Caption(new Rect(x+130,top+45,476,31),Timbres[i],16,secondary);
                Label(new Rect(x+615,top,275,91),room.SingerNest(i)>=0?"В студии   ·   V":"Расставь декор",17,amber);
                continue;
            }
            if(!room.LearnedRecipe(i)){
                Label(r,"Рецепт скрыт   ·   Жди свиток от Плюша",17,secondary);
                continue;
            }
            ItemIcon(new Rect(x+32,top+3,84,84),34+i);
            int kind=IslandRoom.Birdbath+2*i;
            Caption(new Rect(x+126,top+4,519,31),IslandRoom.Helpers[i]+"   ·   "+DecorName(kind)+" + "+DecorName(kind+1),19,paper);
            Caption(new Rect(x+126,top+34,560,26),Duties[i],15,secondary);
            string charge="";
            for(int s=0;s<workers.Length;s++)if(IslandRoom.Role(s)==i && room.Anchor(s)>=0)
                charge+="    "+(room.Resting(s)?"Сон "+IslandRoom.TimeLeft(room.Delay(s)):"Силы "+room.Energy(s)+"/3");
            Caption(new Rect(x+126,top+60,560,27),$"На острове {room.HelperCount(i)}/{IslandRoom.Limits[i]}"+charge,14,amber);
            if(MenuButton(new Rect(x+689,top+20,195,49),"Декор   ·   I")){
                decorPage=1;OpenBag(0);return;
            }
        }
        Label(new Rect(x+25,y+496,882,44),singerMail?"По одному вокалисту каждого вида. Для новой записи нужна собранная пара.":
            "Верстак  ·  Уют и Свет      /      Радиус 7 м      /      1 дело в минуту, после трёх — 20 минут отдыха",16,paper);
    }
}
