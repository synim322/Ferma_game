using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

public partial class Garden {
    bool voiceOpen,fromConsole,editingChorus;
    string[] lexicon,inputs=Array.Empty<string>();
    readonly int[] offered={0,1,2,3,4};
    string voiceMessage="";
    int inputIndex,reviewTempo;
    AudioClip savedTake,review;
    VocalTake.Capture capture;
    AsyncOperation permission;
    bool Listening=>permission!=null || capture!=null;
    Verse Line=>profile.verse;
    string CurrentWords {
        get=>editingChorus?Line.chorus:Line.notes;
        set{if(editingChorus)Line.chorus=value;else Line.notes=value;}
    }
    bool MonitorChorus=>editingChorus && Line.HasChorus;
    void EditPhrase(bool chorus){
        if(mixPage!=0)SwitchMix(0);
        editingChorus=chorus;
        Line.customText=false;
        OfferWords();
        if(Line.mode==Verse.Singer)ApplyVocal();
    }

    void ReleaseVocals(){
        permission=null;
        if(capture!=null){capture.Close();capture=null;}
        sound?.Vocals.Clear();
        sound?.Partner.Clear();
        sound?.SetArrangement();
        StopMaster();
        heardPart=null;
        if(savedTake)Destroy(savedTake);
        if(review)Destroy(review);
        savedTake=review=null;
        voiceOpen=false;
    }
    void LoadVerse(Verse verse){
        ReleaseVocals();
        profile.verse=verse?.Copy()??new Verse();
        editingChorus=false;
        voiceMessage="";
        if(Line.take.Length>0){
            try{savedTake=VocalTake.Read(Line.take,Line.bpm);}
            catch(Exception e) when(e is IOException || e is UnauthorizedAccessException || e is InvalidDataException){
                voiceMessage="Файл дубля недоступен.";
                if(Line.mode==Verse.Mic)Line.mode=0;
            }
        }
        ApplyVocal();
    }
    void ApplyVocal(){
        sound.BeatLevel(Line.beatDb);
        try{
            if(review)sound.Vocals.Set(new Verse{mode=Verse.Mic},reviewTempo,review);
            else if(voiceOpen && mixPage==0 && editingChorus && Line.mode==Verse.Singer && !Line.HasChorus)
                sound.Vocals.Clear();
            else sound.Vocals.Set(Line,room.RequestedTempo,savedTake,MonitorChorus);
        }catch(Exception e) when(e is IOException || e is UnauthorizedAccessException || e is InvalidDataException){
            voiceMessage="Голос недоступен. Проверь файлы записи.";
        }
    }
    void ChooseVocal(int mode){
        if(mode==Verse.Singer && (!room.CanSing(Line.singer) ||
            Line.Trio && (!room.CanSing(Line.chorusSinger) || !room.CanSing(Line.backingSinger)))){
            Line.singer=Line.chorusSinger=Line.backingSinger=0;
            voiceMessage="Декор разобран. Поёт герой.";
        }
        Line.mode=mode;
        if(mode==Verse.Singer){Line.customText=false;Line.showLyrics=true;}
        if(mode!=0 && sound.Paused)sound.Toggle(room);
        ApplyVocal();
        Checkpoint(true);
    }
    void OfferWords(){
        for(int i=0;i<3;i++){
            int other=UnityEngine.Random.Range(i,Verse.Options);
            (offered[other],offered[i])=(offered[i],offered[other]);
        }
    }
    string Word(int index,int choice)=>lexicon[index*Verse.Options+choice];
    void LoadWords(){
        lexicon??=Resources.Load<TextAsset>("Island/VerseWords").text.Split(
            new[]{' ','\r','\n'},StringSplitOptions.RemoveEmptyEntries);
    }
    void ShowLyrics(float x,float y){
        if(profile?.verse==null || !Line.showLyrics || !room.HomeReady || sound.Paused || sound.Walking)return;
        int bar=sound.BarIndex;
        if(Line.customText){
            string value=Line.lyrics[bar];
            if(string.IsNullOrWhiteSpace(value))return;
            Fill(new Rect(x-275,y,550,44),ink);
            Label(new Rect(x-270,y,540,44),value,19,paper);
        }else if(Line.notes.Length==Verse.Length){
            LoadWords();
            string words=MonitorChorus?Line.chorus:Line.notes;
            int current=PopBand.WordAt(sound.Position);
            Fill(new Rect(x-155,y,310,44),ink);
            for(int i=bar*2;i<bar*2+2;i++)
                Label(new Rect(x-150+i%2*150,y,150,44),Word(i,words[i]-'0'),20,i==current?amber:paper);
        }
    }
    void PickWord(int choice){
        CurrentWords+=(char)('0'+choice);
        if(CurrentWords.Length==Verse.Length && Line.notes.Length==Verse.Length)ChooseVocal(Verse.Singer);
        else {OfferWords();Checkpoint(true);}
    }
    void TrimPhrase(int length){
        CurrentWords=CurrentWords.Substring(0,length);
        if(Line.mode==Verse.Singer && !editingChorus)ChooseVocal(0);
        else{
            if(Line.mode==Verse.Singer)ApplyVocal();
            Checkpoint(true);
        }
        OfferWords();
    }
    void OpenVoice(){
        if(!room.HomeReady || profile==null)return;
        if(profile.verse==null)LoadVerse(null);
        fromConsole=studio;
        mixPage=0;
        mixStatus="";
        releaseTitle=string.IsNullOrEmpty(releaseTitle)?songTitle:releaseTitle;
        voiceOpen=studio=sequencer=true;
        decorating=album=history=tempoDrag=false;
        LoadWords();
        OfferWords();
        RefreshInputs();
    }
    void CloseVoice(){
        bool resetLoop=editingChorus && Line.mode==Verse.Singer;
        editingChorus=false;
        if(draggingLevel==3 || resetLoop)ApplyVocal();
        draggingLevel=-1;
        StopMaster();
        mixPage=0;
        CancelCapture();
        if(review)DiscardReview();
        voiceOpen=false;
        studio=fromConsole;
        Checkpoint(true);
    }
    void RefreshInputs(){
        string current=inputs.Length==0?null:inputs[inputIndex];
        inputs=Microphone.devices;
        inputIndex=Math.Max(0,Array.IndexOf(inputs,current));
    }
    void ArmMic(){
        voiceMessage="";
        GUI.FocusControl(null);
        Checkpoint(true);
        if(!Application.HasUserAuthorization(UserAuthorization.Microphone)){
            permission=Application.RequestUserAuthorization(UserAuthorization.Microphone);
            return;
        }
        StartMic();
    }
    void StartMic(){
        if(!Application.HasUserAuthorization(UserAuthorization.Microphone)){
            voiceMessage="Нет доступа к микрофону.";return;
        }
        RefreshInputs();
        if(inputs.Length==0){voiceMessage="Микрофон не найден.";return;}
        if(!Application.isFocused){voiceMessage="Вернись в игру и нажми запись.";return;}
        if(room.Tempo!=room.RequestedTempo){voiceMessage="Подожди смены темпа.";return;}
        try{
            if(sound.Paused)sound.Toggle(room);
            capture=new VocalTake.Capture(inputs[inputIndex],room.Tempo);
            sound.Vocals.Clear();
        }catch(Exception){
            voiceMessage="Проверь устройство и разрешения.";
            CancelCapture();
        }
    }
    void CancelCapture(){
        permission=null;
        if(capture==null)return;
        var old=capture;
        capture=null;
        old.Close();
        ApplyVocal();
    }
    void PollMic(){
        if(permission!=null && permission.isDone){permission=null;StartMic();}
        if(capture==null)return;
        if(sound.Paused || !room.Connected || capture.Tempo!=room.Tempo || capture.Tempo!=room.RequestedTempo){
            voiceMessage="Дубль отменён. Изменился ритм.";
            CancelCapture();return;
        }
        try{
            review=capture.Poll(room);
            if(!review)return;
            reviewTempo=capture.Tempo;
            voiceMessage="Прослушай дубль поверх бита.";
        }catch(InvalidDataException e){voiceMessage=e.Message;}
        catch(Exception){voiceMessage="Нет сигнала. Проверь микрофон.";}
        CancelCapture();
    }
    void DiscardReview(){
        var clip=review;
        review=null;
        ApplyVocal();
        Destroy(clip);
        voiceMessage="";
    }
    void KeepTake(){
        if(profileBlocked){voiceMessage="Запись профиля отключена.";return;}
        try{Line.take=VocalTake.Save(review);}
        catch(Exception e) when(e is IOException || e is UnauthorizedAccessException){
            voiceMessage="Не удалось записать файл дубля.";return;
        }
        Line.bpm=reviewTempo;
        if(savedTake)Destroy(savedTake);
        savedTake=review;
        review=null;
        ChooseVocal(Verse.Mic);
        voiceMessage=profileError??"Дубль сохранён на устройстве.";
    }
    void VoiceInput(Keyboard k){
        if(!room.HomeReady || !room.Connected){CloseVoice();return;}
        if(k!=null && (k.escapeKey.wasPressedThisFrame || k.tabKey.wasPressedThisFrame)){
            if(mixPage>0)SwitchMix(0);
            else if(Listening)CancelCapture();
            else if(review)voiceMessage="Сохрани или удали новый дубль.";
            else CloseVoice();
            return;
        }
        if(Listening){PollMic();return;}
        if(mixPage>0)return;
        if(k==null || Line.customText)return;
        if(k.pKey.wasPressedThisFrame)sound.Toggle(room);
        if(review || CurrentWords.Length>=Verse.Length)return;
        int choice=k.digit1Key.wasPressedThisFrame?0:k.digit2Key.wasPressedThisFrame?1:k.digit3Key.wasPressedThisFrame?2:-1;
        if(choice>=0)PickWord(offered[choice]);
    }

