using UnityEngine;

public partial class Garden {
    int lastBiome=-1;
    float ambientUntil;
    bool ambientPending;
    string walkHint;
    float hintAlpha;
    bool hintNotice;

    // New islands expose a recording source across an entire biome.
    // Time out only that reminder, never a nearby object or an active recording.
    void UpdateWalkHints(Vector3 player){
        if(PanelOpen){walkHint=null;hintAlpha=0;return;}
        int biome=IslandLand.Biome(player);
        if(biome!=lastBiome){
            lastBiome=biome;
            ambientPending=true;
        }
        bool ambient=!room.LegacyGarden && farmHint==null && recording<0 && NewSound;
        if(ambientPending && ambient && !orbiting && room.Connected && Time.time>=messageTime){
            ambientPending=false;
            ambientUntil=Time.time+4;
        }
        bool warning=profileError!=null || !room.Connected || room.SaveFailed;
        hintNotice=!warning && recording<0 && Time.time<messageTime;
        bool timed=hintNotice || (!warning && ambient);
        float until=hintNotice?messageTime:ambientUntil;
        walkHint=warning?profileError??(!room.Connected?"Ждём подключения к комнате":"Не удалось сохранить остров"):
            hintNotice?notice:ambient && (Time.time>=ambientUntil || orbiting)?null:RecorderPrompt();
        float target=walkHint==null?0:timed?Mathf.Clamp01((until-Time.time)*4):1;
        hintAlpha=Mathf.MoveTowards(hintAlpha,target,Time.unscaledDeltaTime*8);
    }

    void WalkHud(float w,float h,Vector3 player){
        if(!orbiting){
            if(WeatherBadge(w-336,22,recording<0)){EndOrbit();islandPanel=Panel.Region;BeginLocation();return;}
            Rect menu=new(22,22,148,48);
            Fill(menu,Over(menu)?panel:ink);
            Sakura(menu.x+25,menu.center.y,15);
            Caption(new Rect(menu.x+48,menu.y,64,48),"Меню",17,paper);
            Keycap(new Rect(menu.xMax-40,menu.y+10,29,28),"Q");
            if(Hit(menu)){islandPanel=Panel.Actions;return;}
            Rect bag=new(181,22,heldTool<0?157:207,48);
            Fill(bag,Over(bag)?panel:ink);
            if(heldTool>=0)ItemIcon(new Rect(bag.x+7,bag.y+3,42,42),20+heldTool);
            Caption(new Rect(bag.x+(heldTool<0?16:56),bag.y,110,48),heldTool<0?"Рюкзак":IslandRoom.Tools[heldTool].name,17,paper);
            Keycap(new Rect(bag.xMax-40,bag.y+10,29,28),"I");
            if(Hit(bag)){OpenBag(heldTool<0?0:2);return;}
            if(recording<0 && WaveDock(w,h))return;
        }
        Route(w,player);
        if(marker<0 && !sound.Broadcast)ShowLyrics(w*.5f,22);
        if(room.HasMail && !orbiting && MenuButton(new Rect(22,82,245,44),"Свиток в почте   ·   O",true)){
            islandPanel=Panel.Shop;shopPage=5;singerMail=room.SingerWaiting;return;
        }
        if(walkHint==null || hintAlpha<=0)return;
        bool key=walkHint.StartsWith("E   ",System.StringComparison.Ordinal);
        string text=key?walkHint.Substring(4).TrimStart():walkHint;
        style.fontSize=18;
        float width=Mathf.Ceil(style.CalcSize(new GUIContent(text)).x)+(key?80:44);
        var r=new Rect((w-width)/2,h-84+6*(1-hintAlpha),width,52);
        var old=GUI.contentColor;
        GUI.contentColor=new Color(1,1,1,hintAlpha);
        Color bg=hintNotice?paper:ink;
        bg.a=hintAlpha;
        Round(new Rect(r.x,r.y+3,width,r.height),new Color(.038f,.126f,.17f,.36f*hintAlpha),18);
        Round(r,bg,18);
        Round(r,new Color(1,.96f,.8f,.2f*hintAlpha),18,1);
        if(key)Keycap(new Rect(r.x+10,r.y+9,34,34),"E",hintAlpha);
        float inset=key?36:0;
        Label(new Rect(r.x+inset,r.y,r.width-inset,r.height),text,18,hintNotice?ink:paper);
        if(recording>=0){
            Round(new Rect(r.x+16,r.yMax-6,width-32,4),trackBed,2);
            Round(new Rect(r.x+16,r.yMax-6,(width-32)*recordTime,4),amber,2);
        }
        GUI.contentColor=old;
    }
    void Keycap(Rect r,string key,float opacity=1){
        Color color=amber;color.a=opacity;
        Round(r,color,9);
        Label(r,key,16,ink);
    }

