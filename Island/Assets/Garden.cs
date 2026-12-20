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
    Color ink=new Color(.095f,.105f,.205f), paper=new Color(1,.964f,.88f);
    Color[] colors={new(1,.53f,.52f),new(.81f,.65f,1),new(.39f,.88f,.88f),new(1,.79f,.38f),new(.62f,.93f,.58f)};
    void Start(){
        Application.runInBackground=true; Application.targetFrameRate=60;
        test=Array.Exists(Environment.GetCommandLineArgs(),s=>s=="-jamtest");
        OpenCoasts();
        room=new IslandRoom(test); sound=new GardenSound(gameObject);
        if(!room.Host) heroes[1].position=new Vector3(1,0,-3);
        focus=heroes[room.Host?0:1].position+Vector3.up*1.14f;
        SetupOrbit();
        if(test) Debug.Log("CLIENT host="+room.Host);
    }
    void OnDestroy(){EndOrbit();EndCameraTest();room?.Dispose();foreach(var mat in swatches.Values)Destroy(mat);}
    void Update(){
        var k=Keyboard.current;
        var me=heroes[room.Host?0:1]; var friend=heroes[room.Host?1:0];
        if(k!=null && k.tabKey.wasPressedThisFrame){studio=!studio;inventory=false;map=false;}
        if(k!=null && k.iKey.wasPressedThisFrame){inventory=!inventory;studio=false;map=false;}
        if(k!=null && k.escapeKey.wasPressedThisFrame){studio=false;inventory=false;map=false;}
        if(k!=null && k.mKey.wasPressedThisFrame){map=!map;studio=false;inventory=false;}
        ReadOrbit(me,k);
        if(!studio && !inventory && !map && k!=null){
            Vector3 input=new Vector3((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),0,(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0));
            Vector3 dir=Quaternion.Euler(0,yaw,0)*input.normalized;
            Vector3 p=me.position+dir*Time.deltaTime*(k.leftShiftKey.isPressed?6f:3.3f);
            foreach(var s in spots) if((p-s.position).magnitude<.78f) p=s.position+(p-s.position).normalized*.78f;
            me.position=CoastMove(Avoid(p));
            if(dir.sqrMagnitude>.1f) me.rotation=Quaternion.RotateTowards(me.rotation,Quaternion.LookRotation(dir),Time.deltaTime*620);
            if(k.spaceKey.wasPressedThisFrame) mood=2;
        }
        if(test){
            var destination=Centre(room.Host?0:1)+Vector3.back*(Time.time<3.6f?3:1.55f);
            me.position=CoastMove(Vector3.MoveTowards(me.position,destination,6*Time.deltaTime));
        }
        mood-=Time.deltaTime;
        room.Update(me.position,mood>0?1:0);
        friend.gameObject.SetActive(room.Together);
        Vector3 diff=room.Other-friend.position;
        if(diff.magnitude>.04f) friend.rotation=Quaternion.LookRotation(diff);
        friend.position=Vector3.Lerp(friend.position,room.Other,Time.deltaTime*15);
        double beat=IslandRoom.Now/.625;
        float pulse=Mathf.Pow(1-(float)(beat%1),3);
        me.localScale=new Vector3(1,1+pulse*(mood>0?.25f:.04f),1);
        friend.localScale=new Vector3(1,1+pulse*(room.OtherMood>0?.25f:.04f),1);
        near=-1; float best=2.55f;
        for(int i=0;i<4;i++){
            float d=Vector3.Distance(me.position,spots[i].position);
            if(d<best){ best=d; near=i; }
            spots[i].localScale=new Vector3(1,1+pulse*.09f,1);
        }
        if(desk){SpringUpdate(me,pulse);CoastTick(me.position,pulse);}
        if(!studio && !inventory && !map && near>=0 && k!=null && k.eKey.wasPressedThisFrame) Interact();
        sound.Update(room);
        if(test){
            if(!acted && room.Together && Time.time>1){
                int row=room.Host?0:1;
                if((room.Collected&(1<<row))==0) room.Act(IslandRoom.Collect+row);
                else {
                    if(row==1) {room.Act(IslandRoom.Style+1); room.Act(IslandRoom.Fill+1);}
                    else {room.Act(0); room.Act(IslandRoom.Sow);}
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
                if(IslandRoom.Tick%4!=0){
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
    void CaptureCamera(){
        var target=RenderTexture.GetTemporary(960,540,24);
        var old=RenderTexture.active;
        var image=new Texture2D(960,540,TextureFormat.RGB24,false);
        try{
            view.targetTexture=target;
            view.Render();
            RenderTexture.active=target;
            image.ReadPixels(new Rect(0,0,960,540),0,0);
            image.Apply();
            System.IO.File.WriteAllBytes(Application.dataPath+"/../../check"+room.Host+".png",image.EncodeToPNG());
        }finally{
            view.targetTexture=null; RenderTexture.active=old;
            RenderTexture.ReleaseTemporary(target); Destroy(image);
        }
    }
    void Collect(){ if((room.Collected&(1<<near))==0) room.Act(IslandRoom.Collect+near); sound.Hear(near,room.Next); }
    void Fill(Rect r,Color color){GUI.color=color; GUI.DrawTexture(r,Texture2D.whiteTexture); GUI.color=Color.white;}
    GUIStyle style;
    bool Label(Rect r,string value,int size,Color c,bool button=false){
        style.fontSize=size; style.normal.textColor=c;
        GUI.Label(r,value,style);
        return button && !orbiting && GUI.Button(r,GUIContent.none,GUIStyle.none);
    }
    void OnGUI(){
        if(room==null)return;
        style??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
        float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        float w=Screen.width/scale,h=Screen.height/scale;
        Rect top=new Rect(28,26,310,64);
        Fill(top,ink);Label(top,"Остров звука    /    "+(room.Together?"Вдвоём":room.Host?"1 игрок":"Ждём хоста"),20,paper);
        Rect toggle=new Rect(w-288,26,260,64);
        Fill(toggle,paper);if(Label(toggle,studio?"Закрыть   ·   Tab":"Открыть бит   ·   Tab",20,ink,true)){ studio=!studio;inventory=false;map=false; }
        var player=heroes[room.Host?0:1].position;
        if(map){MapPanel(w,h,player);return;}
        if(inventory){Collection(w,h);return;}
        if(!studio){
            for(int i=0;i<4;i++){
                if(Vector3.Distance(player,spots[i].position)>10) continue;
                var pos=view.WorldToScreenPoint(spots[i].position+Vector3.up*2.15f);
                if(pos.z<=0)continue;
                Rect tag=new Rect(pos.x/scale-100,h-pos.y/scale,200,34);
                if(tag.y<95 || tag.y>h-100)continue;
                Fill(tag,colors[i]); Label(tag,titles[i],16,ink);
            }
            Rect library=new Rect(350,26,197,64);
            Fill(library,colors[4]);
            if(Label(library,"Мои звуки    I",19,ink,true))inventory=true;
            if(desk){
                string status=room.ReadyAt>0?(room.Remaining>0?"Рост   ·   "+room.Remaining+" с":"Урожай готов"):"Грядка за цветком";
                var badge=new Rect(559,26,246,64);Fill(badge,ink);Label(badge,status,18,paper);
            }
            Route(w,player);
            Rect cameraGuide=new Rect((w-680)/2,h-129,680,38);
            Fill(cameraGuide,new Color(.07f,.09f,.18f,.87f));
            Label(cameraGuide,orbiting?"Обзор    /    Отпусти ПКМ для курсора":"Зажми ПКМ   Обзор       Колесо   Масштаб       R   За спину",17,paper);
            Rect hint=new Rect((w-810)/2,h-86,810,54);Fill(hint,ink);
            Label(hint,Prompt(),19,paper);
            return;
        }
        float x=w/2-574,y=h/2-254;
        if(near==5) TapeDeck(w);
        Fill(new Rect(x,y,1148,573),ink);
        Color slate=new Color(.2f,.22f,.34f);
        Label(new Rect(x+24,y+10,420,48),"96 BPM     /     4 такта",23,paper);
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
            if(IslandRoom.Tick%4==j) Fill(head,paper);
            Label(head,"Такт "+(j+1),17,IslandRoom.Tick%4==j?ink:paper);
        }
        for(int i=0;i<5;i++){
            bool open=(room.Collected&(1<<i))!=0;
            Rect card=new Rect(x+24,y+111+i*70,210,64);
            Fill(card,open?colors[i]:new Color(.31f,.32f,.45f));
            if(Label(card,open?titles[i]:"Найди: "+titles[i].Split('/')[0],17,open?ink:paper,open))sound.Hear(i,room.Next);
            bool Button(float left,float width,string text,bool selected=false){
                Rect r=new Rect(x+left,card.y,width,64);
                Fill(r,selected?colors[i]:slate);
                return Label(r,open?text:"–",17,selected?ink:paper,open);
            }
            if(Button(246,140,variants[i*2+(IslandRoom.Voice(room.Next,i)>=5?1:0)])){
                room.Act(IslandRoom.Style+i);
                sound.Hear(i,room.Host?room.Next:room.Next^(1<<(20+i)));
            }
            if(Button(396,96,((room.Next>>(4*i))&15)==15?"Убрать":"На все"))room.Act(IslandRoom.Fill+i);
            if(Button(902,102,"Соло",sound.Solo==i))sound.Listen(i,true);
            if(Button(1014,110,"Без звука",(sound.Muted&(1<<i))!=0 && sound.Solo<0))sound.Listen(i,false);
            for(int j=0;j<4;j++){
                Rect cell=new Rect(x+502+j*99,card.y,90,62);
                int key=i*4+j; bool on=(room.Next&(1<<key))!=0;
                Fill(cell,on?colors[i]:new Color(.2f,.22f,.34f));
                if(Label(cell,on?"●":open?"+":"·",24,on?ink:paper,open))room.Act(key);
            }
        }
        Fill(new Rect(x+24,y+474,1100,4),slate);
        Fill(new Rect(x+24,y+474,1100*(float)(IslandRoom.Now%10)/10,4),colors[2]);
        string help=sound.Solo>=0?"Соло  /  "+titles[sound.Solo]+"     ·     Нажми «Соло» ещё раз, чтобы вернуться к миксу":
            (room.Next&0x60fffff)==0?"Выбери «На все», чтобы заполнить дорожку, или нажми на отдельный такт.":
            "Нажми на название, чтобы услышать партию. Стили и такты общие для двух игроков.";
        Label(new Rect(x,y+493,1148,47),room.Current!=room.Next?"Изменения вступят в начале такта":help,17,paper);
    }
}
