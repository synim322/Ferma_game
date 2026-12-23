using UnityEngine;

public partial class Garden {
    TitleLoop intro;
    static readonly Color amber=new(1,.77f,.35f),panel=new(.095f,.316f,.342f),
        trackBed=new(.135f,.406f,.426f),secondary=new(.74f,.91f,.835f),blackout=new(.066f,.18f,.24f);
    readonly string[] titleTracks={"Бочка","Хлопок","Шейкер","Клавиши"};
    readonly float[] levels=new float[2];
    bool adjusting,rhythmOpen;
    void SetRhythm(bool open){
        rhythmOpen=open;
        adjusting=tempoDrag=false;
    }
    void UpdateTitle(){
        intro.Update();
        for(int channel=0;channel<2;channel++){
            AudioListener.GetOutputData(output,channel==1 && AudioSettings.speakerMode!=AudioSpeakerMode.Mono?1:0);
            float peak=0;
            foreach(float sample in output)peak=Mathf.Max(peak,Mathf.Abs(sample));
            levels[channel]=Mathf.Max(Mathf.Sqrt(peak)*1.95f,levels[channel]-Time.unscaledDeltaTime*2);
        }
    }
    void Caption(Rect r,string value,int size,Color color){
        style.alignment=TextAnchor.MiddleLeft;
        Label(r,value,size,color);
        style.alignment=TextAnchor.MiddleCenter;
    }
    bool Hit(Rect r){
        if(orbiting || !GUI.Button(r,GUIContent.none,GUIStyle.none))return false;
        Cue("Button",.14f);
        return true;
    }
    bool Over(Rect r)=>r.Contains(Event.current.mousePosition);
    void Stripe(Rect r,Color color){
        Fill(new Rect(r.x,r.y,4,r.height),color);
    }
    void WaveMark(float x,float y,float scale,Color color){
        for(int j=0;j<7;j++){
            float height=(j switch{0=>8,1=>19,2=>30,3=>14,4=>24,5=>16,_=>7})*scale;
            Fill(new Rect(x+j*5*scale,y-height/2,3*scale,height),color);
        }
    }
    void Triangle(float x,float y,float radius,Color color){
        for(int i=0;i<12;i++){
            float h=radius*(1-i/12f);
            Fill(new Rect(x+i*radius/8,y-h,radius/8+1,2*h),color);
        }
    }
    void Transport(float w){
        float cx=w/2;
        Fill(new Rect(0,0,w,56),panel);
        Fill(new Rect(0,55,w,1),blackout);
        Sakura(37,28,19);
        Caption(new Rect(73,5,205,46),"ISLAND  JAM",18,paper);
        Fill(new Rect(233,12,1,32),trackBed);
        Caption(new Rect(255,5,180,46),pageMode==ScreenMode.Home?"СТАРТ":"МУЗЫКАНТ",13,secondary);
        Rect time=new Rect(cx-109,10,60,36);
        Fill(time,blackout);Label(time,"4 / 4",15,paper);
        Rect play=new Rect(cx-35,9,47,38),stop=new Rect(cx+16,9,46,38);
        Fill(play,Over(play)?paper:intro.Playing?colors[2]:trackBed);
        Color symbol=Over(play)||intro.Playing?ink:paper;
        if(intro.Playing){
            Fill(new Rect(play.x+17,20,5,16),symbol);Fill(new Rect(play.x+26,20,5,16),symbol);
        }else Triangle(play.x+17,28,9,symbol);
        if(Hit(play))intro.Toggle();
        Fill(stop,Over(stop)?secondary:trackBed);Fill(new Rect(stop.x+16,21,14,14),paper);
        if(Hit(stop))intro.Stop();
        Rect counter=new Rect(cx+76,10,136,36);
        Fill(counter,blackout);
        Label(counter,$"{intro.Measure+1:00}  ·  {intro.Step/4+1:00}  ·  {intro.Step%4+1:00}",15,amber);
        Rect volume=new Rect(w-305,11,156,34);
        Label(new Rect(volume.x-76,10,72,36),"ЗВУК",13,secondary);
        var e=Event.current;
        if(e.type==EventType.MouseDown && e.button==0 && Over(volume)){adjusting=true;e.Use();}
        if(adjusting){
            intro.Volume((e.mousePosition.x-volume.x)/volume.width);
            if(e.rawType==EventType.MouseUp)adjusting=false;
        }
        Fill(new Rect(volume.x,26,volume.width,4),blackout);
        Fill(new Rect(volume.x,26,volume.width*intro.Level,4),amber);
        Fill(new Rect(volume.x+volume.width*intro.Level-4,19,8,18),paper);
        for(int row=0;row<2;row++)for(int j=0;j<16;j++)
            Fill(new Rect(w-122+j*6,20+row*10,5,7),levels[row]>j/16f?(j>12?amber:colors[2]):blackout);
    }
    void HomeDeck(float w,float h){
        float y=h-210;
        Fill(new Rect(0,y,w,210),ink);
        Fill(new Rect(10,y+3,w-20,38),panel);
        Caption(new Rect(24,y+2,170,40),"СЕКВЕНСОР",15,paper);
        Caption(new Rect(200,y+2,540,40),"Нажимай на клетки, чтобы менять ритм в меню",15,secondary);
        Rect reset=new Rect(w-152,y+6,127,30);
        Fill(reset,Over(reset)?secondary:trackBed);
        if(Label(reset,"Сбросить",14,Over(reset)?ink:paper,true))intro.Reset();
        float left=201,cell=(w-left-20)/16;
        int cursor=intro.Step;
        for(int j=0;j<16;j++){
            var r=new Rect(left+cell*j,y+45,cell-5,20);
            if(cursor==j && intro.Playing)Fill(new Rect(r.x,r.yMax-3,r.width,3),amber);
            Label(r,(j+1).ToString("00"),12,cursor==j?amber:j%4==0?paper:secondary);
        }
        for(int i=0;i<4;i++){
            float top=y+69+i*33;
            bool muted=intro.Muted(i);
            Color tint=colors[i];
            var channel=new Rect(22,top,168,29);
            Fill(channel,Over(channel)?trackBed:panel);Stripe(channel,muted?secondary:tint);
            Caption(new Rect(36,top,120,29),titleTracks[i],15,muted?secondary:paper);
            Rect mute=new Rect(156,top+4,26,21);Fill(mute,muted?amber:blackout);
            Label(mute,"M",13,muted?ink:secondary);
            if(Hit(channel))intro.Mute(i);
            for(int j=0;j<16;j++){
                Rect pad=new Rect(left+cell*j,top,cell-(j%4==3?9:5),29);
                bool on=intro.On(i,j);
                Color baseColor=j/4%2==0?trackBed:panel;
                Color tone=on?(muted?Color.Lerp(baseColor,tint,.28f):tint):baseColor;
                if(j==cursor && intro.Playing)tone=Color.Lerp(tone,paper,on?.40f:.14f);
                Fill(pad,Over(pad)?Color.Lerp(tone,paper,.4f):tone);
                if(on)Round(new Rect(pad.x+8,pad.y+5,pad.width*.43f,4),new Color(1,1,.85f,.55f),2);
                if(Hit(pad))intro.Flip(i,j);
            }
        }
    }
    void Home(float w,float h){
        float width=w/2-145;
        float x=width-438;
        bool saved=library.saves.Count>0;
        float height=saved?444:336;
        float y=(h-(rhythmOpen?154:0)-height)/2+12;
        Fill(new Rect(x-36,y-12,456,height),ink);
        Sakura(x+350,y+58,35);
        Sakura(x+385,y+32,14);
        Sakura(x+315,y+87,12);
        Caption(new Rect(x,y+5,400,30),(CustomIsland?"ДОМАШНИЙ ОСТРОВ":"СОВМЕСТНАЯ ИГРА")+
            "    ·    "+System.DateTime.Now.ToString("HH:mm"),14,amber);
        var logo=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold,fontSize=54,
            alignment=TextAnchor.MiddleLeft,wordWrap=false,clipping=TextClipping.Overflow};
        var title=new GUIContent("Island Jam");
        while(logo.fontSize>26 && logo.CalcSize(title).x>306)logo.fontSize--;
        logo.normal.textColor=new Color(.025f,.11f,.16f);
        GUI.Label(new Rect(x,y+30,315,86),title,logo);
        logo.normal.textColor=new Color(1,.96f,.78f);
        GUI.Label(new Rect(x,y+26,315,86),title,logo);
        if(saved){
            Rect profileRow=new Rect(x,y+122,383,44);
            Fill(profileRow,blackout);
            Label(profileRow,profile.name+"   /   "+profile.island,16,colors[2]);
            int n=library.saves.Count;
            if(n>1){
                if(MenuButton(new Rect(x,y+122,38,44),"‹"))SelectProfile((selection+n-1)%n);
                if(MenuButton(new Rect(x+345,y+122,38,44),"›"))SelectProfile((selection+1)%n);
            }
        }else Caption(new Rect(x,y+118,400,40),"Вырасти звуки. Собери свой первый бит.",17,secondary);
        bool Action(int index,string title,bool primary=false){
            Rect r=new Rect(x,y+178+index*56,383,48);
            bool hover=Over(r);
            Fill(r,primary?(hover?paper:amber):hover?trackBed:panel);
            Color text=primary?ink:paper;
            if(primary)Triangle(x+20,r.center.y,8,text);
            else Round(new Rect(x+16,r.center.y-6,12,12),hover?amber:colors[2],6);
            Caption(new Rect(x+49,r.y,306,48),title,19,text);
            return Hit(r);
        }
        if(saved && Action(0,"Продолжить",true)){
            if(profile.climate?.Chosen==true)EnterIsland();
            else{Creator(true);BeginLocation();}
            return;
        }
        if(Action(saved?1:0,CustomIsland?"Новая игра":"Новый музыкант",!saved)){Creator(false);return;}
        if(saved && Action(2,"Изменить персонажа")){Creator(true);return;}
        if(Action(saved?3:1,"Выйти"))Application.Quit();
        if(profileError!=null)Caption(new Rect(x,y+height-49,400,30),profileError,14,colors[0]);
        Rect rhythm=new Rect(w-180,rhythmOpen?76:24,156,46);
        Fill(rhythm,Over(rhythm)?panel:ink);
        WaveMark(rhythm.x+17,rhythm.center.y,.75f,amber);
        Caption(new Rect(rhythm.x+55,rhythm.y,100,46),rhythmOpen?"Свернуть":"Ритм",17,paper);
        if(Hit(rhythm))SetRhythm(!rhythmOpen);
    }
}