    void VoicePanel(float w,float h){
        float x=w*.5f-563,y=h*.5f-294;
        Round(new Rect(0,0,w,h),new Color(.035f,.09f,.14f,.45f),0);
        Fill(new Rect(x,y,1126,588),ink);
        if(mixPage>0){MixPanel(x,y);return;}
        Caption(new Rect(x+30,y+14,360,48),"Домашняя студия   /   Вокал",23,paper);
        Label(new Rect(x+407,y+15,302,46),room.Tempo+" BPM    ·    4 такта",18,amber);
        string transport=(sound.Paused?"Играть":"Пауза")+(Line.customText?"":"   P");
        if(MenuButton(new Rect(x+745,y+15,159,44),transport,false,!Listening))sound.Toggle(room);
        if(MenuButton(new Rect(x+915,y+15,185,44),fromConsole?"К пульту   Esc":"В комнату   Esc",false,!review && !Listening)){
            CloseVoice();return;
        }

        bool edit=!Listening && !review;
        int count=CurrentWords.Length;
        bool full=count==Verse.Length;
        int beat=(int)(sound.Position%16);
        Fill(new Rect(x+24,y+80,668,389),blackout);
        if(Line.customText)Caption(new Rect(x+45,y+94,335,40),"Свой текст   /   4 такта",20,paper);
        else{
            if(MenuButton(new Rect(x+44,y+93,177,39),"Куплет   "+Line.notes.Length+"/8",!editingChorus,edit) && editingChorus){
                EditPhrase(false);return;
            }
            if(MenuButton(new Rect(x+229,y+93,180,39),"Припев   "+Line.chorus.Length+"/8",editingChorus,edit) && !editingChorus){
                EditPhrase(true);return;
            }
        }
        if(MenuButton(new Rect(x+419,y+93,251,39),Line.customText?"К игре со словами":"Написать свой текст",false,edit)){
            GUI.FocusControl(null);
            Line.customText=!Line.customText;
            Line.showLyrics=false;
            if(Line.customText && Line.mode==Verse.Singer)ChooseVocal(0);
            else Checkpoint(true);
            return;
        }
        if(Line.customText)WriteLyrics(x,y,beat,edit);
        else WordGame(x,y,count,full,beat,edit);
        MicPanel(x+709,y+80);
        Label(new Rect(x+24,y+488,142,45),"На бите",18,paper);
        if(MenuButton(new Rect(x+171,y+488,174,45),"Без голоса",Line.mode==0 && edit,edit))ChooseVocal(0);
        string vocal=Line.Trio && Line.chorus.Length==Verse.Length?"Группа":SingerName(Line.singer);
        if(MenuButton(new Rect(x+355,y+488,224,45),vocal,Line.mode==Verse.Singer && edit,edit && Line.notes.Length==Verse.Length))
            ChooseVocal(Verse.Singer);
        if(MenuButton(new Rect(x+589,y+488,214,45),"Мой дубль",Line.mode==Verse.Mic && edit,edit && savedTake))
            ChooseVocal(Verse.Mic);
        if(MenuButton(new Rect(x+817,y+488,285,45),"Биты и сведение   ›",true,edit))SwitchMix(6);
        Label(new Rect(x+24,y+539,1078,38),profileError??(PopBand.Enabled(Line)?
            "Бит «"+PopBand.Names[Line.beat]+"»   ·   Выбери «Без голоса», чтобы услышать инструментал.":
            "На вкладке «Биты» можно выбрать одну из трёх аранжировок или оставить партии с пульта."),16,amber);
    }
    void WriteLyrics(float x,float y,int beat,bool edit){
        for(int i=0;i<4;i++){
            float top=y+143+i*57;
            bool active=beat/4==i;
            var r=new Rect(x+106,top,553,44);
            Fill(new Rect(x+44,top,52,44),active?amber:ink);
            Label(new Rect(x+44,top,52,44),"0"+(i+1),17,active?ink:paper);
            if(edit)Line.lyrics[i]=NameBox(r,Line.lyrics[i],32).Replace('\n',' ').Replace('\r',' ');
            else Label(r,Line.lyrics[i],19,active?amber:paper);
            if(active)Fill(new Rect(r.x,r.yMax, r.width*(float)(sound.Position%4)/4,4),amber);
        }
        Label(new Rect(x+44,y+364,621,40),"Одна строка на такт. Читай под бит или запиши на микрофон.",16,paper);
        if(MenuButton(new Rect(x+44,y+411,621,43),Line.showLyrics?"Скрыть текст на острове":"Наложить текст на бит",true,edit)){
            GUI.FocusControl(null);
            Line.showLyrics=!Line.showLyrics;
            if(Line.showLyrics && sound.Paused)sound.Toggle(room);
            Checkpoint(true);
            voiceMessage=Line.showLyrics?"Текст виден в доме и на острове.":"";
        }
    }
    void WordGame(float x,float y,int count,bool full,int beat,bool edit){
        for(int i=0;i<8;i++){
            var r=new Rect(x+44+i%4*159,y+147+i/4*60,151,52);
            bool singing=!sound.Paused && PopBand.WordAt(sound.Position)==i && i<count;
            Fill(r,singing?amber:i==count?panel:ink);
            Label(r,i<count?Word(i,CurrentWords[i]-'0'):i==count?"?":"·",21,singing?ink:i<=count?paper:secondary);
        }
        for(int i=0;i<16;i++)
            Fill(new Rect(x+45+i*39.7f,y+278,35,7),beat==i?amber:i%4==0?paper:trackBed);
        string hint=!full?"Выбери следующее слово   ·   1, 2 или 3":
            Line.notes.Length<Verse.Length?"Припев готов. Собери куплет на соседней вкладке.":
            Line.chorus.Length<Verse.Length?"Куплет готов. Добавь припев или оставь одну фразу.":
            Line.GroupActive?(editingChorus?"Припев   ·   "+SingerName(Line.chorusSinger)+"   +   "+SingerName(Line.backingSinger):
                "Куплет   ·   "+SingerName(Line.singer)):"Обе части готовы. В «Голосах» можно собрать группу.";
        Label(new Rect(x+44,y+298,628,40),hint,17,secondary);
        if(!full){
            for(int i=0;i<3;i++){
                int id=offered[i];
                if(MenuButton(new Rect(x+44+i*212,y+348,204,52),(i+1)+"    "+Word(count,id),true,edit)){
                    PickWord(id);return;
                }
            }
        }else{
            if(MenuButton(new Rect(x+44,y+348,302,52),"Голоса и группа   ›",true,edit))SwitchMix(1);
            if(MenuButton(new Rect(x+359,y+348,313,52),Line.showLyrics?"Скрыть текст":"Показать текст",false,edit)){
                Line.showLyrics=!Line.showLyrics;
                Checkpoint(true);
            }
        }
        if(MenuButton(new Rect(x+44,y+411,302,43),"Отменить слово",false,edit && count>0)){
            TrimPhrase(count-1);return;
        }
        if(MenuButton(new Rect(x+359,y+411,313,43),editingChorus?"Очистить припев":"Очистить куплет",false,edit && count>0)){
            TrimPhrase(0);return;
        }
    }
    void MicPanel(float x,float y){
        Fill(new Rect(x,y,393,389),blackout);
        Caption(new Rect(x+20,y+14,354,40),"Микрофон",20,paper);
        bool edit=!Listening && !review;
        string device=inputs.Length==0?"Нет устройств":inputs[inputIndex];
        if(device.Length>32)device=device.Substring(0,30)+"…";
        if(MenuButton(new Rect(x+18,y+64,357,44),device+"   ›",false,edit)){
            RefreshInputs();
            if(inputs.Length>0)inputIndex=(inputIndex+1)%inputs.Length;
            voiceMessage="";
        }
        string status=voiceMessage;
        if(Listening){
            if(capture==null || !capture.Ready)status="Подключаем микрофон…";
            else{
                double beats=sound.Position-capture.StartBeat;
                status=beats<0?"До записи   ·   "+Math.Ceiling(-beats)+" долей":
                    "●   Запись   ·   "+Math.Min(16,1+(int)beats)+" / 16";
            }
        }else if(status=="")status=inputs.Length==0?"Подключи и нажми на список.":"Надень наушники для записи.";
        Label(new Rect(x+12,y+126,369,46),status,17,Listening?amber:paper);
        Fill(new Rect(x+20,y+181,353,10),ink);
        if(capture!=null)Fill(new Rect(x+20,y+181,353*Mathf.Sqrt(Mathf.Clamp01(capture.Level)),10),capture.Level>.96f?colors[0]:colors[2]);
        if(review){
            if(MenuButton(new Rect(x+18,y+215,175,52),"Сохранить",true))KeepTake();
            if(MenuButton(new Rect(x+201,y+215,174,52),"Удалить дубль"))DiscardReview();
        }else if(Listening){
            if(MenuButton(new Rect(x+18,y+215,357,52),"Отменить запись   Esc",true))CancelCapture();
        }else if(MenuButton(new Rect(x+18,y+215,357,52),"Записать   ·   4 такта",true,
            inputs.Length>0 || !Application.HasUserAuthorization(UserAuthorization.Microphone)))ArmMic();
        Label(new Rect(x+15,y+284,363,39),"Запись начнётся с первой доли.",16,secondary);
        Label(new Rect(x+15,y+321,363,39),"Сохранённые дубли остаются на ПК.",16,secondary);
    }
}
