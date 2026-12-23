using System.Collections.Generic;
using UnityEngine;

public sealed partial class IslandRoom {
    public Vector3 Guide {get;private set;}=IslandLand.Start;
    static readonly Vector3[] Tour={new(-12,0,-3),new(-19,0,-9),new(-6,0,-20),
        new(5,0,-24),new(17,0,-12),new(13,0,3),new(5,0,10),new(-6,0,7),IslandLand.Start};
    readonly Stack<Vector3> route=new();
    double depart,lastWalk;
    int stop,layoutRevision,planned;
    void ResetGuide(){
        Guide=IslandLand.Start;stop=0;route.Clear();depart=lastWalk=0;
    }
    static readonly Vector2Int[] Directions={Vector2Int.left,Vector2Int.right,Vector2Int.up,Vector2Int.down};
    static Vector3 GridPoint(Vector2Int p)=>new(p.x,0,p.y);
    bool Passable(Vector3 p){
        if((Garden.Shore(p)-p).sqrMagnitude>.001f || LegacyGarden && !IslandLand.Clear(p,.21f))return false;
        int cell=IslandLand.Index(p);
        if(cell>=0 && cell==BenchSlot)return false;
        if(cell<0 || plots[cell]==0 || Flat(Recipe(plots[cell])))return true;
        return (IslandLand.Point(cell)-p).sqrMagnitude>(IsCrop(plots[cell])?.64f:2.88f);
    }
    void PlanWalk(){
        route.Clear();planned=layoutRevision;
        var target=Tour[stop];
        var start=new Vector2Int(Mathf.RoundToInt(Guide.x),Mathf.RoundToInt(Guide.z));
        var queue=new Queue<Vector2Int>();
        var parent=new Dictionary<Vector2Int,Vector2Int>{{start,start}};
        queue.Enqueue(start);
        var best=start;
        float dist=(GridPoint(best)-target).sqrMagnitude;
        while(queue.Count>0 && dist>.1f){
            var cell=queue.Dequeue();
            foreach(var d in Directions){
                var n=cell+d;
                if(parent.ContainsKey(n) || !Passable(GridPoint(n)))continue;
                parent.Add(n,cell);queue.Enqueue(n);
                float cost=(GridPoint(n)-target).sqrMagnitude;
                if(cost<dist){dist=cost;best=n;}
            }
        }
        for(var n=best;n!=start;n=parent[n])route.Push(GridPoint(n));
        if(route.Count==0){stop=(stop+1)%Tour.Length;depart=Now+1;}
    }
    public bool PauseWalk;
#if UNITY_EDITOR
    public bool CheckTour(){
        if(!testing)return false;
        int visits=0;
        var start=Now;
        for(int i=0;i<2200;i++){
            int old=stop;
            WalkGuideAt(start+i*.1);
            if(old==stop)continue;
            if((Guide-Tour[old]).sqrMagnitude>9)return false;
            if(++visits==Tour.Length){ResetGuide();return true;}
        }
        return false;
    }
#endif
    void WalkGuide()=>WalkGuideAt(Now);
    void WalkGuideAt(double now){
        float dt=(float)System.Math.Clamp(now-lastWalk,0,.1);
        lastWalk=now;
        if(depart==0)depart=now+12;
        if(PauseWalk && !Together || !Occupied || now<depart || CloseTo(Guide,0,2.4f) || CloseTo(Guide,1,2.4f))return;
        if(route.Count==0 || planned!=layoutRevision)PlanWalk();
        if(route.Count==0)return;
        Guide=Vector3.MoveTowards(Guide,route.Peek(),1.42f*dt);
        if(Guide==route.Peek()){
            route.Pop();
            if(route.Count==0){stop=(stop+1)%Tour.Length;depart=now+4;}
        }
    }
}

public partial class Garden {
    Transform pip,coat;
    readonly Transform[] hands=new Transform[2],boots=new Transform[2];
    float guideStride;
    void SpawnGuide(){
        pip=new GameObject("Плюш").transform;
        pip.position=room.Guide;
        coat=FurniturePart(pip,"Pip");
        for(int i=0;i<2;i++){
            hands[i]=FurniturePart(coat,"PipHand");
            boots[i]=FurniturePart(pip,"PipBoot");
        }
    }
    void AnimateGuide(Vector3 player){
        var prev=pip.position;
        var target=IslandFloor(room.Guide);
        target.y=FloorHeight(target);
        pip.position=(prev-target).sqrMagnitude>4?target:Vector3.Lerp(prev,target,Time.deltaTime*14);
        var step=pip.position-prev;step.y=0;
        float speed=Mathf.Clamp01(step.magnitude/Mathf.Max(.001f,Time.deltaTime*1.35f));
        guideStride+=step.magnitude*8.2f;
        bool greet=(player-pip.position).sqrMagnitude<7;
        var face=greet?player-pip.position:speed>.1f?step:pip.forward;
        face.y=0;
        if(face.sqrMagnitude>.000001f)pip.rotation=Quaternion.RotateTowards(pip.rotation,Quaternion.LookRotation(face),440*Time.deltaTime);
        float swing=Mathf.Sin(guideStride)*speed;
        coat.localPosition=Vector3.up*(.042f*Mathf.Abs(swing)+.014f*Mathf.Sin(Time.time*3));
        coat.localRotation=Quaternion.Euler(0,6*swing,4*swing);
        for(int i=0;i<2;i++){
            float side=2*i-1;
            boots[i].localPosition=new(.152f*side,.252f+.115f*speed*Mathf.Max(0,side*Mathf.Cos(guideStride)),.19f*swing*side);
            boots[i].localRotation=Quaternion.Euler(-17*swing*side,0,0);
            hands[i].localPosition=new(.349f*side,.62f,0);
            hands[i].localRotation=Quaternion.Euler(38*swing*side,0,side*(greet && i==1?123+18*Mathf.Sin(Time.time*6):29));
        }
    }
}
