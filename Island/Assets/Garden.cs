using UnityEngine;
using UnityEngine.InputSystem;
using System;
public partial class Garden : MonoBehaviour {
    public Transform[] spots, heroes;
    public Camera view;
    IslandRoom room;
    GardenSound sound;
    float yaw, pitch=35, distance=7.6f, mood;
    int near=-1;
    bool found,studio,test,acted,shot,harvested,tapeTest;
    int confirmTape=-1;
    float confirmUntil;
    readonly string[] variants={"Пульс","Синкопа","Тёплый","Октавы","Капли","Свинг","Аккорды","Перебор","Звон","Трель"};
    readonly float[] output=new float[1024];
    float testPeak;
    string[] titles={"Цветок  /  Бит","Гриб  /  Бас","Ручей  /  Шорох","Дерево  /  Клавиши","Цветы  /  Звон"};
    Color ink=new Color(.065f,.225f,.268f), paper=new Color(1,.964f,.846f);
    Color[] colors={new(1,.49f,.41f),new(.73f,.6f,1),new(.32f,.85f,.72f),new(1,.67f,.23f),new(.48f,.78f,1)};
    double lastOccupied;
    bool closeWhenEmpty;
    void Start(){
        Application.runInBackground=true; Application.targetFrameRate=60;
        test=Array.Exists(Environment.GetCommandLineArgs(),s=>s=="-jamtest");
        bool Flag(string flag)=>Array.Exists(Environment.GetCommandLineArgs(),s=>s==flag);
        dedicated=Flag("-jamjoin");
        arrivalTest=Flag("-arrivaltest");
        studioTest=Flag("-studiotest") && (dedicated || Flag("-jamserver"));
        if(arrivalTest || studioTest)profileFile=System.IO.Path.Combine(Application.temporaryCachePath,Guid.NewGuid()+".profiles.json");
        try{room=new IslandRoom(test || arrivalTest || studioTest,arrivalTest?profileFile+".room":null,server:Flag("-jamserver"),join:dedicated);}
        catch(System.Net.Sockets.SocketException e){
            Debug.LogError("Room port unavailable: "+e.Message); enabled=false; Application.Quit(2);return;
        }
        if(room.Server){
            Application.targetFrameRate=50;
            if(studioTest)room.SeedStudioCheck();
            closeWhenEmpty=test || studioTest || Flag("-jamautoquit");
            lastOccupied=IslandRoom.Now;
            Debug.Log("JAM SERVER READY");
            return;
        }
        OpenCoasts();
        PlantIsland();
        DressPlayers();
        sound=new GardenSound(gameObject,room);
        SetupIslandAudio();
        LoadOptions();
        if(!room.Host) heroes[1].position=new Vector3(1,0,-3);
        focus=heroes[room.Host?0:1].position+Vector3.up*1.14f;
        SetupOrbit();UpdateScenery();
        room.Look=MySlot;
        if(!test)OpenHome();
        if(Flag("-uipreview"))Invoke(nameof(SaveTitlePreview),2);
        if(test) Debug.Log("CLIENT host="+room.Host);
    }
    void SaveTitlePreview(){
        if(InMenu)ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(Application.dataPath,"../../IslandJam-Title.png"));
    }
    void OnApplicationQuit(){if(room!=null && heroes[MySlot])Checkpoint(true);}
    void OnDestroy(){StopForecast();if(weatherMaterial)Destroy(weatherMaterial);DisconnectWave();CloseWaveSession();ReleaseVocals();EndOrbit();EndCameraTest();room?.Dispose();foreach(var mat in swatches.Values)Destroy(mat);}
    void Update(){
        if(room.Server){
            room.Update(Vector3.zero,0);
            if(room.Occupied)lastOccupied=IslandRoom.Now;
            if(closeWhenEmpty && IslandRoom.Now-lastOccupied>(studioTest && Time.unscaledTime>20?4:test?25:60)){
                Debug.Log($"SERVER STOP revision={room.Revision} mask={room.Next} collected={room.Collected}");
                Application.Quit();
            }
            return;
        }
        if(arrivalTest)ArrivalCheck();
        if(studioTest)StudioCheck();
        if(pageMode==ScreenMode.Play && profile!=null)NetworkTick();
        if(!InMenu && !Visiting && profile!=null)MonitorStudio();
        KeyFeedback();
        if(!Visiting)SendTempo();
        if(!InMenu && (!studio || history || album))tempoDrag=false;
        if(InMenu){
            if(rhythmOpen && Keyboard.current!=null && Keyboard.current.escapeKey.wasPressedThisFrame)SetRhythm(false);
            UpdateTitle();
            if(!room.LocalAuthority || room.Together){
                room.Update(profile.position,0);
                if(room.Connected && !tempoDrag && stagedBpm==0 && Time.unscaledTime>commitAt+.35f)intro.SetTempo(room.RequestedTempo);
            }
            return;
        }
        if(pageMode==ScreenMode.Welcome){room.Update(heroes[MySlot].position,0);return;}
        var k=Keyboard.current;
        if(SocialInput(k))return;
        if(!Visiting && UpdateWave(k))return;
        RefreshBuildings();
        if(insideCabin){CabinUpdate(k);return;}
        if(!Visiting){
            if(voiceOpen){VoiceInput(k);k=null;}
            else HandlePanel(ref k);
            if(k!=null && k.iKey.wasPressedThisFrame && !(album && studio)){
                if(inventory)inventory=false;
                else OpenBag(building && Sowing?1:0);
                k=null;
            }
            ToolKeys(k);
            if(k!=null && ((k.bKey.wasPressedThisFrame && !studio && !inventory && !map && CanPlace) ||
                (building && k.escapeKey.wasPressedThisFrame)))ToggleBuild(true);
            if(building){BuildInput(k);k=null;}
            if(album && studio && k!=null && !k.escapeKey.wasPressedThisFrame && !k.tabKey.wasPressedThisFrame)k=null;
        }
        var me=heroes[room.Host?0:1]; var friend=heroes[room.Host?1:0];
        var previous=me.position;
        var previousFriend=friend.position;
        bool hadFriend=friend.gameObject.activeSelf && room.Together;
        if(!Visiting && k!=null && k.tabKey.wasPressedThisFrame){studio=!studio;inventory=false;map=false;}
        if(k!=null && k.escapeKey.wasPressedThisFrame){studio=false;inventory=false;map=false;}
        if(!Visiting && k!=null && k.mKey.wasPressedThisFrame){map=!map;studio=false;inventory=false;}
        ReadOrbit(me,k);
        if(!studio && !inventory && !map && k!=null){
            Vector3 input=new Vector3((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),0,(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0));
            Vector3 dir=Quaternion.Euler(0,yaw,0)*input.normalized;
            Vector3 p=me.position+dir*Time.deltaTime*(k.leftShiftKey.isPressed?6f:3.3f);
            if(room.LegacyGarden)foreach(var s in spots)p=Outside(p,s.position,.78f);
            me.position=CoastMove(Avoid(p));
            if(dir.sqrMagnitude>.1f) me.rotation=Quaternion.RotateTowards(me.rotation,Quaternion.LookRotation(dir),Time.deltaTime*620);
            if(k.spaceKey.wasPressedThisFrame) mood=2;
        }
        if(test){
            var destination=Centre(room.Host?0:1)+Vector3.back*(Time.time<3.6f?3:1.55f);
            me.position=CoastMove(Vector3.MoveTowards(me.position,destination,6*Time.deltaTime));
        }
        me.position=IslandFloor(me.position);
        var feet=me.position;feet.y=FloorHeight(feet);me.position=feet;
        mood-=Time.deltaTime;
        room.Update(me.position,mood>0?1:0);
        Checkpoint(false);
        if(room.Together)Wear(1-MySlot,room.OtherLook);
        if(!Visiting)EditBeat(k);
        ShowNetworkPeers();
        friend.gameObject.SetActive(room.Together);
        Vector3 diff=room.Other-friend.position;
        diff.y=0;
        if(diff.magnitude>.04f) friend.rotation=Quaternion.LookRotation(diff);
        friend.position=IslandFloor(Vector3.Lerp(friend.position,room.Other,Time.deltaTime*15));
        feet=friend.position;feet.y=FloorHeight(feet);friend.position=feet;
        if(!Visiting && k!=null && k.pKey.wasPressedThisFrame){
            if(waveTrack!=null && !studio && !waveSuspended)ToggleWave();else sound.Toggle(room);
        }
        double beat=sound.Position;
        float pulse=Mathf.Pow(1-(float)(beat%1),3);
        LivingTick(me.position,pulse);
        me.localScale=new Vector3(1,1+pulse*(mood>0?.25f:.04f),1);
        friend.localScale=new Vector3(1,1+pulse*(room.OtherMood>0?.25f:.04f),1);
        near=-1; float best=2.55f;
        for(int i=0;i<4;i++){
            if(!room.LegacyGarden)continue;
            float d=Vector3.Distance(me.position,spots[i].position);
            if(d<best){ best=d; near=i; }
            spots[i].localScale=new Vector3(1,1+pulse*.09f,1);
        }
        if(desk){SpringUpdate(me,pulse);CoastTick(me.position,pulse);}
        FarmTick(me.position,ref k);
        if(!Visiting){
            RecordInput(k);
            UpdateWalkHints(me.position);
        }
        sound.Update(room);
        IslandMix();
        Footfall(MySlot,previous,me.position,me.position);
        if(hadFriend)Footfall(1-MySlot,previousFriend,friend.position,me.position);
        else stepTravel[1-MySlot]=0;
        if(test){
            if(!acted && room.Together && Time.time>1){
                int row=room.Host?0:1;
                if((room.Collected&(1<<row))==0){
                    if(room.Stage(row)==0)room.Act(IslandRoom.Seed+row);
                    else if(room.Stage(row)<0)room.Act(IslandRoom.Water+row);
                    else if(room.Seconds(row)==0)room.Act(IslandRoom.Collect+row);
                }
                else {
                    if(row==1) {room.Act(IslandRoom.Style+1); room.Act(IslandRoom.Fill+1);}
                    else {room.Act(0);room.Act(IslandRoom.Sow);room.Act(IslandRoom.Water+4);}
                    acted=true;
                }
            }
            if(!room.Host && room.ReadyAt>0 && room.Remaining==0 && !harvested){
                room.Act(IslandRoom.Harvest);room.Act(IslandRoom.Fill+4);harvested=true;
            }
            int shore=room.Host?0:1;
            if(near==7+shore && !found && room.Together){
                Interact(); room.Act(IslandRoom.Layer+shore); found=true;
            }
            const int expected=1 | (15<<4) | (1<<21) | (15<<16) | (3<<25); // Kick, four bass cells, octave pattern.
            if(!room.Host && room.Next==expected && !tapeTest){
                room.Act(IslandRoom.Store);
                room.Act(1);
                room.Act(IslandRoom.Swap);
                tapeTest=true;
            }
            if(Time.time>4 && room.Current==expected){
                if(sound.Solo!=1) sound.Listen(1,true);
                if(sound.BarIndex!=0){
                    AudioListener.GetOutputData(output,0);
                    foreach(float sample in output)testPeak=Mathf.Max(testPeak,Mathf.Abs(sample));
                }
            }
            if(Time.time>6 && !shot){
                shot=true; studio=!room.Host;
                CaptureCamera();
            }
            if(Time.time>17){
                bool ok=cameraPassed && room.Current==expected && found && room.Collected==115 && room.ReadyAt==0 && testPeak>.02f && room.Tapes[0]==(expected^2);
                Debug.Log($"RESULT pass={ok} together={room.Together} mask={room.Current} collected={room.Collected} bassPeak={testPeak}");
                Application.Quit(ok?0:1);
            }
        }
    }
    void CaptureCamera(string filename=null){
        var target=RenderTexture.GetTemporary(960,540,24);
        var old=RenderTexture.active;
        var image=new Texture2D(960,540,TextureFormat.RGB24,false);
        try{
            view.targetTexture=target;
            view.Render();
            RenderTexture.active=target;
            image.ReadPixels(new Rect(0,0,960,540),0,0);
            image.Apply();
            System.IO.File.WriteAllBytes(Application.dataPath+"/../../"+(filename??"check"+room.Host)+".png",image.EncodeToPNG());
        }finally{
            view.targetTexture=null; RenderTexture.active=old;
            RenderTexture.ReleaseTemporary(target); Destroy(image);
        }
    }
    void Collect(){ if((room.Collected&(1<<near))==0) room.Act(IslandRoom.Collect+near); sound.Hear(near,room.Next); }
    static void Round(Rect r,Color color,float radius,float border=0){
        if(Event.current.type==EventType.Repaint && r.width>0 && r.height>0)
            GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,border,radius);
    }
    void Fill(Rect r,Color color){
        if(Event.current.type!=EventType.Repaint)return;
        bool card=r.height>145 && r.width>300;
        float radius=card?27:Mathf.Min(17,Mathf.Min(r.width,r.height)*.42f);
        if(r.height<8 || r.width<8)radius=0;
        if(card || (r.height>=32 && r.width>70 && color.a>.9f)){
            var shade=r;shade.y+=card?6:3;
            Round(shade,new Color(.038f,.126f,.17f,.36f),radius);
        }
        Round(r,color,radius);
        if(card || (r.height>=28 && r.width>24 && color.a>.9f))
            Round(r,new Color(1,.96f,.8f,card?.32f:.18f),radius,card?2:1);
    }
    void Sakura(float x,float y,float size){
        var saved=GUI.matrix;
        for(int i=0;i<5;i++){
            GUIUtility.RotateAroundPivot(72,new Vector2(x,y));
            Round(new Rect(x-size*.32f,y-size,size*.64f,size*.92f),i%2==0?new Color(1,.65f,.73f):new Color(1,.51f,.62f),size*.32f);
        }
        GUI.matrix=saved;
        Round(new Rect(x-size*.27f,y-size*.27f,size*.54f,size*.54f),amber,size);
    }
    string NameBox(Rect r,string value,int limit){
        Fill(r,paper);
        var text=new GUIStyle(GUIStyle.none){fontSize=19,alignment=TextAnchor.MiddleCenter,
            padding=new RectOffset(12,12,4,4),clipping=TextClipping.Clip,fontStyle=FontStyle.Bold};
        text.normal.textColor=text.focused.textColor=ink;
        var old=GUI.skin.settings.cursorColor;GUI.skin.settings.cursorColor=ink;
        string result=GUI.TextField(r,value,limit,text);
        GUI.skin.settings.cursorColor=old;
        return result;
    }
    GUIStyle style;
    bool Label(Rect r,string value,int size,Color c,bool button=false){
        style.fontSize=size; style.normal.textColor=c.grayscale>.25f?c.gamma:c;
        style.richText=false;
        if(button && !orbiting && Over(r))Fill(r,new Color(1,1,1,.09f));
        GUI.Label(r,value,style);
        return button && Hit(r);
    }
    int dragRow=-1, dragSource=-1, dropTarget=-1;
    bool history;
    bool album;
    string songTitle="",albumMessage="";
    int songAction, songRevision, songTempo;

    void AlbumPanel(float x,float y){
        bool Button(float left,float top,float width,string text,bool active=true,bool accent=false){
            var r=new Rect(x+left,y+top,width,44);
            Fill(r,!active?panel:accent?amber:paper);
            return Label(r,text,17,active?ink:secondary,active);
        }
        Caption(new Rect(x+24,y+12,320,44),"Мой альбом   /   "+room.SongTotal+" из 6",22,amber);
        Label(new Rect(x+340,y+12,200,44),"Название песни",17,paper);
        string title=NameBox(new Rect(x+546,y+12,390,44),songTitle,24);
        if(title!=songTitle){songTitle=title;songAction=0;albumMessage="";}
        if(Button(952,12,172,"К пульту")){album=false;return;}
        if(songRevision!=room.Revision || songTempo!=room.RequestedTempo)songAction=0;
        bool canRecord=room.TrackCost(out string ingredients,profile?.verse);
        for(int i=0;i<IslandRoom.SongCount;i++){
            float top=68+i*68;
            var song=room.Songs[i];
            Fill(new Rect(x+24,y+top,1100,60),trackBed);
            Label(new Rect(x+30,y+top,52,60),"0"+(i+1),17,amber);
            Caption(new Rect(x+92,y+top,372,60),song?.title??"Свободно",18,song==null?secondary:paper);
            if(song!=null){
                if(PopBand.Arranged(song))Label(new Rect(x+460,y+top,143,60),PopBand.Names[song.verse.beat],17,amber);
                else for(int row=0;row<5;row++)
                    for(int bar=0;bar<4;bar++)
                        Fill(new Rect(x+470+bar*32,y+top+6+row*10,28,8),
                            (song.pattern&(1<<(row*4+bar)))!=0?colors[row]:ink);
                Label(new Rect(x+606,y+top,120,60),song.bpm+" BPM",16,paper);
            }
            int id=i+1;
            if(Button(734,top+8,182,songAction==id?"Заменить?":song==null?"Сохранить":"Заменить",
                canRecord && !string.IsNullOrWhiteSpace(songTitle),songAction==id)){
                if(song==null || songAction==id){
                    bool added=song==null;
                    int before=room.Coins;
                    albumMessage=!room.SaveSong(i,songTitle,profile?.verse)?"Не удалось записать песню":
                        room.Coins>before?$"Новая композиция   ·   +{room.Coins-before} монет   ·   Баланс {room.Coins}":
                        added && room.SongTotal==3?"Первый альбом готов! Три песни сохранены. Можно добавить ещё три.":"Песня сохранена в альбоме";
                    if(room.Coins>before)Foley("Coins");
                    songAction=0;
                }else songAction=id;
            }
            if(Button(928,top+8,184,songAction==-id?"Открыть всем?":"Открыть",song!=null,songAction==-id)){
                if(songAction==-id){
                    room.OpenSong(i);
                    if(room.HomeReady && profile!=null){LoadVerse(song.verse);Checkpoint(true);}
                    album=false;return;
                }
                songAction=-id;
            }
        }
        songRevision=room.Revision;songTempo=room.RequestedTempo;
        string tip=songAction<0?"Общий бит и темп изменятся. Сохрани текущую песню перед открытием.":
            songAction>0?"Старая запись в этой строке будет заменена.":albumMessage!=""?albumMessage:
            PopBand.Enabled(profile?.verse)?"Сохрани выбранную аранжировку и вокал в альбоме.":
            !room.HasMusic?"Добавь хотя бы один такт или партию берега на пульте.":
            $"Новая композиция приносит {IslandRoom.SongReward} монет один раз. Введи название и выбери строку.";
        style.wordWrap=true;
        Label(new Rect(x+24,y+479,1100,44),ingredients,ingredients.Length>98?14:16,canRecord?amber:GradeInk[4]);
        style.wordWrap=false;
        Label(new Rect(x+24,y+523,1100,36),canRecord || !room.HasMusic?tip:"Собери урожай или возьми плоды из сундука. Черновик можно редактировать бесплатно.",16,paper);
    }
    int page, confirmVersion=-1, confirmBase;
    bool wasOn;
    static Rect Card(int row)=>new Rect(24,111+row*70,210,64);
    static Rect Cell(int key)=>new Rect(502+key%4*99,Card(key/4).y,90,62);
    void EditBeat(Keyboard keyboard){
        var mouse=Mouse.current;
        if(!studio)history=album=false;
        if(!studio || voiceOpen || history || album || sequencer || orbiting || mouse==null || !Application.isFocused){dragRow=-1;return;}
        if(keyboard!=null && keyboard.ctrlKey.isPressed && keyboard.zKey.wasPressedThisFrame){
            dragRow=-1;
            if(room.CanUndo)room.Act(IslandRoom.Undo);
            return;
        }
        float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
        Vector2 p=mouse.position.ReadValue();
        p=new Vector2(574+(p.x-Screen.width*.5f)/scale,254+(Screen.height*.5f-p.y)/scale);
        int hit=-1;
        for(int key=0;key<IslandRoom.Collect;key++)if(Cell(key).Contains(p))hit=key;
        if(mouse.leftButton.wasPressedThisFrame){
            dragRow=-1;
            for(int i=0;i<IslandRoom.Lanes;i++){
                if((room.Collected&(1<<i))==0)continue;
                if(Card(i).Contains(p) || (hit>=0 && hit/4==i)){
                    dragRow=i; dragSource=hit;
                    wasOn=hit>=0 && (room.Next&(1<<hit))!=0;
                    break;
                }
            }
        }
        if(dragRow<0)return;
        dropTarget=hit>=0 && hit/4==dragRow && (room.Next&(1<<hit))==0 ? hit : -1;
        if(mouse.leftButton.wasReleasedThisFrame){
            if(dragSource<0 && Card(dragRow).Contains(p))sound.Hear(dragRow,room.Next);
            else if(hit>=0 && hit==dragSource && wasOn && (room.Next&(1<<hit))!=0)room.Act(hit);
            else if(dropTarget>=0 && (dragSource<0 || wasOn || hit==dragSource))
                room.Act(IslandRoom.Drop(wasOn?dragSource:-1,dropTarget));
            dragRow=-1;
        }else if(!mouse.leftButton.isPressed)dragRow=-1;
    }
    void HistoryPanel(float x,float y,Color slate){
        var list=room.History;
        int pages=(list.Count+5)/6;
        Label(new Rect(x+24,y+12,1100,46),"История бита    /    "+(page+1)+" из "+pages,24,paper);
        for(int i=0;i<6;i++){
            int index=list.Count-1-page*6-i;
            if(index<0)break;
            var v=list[index];
            float top=y+68+68*i;
            Fill(new Rect(x+24,top,1100,60),slate);
            string who=v.author<0?"—":v.author==0?"Ведущий":"Гость";
            string stamp=DateTimeOffset.FromUnixTimeSeconds(v.time).ToLocalTime().ToString("dd.MM  HH:mm:ss");
            Label(new Rect(x+25,top,240,60),"№ "+v.revision+"    "+stamp,17,paper);
            Label(new Rect(x+270,top,280,60),who+"   /   "+IslandRoom.Describe(v),18,paper);
            for(int row=0;row<5;row++)
                for(int bar=0;bar<4;bar++)
                    Fill(new Rect(x+568+bar*36,top+6+row*10,32,8),
                        (v.pattern&(1<<(row*4+bar)))!=0?colors[row]:ink);
            int layers=((v.pattern>>25)&1)+((v.pattern>>26)&1);
            Label(new Rect(x+722,top,148,60),"Берега   "+layers+" / 2",16,paper);
            bool same=room.Next==v.pattern;
            bool confirm=confirmVersion==v.revision && confirmBase==room.Revision;
            Rect restore=new Rect(x+880,top+6,234,48);
            Fill(restore,same?ink:confirm?colors[0]:paper);
            if(Label(restore,same?"Как сейчас":confirm?"Вернуть всем?":"Восстановить",17,same?paper:ink,!same)){
                if(confirm){room.Restore(v.revision);history=false;return;}
                confirmVersion=v.revision;confirmBase=room.Revision;
            }
        }
        bool Nav(float left,string title,bool active){
            var r=new Rect(x+left,y+493,156,52);
            Fill(r,active?paper:slate);
            return Label(r,title,17,active?ink:Color.gray,active);
        }
        if(Nav(24,"Новее",page>0)){page--;confirmVersion=-1;}
        if(Nav(192,"Старее",page+1<pages)){page++;confirmVersion=-1;}
        Label(new Rect(x+352,y+493,610,52),"Меняется только общий бит. Кассеты и находки сохранятся.",17,paper);
        if(Nav(968,"К пульту",true))history=false;
    }
    void OnGUI(){
        if(room==null || room.Server)return;
        DrawInterface();
    }
    void DrawInterface(){
        style??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
        float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        float w=Screen.width/scale,h=Screen.height/scale;
        if(pageMode!=ScreenMode.Play){Menu(w,h);return;}
        if(SocialUI(w,h))return;
        if(tour!=null){TourHud(w,h);return;}
        if(waveOpen){WavePanel(w,h);return;}
        if(voiceOpen){VoicePanel(w,h);return;}
        if(insideCabin && !studio){CabinHud(w,h,scale);return;}
        if(islandPanel!=Panel.None){DrawPanel(w,h);return;}
        if(building){BuildPanel(w,h,scale);return;}
        var player=heroes[MySlot].position;
        if(!studio && !map && !inventory){WalkHud(w,h,player);return;}
        Round(new Rect(0,0,w,h),new Color(.035f,.09f,.14f,.38f),0);
        if(MenuButton(new Rect(w-200,12,176,44),"Закрыть   Esc")){
            studio=inventory=map=false;
            return;
        }
        if(map){MapPanel(w,h,player);return;}
        if(inventory){Backpack(w,h);return;}
        float x=w/2-574,y=h/2-254;
        if(!history && !album){
            if(near==5)TapeDeck(w);
            else if(!sequencer && MenuButton(new Rect(x,10,174,44),sound.Paused?"Продолжить   P":"Пауза   P"))sound.Toggle(room);
            TempoControl(new Rect(x+804,10,TempoWidth,44));
        }
        Fill(new Rect(x,y,1148,573),ink);
        Color slate=trackBed;
        if(!room.Connected){
            Label(new Rect(x,y,1148,573),"Подключение к комнате…",24,paper);return;
        }
        if(album){AlbumPanel(x,y);return;}
        if(sequencer && !history){SoundGrid(x,y);return;}
        if(history){page=Math.Min(page,(room.History.Count-1)/6);HistoryPanel(x,y,slate);return;}
        Rect pause=new Rect(x+24,y+12,210,44);
        if(near==5){
            Fill(pause,sound.Paused?colors[1]:colors[2]);
            if(Label(pause,sound.Paused?"Продолжить   P":"Пауза   P",18,ink,true))sound.Toggle(room);
        }else{
            Fill(pause,blackout);
            Label(pause,"4 / 4     ·     ТАКТ   0"+(sound.BarIndex+1),17,amber);
        }
        Rect undo=new Rect(x+246,y+12,202,44);
        Fill(undo,room.CanUndo?paper:slate);
        if(Label(undo,"Отменить   Ctrl+Z",17,room.CanUndo?ink:Color.gray,room.CanUndo))room.Act(IslandRoom.Undo);
        for(int i=0;i<2;i++){
            bool open=(room.Collected&(32<<i))!=0, on=(room.Next&(1<<(25+i)))!=0;
            Rect track=new Rect(x+461+i*336,y+12,324,44);
            Fill(track,on?colors[i==0?3:1]:slate);
            string action=open?(on?"Убрать":"Добавить"):"Найти";
            if(Label(track,action+"   /   "+Track[i],17,on?ink:paper,true)){
                if(open) room.Act(IslandRoom.Layer+i);
                else {marker=i;studio=false;}
            }
        }
        Label(new Rect(x+24,y+68,210,35),"Прослушать",17,paper);
        Label(new Rect(x+246,y+68,140,35),"Сменить стиль",17,paper);
        Label(new Rect(x+902,y+68,220,35),"Только у меня",17,paper);
        for(int j=0;j<4;j++){
            Rect head=new Rect(x+502+j*99,y+68,90,35);
            Fill(head,sound.BarIndex==j?amber:panel);
            Label(head,"Такт "+(j+1),17,sound.BarIndex==j?ink:paper);
        }
        for(int i=0;i<5;i++){
            bool open=(room.Collected&(1<<i))!=0;
            Rect card=Card(i); card.position+=new Vector2(x,y);
            Fill(card,open?colors[i]:panel);
            Label(card,open?titles[i]:"Найди: "+titles[i].Split('/')[0],17,open?ink:paper);
            bool Button(float left,float width,string text,bool selected=false){
                Rect r=new Rect(x+left,card.y,width,64);
                Fill(r,selected?colors[i]:slate);
                return Label(r,open?text:"–",17,selected?ink:paper,open);
            }
            if(Button(246,140,variants[i*2+(IslandRoom.Voice(room.Next,i)>=5?1:0)])){
                room.Act(IslandRoom.Style+i);
                sound.Hear(i,room.LocalAuthority?room.Next:room.Next^(1<<(20+i)));
            }
            if(Button(396,96,((room.Next>>(4*i))&15)==15?"Убрать":"На все"))room.Act(IslandRoom.Fill+i);
            if(Button(902,102,"Соло",sound.Solo==i))sound.Listen(i,true);
            if(Button(1014,110,"Без звука",(sound.Muted&(1<<i))!=0 && sound.Solo<0))sound.Listen(i,false);
            for(int j=0;j<4;j++){
                int key=i*4+j; bool on=(room.Next&(1<<key))!=0;
                Rect cell=Cell(key); cell.position+=new Vector2(x,y);
                bool hover=dragRow==i && key==dropTarget;
                Fill(cell,hover?paper:on?colors[i]:open?trackBed:panel);
                if(on){
                    for(int beat=0;beat<8;beat++){
                        float height=8+Mathf.Abs(Mathf.Cos((i+1)*beat+j))*22;
                        Fill(new Rect(cell.x+11+beat*9,cell.center.y-height/2,5,height),ink);
                    }
                }else Label(cell,open?"+":"·",22,hover?ink:secondary);
            }
        }
        Fill(new Rect(x+24,y+474,1100,4),slate);
        Fill(new Rect(x+24,y+474,1100*(float)(sound.Position%16)/16,4),amber);
        string help=sound.Solo>=0?"Соло  /  "+titles[sound.Solo]+"     ·     Нажми «Соло» ещё раз, чтобы вернуться к миксу":
            "Нажми на название, чтобы послушать. Перетащи карточку или партию на свободный такт в той же строке.";
        Rect versions=new Rect(x+24,y+493,210,47);
        Fill(versions,slate);
        if(Label(versions,(room.Host?"История   /   № ":"Версия   № ")+room.Revision,17,paper,room.Host)){
            history=true;page=0;confirmVersion=-1;
        }
        string beatStatus=room.SaveFailed?"Не удалось сохранить черновик. Изменения пока только в памяти.":
            room.FromBackup?"Открыта резервная копия черновика.":
            sound.Paused?"Пауза у тебя    /    P — продолжить":room.Current!=room.Next?"Изменения вступят в начале такта":help;
        if(room.CanManageSongs){
            if(MenuButton(new Rect(x+246,y+493,154,47),"Альбом   "+room.SongTotal+"/6",true)){
                album=true;songAction=0;songTitle=albumMessage="";
            }
        }
        if(MenuButton(new Rect(x+410,y+493,188,47),"Мой бит   ·   16",true))sequencer=true;
        Label(new Rect(x+606,y+493,518,47),beatStatus==help?"Перетащи партию на такт или открой «Мой бит»":beatStatus,15,paper);
    }
}
