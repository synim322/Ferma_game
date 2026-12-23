using System.Collections.Generic;
using UnityEngine;

public partial class Garden {
    static readonly string[] WildTrees={"CocoPalm","AmethystTree","CloudCherry","ChorusBells"};
    static readonly string[] WildFlowers={"DuneFan","PrismFern","PinkSorrel","DaisyPatch"};
    readonly List<(int cell,Transform plant,bool tall,bool musical)> vegetation=new();
    readonly List<(Transform body,Transform left,Transform right,Vector3 centre,bool bird)> wildlife=new();
    Light daylight;
    Color daySky,dayAmbient,daySun;
    float dayIntensity,islandTime;
    Transform wildRoot;

    void PlantIsland(){
        wildRoot=new GameObject("Living island").transform;
        var random=new System.Random(130);
        float Range(float lo,float hi)=>Mathf.Lerp(lo,hi,(float)random.NextDouble());
        var trees=new List<Vector3>();
        for(int i=0;i<IslandLand.Count;i++){
            Vector3 p=IslandLand.Point(i);
            int b=IslandLand.Biome(p);
            bool tall=Range(0,1)<.19f && (p-IslandLand.Start).sqrMagnitude>24 &&
                !trees.Exists(other=>(other-p).sqrMagnitude<15);
            if(!tall && Range(0,1)>.55f)continue;
            if(tall)trees.Add(p);
            var plant=new GameObject(tall?WildTrees[b]:WildFlowers[b]).transform;
            plant.SetParent(wildRoot,false);
            var offset=tall?.12f:.55f;
            plant.position=p+new Vector3(Range(-offset,offset),0,Range(-offset,offset));
            Model(plant,plant.name,Vector3.zero,Range(.82f,1.14f),Range(0,360));
            if(tall)cover.AddRange(plant.GetComponentsInChildren<Renderer>());
            vegetation.Add((i,plant,tall,tall && b==3));
            if(!tall && i%9==0)SpawnVisitor(plant.position,false);
        }
        for(int i=0;i<3;i++)SpawnVisitor(new Vector3(0,0,-7),true);
        daylight=GameObject.Find("Afternoon")?.GetComponent<Light>();
        daySky=view.backgroundColor;
        dayAmbient=RenderSettings.ambientLight;
        clearFogStart=RenderSettings.fogStartDistance;
        clearFogEnd=RenderSettings.fogEndDistance;
        if(daylight){
            sunnyAngle=daylight.transform.rotation;
            dayIntensity=daylight.intensity;
            daySun=daylight.color;
        }
    }

    void SpawnVisitor(Vector3 centre,bool bird){
        var body=new GameObject(bird?"Swift":"Butterfly").transform;
        body.SetParent(wildRoot,false);
        if(bird)Model(body,"SwiftBody",Vector3.zero,1,180);
        Transform Wing(int side){
            var hinge=new GameObject("Wing").transform;
            hinge.SetParent(body,false);
            hinge.localScale=new Vector3(side,1,1);
            Model(hinge,bird?"SwiftWing":"ButterWing",Vector3.zero,1,180);
            return hinge;
        }
        wildlife.Add((body,Wing(-1),Wing(1),centre,bird));
    }

    void LivingTick(Vector3 player,float pulse){
        // No changes to the terrain grid, NPC routes or save data.
        if(room.LegacyGarden){
            if(wildRoot.gameObject.activeSelf){
                wildRoot.gameObject.SetActive(false);
                HideStand();
            }
            return;
        }
        if(!wildRoot.gameObject.activeSelf)wildRoot.gameObject.SetActive(true);
        if(islandPanel!=Panel.Pause && islandPanel!=Panel.Settings)islandTime+=Time.deltaTime;
        float t=islandTime;
        float accent=!sound.Paused && !sound.Walking && (room.PlayingSteps || (room.Current&0x60fffff)!=0)?pulse:0;
        UpdateTourStand(accent);
        foreach(var (cell,plant,tall,musical) in vegetation){
            bool visible=shown[cell]==0 && cell!=room.BenchSlot && cell!=standCell && !building;
            if(visible && tall){
                var p=plant.position;
                visible=(player-p).sqrMagnitude>1.3f && (room.Guide-p).sqrMagnitude>1.3f &&
                    (!room.Together || (room.Other-p).sqrMagnitude>1.3f);
            }
            if(plant.gameObject.activeSelf!=visible)plant.gameObject.SetActive(visible);
            if(!visible || (player-plant.position).sqrMagnitude>400)continue;
            float sway=windSway*Mathf.Sin(t*(1.15f+.55f*windSway)+cell*.85f);
            plant.localRotation=Quaternion.Euler(0,0,(tall?1.7f:5)*sway);
            if(musical)plant.localScale=new Vector3(1,1+.16f*accent,1);
        }
        for(int i=0;i<wildlife.Count;i++){
            var (body,left,right,centre,bird)=wildlife[i];
            bool visible=!building && (bird || (player-centre).sqrMagnitude<256);
            if(body.gameObject.activeSelf!=visible)body.gameObject.SetActive(visible);
            if(!visible)continue;
            float phase=bird?t*.24f+i*.12f:t*(.7f+i*.032f)+i;
            float x=Mathf.Cos(phase),z=Mathf.Sin(phase);
            float rx=bird?16+i%3:1.04f,rz=bird?12:.77f;
            float height=bird?4.7f+.36f*(i%3)+.48f*Mathf.Sin(phase*3):.88f+.31f*Mathf.Sin(phase*3);
            body.position=centre+new Vector3(x*rx,height,z*rz);
            body.rotation=Quaternion.LookRotation(new Vector3(-z*rx,0,x*rz));
            float flap=bird?20*Mathf.Sin(16*t+i)*Mathf.Clamp01(2*Mathf.Cos(3*t+i)):38+34*Mathf.Sin(31*t+i);
            left.localRotation=Quaternion.Euler(0,0,-flap);
            right.localRotation=Quaternion.Euler(0,0,flap);
        }
    }

}
