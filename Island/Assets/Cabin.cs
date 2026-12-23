using UnityEngine;
using UnityEngine.InputSystem;

public partial class Garden {
    // The island and its shared clock stay live. Network positions and checkpoints
    // use the doorway, never coordinates from the cutaway set.
    static readonly Vector3 CabinOrigin=new(0,100,0);
    static readonly Vector3 ConsolePoint=new(0,0,2.38f),MicPoint=new(-1.85f,0,1.65f);
    static readonly string[] Props={"CabinChair","CabinFern","CabinLamp","CabinVinyl","CabinPouf","CabinDeck"};
    static readonly string[] PropNames={"Кресло","Папоротник","Торшер","Винил","Пуф","Проигрыватель"};
    const int PlaceCount=14;
    readonly Transform[] furnitureSlots=new Transform[PlaceCount];
    static readonly string[] Fittings={"CabinRug","CabinMat","CabinLights"};
    static readonly string[] FittingNames={"Ковёр","Коврик у двери","Гирлянда"};
    readonly Transform[] fittings=new Transform[Fittings.Length];
    Transform cabin,equipment;
    Vector3 doorPosition;
    bool insideCabin,decorating;
    int cabinGear,chosenProp,propTurn;
    float facing;
    Vector3 CabinFeet=>heroes[MySlot].position-CabinOrigin;
    bool ByExit=>CabinFeet.z < -2 && Mathf.Abs(CabinFeet.x)<1.07f;
    bool ByMic=>(CabinFeet-MicPoint).sqrMagnitude<2.6f;
    bool ByDesk=>(CabinFeet-ConsolePoint).sqrMagnitude<4.2f;
    static Vector3 PropPlace(int i)=>i<10?new(i<5?-3.66f:3.66f,0,(i%5-2)*1.23f):
        new((i<12?i-12:i-11)*1.22f,0,-2.46f);

