using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static partial class IslandBuild {
    static Transform Box(Transform root,string color,float x,float y,float z,float a,float b,float c){
        return Shape(root,color,x,y,z,a,b,c,PrimitiveType.Cube);
    }
    static void PopulateSpring(UnityEngine.SceneManagement.Scene scene,Garden game){
        foreach(var hero in game.heroes){
            for(int side=0;side<2;side++){
                hero.GetChild(10+6*side).name="Hand"+side;
                hero.GetChild(11+6*side).name="Shoe"+side;
            }
        }
        foreach(var root in scene.GetRootGameObjects()){
            if(root.name=="Grove" || root.name=="Piano"){
                var col=root.AddComponent<SphereCollider>(); col.center=new Vector3(0,2.7f,0); col.radius=1.67f;
                var trunk=root.AddComponent<CapsuleCollider>(); trunk.center=Vector3.up; trunk.height=2; trunk.radius=.27f;
            }
        }
        var desk=game.desk=Group("Listening pavilion",0,6.1f);
        for(int i=-6;i<=6;i++)Box(desk,i%2==0?"DF996C":"EBAC79",i*.44f,.04f,0,.425f,.13f,3.8f);
        for(int s=-1;s<=1;s+=2){
            for(int z=-1;z<=1;z+=2)Box(desk,bark,2.48f*s,1.66f,1.36f*z,.18f,3.4f,.18f).gameObject.AddComponent<BoxCollider>();
            Box(desk,"AA534E",s*1.52f,3.68f,0,3.35f,.2f,4.4f).localEulerAngles=new Vector3(0,0,-s*16);
            Box(desk,bark,s*2.6f,3.27f,0,.65f,.2f,4.45f);
            Box(desk,dark,1.55f*s,.84f,0,.69f,1.44f,.65f);
            foreach(float y in new[]{.62f,1.23f}){
                Shape(desk,gold,1.55f*s,y,-.33f,.51f,.51f,.07f);
                Shape(desk,dark,1.55f*s,y,-.37f,.29f,.29f,.07f);
            }
            Box(desk,bark,.92f*s,.55f,0,.12f,1,.62f);
        }
        Box(desk,dark,0,4.17f,0,.3f,.23f,4.6f);
        Box(desk,bark,0,3.13f,-1.43f,5.63f,.24f,.24f);
        Box(desk,cream,0,1.5f,1.54f,5,2.85f,.1f);
        for(int i=-5;i<=5;i++)Box(desk,bark,i*.48f,1.53f,1.44f,.075f,2.94f,.09f);
        Box(desk,bark,0,1,0,2.44f,.14f,1.1f);
        Box(desk,dark,0,1.48f,.23f,1.44f,.81f,.15f);
        Box(desk,"369595",0,1.48f,.14f,1.31f,.68f,.03f);
        game.meters=new Transform[10];
        for(int i=0;i<10;i++){
            Box(desk,cream,(i-4.5f)*.17f,1.13f,-.27f,.15f,.08f,.48f);
            if(i%3!=0)Box(desk,dark,(i-5)*.17f,1.18f,-.16f,.08f,.07f,.27f);
            game.meters[i]=Box(desk,i%2==0?gold:cream,(i-4.5f)*.122f,1.47f,.11f,.075f,.3f,.03f);
        }
        game.lamps=new Transform[5];
        for(int i=0;i<5;i++){
            float x=(i-2)*1.07f;
            Box(desk,dark,x,2.88f,-1.54f,.044f,.53f,.044f);
            game.lamps[i]=Shape(desk,i%2==0?"FF735A":gold,x,2.56f,-1.54f,.43f,.57f,.43f);
            Box(desk,dark,x,2.27f,-1.54f,.2f,.07f,.2f);
        }
        var plot=game.plot=Group("Bellflower bed",0,1.95f);
        Box(plot,"8E5846",0,.055f,0,1.85f,.14f,1.24f);
        for(int s=-1;s<=1;s+=2){
            Box(plot,"DC935B",0,.15f,s*.67f,2,.29f,.12f);
            Box(plot,"DC935B",s*.96f,.15f,0,.12f,.29f,1.34f);
        }
        var plant=game.plant=Group("Chimes",0,1.95f);
        plant.position+=Vector3.up*.12f;
        for(int i=-1;i<=1;i++){
            float y=1.44f-.4f*Mathf.Abs(i);
            Shape(plant,green,i*.47f,y/2,0,.075f,y*1.15f,.075f);
            Shape(plant,"42B887",i*.47f+.12f,.4f,0,.24f,.57f,.19f).localEulerAngles=Vector3.back*42;
            Shape(plant,gold,i*.47f,y-.17f,0,.23f,.23f,.23f);
            Shape(plant,water,i*.47f,y,0,.54f,.42f,.54f);
            Shape(plant,cream,i*.47f,y-.1f,0,.59f,.11f,.59f);
        }
        var pet=game.pet=Group("Mochi",-4.1f,-1.25f);
        Shape(pet,cream,0,.53f,0,1.2f,1.13f,1.02f);
        for(int s=-1;s<=1;s+=2){
            Shape(pet,cream,.28f*s,1.21f,0,.32f,.92f,.33f).localEulerAngles=Vector3.back*s*18;
            Shape(pet,pink,.28f*s,1.23f,-.08f,.18f,.64f,.24f).localEulerAngles=Vector3.back*s*18;
            Shape(pet,dark,.19f*s,.64f,-.47f,.095f,.15f,.08f);
            Shape(pet,pink,.31f*s,.51f,-.43f,.19f,.085f,.08f);
            Shape(pet,cream,.32f*s,.13f,-.24f,.36f,.25f,.37f);
        }
        Shape(pet,"B56A62",0,.55f,-.51f,.11f,.08f,.08f);
        Shape(pet,gold,0,.25f,-.44f,.22f,.22f,.22f);
        Random.InitState(893);
        game.grass=new Transform[95];
        for(int i=0;i<game.grass.Length;i++){
            float a=Random.Range(0f,6.28f),r=Random.Range(3.1f,8.5f);
            var grass=game.grass[i]=Group("Sedge",Mathf.Sin(a)*r,Mathf.Cos(a)*r);
            if(Mathf.Abs(grass.position.x)<3 && grass.position.z>3.9f)grass.position+=Vector3.right*3;
            for(int j=-1;j<2;j++)
                Shape(grass,j==0?"70B879":"449E72",j*.086f,.132f,0,.095f,.4f,.075f).localEulerAngles=Vector3.back*j*31;
            if(i%3==0)Shape(grass,i%2==0?pink:cream,0,.36f,0,.18f,.18f,.18f);
        }
        const string path="Assets/Scenes/Spring.unity";
        EditorSceneManager.SaveScene(scene,path);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(path,true)};
        BuildExisting();
    }
}
