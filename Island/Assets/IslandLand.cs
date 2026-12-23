using UnityEngine;
using System.Collections.Generic;

// Shared coordinates for server simulation, building cursor and scenery.
public static class IslandLand {
    public static readonly Vector3 Bench=new(3.6f,0,-3.6f);
    public static readonly Vector3 Start=new(-1.88f,0,-1.85f);
    public static readonly Vector3[] Nodes={
        new(-2.8f,0,-3.5f),new(1.7f,0,-5),new(-4,0,-6),new(5.6f,0,-2),
        new(-10,0,-4),new(-13,0,3),new(-18,0,2),new(-17,0,-4),
        new(10,0,-4),new(12,0,3),new(18,0,2),new(17,0,-4),
        new(-10,0,-17),new(11,0,-18),new(3,0,-27),new(-5,0,-26),
        new(-19,0,-12),new(-16,0,-17),new(18,0,-14),new(15,0,-17),
        new(-4,0,10),new(4,0,10),new(-10,0,8),new(11,0,8)
    };
    public static readonly string[] Names={"Пальмовый берег","Кристальная роща","Сад сакуры","Цветочная поляна"};
    public static int Biome(Vector3 p){
        float x=p.x,z=p.z;
        float a=x+2.55f*Mathf.Sin(.29f*z)+1.2f*Mathf.Sin(.57f*z+.19f*x)+.7f*Mathf.Cos(.93f*z);
        float b=-8-.43f*Mathf.Abs(x)-z+2.3f*Mathf.Sin(.33f*x)+1.15f*Mathf.Cos(.62f*x+.18f*z);
        return b>0?3:a< -7.8f?0:a>7.8f?1:2;
    }
    public const float Pitch=2.4f;
    static readonly Vector3 origin=new(0,0,-17);
    static readonly Dictionary<Vector2Int,int> ids=new();
    static readonly Vector3[] cells;
    public static readonly int LegacyCount;
    static readonly List<(Vector3 p,float radius)> landmarks=new();
    static IslandLand(){
        void Keep(float x,float z,float r)=>landmarks.Add((new Vector3(x,0,z),r));
        Keep(-1.65f,0,1);Keep(1.65f,0,1);Keep(0,1.95f,1);
        Keep(-4,3,1.65f);Keep(4,3,1);Keep(-4.1f,-1.25f,1);
        Keep(-15,.7f,1.65f);Keep(15,.7f,1.65f);
        landmarks.Add((Bench,1.15f));
        for(int i=0;i<13;i++){
            float a=i*.47f,z=9.4f*Mathf.Sin(a);
            if(Mathf.Abs(z)>=4 && z>=-6)Keep(9.4f*Mathf.Cos(a),z,.68f);
        }
        for(int i=0;i<32;i++){
            float a=i*Mathf.PI/16,x=25*Mathf.Cos(a),z=21*Mathf.Sin(a)-7;
            if(Mathf.Abs(x)>=9 || z>=0)Keep(x,z,i%3==0?.72f:.3f);
        }
        for(int sign=-1;sign<=1;sign+=2)for(int j=0;j<20;j++){
            float a=j*Mathf.PI/10;
            if(Mathf.Abs(Mathf.Sin(a))<.42f && Mathf.Cos(a)*sign<0)continue;
            Keep(sign*15+7.92f*Mathf.Cos(a),7.92f*Mathf.Sin(a),.73f);
        }
        var result=new List<Vector3>();
        void Add(int x,int z,bool extended=false){
            Vector2Int key=new(x,z);
            if(ids.ContainsKey(key))return;
            var p=origin+new Vector3(x,0,z)*Pitch;
            // Keep the original 7x7 save indices intact.
            if(result.Count>=49){
                if(!extended && !Clear(p,1.08f) || (p-new Vector3(0,0,-3)).sqrMagnitude<4.33f)return;
                foreach(var n in Nodes)if((p-n).sqrMagnitude<2.8f)return;
                for(int i=0;i<4;i++){
                    var corner=p+new Vector3((i&1)*2-1,0,(i&2)-1)*1.15f;
                    if((Garden.Shore(corner)-corner).sqrMagnitude>.001f)return;
                }
            }
            ids.Add(key,result.Count);result.Add(p);
        }
        for(int z=-3;z<=3;z++)for(int x=-3;x<=3;x++)Add(x,z);
        for(int z=-7;z<=16;z++)for(int x=-13;x<=13;x++)Add(x,z);
        LegacyCount=result.Count;
        for(int z=-7;z<=16;z++)for(int x=-13;x<=13;x++)Add(x,z,true);
        cells=result.ToArray();
    }
    public static bool Clear(Vector3 p,float margin){
        if(Mathf.Abs(p.x)<2.9f+margin && Mathf.Abs(p.z-6.1f)<1.9f+margin)return false;
        foreach(var l in landmarks)if((p-l.p).sqrMagnitude<(l.radius+margin)*(l.radius+margin))return false;
        return true;
    }
    public static int Count=>cells.Length;
    public static Vector3 Point(int i)=>cells[i];
    public static int Index(Vector3 p){
        var d=(p-origin)/Pitch;
        return ids.TryGetValue(new(Mathf.RoundToInt(d.x),Mathf.RoundToInt(d.z)),out int id)?id:-1;
    }
}