    void EnterCabin(){
        if(profile==null || !room.HomeReady || room.StudioCell<0)return;
        EndOrbit();
        var me=heroes[MySlot];
        doorPosition=me.position;
        insideCabin=true;
        decorating=studio=history=album=false;
        near=recording=-1;
        cabin=new GameObject("Домашняя студия").transform;
        cabin.position=CabinOrigin;
        var shell=FurniturePart(cabin,"CabinWall");
        facing=shell.GetComponentInChildren<MeshRenderer>().bounds.center.z<0?180:0;
        Model(shell,"CabinFloor",Vector3.zero,1);
        shell.localRotation=Quaternion.Euler(0,facing,0);
        Model(cabin,"CabinMic",MicPoint,1.12f,facing-18);
        RefreshEquipment();
        // The original 14-slot rooms had both rugs and lights built into the shell.
        bool oldRoom=profile.furnishings?.Length==PlaceCount;
        System.Array.Resize(ref profile.furnishings,PlaceCount+Fittings.Length);
        for(int i=0;i<PlaceCount;i++)PlaceProp(i,profile.furnishings[i]);
        for(int i=0;i<Fittings.Length;i++){
            if(oldRoom)profile.furnishings[PlaceCount+i]=1;
            fittings[i]=FurniturePart(shell,Fittings[i]);
            fittings[i].gameObject.SetActive(profile.furnishings[PlaceCount+i]==1);
        }
        me.position=CabinOrigin+new Vector3(0,0,-1.84f);
        last[MySlot]=me.position;
        me.rotation=Quaternion.identity;
        view.orthographic=true;
        Cue("Lift");
        Checkpoint(true);
    }
    void RefreshEquipment(){
        int state=room.Gear(0)+4*room.Gear(1)+16*room.Gear(2);
        if(equipment && state==cabinGear)return;
        if(equipment)Destroy(equipment.gameObject);
        cabinGear=state;
        equipment=new GameObject("Пульт").transform;
        equipment.SetParent(cabin,false);
        equipment.localPosition=ConsolePoint;
        equipment.localScale=Vector3.one*1.52f;
        equipment.localRotation=Quaternion.Euler(0,facing,0);
        StudioEquipment(equipment);
    }
    void ExitCabin(){
        if(voiceOpen)CloseVoice();
        insideCabin=decorating=studio=album=history=false;
        view.orthographic=false;
        Destroy(cabin.gameObject);
        equipment=null;
        var me=heroes[MySlot];
        me.position=IslandFloor(WalkPlots(Avoid(doorPosition)));
        me.position+=Vector3.up*(FloorHeight(me.position)-me.position.y);
        last[MySlot]=me.position;
        me.rotation=Quaternion.Euler(0,yaw,0);
        focus=me.position+Vector3.up*1.14f;
        velocity=Vector3.zero;
        Checkpoint(true);
        Cue("Lift");
    }
    void CabinCamera(){
        view.orthographicSize=Mathf.Max(5.05f,5.75f/view.aspect);
        var direction=Quaternion.Euler(37,0,0);
        view.transform.SetPositionAndRotation(CabinOrigin+Vector3.up*1.38f+direction*Vector3.back*14,direction);
    }
    void OpenConsole(){
        studio=sequencer=true;
        album=history=decorating=false;
    }
    void CabinUpdate(Keyboard k){
        room.Update(doorPosition,0);
        if(!room.HomeReady || !room.Connected || room.StudioCell<0){ExitCabin();return;}
        RefreshEquipment();
        bool close=k!=null && k.escapeKey.wasPressedThisFrame;
        bool tab=k!=null && k.tabKey.wasPressedThisFrame;
        if(voiceOpen)VoiceInput(k);
        else if(studio){
            if(close || tab)studio=history=album=false;
            else{
                EditBeat(k);
                if(!album && k!=null && k.pKey.wasPressedThisFrame)sound.Toggle(room);
            }
        }else if(k!=null){
            if(k.bKey.wasPressedThisFrame || close && decorating)decorating=!decorating;
            else if(decorating){
                if(k.rKey.wasPressedThisFrame)propTurn=(propTurn+1)%4;
            }else if(close){ExitCabin();return;}
            else if(tab)OpenConsole();
            else if(k.vKey.wasPressedThisFrame)OpenVoice();
            else{
                if(k.pKey.wasPressedThisFrame)sound.Toggle(room);
                WalkCabin(k);
                if(k.eKey.wasPressedThisFrame){
                    if(ByExit){ExitCabin();return;}
                    if(ByMic)OpenVoice();
                    else if(ByDesk)OpenConsole();
                }
            }
        }
        Walk(MySlot,false);
        sound.Update(room);
        IslandMix();
    }
    void WalkCabin(Keyboard k){
        var me=heroes[MySlot];
        Vector3 input=new((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),0,
            (k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0));
        if(input.sqrMagnitude==0)return;
        var previous=me.position;
        var p=CabinFeet+input.normalized*Mathf.Min(.22f,Time.deltaTime*(k.leftShiftKey.isPressed?5:3.3f));
        p.z=Mathf.Clamp(p.z,-3.15f,2.99f);
        p.x=Mathf.Clamp(p.x,-4.12f,4.12f);
        // Keep the passage between the door, desk stool and mic stand clear.
        if(p.z>1.82f && Mathf.Abs(p.x)<1.81f){
            if(Mathf.Abs(CabinFeet.x)>=1.81f)p.x=Mathf.Sign(p.x)*1.81f;
            else p.z=1.82f;
        }
        p=Outside(p,new Vector3(0,0,1.68f),.73f);
        p=Outside(p,MicPoint,.66f);
        for(int i=0;i<PlaceCount;i++)if(furnitureSlots[i])p=Outside(p,PropPlace(i),.84f);
        me.position=CabinOrigin+p;
        me.rotation=Quaternion.RotateTowards(me.rotation,Quaternion.LookRotation(input),Time.deltaTime*650);
        Footfall(MySlot,previous,me.position,me.position);
    }
    // Zero = empty. Each piece has four orientations, stored clockwise from the aisle.
    void PlaceProp(int index,int value){
        if(furnitureSlots[index])Destroy(furnitureSlots[index].gameObject);
        furnitureSlots[index]=null;
        if(value<1 || value>Props.Length*4)value=0;
        profile.furnishings[index]=value;
        if(value==0)return;
        var item=furnitureSlots[index]=FurniturePart(cabin,Props[(value-1)/4]);
        item.localPosition=PropPlace(index);
        float towardAisle=index<5?-65:index<10?65:180;
        item.localRotation=Quaternion.Euler(0,facing+towardAisle+90*((value-1)%4),0);
    }
    void CabinHud(float w,float h,float scale){
        float x=w*.5f;
        Fill(new Rect(x-484,14,968,58),ink);
        Caption(new Rect(x-461,20,280,46),"Студия    ·    "+System.DateTime.Now.ToString("HH:mm"),22,paper);
        if(MenuButton(new Rect(x-179,22,148,42),decorating?"Готово   B":"Декор   B",decorating))decorating=!decorating;
        if(MenuButton(new Rect(x-21,22,151,42),"Пульт   Tab")){OpenConsole();return;}
        if(MenuButton(new Rect(x+140,22,179,42),"Текст и голос   V",!decorating)){OpenVoice();return;}
        if(MenuButton(new Rect(x+329,22,143,42),"На остров")){ExitCabin();return;}
        if(!decorating){
            if(ByDesk && CanConnect && MenuButton(new Rect(x-161,h-181,322,43),FriendsCaption(),Invitations>0)){OpenSocial();return;}
            if(ByDesk && MenuButton(new Rect(x-161,h-231,322,43),"Волна   L")){OpenWave();return;}
            if(ByDesk && MenuButton(new Rect(x-161,h-131,322,43),MailCaption(),true)){OpenMailbox();return;}
            ShowLyrics(x,81);
            string tip=ByExit?"E    Выйти на остров":ByMic?"E    Записать голос":ByDesk?"E    Открыть пульт":
                "W A S D    Ходить     ·     E    У стола, микрофона или выхода";
            Fill(new Rect(x-340,h-76,680,52),ink);
            Label(new Rect(x-340,h-76,680,52),profileError??tip,18,amber);
            return;
        }
        for(int i=0;i<fittings.Length;i++){
            bool on=fittings[i].gameObject.activeSelf;
            if(MenuButton(new Rect(x-594,106+50*i,208,42),(on?"−  ":"+  ")+FittingNames[i],on)){
                fittings[i].gameObject.SetActive(!on);
                profile.furnishings[PlaceCount+i]=on?0:1;
                Checkpoint(true);
            }
        }
        for(int i=0;i<PlaceCount;i++){
            Vector3 pt=view.WorldToScreenPoint(CabinOrigin+PropPlace(i)+Vector3.up*.29f);
            bool clear=chosenProp==Props.Length;
            bool replace=!clear && furnitureSlots[i];
            float width=replace?84:48;
            var button=new Rect(pt.x/scale-width*.5f,h-pt.y/scale-19,width,38);
            bool allowed=clear?furnitureSlots[i]!=null:(CabinFeet-PropPlace(i)).sqrMagnitude>.8f;
            if(MenuButton(button,clear?"×":replace?"Сменить":"+",false,allowed)){
                PlaceProp(i,clear?0:1+4*chosenProp+propTurn);
                Checkpoint(true);
                Cue(clear?"Lift":"Build");
            }
        }
        Fill(new Rect(x-596,h-100,1192,88),ink);
        Label(new Rect(x-587,h-99,1174,34),profileError??"Выбери предмет и место. Занятый предмет заменится.   ·   R   Повернуть перед установкой",16,paper);
        for(int i=0;i<=Props.Length;i++){
            if(MenuButton(new Rect(x-583+i*142,h-63,135,40),i==Props.Length?"Убрать":PropNames[i],chosenProp==i))chosenProp=i;
        }
        if(MenuButton(new Rect(x+419,h-63,163,40),"Поворот   "+90*propTurn+"°",false,chosenProp<Props.Length))
            propTurn=(propTurn+1)%4;
    }
}
