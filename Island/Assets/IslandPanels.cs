using UnityEngine;
using UnityEngine.InputSystem;

public partial class Garden {
    enum Panel {None,Shop,Bench,Jobs,Pause,Settings,Actions,Storage,Journal,Region}
    Panel islandPanel;
    int jobPage,shopPage;
    static readonly int[] SeedCatalogue={0,7,8,3,4,9,1,6,10,2,5,11};
    bool resumeAudio;
    float sensitivity;
    void LoadOptions(){
        sensitivity=Mathf.Clamp(PlayerPrefs.GetFloat("OrbitSpeed",1),.4f,2);
        AudioListener.volume=Mathf.Clamp01(PlayerPrefs.GetFloat("MasterVolume",1));
    }
    void OpenPause(){
        EndOrbit();
        islandPanel=Panel.Pause;
        resumeAudio=!sound.Paused;
        if(resumeAudio)sound.Toggle(room);
        room.PauseWalk=true;
    }
    void Back(){
        if(islandPanel==Panel.Region){locationStep=false;GUIUtility.keyboardControl=0;}
        if(islandPanel==Panel.Settings){
            PlayerPrefs.Save();islandPanel=Panel.Pause;return;
        }
        if(islandPanel==Panel.Pause){
            if(resumeAudio && sound.Paused)sound.Toggle(room);
            room.PauseWalk=false;
        }
        islandPanel=Panel.None;
    }
    void GoHome(){
        Checkpoint(true);
        if(profileError!=null || room.SaveFailed)return;
        Back();
        album=history=studio=inventory=map=false;
        marker=recording=confirmTape=-1;
        messageTime=recordTime=0;
        pip.gameObject.SetActive(false);
        foreach(var r in cover)if(r)r.forceRenderingOff=false;
        OpenHome();
    }
    void HandlePanel(ref Keyboard k){
        if(islandPanel==Panel.Region){
            if(k!=null && k.escapeKey.wasPressedThisFrame)Back();
            k=null;return;
        }
        if(k!=null && k.jKey.wasPressedThisFrame && recording<0){
            if(islandPanel==Panel.Journal){Back();k=null;return;}
            if(!PanelOpen || islandPanel==Panel.Actions){EndOrbit();islandPanel=Panel.Journal;k=null;return;}
        }
        if(islandPanel==Panel.Actions && k!=null){
            if(k.escapeKey.wasPressedThisFrame || k.qKey.wasPressedThisFrame){
                Back();k=null;return;
            }
            if(k.mKey.wasPressedThisFrame || k.iKey.wasPressedThisFrame || k.tabKey.wasPressedThisFrame ||
                k.oKey.wasPressedThisFrame || (CanPlace && k.bKey.wasPressedThisFrame))Back();
            else if(k.pKey.wasPressedThisFrame)sound.Toggle(room);
        }
        if(islandPanel!=Panel.None){
            if(k!=null && k.iKey.wasPressedThisFrame && (islandPanel==Panel.Shop || islandPanel==Panel.Bench)){
                OpenBag(islandPanel==Panel.Shop?1:benchPage==0?2:0);k=null;return;
            }
            if(k!=null && (k.escapeKey.wasPressedThisFrame || islandPanel==Panel.Shop && k.oKey.wasPressedThisFrame))Back();
            k=null;return;
        }
        if(k!=null && studio && !album && !history && k.oKey.wasPressedThisFrame){
            studio=false;EndOrbit();shopPage=4;islandPanel=Panel.Shop;k=null;return;
        }
        if(k==null || PanelOpen)return;
        if(k.escapeKey.wasPressedThisFrame)OpenPause();
        else if(k.qKey.wasPressedThisFrame){EndOrbit();islandPanel=Panel.Actions;}
            else if(k.oKey.wasPressedThisFrame){EndOrbit();islandPanel=Panel.Shop;if(room.HasMail){shopPage=5;singerMail=room.SingerWaiting;}}
        if(islandPanel!=Panel.None)k=null;
    }
    void DrawPanel(float w,float h){
        if(islandPanel==Panel.Region){
            Round(new Rect(0,0,w,h),blackout,0);
            LocationCard((w-685)*.5f,(h-632)*.5f);return;
        }
        if(islandPanel==Panel.Journal){WorldJournal(w,h);return;}
        if(islandPanel==Panel.Storage){StoragePanel(w,h);return;}
        if(islandPanel==Panel.Actions){ActionsPanel(w,h);return;}
        Round(new Rect(0,0,w,h),new Color(.035f,.09f,.14f,.57f),0);
        bool pause=islandPanel==Panel.Pause || islandPanel==Panel.Settings;
        float width=pause?510:932,height=islandPanel==Panel.Settings?550:pause?424:558;
        float x=(w-width)/2,y=(h-height)/2;
        Fill(new Rect(x,y,width,height),ink);
        string title=islandPanel switch{
            Panel.Shop=>"Остров онлайн   /   "+(shopPage==4?"Студия":shopPage==5?"Свитки":"Саженцы"),Panel.Bench=>"Верстак",
            Panel.Jobs=>"Плюш   /   Задания",Panel.Pause=>"Пауза",_=>"Настройки"
        };
        Sakura(x+42,y+41,19);
        Caption(new Rect(x+76,y+13,width-245,55),title,25,paper);
        if(MenuButton(new Rect(x+width-148,y+20,122,42),pause?"Назад  Esc":"Закрыть  Esc")){Back();return;}
        if(pause){
            if(islandPanel==Panel.Settings){
                void Adjust(float top,string label,float value,float min,float max,System.Action<float> change){
                    Caption(new Rect(x+36,top,280,52),label+"   "+Mathf.RoundToInt(value*100)+"%",18,paper);
                    if(MenuButton(new Rect(x+324,top,62,52),"−"))change(Mathf.Max(min,value-.1f));
                    if(MenuButton(new Rect(x+398,top,62,52),"+"))change(Mathf.Min(max,value+.1f));
                }
                Adjust(y+98,"Общая громкость",AudioListener.volume,0,1,v=>{AudioListener.volume=v;PlayerPrefs.SetFloat("MasterVolume",v);});
                Adjust(y+163,"Шаги и эффекты",fxLevel,0,1,v=>{fxLevel=v;PlayerPrefs.SetFloat("IslandEffects",v);});
                Adjust(y+228,"Звуки природы",airLevel,0,1,v=>{airLevel=v;PlayerPrefs.SetFloat("IslandAmbience",v);});
                Adjust(y+293,"Скорость камеры",sensitivity,.4f,2,v=>{sensitivity=v;PlayerPrefs.SetFloat("OrbitSpeed",v);});
                if(MenuButton(new Rect(x+36,y+366,438,53),"Музыка острова   ·   "+(islandMusic?"Вкл":"Выкл"))){
                    islandMusic=!islandMusic;PlayerPrefs.SetInt("IslandMusic",islandMusic?1:0);
                }
                if(MenuButton(new Rect(x+36,y+453,438,55),"Готово",true))Back();
            }else{
                Label(new Rect(x+22,y+80,width-44,48),profileError??(room.SaveFailed?"Ошибка сохранения":room.Together?
                    "Общий остров продолжает жить":"Растения продолжают расти"),16,secondary);
                if(MenuButton(new Rect(x+36,y+144,438,58),"Продолжить",true)){Back();return;}
                if(MenuButton(new Rect(x+36,y+216,438,58),"Настройки"))islandPanel=Panel.Settings;
                if(MenuButton(new Rect(x+36,y+288,438,58),"В главное меню"))GoHome();
            }
            return;
        }
        bool jobs=islandPanel==Panel.Jobs,shop=islandPanel==Panel.Shop,work=islandPanel==Panel.Bench;
        if(work){
            string[] tabs={"Инструменты","Сад","Двор","Музыка","Уют","Свет"};
            for(int n=0;n<tabs.Length;n++)
                if(MenuButton(new Rect(x+24+124*n,y+74,118,42),tabs[n],benchPage==n))benchPage=n;
            if(MenuButton(new Rect(x+770,y+74,138,42),"Рюкзак   ·   I")){decorPage=benchPage>=4?1:0;OpenBag(benchPage==0?2:0);return;}
            Label(new Rect(x+440,y+14,320,44),$"Дерево  {room.Wood}     Камень  {room.Stone}",16,amber);
        }
        int page=jobs?jobPage:shop?shopPage:0;
        if(jobs || shop){
            int pages=jobs?IslandRoom.JobCount/4:6;
            for(int n=0;n<pages;n++){
                string tab=jobs?(n==0?"Знакомство":n==1?"Музыка":n==2?"Фестиваль":"Студия"):
                    n<4?"Ур. "+(n+1):n==4?"Студия":room.HasMail?"Свитки  !":"Свитки";
                float step=jobs?172:119;
                if(MenuButton(new Rect(x+28+step*n,y+74,step-6,42),tab,n==page)){
                    page=n;
                    if(jobs)jobPage=n;else shopPage=n;
                }
            }
        }
        if(!work)Label(new Rect(x+748,y+74,155,42),room.Coins+" монет",19,amber);
        if(shop){
            if(page==4){StudioShop(x,y);return;}
            if(page==5){ScrollBook(x,y);return;}
            if(MenuButton(new Rect(x+722,y+449,166,53),"Рюкзак   ·   I")){OpenBag(1);return;}
            Caption(new Rect(x+46,y+438,655,35),"Каждый урожай открывает звук. Саженец вернётся в рюкзак.",17,paper);
            Caption(new Rect(x+46,y+473,655,35),"В родном биоме растения созревают вдвое быстрее.",16,secondary);
            if(room.Coins<4)Label(new Rect(x+26,y+523,width-52,30),"Монеты дают задания Плюша и сохранение новой музыки в альбоме",15,amber);
        }
        int lines=shop?3:work && (benchPage==0 || benchPage==5)?2:4;
        for(int line=0;line<lines;line++){
            int i=shop?SeedCatalogue[page*3+line]:page*4+line;
            float top=y+126+100*line;
            Rect card=new(x+24,top,width-48,90);
            Fill(card,trackBed);Stripe(card,colors[line]);
            void Text(string a,string b){
                Caption(new Rect(x+48,top+7,472,37),a,20,paper);
                Caption(new Rect(x+48,top+43,493,36),b,16,secondary);
            }
            void Status(string s)=>Label(new Rect(x+532,top+20,163,50),s,17,amber);
            bool Button(string s,bool enabled)=>MenuButton(new Rect(x+698,top+19,190,52),s,true,enabled && room.Connected);
            if(islandPanel==Panel.Jobs){
                var j=IslandRoom.Jobs[i];
                Text(j.name+"    ·    +"+j.reward+" монет"+(i==IslandRoom.StudioJob?" и студия I":""),j.text);
                if(i==IslandRoom.StudioJob && room.StudioUnlocked){
                    Status("Получено");
                    if(Button("Открыть студию",true)){shopPage=4;islandPanel=Panel.Shop;return;}
                    continue;
                }
                Status(room.Progress(i));
                bool taken=room.Accepted(i);
                if(Button(room.Paid(i)?"Завершено":!taken?"Принять":room.Done(i)?"Получить":"В работе",
                    !taken || !room.Paid(i) && room.Done(i))){
                    room.Act((taken?IslandRoom.Claim:IslandRoom.Accept)+i);Foley(taken?"Coins":"Parcel");
                }
            }else if(islandPanel==Panel.Shop){
                int price=IslandRoom.Prices[i];
                string region=IslandLand.Names[IslandRoom.Native(i)];
                int minutes=IslandRoom.GrowSeconds(i,IslandRoom.Native(i))/60;
                Text($"{IslandRoom.Species[i]}   ·   Ур. {IslandRoom.Level(i)}",$"{region}  ·  {minutes} мин    /    Вне биома {minutes*2} мин");
                if(MenuButton(new Rect(x+352,top+6,150,35),"Слушать")){
                    int row=IslandRoom.Rows[i],id=room.NextFruit(row);
                    PreviewPad(id<0?row*5:id);
                }
                if(MenuButton(new Rect(x+514,top+19,172,52),"Сажать   ×"+room.Stock(i),false,room.Stock(i)>0)){
                    Back();recipe=IslandRoom.SeedRecipe(i);ToggleBuild();return;
                }
                if(Button("Заказать   ·   "+price,room.Coins>=price && room.Stock(i)<99)){
                    room.Act(IslandRoom.Order+i);Foley("Coins");
                }
            }else if(benchPage>0){
                int slot=(benchPage-1)*4+line,kind=IslandRoom.DecorRecipes[slot];
                var cost=IslandRoom.Cost(kind);
                ItemIcon(new Rect(x+42,top+6,78,78),DecorIcon(slot));
                Caption(new Rect(x+140,top+8,345,37),DecorName(kind),20,paper);
                Caption(new Rect(x+140,top+45,360,32),$"Дерево {cost.wood}    ·    Камень {cost.stone}",16,secondary);
                Status("В рюкзаке  ×"+room.InBag(kind));
                bool enough=room.Wood>=cost.wood && room.Stone>=cost.stone && room.InBag(kind)<99;
                if(Button(room.CanBuild?"Создать":"У хозяина",room.CanBuild && enough)){
                    if(room.CraftDecor(kind))Foley("Forge");else Foley("Blocked",.14f);
                }
            }else{
                var t=IslandRoom.Tools[i];
                Text(t.name,i==0?"Подготовка земли и посадка":"Полив растений");
                Status($"Дерево {t.wood}  Камень {t.stone}");
                if(Button(room.Tool(i)?"Готово":"Создать",!room.Tool(i) && room.Wood>=t.wood && room.Stone>=t.stone)){
                    room.Act(IslandRoom.Craft+i);Foley("Forge");
                }
            }
        }
        if(work && benchPage==0){
            Round(new Rect(x+24,y+326,width-48,94),trackBed,14);
            ItemIcon(new Rect(x+36,y+330,84,84),23);
            Caption(new Rect(x+135,y+332,465,39),"Сундук острова",20,paper);
            var cost=IslandRoom.Cost(IslandRoom.Chest);
            Caption(new Rect(x+135,y+373,490,34),$"Дерево {cost.wood}    ·    Камень {cost.stone}    ·    Для урожая и вещей",16,secondary);
            bool packed=room.InBag(IslandRoom.Chest)>0;
            bool can=room.CanBuild && (packed || !room.HasChest && room.Wood>=cost.wood && room.Stone>=cost.stone);
            if(MenuButton(new Rect(x+698,y+347,190,52),packed?"Поставить":room.HasChest?"На острове":"Создать",true,can)){
                if(packed){Back();PlaceFromBag(IslandRoom.Chest);return;}
                if(room.CraftDecor(IslandRoom.Chest))Foley("Forge");
            }
            Label(new Rect(x+26,y+441,width-52,54),"Готовые вещи попадут в рюкзак   ·   1 — мотыга, 2 — лейка",17,paper);
        }
    }
}
