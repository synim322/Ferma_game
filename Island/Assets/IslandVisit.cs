using System;
using UnityEngine;

public sealed partial class IslandRoom {
    // Whitelist only visible scenery. This is deliberately separate from Draft and the command protocol.
    [Serializable] public sealed class Landscape {
        public int[] plots,deadlines,grades,gear;
        public int bench,house;
        public bool legacy;
        public bool Valid()=>plots?.Length==PlotCount && Array.TrueForAll(plots,ValidPlot) &&
            deadlines?.Length==PlotCount && Array.TrueForAll(deadlines,t=>t>=-1) &&
            grades?.Length==PlotCount && Array.TrueForAll(grades,g=>g>=0 && g<GradeCount) &&
            gear?.Length==3 && Array.TrueForAll(gear,n=>n>=0 && n<=3) &&
            bench>=0 && bench<=PlotCount && house>=0;
    }
    public Landscape Postcard(){
        var grades=new int[PlotCount];
        Array.Copy(bank,GradeOffset,grades,0,PlotCount);
        return new Landscape{plots=plots,deadlines=ready,grades=grades,bench=BenchSlot+1,
            gear=new[]{Gear(0),Gear(1),Gear(2)},house=bank[Expansion+House],legacy=LegacyGarden};
    }
    readonly bool readOnly;
    public IslandRoom(Landscape scene){
        readOnly=true;protectFiles=true;Host=true;
        ResetFarm();
        LoadTempo(DefaultTempo);
        ShowLandscape(scene);
    }
    public void ShowLandscape(Landscape scene){
        if(!readOnly || !scene.Valid())return;
        Array.Copy(scene.plots,plots,PlotCount);
        Array.Copy(scene.deadlines,ready,PlotCount);
        Array.Copy(scene.grades,0,bank,GradeOffset,PlotCount);
        bank[38]=scene.bench;
        bank[39]=scene.legacy?1:0;
        bank[5]=scene.gear[0]>0?1<<StudioJob:0;
        for(int i=0;i<3;i++)bank[Expansion+i]=Math.Max(0,scene.gear[i]-1);
        bank[Expansion+House]=scene.house;
        layoutRevision++;
    }
}

public partial class Garden {
    IslandRoom homeRoom;
    IslandRoom PersonalRoom=>homeRoom??room;
    bool Visiting=>homeRoom!=null;
    Vector3 homePosition;
    Quaternion homeRotation;
    int homeTool;
    string destinationId="",visitingName="";
    void ArriveAtFriend(IslandRoom.Landscape scene,string name){
        if(insideCabin)ExitCabin();
        Checkpoint(true);
        StopWave();
        sound.Broadcast=false;
        sound.LeaveIsland();
        waveOpen=mailOpen=socialOpen=false;
        var me=heroes[MySlot];
        homePosition=me.position;homeRotation=me.rotation;
        homeTool=heldTool;heldTool=-1;
        visitingName=name;
        homeRoom=room;
        room=new IslandRoom(scene);
        float angle=visitors.Length*2.4f;
        LandOnIsland(new Vector3(Mathf.Cos(angle),0,-3+Mathf.Sin(angle)),Quaternion.identity);
        BeginIslandFlight();
    }
    void BeginIslandFlight(){
        destination=0;
        tour=new TourState{islandFlight=true,phase=ShowPhase.Flying,sky=view.backgroundColor,
            fog=RenderSettings.fog,orthographic=view.orthographic,
            cameraPosition=view.transform.position,cameraRotation=view.transform.rotation};
        StopEffects();
        RenderSettings.fog=false;view.orthographic=false;
        try{TourScene();}
        catch(Exception e){EndTrip();Debug.LogWarning("Перелёт: "+e.Message);}
    }
    void LandOnIsland(Vector3 point,Quaternion rotation){
        var me=heroes[MySlot];
        UpdateScenery();
        sound.Update(room);
        RefreshBuildings();
        UpdateBeds(0);
        me.position=IslandFloor(WalkPlots(Avoid(point)));
        me.rotation=rotation;
        last[MySlot]=me.position;
        focus=me.position+Vector3.up*1.14f;
        heroes[1-MySlot].gameObject.SetActive(false);
        velocity=Vector3.zero;
        Cue("Lift");
    }
    void FlyHome(){
        destinationId="";
        if(!Visiting)return;
        if(tour?.islandFlight==true)EndTrip();
        CloseSocial();
        jam=null;queued=null;sceneId="";
        sound.LeaveIsland();
        room.Dispose();
        room=homeRoom;homeRoom=null;
        heldTool=homeTool;
        LoadVerse(profile.verse);
        LandOnIsland(homePosition,homeRotation);
        ClearVisitors();nextSync=0;
    }
    // Slots 0–1 are also used by the legacy test harness. Allocate visitors on first use.
    const int IslandCapacity=12, AvatarSlots=IslandCapacity+1;
    readonly string[] visitorIds=new string[AvatarSlots];
    WaveNetwork.Peer[] visitors=Array.Empty<WaveNetwork.Peer>();
    void ClearVisitors(){
        visitors=Array.Empty<WaveNetwork.Peer>();
        if(heroes==null)return;
        for(int slot=2;slot<heroes.Length;slot++){
            visitorIds[slot]=null;
            if(heroes[slot])heroes[slot].gameObject.SetActive(false);
        }
    }
    void ShowNetworkPeers(){
        for(int i=2;i<AvatarSlots;i++){
            if(visitorIds[i]==null || Array.Exists(visitors,p=>p.id==visitorIds[i]))continue;
            visitorIds[i]=null;
            heroes[i].gameObject.SetActive(false);
        }
        foreach(var p in visitors){
            int i=Array.IndexOf(visitorIds,p.id,2);
            bool arrived=i<0;
            if(arrived)i=Array.IndexOf(visitorIds,null,2);
            if(i<0)break;
            visitorIds[i]=p.id;
            if(!heroes[i]){
                heroes[i]=new GameObject("Visitor "+i).transform;
                DressPlayer(i);
            }
            var actor=heroes[i];
            Wear(i,p.look);
            actor.gameObject.SetActive(true);
            var dest=IslandFloor(new Vector3(p.x*.01f,0,p.z*.01f));
            dest.y=FloorHeight(dest);
            Vector3 delta=dest-actor.position;
            delta.y=0;
            if(delta.sqrMagnitude>.001f)
                actor.rotation=Quaternion.RotateTowards(actor.rotation,Quaternion.LookRotation(delta),Time.deltaTime*600);
            actor.position=arrived?dest:Vector3.Lerp(actor.position,dest,1-Mathf.Exp(-9*Time.deltaTime));
            if(arrived)last[i]=dest;
            Walk(i,p.dance);
        }
    }
    void VisitorNames(float w,float h){
        foreach(var p in visitors){
            int i=Array.IndexOf(visitorIds,p.id,2);
            if(i<0 || !heroes[i] || !heroes[i].gameObject.activeSelf)continue;
            var point=view.WorldToViewportPoint(heroes[i].position+Vector3.up*2.35f);
            if(point.z<1 || point.z>20 || point.x<0 || point.x>1 || point.y<0 || point.y>1)continue;
            var tag=new Rect(point.x*w-70,(1-point.y)*h-14,140,28);
            Round(tag,blackout,9);
            Label(tag,ShortWave(p.name,13),14,p.id==destinationId?amber:paper);
        }
    }
}
