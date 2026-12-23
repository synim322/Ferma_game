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
        obj.GetComponent<Renderer>().sharedMaterial=Tint(hex);
        return t;
    }
    Material Tint(string hex){
        if(!swatches.TryGetValue(hex,out var mat)){
            ColorUtility.TryParseHtmlString("#"+hex,out var tint);
            mat=new Material(spots[0].GetComponentInChildren<Renderer>().sharedMaterial){color=tint};
            swatches.Add(hex,mat);
        }
        return mat;
    }
    readonly List<GameObject> historic=new();
    bool? oldLook;
    void UpdateScenery(){
        bool old=room.LegacyGarden;
        if(oldLook==old)return;
        oldLook=old;
        foreach(var obj in historic)obj.SetActive(old);
        foreach(var t in relics)t.gameObject.SetActive(old);
    }
    void OpenCoasts(){
        var meadow=GameObject.Find("Meadow").transform;
        historic.Add(spots[2].gameObject);historic.Add(desk.gameObject);historic.Add(pet.gameObject);
        foreach(Transform t in meadow){
            if(t.localPosition.y< -1.5f)historic.Add(t.gameObject);
            if(t.localPosition.y< -1.5f)t.position=new Vector3(0,-2,-7)+
                (t.position-new Vector3(0,-2,-7)).normalized*46;
            else if(t.localScale.x>15 && t.localScale.x<50 ||
                t.position.z< -3 && Mathf.Abs(t.position.x)<1.9f)t.gameObject.SetActive(false);
            else if(t.localPosition.y>0)historic.Add(t.gameObject);
        }
        foreach(var g in grass)if(g.position.z< -3 && Mathf.Abs(g.position.x)<2)g.gameObject.SetActive(false);
        foreach(var g in grass)if(g.gameObject.activeSelf)historic.Add(g.gameObject);
        foreach(var root in gameObject.scene.GetRootGameObjects()){
            if(root.name!="Grove")continue;
            if(Mathf.Abs(root.transform.position.z)<4 || root.transform.position.z< -6)root.SetActive(false);
            else{historic.Add(root);trunks.Add(root.transform.position);}
        }
        Model(meadow,"FourWinds",new(0,0,-7),1);
        var decorations=new GameObject("Original garden").transform;
        historic.Add(decorations.gameObject);
        Model(decorations,"QuietTrail",new(0,0,-7.7f),1);
        for(int i=0;i<32;i++){
            float a=i*Mathf.PI/16;
            Vector3 p=new(25*Mathf.Cos(a),0,21*Mathf.Sin(a)-7);
            if(Mathf.Abs(p.x)<9 && p.z<0)continue;
            if(i%3==0)Palm(decorations,p);
            else Model(decorations,"BloomPot",p,.52f);
        }
        PrepareBeds();
        SpawnFarm(meadow);
        for(int side=0;side<2;side++){
            bool beach=side==0;
            Transform zone=new GameObject(CoastName[side]).transform;
            historic.Add(zone.gameObject);zone.position=Centre(side);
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
            relic.position=Centre(side)+Vector3.forward*.7f;

            Piece(relic,beach?"C37B53":"614790",Vector3.zero,new(3,.12f,3),PrimitiveType.Cylinder);
            Piece(relic,beach?"FFF1AE":"9FFAFF",new(0,.13f,0),new(2.66f,.035f,2.66f),PrimitiveType.Cylinder);
            Model(relic,beach?"SunsetCongas":"PrismChoir",Vector3.up*.17f,beach?1:.93f);
            for(int j=0;j<13;j++){
                float x=(beach?-1:1)*(5.5f+j*.67f);
                Piece(decorations,beach?"E8AF77":"A29AD9",new(x,.028f,.42f*Mathf.Sin(j*.54f)),new(.58f,.064f,1.43f),PrimitiveType.Cube).localEulerAngles=Vector3.up*(Mathf.Sin(j)*7);
            }
        }
    }
    void Model(Transform parent,string id,Vector3 position,float scale,float yaw=0){
        var model=Instantiate(Resources.Load<GameObject>("Coast/"+id),parent,false);
        model.transform.localPosition=position;
        model.transform.Rotate(Vector3.up,yaw,Space.World);
        model.transform.localScale*=scale;
        foreach(var renderer in model.GetComponentsInChildren<MeshRenderer>()){
            var materials=renderer.sharedMaterials;
            for(int i=0;i<materials.Length;i++){
                string name=materials[i].name;
                string hex=name.Substring(name.IndexOf("Tint_")+5,6);
                materials[i]=Tint(hex);
                if(hex=="FDFEFC")materials[i].mainTexture=Resources.Load<Texture2D>("Coast/BiomeWash");
            }
            renderer.sharedMaterials=materials;
        }
    }
    void Palm(Transform root,Vector3 pos){
        trunks.Add(root.position+pos);
        Model(root,"LagoonPalm",pos,1);
    }
    void Crystal(Transform root,Vector3 pos,float scale){
        Model(root,"AmethystBank",pos,scale,pos.x*87);
    }
    static float CoastRadius(Vector2 d){
        // The imported FBX mirrors Blender X. Match the cap in orchard.py.
        float a=Mathf.Atan2(d.y,-d.x);
        return .965f+.055f*Mathf.Cos(3*a)+.035f*Mathf.Cos(7*a)-.025f*Mathf.Cos(5*a);
    }
    static float CoastFraction(Vector3 p){
        var d=new Vector2(p.x/29,(p.z+7)/25);
        return d.magnitude/CoastRadius(d);
    }
    public static Vector3 Shore(Vector3 p){
        var d=new Vector2(p.x/29,(p.z+7)/25);
        d=Vector2.ClampMagnitude(d,CoastRadius(d));
        return new Vector3(d.x*29,0,d.y*25-7);
    }
    public static Vector3 Outside(Vector3 p,Vector3 centre,float radius){
        p.y=centre.y=0;
        Vector3 d=p-centre;
        if(d.sqrMagnitude>=radius*radius)return p;
        return centre+(d.sqrMagnitude<.000001f?Vector3.back:d.normalized)*radius;
    }
    // The three flat islands overlap. Floors are visual meshes without physics.
    public static Vector3 Ground(Vector3 p){
        p=Shore(p);
        float x=Mathf.Abs(p.x);
        p.y=.01f;
        if(x>=5.2f && x<13.86f && Mathf.Abs(p.z-.42f*Mathf.Sin((x-5.5f)*.54f/.67f))<.72f)p.y=.068f;
        if(x<2.94f && Mathf.Abs(p.z-6.1f)<1.9f)p.y=.116f;
        if((new Vector2(x-Span,p.z-.7f)).sqrMagnitude<2.25f)p.y=.174f;
        return p;
    }
    Vector3 IslandFloor(Vector3 p){
        if(room.LegacyGarden)return Ground(p);
        p=Shore(p);p.y=.01f;return p;
    }
    Vector3 CoastMove(Vector3 p){
        p=WalkPlots(p);
        if(room.HasBench)p=Outside(p,room.BenchPoint,1.12f);
        if(room.LegacyGarden)foreach(var pos in trunks)p=Outside(p,pos,.6f);
        if(room.LegacyGarden)foreach(var t in relics)p=Outside(p,t.position,1.15f);
        return IslandFloor(p);
    }
    void CoastTick(Vector3 p,float pulse){
        for(int i=0;i<2;i++){
            var t=relics[i];
            if(room.LegacyGarden && Vector3.Distance(p,t.position)<2.8f)near=7+i;
            bool playing=(room.Current&(1<<(25+i)))!=0 && sound.Solo<0;
            t.localScale=Vector3.one*(1+pulse*(playing?.13f:.035f));
        }
        // On new islands the biome itself is the recorder source.
        if(!room.LegacyGarden && near<0){
            int region=IslandLand.Biome(p);
            int row=region==0?5:region==1?6:2;
            if(!room.Complete(row) || test)near=row==2?2:row+2;
        }
        if(marker>=0 && Vector3.Distance(p,Destination)<2.7f)marker=-1;
    }
    void Discover(int i){
        room.Act(IslandRoom.Discover+i);
        sound.Hear(5+i,0);
        notice=Track[i]+"   /   I → Звуки → Партии";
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
            Label(new Rect(r.x,r.y+70,308,32),side==2?(room.LegacyGarden?"Моти  /  Студия":"Шорох"):Track[side]+((room.Collected&(32<<side))>0?"   ·   собрано":"   ·   найти"),17,ink);
            if(Label(new Rect(r.x,r.y+123,308,53),"Показать путь",18,ink,true)){marker=side;map=false;}
        }
        void Pin(Vector3 p,Color c){Fill(new Rect(w/2+p.x*20-7,y+195-p.z*1.6f,14,14),c);}
        if(room.Together) Pin(room.Other,Color.blue);
        Pin(me,new Color(.87f,.16f,.27f));
        if(MenuButton(new Rect(x+24,y+290,940,44),"Цветочная поляна",true)){marker=3;map=false;}
        if(marker>=0 && Label(new Rect(x+330,y+340,328,40),"Снять метку",18,colors[3],true)){marker=-1;map=false;}
    }
    Vector3 Destination=>marker==3?Lagoon:marker==2?Vector3.zero:relics[marker].position;
    void Route(float w,Vector3 p){
        if(marker<0)return;
        Vector3 delta=Destination-p;
        Vector3 d=Quaternion.Euler(0,-view.transform.eulerAngles.y,0)*delta;
        Rect route=new Rect(w/2-151,22,302,46);
        Fill(route,ink);
        var centre=new Vector2(route.x+26,route.center.y);
        var old=GUI.matrix;
        GUIUtility.RotateAroundPivot(Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg,centre);
        Round(new Rect(centre.x-2,centre.y-10,4,22),amber,2);
        for(int j=0;j<10;j++)Round(new Rect(centre.x-j,centre.y-13+j,2*j+1,2),amber,1);
        GUI.matrix=old;
        Label(new Rect(route.x+40,route.y,246,46),IslandLand.Names[marker]+"   ·   "+Mathf.CeilToInt(delta.magnitude)+" м",17,paper);
        if(Hit(route))map=true;
    }
}
