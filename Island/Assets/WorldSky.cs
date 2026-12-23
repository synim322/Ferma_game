using System;
using UnityEngine;

public partial class Garden {
    int foliageSeason=-1,particleMode;
    ParticleSystem weatherParticles;
    Material weatherMaterial;
    float windSway=1;
    Quaternion sunnyAngle;
    float clearFogStart,clearFogEnd;
    static readonly Color[] SeasonLeaves={
        new(.75f,.91f,1),new(.98f,.58f,.72f),new(.35f,.83f,.31f),new(1,.43f,.095f)
    };
    void DressSeason(int season){
        if(foliageSeason==season)return;
        foliageSeason=season;
        var block=new MaterialPropertyBlock();
        foreach(var (cell,plant,tall,musical) in vegetation){
            foreach(var mesh in plant.GetComponentsInChildren<MeshRenderer>(true)){
                var paints=mesh.sharedMaterials;
                for(int i=0;i<paints.Length;i++){
                    var mat=paints[i];
                    if(!mat || !mat.HasProperty("_BaseColor"))continue;
                    Color c=mat.GetColor("_BaseColor");
                    // Preserve bark, fruit, stones and the bell ornaments.
                    if(c.g<=c.r || c.g<c.b*.82f)continue;
                    float tint=season==0?.72f:season==3?.76f:season==1 && cell%3==0?.53f:.12f;
                    var tone=SeasonLeaves[season]*(.75f+.25f*c.maxColorComponent);
                    var paint=Color.Lerp(c,tone,tint);paint.a=c.a;
                    block.SetColor("_BaseColor",paint);
                    mesh.SetPropertyBlock(block,i);
                }
            }
        }
    }
    void SkyTick(){
        if(InMenu || profile==null)return;
        var c=profile.climate;
        ForecastTick(c);
        DateTime wall=DateTime.Now;
        int season=SeasonIndex(wall.Month,c?.southern==true);
        DressSeason(season);
        bool current=ClimateAge(c)<ExpireSeconds;
        int code=current?c.code:0;
        float clouds=current?Mathf.Clamp01(c.clouds*.01f):0;
        float wind=current?Mathf.Clamp01(c.wind/48f):0;
        windSway=1+1.15f*wind;
        float hour=(float)wall.TimeOfDay.TotalHours;
        float tilt=Mathf.Cos((wall.DayOfYear-172)*2*Mathf.PI/365.25f)*(c?.southern==true?-1:1);
        float dawn=6.5f-tilt*1.5f,dusk=18.5f+tilt*1.5f;
        if(current && c.rise>0 && c.set>c.rise && c.set<1440){
            dawn=c.rise/60f;dusk=c.set/60f;
        }
        float sunlight=Mathf.SmoothStep(0,1,Mathf.InverseLerp(dawn-.72f,dawn+.64f,hour))*
            (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(dusk-.64f,dusk+.72f,hour)));
        float warmth=1-Mathf.Clamp01(Mathf.Min(Mathf.Abs(hour-dawn),Mathf.Abs(hour-dusk))/1.32f);
        float night=1-sunlight;
        bool indoors=insideCabin && tour==null;
        float shade=indoors || building?.28f*night:night;
        float arc=Mathf.InverseLerp(dawn,dusk,hour);
        if(daylight){
            daylight.intensity=dayIntensity*(1-.72f*shade)*(1-.4f*clouds);
            daylight.color=Color.Lerp(Color.Lerp(daySun,new Color(1,.53f,.29f),warmth),
                new Color(.55f,.71f,1),shade);
            daylight.transform.rotation=Quaternion.Euler(14+48*Mathf.Sin(arc*Mathf.PI),-97+171*arc,0);
        }
        RenderSettings.ambientLight=Color.Lerp(dayAmbient,new Color(.36f,.42f,.63f),shade);
        var sky=tour!=null?tour.venueSky:daySky;
        if(tour==null)sky=Color.Lerp(sky,new Color(.45f,.79f,.97f),.68f);
        sky=Color.Lerp(sky,new Color(1,.54f,.38f),warmth);
        sky=Color.Lerp(sky,new Color(.09f,.135f,.32f),night);
        sky=Color.Lerp(sky,new Color(.59f,.68f,.78f)*(1-.64f*night),clouds*.79f);
        sky.a=1;
        view.backgroundColor=RenderSettings.fogColor=sky;
        float haze=Mist(code)?.86f:Snowing(code)?.46f:Wet(code)?.35f:0;
        RenderSettings.fogStartDistance=Mathf.Lerp(clearFogStart,4,haze);
        RenderSettings.fogEndDistance=Mathf.Lerp(clearFogEnd,18,haze);
        int mode=indoors || building || tour?.phase==ShowPhase.Flying?0:Snowing(code)?2:Wet(code)?1:
            season==1?3:season==3?4:season==2 && night>.7f?5:0;
        Vector3 centre=tour!=null?tour.root.position:heroes[MySlot].position;
        WeatherFX(mode,centre,wind,code);
    }
    void ResetSky(){
        WeatherFX(0,Vector3.zero,0,0);
        if(daylight){
            daylight.intensity=dayIntensity;daylight.color=daySun;
            daylight.transform.rotation=sunnyAngle;
        }
        RenderSettings.ambientLight=dayAmbient;
        view.backgroundColor=RenderSettings.fogColor=daySky;
        RenderSettings.fogStartDistance=clearFogStart;RenderSettings.fogEndDistance=clearFogEnd;
    }
    void WeatherFX(int mode,Vector3 centre,float wind,int code){
        if(mode==0){
            if(particleMode!=0 && weatherParticles)weatherParticles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            particleMode=0;return;
        }
        if(!weatherParticles){
            var shader=Resources.Load<Shader>("WeatherSpeck");
            if(!shader)return;
            weatherParticles=new GameObject("Island weather").AddComponent<ParticleSystem>();
            weatherParticles.transform.SetParent(transform,false);
            var renderer=weatherParticles.GetComponent<ParticleSystemRenderer>();
            weatherMaterial=new Material(shader);
            renderer.sharedMaterial=weatherMaterial;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows=false;
        }
        bool rain=mode==1,snow=mode==2,fireflies=mode==5;
        float fall=rain?10:snow?1.55f:fireflies?.13f:1.04f;
        float height=fireflies?1:7;
        float drift=fireflies?.06f:rain?.8f+wind*3:.33f+wind;
        var ps=weatherParticles;
        ps.transform.position=centre+new Vector3(-drift*height/(fall*2),height,0);
        if(mode==particleMode)return;
        ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        particleMode=mode;
        var main=ps.main;
        main.loop=true;main.prewarm=true;main.maxParticles=680;
        main.simulationSpace=ParticleSystemSimulationSpace.World;
        main.startSpeed=0;
        main.startLifetime=fireflies?4:height/fall;
        main.startSize3D=true;
        main.startSizeX=rain?.022f:snow?.067f:fireflies?.043f:.105f;
        main.startSizeY=rain?.26f:snow?.067f:fireflies?.043f:.059f;
        main.startSizeZ=.05f;
        main.startRotation=rain?-.16f:new ParticleSystem.MinMaxCurve(0,Mathf.PI*2);
        main.startColor=rain?new Color(.75f,.89f,1,.48f):snow?new Color(.91f,.97f,1,.9f):
            fireflies?new Color(1,.93f,.37f,.85f):mode==3?new Color(1,.65f,.76f,.86f):new Color(1,.52f,.12f,.88f);
        var shape=ps.shape;
        shape.enabled=true;shape.shapeType=ParticleSystemShapeType.Box;
        shape.scale=new Vector3(19,fireflies?1.2f:.08f,19);
        var velocity=ps.velocityOverLifetime;
        velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;
        velocity.x=drift;velocity.y=fireflies?fall:-fall;velocity.z=.1f;
        var noise=ps.noise;
        noise.enabled=!rain;noise.strength=fireflies?.36f:.25f;noise.frequency=.5f;noise.scrollSpeed=.27f;
        var spin=ps.rotationOverLifetime;
        spin.enabled=mode==3 || mode==4;spin.z=1.6f;
        var emit=ps.emission;
        emit.enabled=true;
        emit.rateOverTime=rain?(code is 305 or 308 or 359 or 389?730:424):snow?96:fireflies?9:7;
        ps.Play();
    }
}
