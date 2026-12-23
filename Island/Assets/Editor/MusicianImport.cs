using UnityEditor;
using UnityEngine;
using System;
using System.Linq;

public class MusicianImport : AssetPostprocessor {
    const string Path="Assets/Models/Resources/Musician.fbx";
    void OnPreprocessModel(){
        if(assetPath!=Path)return;
        var importer=(ModelImporter)assetImporter;
        importer.animationType=ModelImporterAnimationType.Legacy;
        importer.importAnimation=true;
        importer.animationCompression=ModelImporterAnimationCompression.Off;
    }
    void OnPreprocessAnimation(){
        if(assetPath!=Path)return;
        var importer=(ModelImporter)assetImporter;
        var clips=importer.defaultClipAnimations;
        foreach(var clip in clips){
            clip.name=clip.takeName.Split('|').Last();
            clip.wrapMode=WrapMode.Loop;
            clip.loopTime=true;
        }
        importer.clipAnimations=clips;
    }
    [MenuItem("Island/Check musician")]
    public static void Check(){
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(Path);
        var instance=UnityEngine.Object.Instantiate(model);
        var mesh=new Mesh();
        try{
            var skins=instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Debug.Log("WARDROBE "+string.Join(",",skins.Select(s=>s.name)));
            var renderer=skins.Single(s=>s.name=="PicoMesh");
            foreach(var part in new[]{"Beanie","Cap","Jacket","Eyes","RoundEyes","Song","Smile","Curls","Bangs","Satchel","Cassette","Phones"})
                if(!skins.Any(s=>s.name==part))throw new Exception("Missing part "+part);
            var clips=AssetDatabase.LoadAllAssetsAtPath(Path).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__")).ToArray();
            Debug.Log("MUSICIAN clips="+string.Join(",",clips.Select(c=>c.name))+" bones="+renderer.bones.Length);
            foreach(var m in skins.SelectMany(s=>s.sharedMaterials))
                if(!m || !m.name.StartsWith("Tint_"))throw new Exception("Invalid musician material");
            var foot=renderer.bones.First(t=>t.name=="FootL");
            foreach(string name in new[]{"Walk","Run","Idle","Dance"}){
                var clip=clips.Single(c=>c.name==name);
                if(!clip.legacy || clip.length<=0)throw new Exception(name+" missing animation");
                Vector3 start=default;float travel=0;
                for(int i=0;i<=12;i++){
                    clip.SampleAnimation(instance,i*clip.length/12);
                    if(i==0)start=foot.position;
                    travel=Mathf.Max(travel,Vector3.Distance(start,foot.position));
                    if(i==0 && name=="Walk"){
                        var bounds=new Bounds(foot.position,Vector3.zero);
                        foreach(var skin in skins){
                            skin.BakeMesh(mesh,false);
                            foreach(var p in mesh.vertices)bounds.Encapsulate(skin.transform.TransformPoint(p));
                        }
                        Debug.Log("MUSICIAN world="+bounds+" left foot="+foot.position);
                        if(bounds.size.y<1.8f || bounds.size.y>2.4f)throw new Exception("Musician scale");
                    }
                }
                Debug.Log($"MUSICIAN {name} duration={clip.length} travel={travel}");
                if(travel<.001f || (name=="Walk" && travel<.25f) || Vector3.Distance(start,foot.position)>.01f)
                    throw new Exception("Broken loop: "+name);
            }
        }finally{
            UnityEngine.Object.DestroyImmediate(mesh);
            UnityEngine.Object.DestroyImmediate(instance);
        }
    }
}
