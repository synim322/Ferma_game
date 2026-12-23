using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor.Build.Reporting;
public static partial class IslandBuild {
    static Transform Group(string name,float x,float z){
        var t=new GameObject(name).transform; t.position=new Vector3(x,0,z); return t;
    }
    static Transform Shape(Transform root,string color,float x,float y,float z,float a,float b,float c,PrimitiveType type=PrimitiveType.Sphere){
        var obj=GameObject.CreatePrimitive(type);
        Object.DestroyImmediate(obj.GetComponent<Collider>());
        var t=obj.transform; t.SetParent(root,false); t.localPosition=new Vector3(x,y,z); t.localScale=new Vector3(a,b,c);
        string path="Assets/Palette/"+color+".mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!mat){
            ColorUtility.TryParseHtmlString("#"+color,out var tint);
            mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=tint};
            mat.SetFloat("_Smoothness",.13f); AssetDatabase.CreateAsset(mat,path);
        }
        obj.GetComponent<Renderer>().sharedMaterial=mat; return t;
    }
    const string bark="79465A",green="48957D",pink="FF91AB",gold="FFCA54",cream="FFF1CF",dark="342E50",water="57D5D6";
    static void Tree(Transform t,string tint){
        Shape(t,bark,0,1.2f,0,.4f,1.35f,.4f,PrimitiveType.Cylinder);
        for(int i=-1;i<=1;i++){
            Shape(t,bark,i*.38f,1.78f,0,.22f,.92f,.22f,PrimitiveType.Cylinder).localEulerAngles=new Vector3(0,0,-i*35);
            Shape(t,tint,i,2.7f-Mathf.Abs(i)*.45f,i*.36f,2.5f,1.92f,2.3f);
            Shape(t,i==0?"FFD4CE":tint,i*.73f,3.24f-Mathf.Abs(i)*.4f,0,2,1.3f,1.8f);
        }
    }
    static Transform Hero(string tint,float x){
        var t=Group("Musician",x,-3);
        Shape(t,tint,0,.56f,0,.72f,.81f,.56f);
        Shape(t,dark,0,1.22f,0,1.14f,1.1f,1.04f);
        Shape(t,"FFCEAB",0,1.17f,.19f,1,.91f,.86f);
        Shape(t,dark,0,1.55f,.34f,1,.36f,.56f);
        Shape(t,tint,0,1.68f,0,1.18f,.54f,1.09f);
        Shape(t,gold,0,1.98f,0,.29f,.29f,.29f);
        for(int i=-1;i<=1;i+=2){
            Shape(t,dark,.19f*i,1.21f,.589f,.075f,.125f,.06f);
            Shape(t,pink,.305f*i,1.11f,.515f,.119f,.059f,.07f);
            Shape(t,gold,.54f*i,1.3f,0,.25f,.53f,.47f);
            Shape(t,dark,.65f*i,1.3f,0,.1f,.32f,.32f);
            Shape(t,cream,.36f*i,.58f,0,.21f,.38f,.25f);
            Shape(t,dark,.17f*i,.15f,.05f,.28f,.33f,.43f);
        }
        return t;
    }
    // Explicit regeneration only. Regular builds use the saved Spring scene.
    public static void Build(){
        if(!AssetDatabase.IsValidFolder("Assets/Palette")) AssetDatabase.CreateFolder("Assets","Palette");
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var game=Group("Island Session",0,0).gameObject.AddComponent<Garden>();
        var island=Group("Meadow",0,0);
        Shape(island,"69BAC8",0,-1.15f,0,160,.15f,160,PrimitiveType.Cylinder);
        Shape(island,"F7CC90",0,-.8f,0,21,.58f,21,PrimitiveType.Cylinder);
        Shape(island,"92D38E",0,-.24f,0,19,.24f,19,PrimitiveType.Cylinder);
        Random.InitState(41);
        for(int i=0;i<36;i++){
            float a=i*2.39996f,r=Random.Range(15f,34f);
            Shape(island,i%2==0?"7496AF":"96BDCE",Mathf.Cos(a)*r,-2,Mathf.Sin(a)*r,9,Random.Range(5f,16f),8);
        }
        for(int i=0;i<13;i++){
            float a=i*.47f;
            var t=Group("Grove",Mathf.Cos(a)*9.4f,Mathf.Sin(a)*9.4f);
            Tree(t,i%3==0?pink:green); t.localScale=Vector3.one*Random.Range(.63f,1.1f);
        }
        for(int i=0;i<170;i++){
            float a=Random.value*6.28f,r=Random.Range(5.5f,9.3f);
            float x=Mathf.Cos(a)*r,z=Mathf.Sin(a)*r;
            Shape(island,i%3==0?cream:i%3==1?gold:"64B58B",x,.055f,z,.16f,.21f,.16f);
        }
        var flower=Group("Drums",-1.65f,0);
        Shape(flower,green,0,.59f,0,.12f,1.4f,.12f);
        for(int i=0;i<8;i++)Shape(flower,pink,.43f*Mathf.Cos(i*.7854f),1.23f+.43f*Mathf.Sin(i*.7854f),0,.5f,.5f,.28f);
        Shape(flower,gold,0,1.23f,-.15f,.67f,.67f,.37f);
        var bass=Group("Bass",1.65f,0);
        Shape(bass,cream,0,.48f,0,.82f,1.15f,.82f);
        Shape(bass,"9F73ED",0,1,0,1.84f,1.16f,1.84f);
        for(int i=-1;i<=1;i++)Shape(bass,cream,i*.51f,1.26f,-.76f+Mathf.Abs(i)*.18f,.21f,.21f,.21f);
        var brook=Group("Spring",-4,3);
        Shape(brook,water,0,.005f,0,3.2f,.17f,2.7f);
        for(int i=0;i<8;i++)Shape(brook,"74809D",1.35f*Mathf.Cos(i*.785f),.13f,1.22f*Mathf.Sin(i*.785f),.59f,.44f,.56f);
        for(int i=0;i<4;i++)Shape(brook,"AAFFFA",0,.3f+i*.29f,0,.39f-i*.06f,.29f,.39f-i*.06f);
        var keys=Group("Piano",4,3);Tree(keys,pink);
        game.spots=new[]{flower,bass,brook,keys};
        game.heroes=new[]{Hero("F07053",-.4f),Hero("4A94F2",1)};
        var cam=Group("Main Camera",0,-9).gameObject.AddComponent<Camera>();
        cam.transform.position=new Vector3(0,4.6f,-9); cam.transform.rotation=Quaternion.Euler(27,0,0);
        cam.clearFlags=CameraClearFlags.SolidColor; cam.backgroundColor=new Color(1,.8f,.73f); cam.fieldOfView=54;
        cam.gameObject.AddComponent<AudioListener>(); cam.tag="MainCamera";game.view=cam;
        var sun=Group("Afternoon",0,0).gameObject.AddComponent<Light>();
        sun.type=LightType.Directional;sun.intensity=1.65f; sun.color=new Color(1,.88f,.76f);sun.shadows=LightShadows.Soft;
        sun.transform.rotation=Quaternion.Euler(48,-38,0);
        RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.74f,.74f,.89f);
        RenderSettings.fog=true; RenderSettings.fogMode=FogMode.Linear; RenderSettings.fogStartDistance=11;RenderSettings.fogEndDistance=42;RenderSettings.fogColor=cam.backgroundColor;
        PlayerSettings.companyName="Synim"; PlayerSettings.productName="Island Jam";
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=720;
        PlayerSettings.runInBackground=true;
        AssetDatabase.SaveAssets();
        PopulateSpring(scene,game);
    }
    [MenuItem("Island/Build Windows")]
    public static void BuildExisting(){
        AudioChecks.Run();
        PlayerSettings.bundleVersion="0.21.0";
        AssetDatabase.SaveAssets();
        var report=BuildPipeline.BuildPlayer(new[]{"Assets/Scenes/Spring.unity"},"Builds/Windows/IslandJam.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
        if(report.summary.result!=BuildResult.Succeeded)throw new System.Exception("Player build failed");
    }
}
