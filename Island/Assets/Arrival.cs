using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[Serializable]
public class JamProfile {
    public string name="Пико",island="Сакура",id="";
    public int look,tempo=IslandRoom.DefaultTempo;
    public bool recorder;
    public int[] furnishings;
    public Verse verse;
    public string artist,waveServer;
    public WaveLibrary wave;
    public IslandClimate climate;
    public Vector3 position=new(-.4f,0,-3);
}
[Serializable]
public class JamProfiles {
    public List<JamProfile> saves=new();
    public static JamProfiles Read(string path){
        if(!File.Exists(path))return new JamProfiles();
        var library=JsonUtility.FromJson<JamProfiles>(File.ReadAllText(path));
        if(library?.saves==null || library.saves.Exists(p=>p==null || p.look<0 ||
           string.IsNullOrWhiteSpace(p.name) || string.IsNullOrWhiteSpace(p.island) ||
           (p.id!="" && !Guid.TryParseExact(p.id,"N",out _))))throw new InvalidDataException("Profile");
        return library;
    }
    public void Write(string path){
        File.WriteAllText(path+".tmp",JsonUtility.ToJson(this));
        if(File.Exists(path))File.Replace(path+".tmp",path,path+".bak");
        else File.Move(path+".tmp",path);
    }
}
public partial class Garden {
    enum ScreenMode { Play, Home, Create, Welcome }
    ScreenMode pageMode;
    JamProfiles library;
    JamProfile profile;
    string profileFile,profileError;
    bool dedicated,editing,profileBlocked;
    int selection,category;
    float turn=158,nextCheckpoint;
    Vector3 checkpoint;
    int MySlot=>room.Host?0:1;
    bool CustomIsland=>room.LocalAuthority && !dedicated;
    bool InMenu=>pageMode==ScreenMode.Home || pageMode==ScreenMode.Create;
    void OpenHome(){
        StopForecast();HideStand();ResetSky();
        locationStep=false;
        DisconnectWave();
        CloseWaveSession();
        room.LeaveStudio();
        ReleaseVocals();
        StopEffects();
        theme.Stop();surf.Stop();breeze.Stop();theme.volume=surf.volume=breeze.volume=0;
        sound.LeaveIsland();
        if(!arrivalTest && !studioTest){
            string slot=(dedicated?"duo":"home")+MySlot;
            if(!dedicated && int.TryParse(Environment.GetEnvironmentVariable("ISLAND_PLAYER"),out int player) && player>0)
                slot="player"+player;
            profileFile=Path.Combine(Application.persistentDataPath,slot+".profiles.json");
        }
        try{library=JamProfiles.Read(profileFile);}
        catch(Exception e){
            Debug.LogWarning(e.Message);
            try{
                if(!File.Exists(profileFile+".bak"))throw new InvalidDataException();
                library=JamProfiles.Read(profileFile+".bak");
                File.Copy(profileFile,profileFile+"."+Guid.NewGuid()+".broken");
                File.Copy(profileFile+".bak",profileFile,true);
                profileError="Загружена резервная копия профилей";
            }catch(Exception){
                profileBlocked=true;profileError="Профили повреждены. Запись отключена.";
                library=new JamProfiles();
            }
        }
        if(library.saves.Count==0 && CustomIsland && (arrivalTest || Path.GetFileName(profileFile)=="home0.profiles.json") &&
            (room.Revision>0 || room.Collected!=0 || room.Next!=0))
            library.saves.Add(new JamProfile{island="Остров 0.7",recorder=true});
        intro??=new TitleLoop(gameObject);
        if(!intro.Playing)intro.Toggle();
        heroes[1-MySlot].gameObject.SetActive(false);
        pageMode=ScreenMode.Home;
        SelectProfile(0);
    }
    void SelectProfile(int index){
        selection=index;
        profile=library.saves.Count==0?new JamProfile{look=MySlot}:library.saves[index];
        intro.SetTempo(room.LocalAuthority || !room.Connected?profile.tempo:room.RequestedTempo);
        menuOverride=false;
        Wear(MySlot,profile.look);
    }
    void Creator(bool edit){
        locationStep=false;
        SetRhythm(false);
        editing=edit;
        profile=edit?JsonUtility.FromJson<JamProfile>(JsonUtility.ToJson(profile)):
            new JamProfile{look=MySlot,island=CustomIsland?"Сакура":"Общий остров",
                id=CustomIsland?Guid.NewGuid().ToString("N"):"",position=new Vector3(MySlot==0?-.4f:1,0,-3)};
        category=0;turn=158;
        Wear(MySlot,profile.look);
        pageMode=ScreenMode.Create;
    }
    void Checkpoint(bool force){
        if(test || Visiting || profile==null || profileBlocked || room.Server || InMenu)return;
        Vector3 p=IslandFloor(insideCabin?doorPosition:heroes[MySlot].position);
        if(!force && (Time.unscaledTime<nextCheckpoint || (p-checkpoint).sqrMagnitude<.01f))return;
        profile.position=p;
        profile.tempo=room.RequestedTempo;
        nextCheckpoint=Time.unscaledTime+4;
        try{library.Write(profileFile);checkpoint=p;profileError=null;}
        catch(Exception e){Debug.LogWarning(e.Message);profileError="Профиль не сохранён. Проверь доступ к папке.";}
    }
    void EnterIsland(){
        profile.wave??=new WaveLibrary();
        profile.wave.Restore();
        HideStand();
        heldTool=-1;bagTab=benchPage=jobPage=shopPage=decorPage=boxDecorPage=0;
        intro.Stop();SetRhythm(false);taps=0;
        profile.name=profile.name.Trim();profile.island=profile.island.Trim();
        if(pageMode==ScreenMode.Home || editing)library.saves.RemoveAt(selection);
        library.saves.Insert(0,profile);
        if(CustomIsland && Guid.TryParseExact(profile.id,"N",out var id))room.OpenIsland(id);
        else if(CustomIsland)room.OpenOriginalIsland();
        if(CustomIsland && (menuOverride || (pageMode==ScreenMode.Create && !editing)))room.StartSolo(intro.Tempo);
        UpdateScenery();UpdateBeds(0);
        var me=heroes[MySlot];
        me.position=IslandFloor(profile.position);me.rotation=Quaternion.identity;
        last[MySlot]=me.position;focus=me.position+Vector3.up*1.14f;
        room.Look=profile.look;
        if(!Guid.TryParseExact(profile.artist,"N",out _))profile.artist=Guid.NewGuid().ToString("N");
        ResumeWaveNetwork();
        LoadVerse(profile.verse);
        view.fieldOfView=54;
        lastBiome=-1;
        pageMode=profile.recorder?ScreenMode.Play:ScreenMode.Welcome;
        Checkpoint(true);
        if(Event.current!=null)GUI.FocusControl(null);
    }
    void TakeRecorder(){
        Cue("Unlock",.22f);
        profile.recorder=true;pageMode=ScreenMode.Play;
        notice="Диктофон получен";messageTime=Time.time+2;
        Checkpoint(true);
    }
    void PreviewCamera(){
        var hero=heroes[MySlot];
        hero.position=new Vector3(0,.01f,-3.6f);
        hero.rotation=Quaternion.Euler(0,turn,0);
        view.fieldOfView=35;
        float half=Screen.height*.5f;
        float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
        bool home=pageMode==ScreenMode.Home;
        float shift=(home?(Screen.width/scale*.5f-145)*.5f:303)*scale/half;
        float range=home?6.75f:5.45f;
        float extent=range*Mathf.Tan(17.5f*Mathf.Deg2Rad);
        view.transform.rotation=Quaternion.Euler(9,0,0);
        var target=hero.position+Vector3.up*1.08f;
        view.transform.position=target-view.transform.forward*range-Vector3.right*(shift*extent)
            -view.transform.up*((home?(rhythmOpen?77:0):-24)*scale/half*extent);
    }
    bool MenuButton(Rect r,string value,bool main=false,bool enabled=true){
        Color bg=main?amber:trackBed;
        if(enabled && Over(r))bg=main?paper:Color.Lerp(trackBed,paper,.18f);
        Fill(r,enabled?bg:blackout);
        if(!main && enabled && Over(r))Stripe(r,amber);
        return Label(r,value,17,enabled?(main?ink:paper):secondary,enabled);
    }
    void Menu(float w,float h){
        float x=w*.5f-610,y=h*.5f-289;
        Color deep=ink;
        if(pageMode==ScreenMode.Welcome){
            Rect card=new Rect(w/2-332,h/2-130,664,260);
            Fill(card,deep);
            Label(new Rect(card.x,card.y+19,664,46),profile.island,30,colors[4]);
            Label(new Rect(card.x,card.y+77,664,34),"Привет, "+profile.name+"! Добро пожаловать на остров.",20,paper);
            Label(new Rect(card.x,card.y+112,664,32),"WASD — идти     ПКМ — обзор     Удерживай E для записи",18,paper);
            if(MenuButton(new Rect(w/2-175,card.y+171,350,56),"Взять диктофон",true))TakeRecorder();
            return;
        }
        if(pageMode==ScreenMode.Home){
            Home(w,h);
            if(pageMode==ScreenMode.Home && rhythmOpen){
                Transport(w);
                TempoControl(new Rect(w/2-297,10,TempoWidth,36));
                HomeDeck(w,h);
            }
            return;
        }
        if(locationStep){LocationCard(x,y);return;}
        const float width=685;
        Fill(new Rect(x,y,width,632),deep);
        Sakura(x+width-59,y+62,31);
        Caption(new Rect(x+32,y+18,620,27),editing?"ПРОФИЛЬ    /    РЕДАКТИРОВАНИЕ":"НОВАЯ ИГРА    /    ПРОФИЛЬ",14,amber);
        Caption(new Rect(x+32,y+50,620,57),editing?"Измени образ":"Создай музыканта",34,paper);
        Label(new Rect(x+32,y+118,288,26),"Имя",16,colors[2]);
        Label(new Rect(x+345,y+118,308,26),"Остров",16,colors[2]);
        profile.name=NameBox(new Rect(x+32,y+150,288,44),profile.name,14);
        if(CustomIsland)profile.island=NameBox(new Rect(x+345,y+150,308,44),profile.island,16);
        else Label(new Rect(x+345,y+150,308,44),profile.island,19,paper);
        string[] tabs={"Лицо","Одежда","Аксессуары"};
        for(int i=0;i<3;i++)if(MenuButton(new Rect(x+32+i*210,y+212,201,45),tabs[i],category==i))category=i;
        int[][] groups={new[]{1,2,3,4,5,6},new[]{9,0,10,11},new[]{7,8,12}};
        int row=0;
        foreach(int field in groups[category]){
            float top=y+271+row++*45;
            Fill(new Rect(x+32,top,605,39),panel);
            Stripe(new Rect(x+32,top,605,39),colors[field%5]);
            Caption(new Rect(x+52,top,199,39),options[field],17,paper);
            int n=Choice(profile.look,field);
            string value=field==10 && n==0?"Джинсы":(choices[field]??choices[0])[n];
            Label(new Rect(x+311,top,268,39),value,18,paper);
            int d=MenuButton(new Rect(x+258,top,50,38),"‹")?-1:MenuButton(new Rect(x+587,top,50,38),"›")?1:0;
            if(d!=0){profile.look=Cycle(profile.look,field,d);Wear(MySlot,profile.look);}
        }
        if(MenuButton(new Rect(x+32,y+557,167,52),"Назад")){SelectProfile(selection);pageMode=ScreenMode.Home;}
        if(MenuButton(new Rect(x+215,y+557,438,52),"Далее   ·   Страна и время",true,
            !string.IsNullOrWhiteSpace(profile.name) && !string.IsNullOrWhiteSpace(profile.island)))BeginLocation();
        if(MenuButton(new Rect(w/2+153,y+550,136,51),"‹    Влево"))turn+=35;
        if(MenuButton(new Rect(w/2+305,y+550,136,51),"Вправо    ›"))turn-=35;
    }
}
