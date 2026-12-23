using UnityEngine;
using System;
public partial class Garden {
    public Transform desk,plot,plant,pet;
    public Transform[] lamps,meters,grass;
    bool inventory;
    float answer,arm=7;
    Vector3 focus,velocity;
    Quaternion aim=Quaternion.Euler(27,0,0);
    readonly Vector3[] last=new Vector3[AvatarSlots];
    readonly float[] stride=new float[AvatarSlots];
    readonly string[] sources={"Цветок","Гриб","Ручей","Дерево","Колокольчики"};
    Vector3 Avoid(Vector3 p){
        if(!room.LegacyGarden)return p;
        p=Outside(p,plot.position,.88f);
        p=Outside(p,pet.position,.88f);
        var d=p-desk.position;
        if(Mathf.Abs(d.x)<2.13f && Mathf.Abs(d.z)<.84f){
            if(2.13f-Mathf.Abs(d.x)<.84f-Mathf.Abs(d.z))p.x=desk.position.x+Mathf.Sign(d.x)*2.13f;
            else p.z=desk.position.z+Mathf.Sign(d.z)*.84f;
        }
        return p;
    }
    readonly Animation[] performers=new Animation[AvatarSlots];
    readonly string[] currentClip=new string[AvatarSlots];
    void DressPlayers(){
        System.Array.Resize(ref heroes,AvatarSlots);
        for(int i=0;i<2;i++)DressPlayer(i);
    }
    void DressPlayer(int i){
        var prefab=Resources.Load<GameObject>("Musician");
        var clips=Resources.LoadAll<AnimationClip>("Musician");
        var root=heroes[i];
        foreach(Transform piece in root)piece.gameObject.SetActive(false);
        var model=Instantiate(prefab,root,false);
        outfits[i]=new Wardrobe(model);
        Wear(i,i);
        var animation=performers[i]=model.GetComponent<Animation>() ?? model.AddComponent<Animation>();
        animation.playAutomatically=false;
        animation.cullingType=AnimationCullingType.AlwaysAnimate;
        foreach(var clip in clips){
            if(clip.name.StartsWith("__"))continue;
            if(!animation.GetClip(clip.name))animation.AddClip(clip,clip.name);
            animation[clip.name].wrapMode=WrapMode.Loop;
        }
        last[i]=root.position;
        animation.Play("Idle");
    }
    void Walk(int i,bool dance){
        var actor=heroes[i];
        float speed=Vector3.Distance(last[i],actor.position)/Mathf.Max(.001f,Time.deltaTime);
        last[i]=actor.position;
        if(!actor.gameObject.activeInHierarchy){currentClip[i]=null;stride[i]=0;return;}
        stride[i]=Mathf.Lerp(stride[i],Mathf.Min(7,speed),1-Mathf.Exp(-16*Time.deltaTime));
        float pace=stride[i];
        string clip=pace>4.65f?"Run":pace>.35f?"Walk":dance?"Dance":"Idle";
        var anim=performers[i];
        if(currentClip[i]!=clip){
            anim.CrossFade(clip,.13f);
            currentClip[i]=clip;
            if(clip=="Dance")anim[clip].normalizedTime=(float)((sound.Position%2)/2);
        }
        anim[clip].speed=clip=="Walk"?Mathf.Clamp(pace/1.6f,.8f,2.4f):
            clip=="Run"?Mathf.Clamp(pace/2.95f,1.3f,2.35f):clip=="Dance"?anim[clip].length*room.Tempo/120f:1;
    }
    void SpringUpdate(Transform me,float pulse){
        Walk(0,(room.Host?mood:room.OtherMood)>0);
        Walk(1,(room.Host?room.OtherMood:mood)>0);
        void Check(Transform t,int id,float range){
            float d=Vector3.Distance(me.position,t.position);
            if(d<range && (near<0 || d<Vector3.Distance(me.position,spots[near].position)))near=id;
        }
        // Only compare against the original four when the regions overlap.
        if(room.LegacyGarden)Check(plot,4,1.8f);
        if(room.LegacyGarden && Vector3.Distance(me.position,desk.position)<2.3f)near=5;
        if(room.LegacyGarden && Vector3.Distance(me.position,pet.position)<1.86f)near=6;
        int bar=sound.BarIndex;
        bool active=(room.Current&0x6000000)!=0 && sound.Solo<0;
        for(int i=0;i<5;i++){
            bool plays=(room.Current&(1<<(4*i+bar)))!=0 && (sound.Solo>=0?sound.Solo==i:(sound.Muted&(1<<i))==0);
            active|=plays;
            float kick=plays?pulse:0;
            if(i<4)spots[i].localScale=new Vector3(1,1+kick*.17f,1);
            lamps[i].localScale=new Vector3(.43f,.57f,.43f)*(1+kick*.48f);
            for(int j=0;j<2;j++)
                meters[2*i+j].localScale=new Vector3(.075f,.045f+(plays?.13f+kick*(.23f+.16f*j):0),.03f);
        }
        foreach(var g in grass){
            var delta=g.position-me.position;
            float press=Mathf.Clamp01(1-delta.magnitude);
            g.localRotation=Quaternion.Euler(press*delta.z*115,0,Mathf.Sin(Time.time*1.7f+g.position.x)*11-press*delta.x*115);
            g.localScale=new Vector3(1,1-press*.7f+(active?.3f*pulse:0),1);
        }
        UpdateBeds(pulse);
        answer-=Time.deltaTime;
        var pos=pet.position;pos.y=(active?.24f:0)*pulse+(answer>0?.25f:0)*Mathf.Abs(Mathf.Sin(Time.time*8));pet.position=pos;
        Vector3 towards=me.position-pos;towards.y=0;
        if(towards.sqrMagnitude>.01f)pet.rotation=Quaternion.Slerp(pet.rotation,Quaternion.LookRotation(-towards),Time.deltaTime*6);
    }
    string Prompt(){
        if(near>=7)return "E   "+Track[near-7]+(((room.Collected&(32<<(near-7)))==0)?"   /   Собрать":"   /   Послушать");
        if(IslandRoom.IsBed(near))return CropHint(near);
        if(near==5)return "E    Студия у воды    /    Открыть пульт";
        if(near==6)return "E    Моти    /    Сыграть вместе";
        return near<0?null:
            "E    "+(((room.Collected>>near)&1)==0?"Собрать":"Послушать")+"    ·    "+titles[near];
    }
    void Interact(){
        if(IslandRoom.IsBed(near))Tend(near);
        else if(near>=7)Discover(near-7);
        else if(near==2)Collect();
        else if(near==5)studio=true;
        else {answer=2.5f; mood=2.5f; sound.Hear(4,1<<24,sound.BarIndex);}
    }
    void TapeDeck(float width){
        float x=width/2-574;
        Fill(new Rect(x,0,608,64),ink);
        for(int i=0;i<2;i++){
            float left=x+304*i;
            bool occupied=room.Tapes[i]>=0;
            Rect save=new Rect(left+8,10,168,44), swap=new Rect(left+180,10,116,44);
            Fill(save,colors[i+2]);
            bool confirm=confirmTape==i && Time.unscaledTime<confirmUntil;
            if(Label(save,confirm?"Перезаписать?":(i==0?"A":"B")+"   /   Записать",17,ink,true)){
                if(occupied && !confirm){confirmTape=i;confirmUntil=Time.unscaledTime+3;}
                else{room.Act(IslandRoom.Store+i);confirmTape=-1;}
            }
            Fill(swap,occupied?paper:ink);
            if(Label(swap,occupied?"Обменять":"Пусто",16,occupied?ink:paper,occupied)){
                room.Act(IslandRoom.Swap+i);confirmTape=-1;
            }
        }
    }
    void Collection(float w,float h){
        float x=w/2-350,y=h/2-255;
        Fill(new Rect(x,y,700,565),ink);
        if(MenuButton(new Rect(x+24,y+12,315,48),"Партии",!libraryPads))libraryPads=false;
        if(MenuButton(new Rect(x+353,y+12,323,48),"Коллекция   /   "+IslandRoom.PadCount+" звуков",libraryPads))libraryPads=true;
        if(libraryPads){Pads(x,y);return;}
        for(int i=0;i<5;i++){
            var r=new Rect(x+24,y+75+i*65,652,53);
            bool open=(room.Collected&(1<<i))!=0;
            Fill(r,panel);Stripe(r,open?colors[i]:trackBed);
            string hint=IslandRoom.IsBed(i)?"Посади и полей   /   "+sources[i]:"Найди на острове  /  "+sources[i];
            if(open)WaveMark(r.x+18,r.center.y,.85f,colors[i]);
            if(Label(r,open?titles[i]+"      ·      "+variants[i*2]+"   /   "+variants[i*2+1]:hint,18,open?paper:secondary,open))sound.Hear(i,room.Next);
        }
        for(int i=0;i<2;i++){
            float top=y+399+i*56;
            var card=new Rect(x+24,top,410,49);var control=new Rect(x+444,top,232,49);
            bool open=(room.Collected&(32<<i))!=0, on=(room.Next&(1<<(25+i)))!=0;
            Fill(card,open?colors[i==0?3:1]:new Color(.23f,.25f,.37f));
            if(Label(card,CoastName[i]+"   /   "+Track[i],17,open?ink:paper,open))sound.Hear(5+i,0);
            Fill(control,on?colors[4]:paper);
            if(Label(control,open?(on?"Убрать из бита":"Добавить на 4 такта"):"Показать путь",16,ink,true)){
                if(open) room.Act(IslandRoom.Layer+i);
                else {marker=i;inventory=false;}
            }
        }
        Label(new Rect(x,y+513,700,40),"Нажми на открытый звук для прослушивания. Tab — открыть бит.",16,paper);
    }
}
