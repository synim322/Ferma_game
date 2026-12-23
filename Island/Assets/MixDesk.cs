using System;
using System.IO;
using UnityEngine;
using Op=IslandRoom.Operation;
using Result=IslandRoom.Outcome;

public partial class Garden {
    int mixPage,recordPage,seenStudioStamp;
    string releaseTitle="",mixStatus="",playingId;
    IslandRoom.Contribution heardPart;
    AudioClip master;
    IslandRoom.Song listeningSong;
    Verse beforeMix;
    int draggingLevel=-1;
    double masterStart;
    bool startedMaster;
    Result lastResult;
    int proposedAt=-1;
    int vocalTempo;
    static readonly string[] MixTabs={"Биты","Голоса","Сведение","Дуэт","Выпуск","Релизы"};
    static readonly int[] TabPages={6,1,2,3,4,5};
    static string SingerName(int i)=>i==0?"Герой":IslandRoom.Singers[i-1];
    static string VoiceName(Verse v)=>v==null || v.mode==0?"Инструментал":v.mode==Verse.Mic?"Микрофон":
        v.GroupActive?"Группа":SingerName(v.singer);
    bool ReadyToSend=>room.Connected && !room.Sending && !profileBlocked && profileError==null;
    void SwitchMix(int page){
        StopMaster();
        if(Event.current!=null)GUI.FocusControl(null);
        bool updateLoop=(mixPage==0)!=(page==0) && editingChorus && Line.mode==Verse.Singer && !Line.HasChorus;
        mixPage=page;
        if(updateLoop)ApplyVocal();
        draggingLevel=-1;
        mixStatus="";
        if(page==2)beforeMix=Line.Copy();
        if(page==5)recordPage=0;
    }
    void SendStudio(Op action,string title="",Verse line=null){
        if(action==Op.Propose)proposedAt=room.Catalog.Count;
        lastResult=Result.None;
        mixStatus="";
        room.Submit(action,profile.artist,profile.name,line,title);
    }
    void MonitorStudio(){
        if(proposedAt>=0 && room.Catalog.Count>proposedAt){
            proposedAt=-1;
            var latest=room.Catalog[room.Catalog.Count-1];
            if(latest.Duo && latest.Own(profile.artist) && voiceOpen && mixPage==4){
                SwitchMix(5);releaseTitle="";Foley("Parcel");
                mixStatus="Второй участник подтвердил выпуск. Сингл в каталоге.";
            }
        }
        if(!room.Connected || !room.HomeReady){
            if(heardPart!=null){sound.Partner.Clear();heardPart=null;}
            sound.SetArrangement();
            StopMaster();return;
        }
        var part=room.FriendPart;
        bool monitor=room.Together && part.Active && (room.MyPart.Active || voiceOpen && mixPage==3);
        bool retune=!Listening && !review && room.Tempo==room.RequestedTempo && vocalTempo!=room.Tempo;
        if(retune){
            vocalTempo=room.Tempo;
            if(Line.mode!=0)ApplyVocal();
        }
        bool shared=monitor && room.MyPart.Active;
        var lead=shared?(room.Host?room.MyPart:part).verse:Line;
        sound.SetArrangement(lead);
        if(!monitor && heardPart!=null){
            heardPart=null;sound.Partner.Clear();
            sound.BeatLevel(Line.beatDb);
        }
        if(monitor && (retune || part!=heardPart || seenStudioStamp!=room.StudioStamp)){
            heardPart=part;seenStudioStamp=room.StudioStamp;
            try{sound.Partner.Set(part.verse,room.RequestedTempo);}
            catch(Exception e) when(e is IOException || e is UnauthorizedAccessException || e is InvalidDataException){
                mixStatus="Файл второй партии недоступен.";
            }
            if(!room.Host && room.MyPart.Active)sound.BeatLevel(part.verse.beatDb);
        }
        if(master){
            if(sound.Auditioning)startedMaster=true;
            else{
                string id=playingId;
                bool complete=startedMaster && AudioSettings.dspTime-masterStart>=master.length-.06;
                StopMaster();
                if(id!=null && complete && !room.Sending)SendStudio(Op.FinishPlay,id);
            }
        }
        if(lastResult==room.Result || room.Result==Result.None)return;
        lastResult=room.Result;
        if(lastResult==Result.Released){
            if(voiceOpen)SwitchMix(5);
            releaseTitle="";Foley("Parcel");
        }
        if(lastResult==Result.Paid)Foley("Coins");
        mixStatus=lastResult switch{
            Result.Shared=>"Партия доступна в этой комнате. Новые правки останутся личными до обновления.",
            Result.Withdrawn=>"Партия снята. Предложение о выпуске отменено.",
            Result.Changed=>"Проект изменился. Проверь состав и подтверди снова.",
            Result.Proposed=>"Предложение отправлено. Ждём второго участника.",
            Result.Released=>"Трек вышел! Он доступен всем профилям этого острова.",
            Result.Missing=>"Проверь декор, наличие дубля и запас плодов.",
            Result.Duplicate=>"Эта запись уже вышла. Новое название или сведение не создают новую песню.",
            Result.Full=>"На этом острове уже 18 релизов.",
            Result.Failed=>"Запись на диск не удалась. Баланс не изменён.",
            Result.Paid=>"Новый слушатель! Остров получил "+IslandRoom.ListenerReward+" монеты.",
            Result.Heard=>"Свои прослушивания и повторы не влияют на рейтинг.",
            Result.Cancelled=>"Предложение отозвано.",
            _=>"Действие недоступно. Проверь название, подключение и состояние студии."
        };
    }
    void StopMaster(){
        if(master){sound.StopPreview();Destroy(master);}
        master=null;listeningSong=null;playingId=null;startedMaster=false;
    }
    void ListenTo(IslandRoom.Song song,string id=null){
        StopMaster();
        try{
            var data=StudioRender.Master(song);
            master=AudioClip.Create("Сведение",data.Length/2,2,StudioRender.Rate,false);
            master.SetData(data,0);
            sound.Preview(master);
            listeningSong=song;
            masterStart=AudioSettings.dspTime;
            playingId=id;mixStatus="";
            if(id!=null)SendStudio(Op.StartPlay,id);
        }catch(Exception e) when(e is IOException || e is UnauthorizedAccessException || e is InvalidDataException){
            mixStatus="Дубль не найден или повреждён. Проверь папку Takes.";
        }
    }
    string PerformanceLabel(){
        var song=listeningSong;
        int bar=Mathf.Clamp((int)((AudioSettings.dspTime-masterStart)*song.bpm/240),0,15);
        bool alternate=PopBand.Alternating(song);
        var section=PopBand.SectionAt(bar,alternate);
        if(section==PopBand.Section.Intro)return "Вступление";
        if(section==PopBand.Section.Break)return "Проигрыш";
        if(section==PopBand.Section.Outro)return "Концовка";
        bool hook=section!=PopBand.Section.Verse;
        var v=alternate && bar%8>=4?song.harmony:song.verse;
        string part=section==PopBand.Section.Answer?"Повтор":hook?"Припев":"Куплет";
        string cast=VoiceName(v);
        if(v.GroupActive){
            cast=!hook?SingerName(v.singer):section==PopBand.Section.Answer?
                SingerName(v.backingSinger)+" + "+SingerName(v.chorusSinger):
                SingerName(v.chorusSinger)+" + "+SingerName(v.backingSinger);
        }
        string label=part+"   ·   "+cast;
        if(v.mode!=Verse.Singer || !v.showLyrics)return label;
        string phrase=hook && v.HasChorus?v.chorus:v.notes;
        int pos=PopBand.PhraseBar(bar,alternate)<2?0:4;
        for(int i=pos;i<pos+4;i++)label+=(i==pos?"     /     ":" ")+Word(i,phrase[i]-'0');
        return label;
    }
    void MixPanel(float x,float y){
        if(MenuButton(new Rect(x+24,y+18,158,47),"‹   К записи")){SwitchMix(0);return;}
        for(int i=0;i<MixTabs.Length;i++){
            int page=TabPages[i];
            string label=MixTabs[i]+(page==3 && room.FriendPart.Active?"  •":"");
            if(MenuButton(new Rect(x+193+i*153,y+18,145,47),label,mixPage==page)){SwitchMix(page);return;}
        }
        Fill(new Rect(x+24,y+83,1078,392),blackout);
        switch(mixPage){
            case 1:CastPanel(x,y);break;
            case 2:LevelsPanel(x,y);break;
            case 3:DuetPanel(x,y);break;
            case 4:PublishPanel(x,y);break;
            case 5:RecordsPanel(x,y);break;
            case 6:BeatsPanel(x,y);break;
        }
        Caption(new Rect(x+40,y+485,320,49),room.RequestedTempo+" BPM     /     "+room.Coins+" монет",18,paper);
        if(master){
            float p=Mathf.Clamp01((float)(AudioSettings.dspTime-masterStart)/master.length);
            Fill(new Rect(x+320,y+505,475,8),trackBed);
            Fill(new Rect(x+320,y+505,475*p,8),amber);
            if(MenuButton(new Rect(x+813,y+486,270,46),"Остановить",true))StopMaster();
        }else if(mixPage!=5){
            bool duo=room.PairReady && (mixPage==3 || mixPage==4);
            Verse lead=duo?(room.Host?room.MyPart:room.FriendPart).verse:Line;
            Verse guest=duo?(room.Host?room.FriendPart:room.MyPart).verse:null;
            string form=PopBand.Names[lead.beat]+"   ·   "+(PopBand.Bars(lead,guest)==16?"16 тактов":"4 такта");
            Label(new Rect(x+303,y+486,487,46),form,17,secondary);
            if(MenuButton(new Rect(x+795,y+486,288,46),duo?"Слушать дуэт":"Слушать целиком",true,room.HasMusic || PopBand.Enabled(lead)))
                ListenTo(duo?room.Duet(""):room.Cut("",Line));
        }else Label(new Rect(x+346,y+486,745,46),"Считается первое полное прослушивание другим профилем острова.",16,secondary);
        string tip=mixPage==5?"Авторы не получают монет за собственные прослушивания.":"Esc   ·   К записи      /      Сведение сохраняется вместе с песней.";
        if(master && (listeningSong.verse?.HasChorus==true || listeningSong.harmony?.HasChorus==true))
            tip=PerformanceLabel();
        Label(new Rect(x+26,y+537,1074,39),profileError??(room.Sending?"Ждём ответ студии…":mixStatus!=""?mixStatus:tip),16,amber);
    }
    static readonly string[] BeatDetails={"Гитара, маримба и упругий бас","Электропиано и медленный грув","Танцевальный ритм и синтезатор"};
    void BeatsPanel(float x,float y){
        Caption(new Rect(x+51,y+98,525,44),"Выбери бит   /   16 тактов",22,paper);
        if(MenuButton(new Rect(x+701,y+98,375,43),Line.mode==0?"Без голоса":"Убрать вокал   ·   "+VoiceName(Line),false,Line.mode!=0)){
            StopMaster();ChooseVocal(0);
        }
        for(int i=1;i<=3;i++){
            float top=y+155+(i-1)*78;
            Rect r=new(x+44,top,1037,67);
            bool selected=Line.beat==i;
            Fill(r,trackBed);Stripe(r,colors[i]);
            Caption(new Rect(x+66,top,167,67),PopBand.Names[i],21,selected?amber:paper);
            Caption(new Rect(x+231,top,463,67),BeatDetails[i-1],17,secondary);
            // Actual kick placements of the first bar, in sixteenths.
            int kicks=i==1?0x441:i==2?0x481:0x1111;
            for(int j=0;j<16;j++){
                bool kick=(kicks&(1<<j))!=0;
                float height=kick?25:j%2==0?13:5;
                Fill(new Rect(x+681+j*9,top+34-height*.5f,6,height),kick?colors[i]:ink);
            }
            if(MenuButton(new Rect(x+851,top+11,213,45),selected?"Выбран":"Выбрать",selected)){
                StopMaster();
                Line.beat=i;
                if(sound.Paused)sound.Toggle(room);
                Checkpoint(true);
                mixStatus=room.MyPart.Active?"Для дуэта обнови партию на вкладке «Дуэт».":"С ближайшего такта звучит «"+PopBand.Names[i]+"».";
            }
        }
        if(MenuButton(new Rect(x+45,y+399,370,54),"Только мой бит   ·   "+(Line.HasChorus?"16 тактов":"4 такта"),Line.beat==0)){
            StopMaster();Line.beat=0;Line.layerBeat=false;mixStatus="";Checkpoint(true);
        }
        if(MenuButton(new Rect(x+427,y+399,650,54),Line.layerBeat?"Мои партии добавлены   ·   Убрать":"Добавить мои партии с пульта",Line.layerBeat,
            PopBand.Enabled(Line) && (room.HasMusic || Line.layerBeat))){
            StopMaster();Line.layerBeat=!Line.layerBeat;Checkpoint(true);
        }
    }
    static readonly string[] Roles={"Куплет","Припев","Гармония"};
    void AssignVoice(int singer,int role){
        StopMaster();
        if(role<0){
            Line.singer=singer;
            Line.chorusSinger=Line.backingSinger=0;
        }else{
            // Swap the displaced singer into the newly vacant slot.
            int[] cast=Line.Trio?new[]{Line.singer,Line.chorusSinger,Line.backingSinger}:new[]{1,2,3};
            int previous=Array.IndexOf(cast,singer);
            cast[previous]=cast[role];
            cast[role]=singer;
            Line.singer=cast[0];Line.chorusSinger=cast[1];Line.backingSinger=cast[2];
            editingChorus=role!=0;
        }
        voiceMessage="";
        ChooseVocal(Verse.Singer);
        mixStatus=room.MyPart.Active?"Для дуэта обнови партию на вкладке «Дуэт».":voiceMessage;
    }
    void CastPanel(float x,float y){
        bool ready=Line.notes.Length==Verse.Length;
        bool full=ready && Line.chorus.Length==Verse.Length;
        bool unlocked=room.CanSing(1) && room.CanSing(2) && room.CanSing(3);
        Caption(new Rect(x+50,y+92,555,47),"Соло или группа из трёх вокалистов",22,paper);
        if(MenuButton(new Rect(x+616,y+94,224,42),"Куплет   "+Line.notes.Length+"/8   ›")){
            EditPhrase(false);return;
        }
        if(MenuButton(new Rect(x+852,y+94,228,42),"Припев   "+Line.chorus.Length+"/8   ›")){
            EditPhrase(true);return;
        }
        for(int i=0;i<4;i++){
            float top=y+144+72*i;
            bool open=room.CanSing(i);
            bool solo=Line.mode==Verse.Singer && !Line.GroupActive && Line.singer==i;
            var r=new Rect(x+45,top,1035,65);
            Fill(r,ink);Stripe(r,colors[i]);
            if(i>0)SingerIcon(new Rect(x+58,top+2,61,61),i-1);
            Caption(new Rect(x+127,top,115,65),SingerName(i),20,solo?amber:paper);
            if(!open){
                string hint=!room.KnowsSinger(i-1)?"Получи свиток Плюша и открой его в магазине   ·   O":
                    "Поставь рядом   ·   "+DecorName(IslandRoom.VocalDecor[i-1,0])+" + "+DecorName(IslandRoom.VocalDecor[i-1,1]);
                Caption(new Rect(x+242,top,821,65),hint,17,secondary);
                continue;
            }
            Caption(new Rect(x+242,top,304,65),i==0?"Голос героя":Timbres[i-1],16,secondary);
            if(MenuButton(new Rect(x+548,top+10,107,45),"Соло",solo,ready)){
                AssignVoice(i,-1);return;
            }
            if(i==0){
                if(MenuButton(new Rect(x+667,top+10,399,45),"Без голоса   ·   Инструментал",Line.mode==0)){
                    StopMaster();ChooseVocal(0);return;
                }
                continue;
            }
            for(int j=0;j<3;j++){
                int assigned=j==0?Line.singer:j==1?Line.chorusSinger:Line.backingSinger;
                if(MenuButton(new Rect(x+667+j*136,top+10,127,45),Roles[j],Line.GroupActive && assigned==i,full && unlocked)){
                    AssignVoice(i,j);return;
                }
            }
        }
        string tip=!full?"Для группы собери куплет и припев по 8 слов. Открой нужную часть сверху.":
            !unlocked?"Для группы нужны все три вокалиста и их декор.":
            Line.GroupActive?"Выбери другую партию, чтобы поменять двух певцов местами.":
            "Выбери партию у любого моба. Двум другим можно будет поменять роли.";
        Label(new Rect(x+45,y+428,1035,43),tip,17,secondary);
    }
    void LevelsPanel(float x,float y){
        if(draggingLevel>=0 && Event.current.rawType==EventType.MouseUp){
            int previous=draggingLevel;
            draggingLevel=-1;
            if(previous==3)ApplyVocal();
            Checkpoint(true);
        }
        Caption(new Rect(x+51,y+99,682,42),"Баланс и ритм   /   "+VoiceName(Line),21,paper);
        if(MenuButton(new Rect(x+733,y+99,155,42),"Отменить")){profile.verse=beforeMix.Copy();RefreshMix();return;}
        if(MenuButton(new Rect(x+899,y+99,176,42),"Сбросить")){
            Line.voiceDb=Line.beatDb=Line.pan=Line.shift=0;RefreshMix();return;
        }
        void Row(int index,string name,ref int value,int min,int max,int step,string suffix){
            float top=y+153+66*index;
            Caption(new Rect(x+54,top,222,51),name,18,paper);
            int next=value;
            var input=Event.current;
            if(input.type==EventType.MouseDown && input.button==0 && Over(new Rect(x+345,top,482,48)))
                draggingLevel=index;
            if(draggingLevel==index && (input.type==EventType.MouseDown || input.type==EventType.MouseDrag)){
                float t=Mathf.Clamp01((input.mousePosition.x-x-357)/458);
                next=min+step*Mathf.RoundToInt((max-min)*t/step);
                input.Use();
            }
            if(MenuButton(new Rect(x+278,top,60,48),"−",false,value>min))next-=step;
            if(MenuButton(new Rect(x+836,top,60,48),"+",false,value<max))next+=step;
            float fraction=(value-min)/(float)(max-min);
            Fill(new Rect(x+357,top+21,458,7),trackBed);
            Fill(new Rect(x+357,top+21,458*fraction,7),colors[index]);
            Fill(new Rect(x+350+458*fraction,top+10,14,30),paper);
            Label(new Rect(x+913,top,162,48),(value>0?"+":"")+value+suffix,18,amber);
            if(next!=value){
                value=Mathf.Clamp(next,min,max);
                StopMaster();
                if(index==3 && draggingLevel<0)ApplyVocal();
                else{
                    sound.Vocals.Balance(Line);
                    sound.BeatLevel(Line.beatDb);
                }
                if(draggingLevel<0)Checkpoint(true);
                if(room.MyPart.Active)mixStatus="Для дуэта обнови партию на вкладке «Дуэт».";
            }
        }
        Row(0,"Бит",ref Line.beatDb,-18,0,1," дБ");
        Row(1,"Голос",ref Line.voiceDb,-18,6,1," дБ");
        Row(2,"Панорама",ref Line.pan,-4,4,1,"");
        Row(3,"Сдвиг голоса",ref Line.shift,-150,150,10," мс");
        Caption(new Rect(x+54,y+412,220,43),"Аранжировка",18,paper);
        if(MenuButton(new Rect(x+278,y+412,796,44),PopBand.Names[Line.beat]+"   ·   Сменить бит   ›"))SwitchMix(6);
    }
    void RefreshMix(){
        StopMaster();ApplyVocal();Checkpoint(true);
        if(room.MyPart.Active)mixStatus="Для дуэта обнови партию на вкладке «Дуэт».";
    }
    void DuetPanel(float x,float y){
        if(CanConnect){
            Caption(new Rect(x+51,y+107,1000,48),"Совместная запись с другом",24,paper);
            Caption(new Rect(x+51,y+174,1000,44),"1    На ноутбуке открой «Волну» и добавь исполнителя в друзья.",19,paper);
            Caption(new Rect(x+51,y+227,1000,44),"2    Прилети к другу и нажми F, чтобы запросить запись в его студии.",19,paper);
            Caption(new Rect(x+51,y+280,1000,44),"3    У каждого две партии. Трек выйдет в «Волне» после согласия обоих.",19,paper);
            if(MenuButton(new Rect(x+51,y+360,500,54),jam!=null?"Открыть общую студию":
                AtLaptop?"Открыть друзей":"Подойди к ноутбуку в студии",true,AtLaptop || jam!=null)){
                CloseVoice();studio=false;OpenSocial();
            }
            return;
        }
        Caption(new Rect(x+51,y+103,995,44),room.Together?"Запись на общий бит":"Для дуэта нужен второй игрок в комнате",22,paper);
        for(int i=0;i<2;i++){
            var p=i==0?room.MyPart:room.FriendPart;
            float top=y+161+76*i;
            var r=new Rect(x+45,top,1036,66);Fill(r,trackBed);Stripe(r,colors[i]);
            Caption(new Rect(x+67,top,205,66),i==0?"Моя партия":"Вторая партия",18,paper);
            Caption(new Rect(x+293,top,500,66),p.Active?p.name+"   /   "+VoiceName(p.verse):"Пока нет записи",18,secondary);
            Label(new Rect(x+778,top,278,66),p.Active?"В дуэте":"Ожидание",17,p.Active?amber:secondary);
        }
        Label(new Rect(x+44,y+315,1038,38),"Передаётся выбранная партия с видимым текстом. Друг услышит сохранённый дубль, если выбран микрофон.",16,paper);
        if(MenuButton(new Rect(x+48,y+365,450,54),room.MyPart.Active?"Обновить партию":"Поделиться партией",true,
            room.Together && ReadyToSend && Line.mode!=0)){
            StopMaster();SendStudio(Op.Share,"",Line);
        }
        if(MenuButton(new Rect(x+510,y+365,240,54),"Снять партию",false,room.MyPart.Active && !room.Sending)){
            StopMaster();SendStudio(Op.Withdraw);
        }
        if(MenuButton(new Rect(x+762,y+365,315,54),"К выпуску   ›",false,room.PairReady))SwitchMix(4);
        Label(new Rect(x+45,y+424,1034,36),"Первый игрок задаёт аранжировку и громкость бита. Каждый сводит свой голос.",15,secondary);
    }
    void PublishPanel(float x,float y){
        bool duo=room.PairReady,waiting=room.MyPart.Active!=room.FriendPart.Active;
        bool proposed=!string.IsNullOrEmpty(room.Proposal);
        string author=duo?(room.Host?room.MyPart.name+" × "+room.FriendPart.name:room.FriendPart.name+" × "+room.MyPart.name):profile.name;
        Caption(new Rect(x+53,y+105,548,42),duo?"Совместный сингл":"Сольный сингл",22,paper);
        Label(new Rect(x+653,y+105,411,42),"Релизы острова   "+room.Catalog.Count+" / "+IslandRoom.ReleaseLimit,17,amber);
        Caption(new Rect(x+54,y+163,185,52),"Название",18,paper);
        if(proposed || duo && !room.Host)Caption(new Rect(x+246,y+163,813,52),proposed?room.Proposal:"Ждём предложение первого игрока",21,amber);
        else releaseTitle=NameBox(new Rect(x+245,y+163,819,52),releaseTitle,24);
        Caption(new Rect(x+52,y+226,1008,42),author+"   ·   "+(duo?"50% + 50%":"100%")+"   /   Доход идёт в общий кошелёк острова",18,paper);
        Verse lead=duo?(room.Host?room.MyPart:room.FriendPart).verse:Line;
        bool can=room.TrackCost(out string cost,lead);
        if(duo && !room.CanPerform((room.Host?room.FriendPart:room.MyPart).verse)){
            can=false;cost="Для второй партии нужен декор её вокалистов.";
        }
        Caption(new Rect(x+52,y+268,1024,40),cost,cost.Length>96?14:16,can?secondary:amber);
        Label(new Rect(x+43,y+311,1037,41),waiting?"Нужна вторая партия. Для соло сними общую запись.":
            "Все игроки острова услышат запись, включая выбранный микрофонный дубль. За нового слушателя +4 монеты.",16,amber);
        bool enabled=!waiting && ReadyToSend && can && (!duo || room.Together);
        if(proposed && room.Host){
            if(MenuButton(new Rect(x+56,y+367,1011,56),"Ожидаем согласия   ·   Отозвать предложение",false,!room.Sending))SendStudio(Op.Cancel);
        }else if(duo && !room.Host){
            if(MenuButton(new Rect(x+56,y+367,1011,56),"Согласиться и выпустить дуэт",true,enabled && proposed))SendStudio(Op.Approve,room.Proposal);
        }else if(MenuButton(new Rect(x+56,y+367,1011,56),duo?"Предложить выпуск 50 / 50":"Выпустить на острове",true,
            enabled && !string.IsNullOrWhiteSpace(releaseTitle))){
            StopMaster();SendStudio(duo?Op.Propose:Op.Solo,releaseTitle,duo?null:Line);
        }
        Label(new Rect(x+47,y+426,1033,36),"Выпущенная версия останется в каталоге, даже если ты изменишь песню в альбоме.",15,secondary);
    }
    void RecordsPanel(float x,float y){
        int count=room.Catalog.Count;
        recordPage=Mathf.Clamp(recordPage,0,Math.Max(0,(count-1)/4));
        Caption(new Rect(x+52,y+96,670,44),"Премьеры острова   /   "+count,22,paper);
        if(MenuButton(new Rect(x+790,y+98,130,40),"‹   Назад",false,recordPage>0))recordPage--;
        if(MenuButton(new Rect(x+931,y+98,140,40),"Дальше   ›",false,(recordPage+1)*4<count))recordPage++;
        if(count==0)Label(new Rect(x+42,y+230,1042,60),"Здесь появится твой первый сингл. Открой «Выпуск» и дай треку название.",19,paper);
        for(int i=0;i<4 && i+4*recordPage<count;i++){
            int index=count-1-i-4*recordPage;
            var entry=room.Catalog[index];
            float top=y+150+i*79;
            var r=new Rect(x+44,top,1037,71);Fill(r,trackBed);Stripe(r,colors[index%colors.Length]);
            Caption(new Rect(x+67,top+3,510,35),entry.song.title,19,paper);
            Caption(new Rect(x+67,top+36,548,29),entry.Credits+"   /   "+entry.song.bpm+" BPM   ·   "+PopBand.Bars(entry.song)+" т.",15,secondary);
            Label(new Rect(x+609,top,216,71),"Слушатели   "+entry.audience,17,amber);
            if(MenuButton(new Rect(x+839,top+12,225,47),playingId==entry.id?"Остановить":"Слушать",true,!room.Sending)){
                if(playingId==entry.id)StopMaster();else ListenTo(entry.song,entry.id);
            }
        }
    }
}
