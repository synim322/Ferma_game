using UnityEngine;
using System;
public partial class Garden {
    public Transform desk,plot,plant,pet;
    public Transform[] lamps,meters,grass;
    bool inventory;
    float answer,arm=7;
    Vector3 focus,velocity;
    Quaternion aim=Quaternion.Euler(27,0,0);
    readonly Vector3[] last=new Vector3[2];
    readonly float[] stride=new float[2];
    readonly string[] sources={"Цветок","Гриб","Ручей","Дерево","Колокольчики"};
    Vector3 Avoid(Vector3 p){
        foreach(var s in new[]{plot,pet}){
            Vector3 diff=p-s.position;
            if(diff.magnitude<.88f)p=s.position+diff.normalized*.88f;
        }
        var d=p-desk.position;
        if(Mathf.Abs(d.x)<2.13f && Mathf.Abs(d.z)<.84f){
            if(2.13f-Mathf.Abs(d.x)<.84f-Mathf.Abs(d.z))p.x=desk.position.x+Mathf.Sign(d.x)*2.13f;
            else p.z=desk.position.z+Mathf.Sign(d.z)*.84f;
        }
        return p;
    }
    void Walk(int i,bool dance,float pulse){
        var t=heroes[i];
        float step=Vector3.Distance(last[i],t.position);
        last[i]=t.position;
        float moving=Mathf.Clamp01(step/Mathf.Max(.001f,Time.deltaTime)/3.2f);
        stride[i]+=step*3.4f;
        float swing=moving*Mathf.Sin(stride[i]);
        for(int s=0;s<2;s++){
            float side=s==0?-1:1;
            var shoe=t.Find("Shoe"+s);var hand=t.Find("Hand"+s);
            shoe.localPosition=new Vector3(.17f*side,.15f+.17f*Mathf.Max(0,swing*side),.05f+swing*side*.24f);
            hand.localPosition=new Vector3(side*(dance?.48f:.36f),dance?.87f+.22f*pulse:.58f,-side*swing*.26f);
            hand.localRotation=Quaternion.Euler(-side*swing*54,0,dance?side*48:0);
        }
        t.localScale=new Vector3(1,1+Mathf.Abs(swing)*.06f+pulse*(dance?.17f:.018f),1);
    }
    void SpringUpdate(Transform me,float pulse){
        Walk(0,(room.Host?mood:room.OtherMood)>0,pulse);
        Walk(1,(room.Host?room.OtherMood:mood)>0,pulse);
        void Check(Transform t,int id,float range){
            float d=Vector3.Distance(me.position,t.position);
            if(d<range && (near<0 || d<Vector3.Distance(me.position,spots[near].position)))near=id;
        }
        // Only compare against the original four when the regions overlap.
        Check(plot,4,1.8f);
        if(Vector3.Distance(me.position,desk.position)<2.3f)near=5;
        if(Vector3.Distance(me.position,pet.position)<1.86f)near=6;
        int bar=IslandRoom.Tick%4;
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
        plant.gameObject.SetActive(room.ReadyAt>0);
        plant.localScale=Vector3.one*(.15f+.85f*Mathf.Clamp01(1-room.Remaining/24f))*(1+.08f*pulse);
        answer-=Time.deltaTime;
        var pos=pet.position;pos.y=(active?.24f:0)*pulse+(answer>0?.25f:0)*Mathf.Abs(Mathf.Sin(Time.time*8));pet.position=pos;
        Vector3 towards=me.position-pos;towards.y=0;
        if(towards.sqrMagnitude>.01f)pet.rotation=Quaternion.Slerp(pet.rotation,Quaternion.LookRotation(-towards),Time.deltaTime*6);
    }
    string Prompt(){
        if(near>=7)return "E   "+Track[near-7]+(((room.Collected&(32<<(near-7)))==0)?"   /   Собрать":"   /   Послушать");
        if(near==4)return room.ReadyAt==0?"E    Посадить колокольчики":room.Remaining>0?"До цветения   ·   "+room.Remaining+" с":"E    Собрать партию колокольчиков";
        if(near==5)return "E    Студия у воды    /    Открыть пульт";
        if(near==6)return "E    Моти    /    Сыграть вместе";
        return near<0?"WASD   Идти     Shift   Бежать     ПКМ   Камера     E   Действие     I   Звуки":
            "E    "+(((room.Collected>>near)&1)==0?"Собрать":"Послушать")+"    ·    "+titles[near];
    }
    void Interact(){
        if(near>=7)Discover(near-7);
        else if(near<4)Collect();
        else if(near==4){
            if(room.ReadyAt==0)room.Act(IslandRoom.Sow);
            else if(room.Remaining==0){ room.Act(IslandRoom.Harvest); sound.Hear(4,room.Next); }
        }else if(near==5)studio=true;
        else {answer=2.5f; mood=2.5f; sound.Hear(4,1<<24,IslandRoom.Tick%4);}
    }
    void TapeDeck(float width){
        float x=width/2-304;
        Fill(new Rect(x,26,608,64),ink);
        for(int i=0;i<2;i++){
            float left=x+304*i;
            bool occupied=room.Tapes[i]>=0;
            Rect save=new Rect(left+8,34,168,48), swap=new Rect(left+180,34,116,48);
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
        Label(new Rect(x,y+13,700,50),"Звуки острова    /    I — закрыть",24,paper);
        for(int i=0;i<5;i++){
            var r=new Rect(x+24,y+75+i*65,652,53);
            bool open=(room.Collected&(1<<i))!=0;
            Fill(r,open?colors[i]:new Color(.23f,.25f,.37f));
            string hint=i==4?"Посади цветок на грядке за грибом":"Найди на острове  /  "+sources[i];
            if(Label(r,open?titles[i]+"      ·      "+variants[i*2]+"   /   "+variants[i*2+1]:hint,19,open?ink:paper,open))sound.Hear(i,room.Next);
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
