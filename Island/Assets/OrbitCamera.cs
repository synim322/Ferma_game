using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public partial class Garden {
    bool orbiting, waitForRelease;
    Vector2 previousPointer;
    readonly List<Renderer> cover=new();
    bool PanelOpen=>islandPanel!=Panel.None||studio||map||inventory||building;

    void SetupOrbit(){
        aim=Quaternion.Euler(pitch,yaw,0);
        arm=distance;
        // The pavilion roof, monitor and large coastal props have no physics colliders.
        foreach(var r in desk.GetComponentsInChildren<Renderer>())
            if(r.bounds.max.y>1.3f)cover.Add(r);
        foreach(var root in gameObject.scene.GetRootGameObjects()){
            if(root.name!=CoastName[0] && root.name!=CoastName[1])continue;
            foreach(var r in root.GetComponentsInChildren<Renderer>())
                if(r.bounds.max.y>1.08f)cover.Add(r);
        }
        foreach(var t in spots)
            foreach(var r in t.GetComponentsInChildren<Renderer>())
                if(r.bounds.max.y>1.1f)cover.Add(r);
        if(test){
            // Both automated clients run hidden. Keep only the test process reading its virtual device.
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            simMouse=InputSystem.AddDevice<Mouse>();
            InputSystem.EnableDevice(simMouse);
        }
    }
    void EndOrbit(){
        if(!orbiting)return;
        orbiting=false;
        if(!test){
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
        }
    }
    void OnApplicationFocus(bool focused){
        if(!focused)CancelCapture();
        if(!focused && !test){EndOrbit();waitForRelease=true;}
    }
    void OnDisable(){
        CancelCapture();
        EndOrbit();
        foreach(var r in cover)if(r)r.forceRenderingOff=false;
    }
    void ReadOrbit(Transform me,Keyboard k){
        Mouse m=test?simMouse:Mouse.current;
        bool pressed=m!=null && m.rightButton.isPressed;
        if(!pressed)waitForRelease=false;
        if(PanelOpen || (!test && (!Application.isFocused || (k!=null && k.escapeKey.wasPressedThisFrame)))){
            EndOrbit();waitForRelease=pressed;return;
        }
        if(!pressed || waitForRelease)EndOrbit();
        else if(!orbiting){
            orbiting=true;
            previousPointer=m.position.ReadValue();
            if(!test){
                Cursor.lockState=CursorLockMode.Locked;
                Cursor.visible=false;
            }
        }else{
            Vector2 delta=m.delta.ReadValue();
            var pos=m.position.ReadValue();
            if(delta.sqrMagnitude<.0001f && !test && Cursor.lockState!=CursorLockMode.Locked)
                delta=pos-previousPointer;
            previousPointer=pos;
            yaw=Mathf.Repeat(yaw+delta.x*.23f*sensitivity,360);
            pitch=Mathf.Clamp(pitch-delta.y*.19f*sensitivity,9,72);
        }
        if(m!=null){
            float scroll=m.scroll.y.ReadValue();
            if(scroll!=0){
                float steps=Mathf.Abs(scroll)>10?scroll/120f:scroll;
                distance=Mathf.Clamp(distance-steps*.8f,3.2f,12);
            }
        }
        if(!test && k!=null && k.rKey.wasPressedThisFrame){
            yaw=me.eulerAngles.y;pitch=35;distance=7.6f;
        }
    }
    void LateUpdate(){
        if(room==null || room.Server)return;
        SkyTick();
        if(tour!=null){TourCamera();return;}
        if(waveOpen)return;
        UpdateHand();
        if(InMenu){PreviewCamera();return;}
        if(insideCabin){CabinCamera();return;}
        if(building){BuildCamera();return;}
        Transform me=heroes[room.Host?0:1];
        if(PanelOpen)EndOrbit();
        float dt=Time.unscaledDeltaTime;
        focus=Vector3.SmoothDamp(focus,me.position+Vector3.up*1.14f,ref velocity,.09f,Mathf.Infinity,dt);
        aim=Quaternion.Slerp(aim,Quaternion.Euler(pitch,yaw,0),1-Mathf.Exp(-23*dt));
        Vector3 back=aim*Vector3.back;
        float limit=distance;
        if(Physics.SphereCast(focus,.22f,back,out var hit,distance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            limit=Mathf.Max(1.75f,hit.distance-.12f);
        arm=Mathf.Min(limit,Mathf.Lerp(arm,limit,1-Mathf.Exp(-7*dt)));
        view.transform.SetPositionAndRotation(focus+back*arm,aim);
        Ray ray=new Ray(focus,back);
        foreach(var r in cover){
            if(!r || !r.gameObject.activeInHierarchy)continue;
            Bounds b=r.bounds;
            b.Expand(.32f);
            r.forceRenderingOff=b.IntersectRay(ray,out float d) && d<arm+.1f;
        }
        if(test)TestOrbit();
    }

    // Queue mouse events on a virtual device only for the isolated two-client test.
    Mouse simMouse;
    int cameraFrame;
    bool cameraPassed,pressedOK,turnedOK,releasedOK;
    float startYaw,turnedYaw;
    void EndCameraTest(){
        if(simMouse!=null && simMouse.added)InputSystem.RemoveDevice(simMouse);
    }
    void TestOrbit(){
        if(cameraFrame>9)return;
        if(Time.unscaledTime<.55f)return;
        int n=cameraFrame++;
        Debug.Log($"Orbit sample {n} enabled={simMouse.enabled} right={simMouse.rightButton.isPressed} movement={simMouse.delta.ReadValue()}");
        if(n==0)startYaw=yaw;
        if(n==1)pressedOK=orbiting;
        if(n==5){
            turnedYaw=yaw;
            turnedOK=Mathf.Abs(Mathf.DeltaAngle(startYaw,yaw))>20 && pitch>40 && distance<7.5f;
        }
        if(n==6)releasedOK=!orbiting && Mathf.Abs(Mathf.DeltaAngle(turnedYaw,yaw))<.01f;
        if(n==9){
            float actual=Mathf.Abs(Mathf.DeltaAngle(startYaw,view.transform.eulerAngles.y));
            cameraPassed=pressedOK && turnedOK && releasedOK && actual>2 && !orbiting;
            Debug.Log($"ORBIT pass={cameraPassed} pressed={pressedOK} delta={turnedYaw-startYaw} pitch={pitch} zoom={distance} released={releasedOK} camera={actual}");
            yaw=0;pitch=35;distance=7.6f;
            return;
        }
        var state=new MouseState{delta=n==0?Vector2.zero:new Vector2(32,-12),scroll=n==2?new Vector2(0,120):Vector2.zero};
        InputSystem.QueueStateEvent(simMouse,state.WithButton(MouseButton.Right,n<5));
    }
}