    void ActionsPanel(float w,float h){
        Rect card=new(22,22,356,CanPlace?614:566);
        Round(new Rect(0,0,w,h),new Color(.025f,.09f,.12f,.24f),0);
        Fill(card,ink);
        Sakura(54,58,18);
        Caption(new Rect(84,34,232,28),profile?.island??"Остров звука",20,paper);
        Caption(new Rect(84,61,242,22),IslandLand.Names[IslandLand.Biome(heroes[MySlot].position)]+
            (room.Together?"   ·   Вдвоём":""),14,secondary);
        Rect close=new(316,38,44,44);
        if(Label(close,"×",26,paper,true) || (Event.current.type==EventType.MouseDown && !Over(card))){
            Back();return;
        }
        Round(new Rect(40,98,320,44),blackout,13);
        void Stock(float left,string name,int count){
            Label(new Rect(left,100,104,19),name,13,secondary);
            Label(new Rect(left,117,104,23),count.ToString(),16,paper);
        }
        Stock(44,"Дерево",room.Wood);
        Stock(148,"Камень",room.Stone);
        Stock(252,"Монеты",room.Coins);

        float y=152;
        bool Row(string title,string key=null,bool active=false){
            Rect row=new(40,y,320,44);
            y+=48;
            Round(row,Over(row)?trackBed:panel,13);
            Caption(new Rect(56,row.y,240,44),title,17,active?amber:paper);
            if(key!=null){
                Rect badge=new(305,row.y+8,42,28);
                Round(badge,blackout,9);
                Label(badge,key,15,Over(row)?amber:secondary);
            }
            return Hit(row);
        }
        if(Row("Карта","M")){Back();map=true;return;}
        if(Row("Музыка мира","J",FanCount>0)){islandPanel=Panel.Journal;return;}
        if(CanPlace && Row("Строить и сажать","B")){Back();ToggleBuild(true);return;}
        if(Row("Магазин","O")){islandPanel=Panel.Shop;return;}
        if(Row("Рюкзак и звуки","I")){OpenBag(0);return;}
        if(Row("Пульт","Tab")){Back();studio=true;return;}
        y+=8;
        Rect music=new(40,y,232,44), play=new(280,y,80,44);
        bool enabled=!SongPresent || !sound.Paused;
        Round(music,enabled && Over(music)?trackBed:blackout,13);
        WaveMark(54,y+22,.68f,enabled?amber:secondary);
        string title=SongPresent?(sound.Walking?"Вернуть мой бит":"Слушать остров"):
            (islandMusic?"Мелодия включена":"Мелодия выключена");
        Caption(new Rect(88,y,180,44),title,16,enabled?paper:secondary);
        if(enabled && Hit(music)){
            if(SongPresent)sound.Walking=!sound.Walking;
            else{
                islandMusic=!islandMusic;
                PlayerPrefs.SetInt("IslandMusic",islandMusic?1:0);
            }
        }
        Round(play,Over(play)?trackBed:blackout,13);
        if(sound.Paused)Triangle(296,y+22,9,amber);
        else for(int i=0;i<2;i++)Round(new Rect(295+i*8,y+14,5,16),paper,2);
        Label(new Rect(318,y,36,44),"P",15,secondary);
        if(Hit(play))sound.Toggle(room);
        y+=48;
        if(Row("Пауза и настройки")){OpenPause();return;}
        Label(new Rect(38,y+5,324,22),"WASD — идти    Shift — бег    ПКМ — вид",14,secondary);
        Label(new Rect(38,y+26,324,22),"Колесо — масштаб    R — за спину",14,secondary);
        Label(new Rect(38,y+47,324,22),"Удерживай E для записи звука",14,amber);
    }
}
