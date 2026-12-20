using UnityEngine;
using System.Collections.Generic;

public partial class Garden {
    static readonly string[] CoastName={"Пальмовый берег","Кристальная роща"};
    static readonly string[] Track={"Конги","Призма"};
    readonly Transform[] relics=new Transform[2];
    readonly Dictionary<string,Material> swatches=new();
    readonly List<Vector3> trunks=new();
    bool map;
    int marker=-1;
    float messageTime;
    string notice;
    const float Span=15;
    static Vector3 Centre(int side)=>Vector3.right*(side==0?-Span:Span);
    Transform Piece(Transform parent,string hex,Vector3 position,Vector3 size,PrimitiveType type=PrimitiveType.Sphere){
        var obj=GameObject.CreatePrimitive(type);
        var collider=obj.GetComponent<Collider>(); collider.enabled=false; Destroy(collider);
        var t=obj.transform; t.SetParent(parent,false);t.localPosition=position;t.localScale=size;
        if(!swatches.TryGetValue(hex,out var mat)){
            ColorUtility.TryParseHtmlString("#"+hex,out var tint);
            mat=new Material(spots[0].GetComponentInChildren<Renderer>().sharedMaterial){color=tint};
            swatches.Add(hex,mat);
        }
        obj.GetComponent<Renderer>().sharedMaterial=mat;
        return t;
    }
    void OpenCoasts(){
        // Leave the authored centre intact. Move distant scenery away from the trails.
        var meadow=GameObject.Find("Meadow").transform;
        foreach(Transform t in meadow){
            if(t.localPosition.y < -1.5f && Mathf.Abs(t.position.z)<14)
                t.position+=Vector3.right*Mathf.Sign(t.position.x)*17;
        }
        foreach(var root in gameObject.scene.GetRootGameObjects()){
            if(root.name!="Grove")continue;
            if(Mathf.Abs(root.transform.position.z)<4)root.SetActive(false);
            else trunks.Add(root.transform.position);
        }
        for(int side=0;side<2;side++){
            bool beach=side==0;
            Transform zone=new GameObject(CoastName[side]).transform;
            zone.position=Centre(side);
            Piece(zone,beach?"EBA573":"8270AC",new(0,-.69f,0),new(18.9f,.53f,18.9f),PrimitiveType.Cylinder);
            Piece(zone,beach?"FFDA90":"B9A5E8",new(0,-.217f,0),new(17.6f,.22f,17.6f),PrimitiveType.Cylinder);
            for(int j=0;j<20;j++){
                float a=j*Mathf.PI/10;
                if(Mathf.Abs(Mathf.Sin(a))<.42f && Mathf.Cos(a)*(beach?1:-1)>0)continue;
                Vector3 p=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*7.92f;
                if(beach && j%3==0) Palm(zone,p);
                else if(!beach && j%2==0) Crystal(zone,p,1.08f+.35f*Mathf.Cos(j));
                else{
                    Piece(zone,beach?"FF9067":"85CADB",p,new(1.05f,.83f,1.22f));
                    Piece(zone,beach?"FFF5CC":"E4E1FA",p+new Vector3(.56f,0,-.36f),new(.72f,.62f,.72f));
                }
            }
            for(int j=0;j<42;j++){
                float a=j*2.4f;
                var p=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*(3.3f+j%7*.64f);
                if(beach){
                    Piece(zone,j%2==0?"FFF6DD":"FF937E",p,new(.36f,.15f,.27f)).localRotation=Quaternion.Euler(0,j*64,0);
                }else Piece(zone,j%2==0?"FFF8FF":"82FFFF",p,new(.13f,.29f,.13f),PrimitiveType.Cube).localRotation=Quaternion.Euler(0,40,28);
            }
            var relic=relics[side]=new GameObject(Track[side]).transform;
            relic.SetParent(zone,false); relic.localPosition=Vector3.forward*.7f;
            Piece(relic,beach?"C37B53":"614790",Vector3.zero,new(3,.12f,3),PrimitiveType.Cylinder);
            Piece(relic,beach?"FFF1AE":"9FFAFF",new(0,.13f,0),new(2.66f,.035f,2.66f),PrimitiveType.Cylinder);
            if(beach){
                for(int s=-1;s<=1;s+=2){
                    float height=s<0?1.4f:1.04f;
                    Piece(relic,"B95648",new(.56f*s,.15f+height/2,0),new(.92f,height*.5f,.92f),PrimitiveType.Cylinder);
                    for(int i=0;i<3;i++)Piece(relic,"FFBD4F",new(.56f*s,.25f+height*.4f*i,0),new(.956f,.05f,.956f),PrimitiveType.Cylinder);
                    Piece(relic,"FFF3CF",new(.56f*s,height+.15f,0),new(1,.08f,1),PrimitiveType.Cylinder);
                }
            }else Crystal(relic,Vector3.up*.16f,.93f);
            for(int j=0;j<13;j++){
                float x=(beach?-1:1)*(5.5f+j*.67f);
                Piece(meadow,beach?"E8AF77":"A29AD9",new(x,.028f,.42f*Mathf.Sin(j*.54f)),new(.58f,.064f,1.43f),PrimitiveType.Cube).localEulerAngles=Vector3.up*(Mathf.Sin(j)*7);
            }
        }
    }
    void Palm(Transform root,Vector3 pos){
        trunks.Add(root.position+pos);
        for(int j=0;j<6;j++)
            Piece(root,j%2==0?"AD6744":"CF8751",pos+Vector3.up*(.27f+j*.52f),new(.49f-j*.026f,.28f,.49f-j*.026f),PrimitiveType.Cylinder);
        for(int j=0;j<8;j++){
            Quaternion q=Quaternion.Euler(0,45*j,0);
            Piece(root,j%2==0?"299D75":"6AC956",pos+Vector3.up*3+q*Vector3.right*1.04f,new(2.7f,.32f,.92f)).localRotation=q*Quaternion.Euler(0,0,-14+j%2*20);
        }
        for(int i=-1;i<2;i++)Piece(root,"954532",pos+new Vector3(i*.29f,2.76f,.24f),Vector3.one*.46f);
    }
    void Crystal(Transform root,Vector3 pos,float scale){
        for(int j=-1;j<=1;j++){
            Quaternion q=Quaternion.Euler(0,0,-j*24);
            float h=(j==0?2.45f:1.52f)*scale;
            Vector3 foot=pos+Vector3.right*j*.45f;
            Piece(root,j==0?"42C9EE":"9875EE",foot+q*Vector3.up*h*.5f,new(.66f,h,.66f),PrimitiveType.Cube).localRotation=q*Quaternion.Euler(0,36,0);
            Piece(root,j==0?"B5FFFF":"FFD2F7",foot+q*Vector3.up*h,Vector3.one*.62f,PrimitiveType.Cube).localRotation=q*Quaternion.Euler(0,36,45);
        }
    }
    public static Vector3 Shore(Vector3 p){
        Vector3 best=Vector3.ClampMagnitude(p,8.85f);
        for(int i=0;i<2;i++){
            Vector3 c=Centre(i),candidate=c+Vector3.ClampMagnitude(p-c,8.18f);
            if((p-candidate).sqrMagnitude<(p-best).sqrMagnitude)best=candidate;
        }
        return best;
    }
    Vector3 CoastMove(Vector3 p){
        foreach(var pos in trunks)if((p-pos).sqrMagnitude<.36f)p=pos+(p-pos).normalized*.6f;
        foreach(var t in relics)if((p-t.position).sqrMagnitude<1.32f)p=t.position+(p-t.position).normalized*1.15f;
        return Shore(p);
    }
    void CoastTick(Vector3 p,float pulse){
        for(int i=0;i<2;i++){
            var t=relics[i];
            if(Vector3.Distance(p,t.position)<2.8f)near=7+i;
            bool playing=(room.Current&(1<<(25+i)))!=0 && sound.Solo<0;
            t.localScale=Vector3.one*(1+pulse*(playing?.13f:.035f));
        }
        if(marker>=0 && Vector3.Distance(p,marker==2?Vector3.zero:relics[marker].position)<2.7f)marker=-1;
    }
    void Discover(int i){
        room.Act(IslandRoom.Discover+i);
        sound.Hear(5+i,0);
        notice=Track[i]+"   /   Открой I, чтобы добавить в бит";
        messageTime=Time.time+3;
    }
    void MapPanel(float w,float h,Vector3 me){
        float x=w/2-494,y=h/2-195;
        Fill(new Rect(x,y,988,390),ink);
        Label(new Rect(x,y+15,988,45),"Домашний остров    /    Выбери цель прогулки",24,paper);
        for(int j=0;j<3;j++){
            int side=j==0?0:j==1?2:1;
            var r=new Rect(x+24+316*j,y+86,308,194);
            var col=side==0?colors[3]:side==1?colors[1]:colors[4];
            Fill(r,col);
            Label(new Rect(r.x,r.y+14,308,42),side==2?"Сад сакуры":CoastName[side],21,ink);
            Label(new Rect(r.x,r.y+70,308,32),side==2?"Моти  /  Студия":Track[side]+((room.Collected&(32<<side))>0?"   ·   собрано":"   ·   найти"),17,ink);
            if(Label(new Rect(r.x,r.y+123,308,53),"Показать путь",18,ink,true)){marker=side;map=false;}
        }
        void Pin(Vector3 p,Color c){Fill(new Rect(w/2+p.x*20-7,y+195-p.z*1.6f,14,14),c);}
        if(room.Together) Pin(room.Other,Color.blue);
        Pin(me,new Color(.87f,.16f,.27f));
        Label(new Rect(x,y+297,988,40),"Красный — ты     /     Синий — друг     /     M — закрыть карту",18,paper);
        if(marker>=0 && Label(new Rect(x+330,y+340,328,40),"Снять метку",18,colors[3],true)){marker=-1;map=false;}
    }
    void Route(float w,Vector3 p){
        string s=p.x< -7.8f?CoastName[0]:p.x>7.8f?CoastName[1]:"Сад сакуры";
        if(marker>=0){
            Vector3 target=marker==2?Vector3.zero:relics[marker].position;
            Vector3 waypoint=target;
            if(Mathf.Abs(target.x-p.x)>7 && Mathf.Abs(p.z)>2)waypoint=new Vector3(Mathf.Round(p.x/15)*15,0,0);
            Vector3 d=Quaternion.Euler(0,-view.transform.eulerAngles.y,0)*(waypoint-p);
            s=(marker==2?"Сад сакуры":CoastName[marker])+"   /   "+Mathf.CeilToInt(Vector3.Distance(p,target))+" м";
            Vector2 centre=new Vector2(w-495,127);
            Fill(new Rect(centre.x-22,centre.y-22,44,44),ink);
            var old=GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg,centre);
            Fill(new Rect(centre.x-2,centre.y-11,4,25),colors[3]);
            for(int j=0;j<10;j++)Fill(new Rect(centre.x-j,centre.y-15+j,2*j+1,2),colors[3]);
            GUI.matrix=old;
        }
        Rect r=new Rect(w-465,105,437,43);
        Fill(r,ink);if(Label(r,s+"     ·     Карта   M",17,paper,true))map=true;
        if(Time.time<messageTime){
            Rect msg=new Rect(w/2-255,161,510,44);Fill(msg,paper);Label(msg,notice,17,ink);
        }
    }
}
