using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public partial class Garden {
    static readonly string[] Cities={"Тихий порт","Сакура","Неоновый берег"};
    static readonly string[] Venues={"Остров маяка","Город-сад","Клуб на крыше"};
    static readonly string[] VenueModels={"TourPort","TourGarden","TourCity"};
    static readonly int[] Seats={8,16,32};
    static readonly string[] Encores={"Мёд и соль","Лепестки","Последний трамвай"};
    readonly List<WaveTrack> program=new();
    int setIndex;
    TourState tour;
    AudioSource stageMusic;
    AudioClip clapClip;
    enum ShowPhase { Flying, Soundcheck, Performing, Result }
    sealed class TourState {
        public ShowPhase phase;
        public WaveTrack track;
        public Transform root,plane,prop,performer;
        public Animation dance;
        public AudioSource crowdSound;
        public Light[] spots=new Light[2];
        public readonly List<Transform> band=new();
        public Transform[] fans;
        public Vector3[] positions;
        public Color sky,venueSky;
        public bool fog,encore,orthographic,islandFlight;
        public Vector3 cameraPosition;
        public Quaternion cameraRotation;
        public float elapsed,beat,responseUntil;
        public int crowd,initial,best,attempt=-1,hits,targets,streak,lastHit=-2;
        public float cheerUntil;
        public string response="";
    }
    int Capacity=>Seats[destination];
    void AddEncores(){
        string[] lines={"03012241","30241042","24401302"};
        for(int i=0;i<3;i++){
            if(Wave.best[i]<Seats[i])continue;
            var t=IslandRadio((i+1)%3+1,Encores[i],92+12*i,lines[i],lines[(i+2)%3]);
            t.key="tour."+i;
            t.artist=Cities[i]+"  /  Бис";
            tracks.Add(t);
        }
    }
    void RefreshSet(){
        program.Clear();
        foreach(var t in tracks)if(t.perform && t.source!=SourceKind.Radio)program.Add(t);
        setIndex=Mathf.Max(0,program.FindIndex(t=>t.key==waveTrack?.key));
    }

    void Depart(){
        if(!mailOpen || !AtLaptop || !room.Connected || tour!=null || destination<0 || destination>=Seats.Length ||
            setIndex<0 || setIndex>=program.Count || !Invited(destination) ||
            !Wave.invitations[destination].accepted || profileBlocked || profileError!=null)return;
        // Re-check the repertoire at departure in case a recording was removed.
        string selected=program[setIndex].key;
        CollectWave();RefreshSet();
        int index=program.FindIndex(t=>t.key==selected);
        if(index<0){waveNotice="Запись больше недоступна. Выбери другую песню.";return;}
        setIndex=index;
        var song=program[setIndex];
        var clip=WaveClip(song);
        if(!clip)return;
        if(!stageMusic)stageMusic=IslandSource();
        if(!clapClip){
            var clap=FieldSounds.Pad(0,2);
            clapClip=AudioClip.Create("Хлопок зала",clap.Length,1,StudioRender.Rate,false);
            clapClip.SetData(clap,0);
        }
        stageMusic.clip=clip;
        tour=new TourState{
            track=song,sky=view.backgroundColor,fog=RenderSettings.fog,
            orthographic=view.orthographic,cameraPosition=view.transform.position,cameraRotation=view.transform.rotation,
            targets=PopBand.Bars(song.song)*2,best=Wave.best[destination],
            initial=Capacity/4+Mathf.Min(Capacity/4,Wave.best[destination]/4)
        };
        tour.crowd=tour.initial;
        waveOpen=mailOpen=false;waveNotice="";
        WaveTick();
        StopEffects();
        RenderSettings.fog=false;
        view.orthographic=false;
        try{
            TourScene();
        }catch(Exception e){
            Debug.LogWarning("Гастроли • "+e.Message);
            EndTrip();waveOpen=mailOpen=true;
            waveNotice="Не удалось загрузить сцену. Проверь модели Tour в Resources/Coast.";
        }
    }
    void EndTrip(){
        if(tour==null)return;
        if(stageMusic){
            stageMusic.Stop();
            if(stageMusic.clip)Destroy(stageMusic.clip);
            stageMusic.clip=null;
        }
        if(tour.root)Destroy(tour.root.gameObject);
        if(view){
            view.backgroundColor=tour.sky;
            view.orthographic=tour.orthographic;
            view.transform.SetPositionAndRotation(tour.cameraPosition,tour.cameraRotation);
        }
        RenderSettings.fog=tour.fog;
        tour=null;
    }
    void ReturnFlight(){
        EndTrip();
        WaveTick();
    }
    void Land(){
        tour.phase=ShowPhase.Soundcheck;
        tour.plane.gameObject.SetActive(false);
        tour.elapsed=0;
    }
    void StartShow(){
        tour.phase=ShowPhase.Performing;
        tour.elapsed=tour.beat=0;
        tour.hits=0;tour.attempt=-1;tour.response="";
        tour.crowd=tour.initial;
        if(tour.dance && tour.dance.GetClip("Dance")){
            tour.dance.Play("Dance");
            tour.dance["Dance"].speed=0;
        }
        stageMusic.Play();
    }
    void FinishShow(){
        var s=tour;
        s.phase=ShowPhase.Result;
        if(s.dance && s.dance.GetClip("Idle"))s.dance.CrossFade("Idle",.25f);
        s.elapsed=0;
        s.encore=s.best<Capacity && s.crowd==Capacity;
        Wave.shows++;
        Wave.best[destination]=Mathf.Max(s.best,s.crowd);
        var invitation=Wave.invitations[destination];
        invitation.accepted=false;
        invitation.closed=true;
        invitation.releases=PersonalReleases();
        invitation.compositions=room.RecordedMusic;
        if(s.encore || s.crowd>s.best && s.crowd<Capacity && s.hits>0)
            OfferShow(destination,true);
        // An NPC audience is local progression only. No listener or currency operation.
        SaveWave();
        DeliverInvitations();
    }
    float ResponseWindow=>Mathf.Min(.4f,tour.track.song.bpm*.0033f);
    void Clap(){
        var s=tour;
        int n=(int)(s.beat/2);
        if(n>=s.targets || n==s.attempt)return;
        s.attempt=n;
        float offset=s.beat-(2*n+1);
        s.responseUntil=Time.unscaledTime+.46f;
        if(Mathf.Abs(offset)>ResponseWindow){
            s.response=offset<0?"Чуть раньше":"Чуть позже";
            return;
        }
        s.streak=s.lastHit==n-1?s.streak+1:1;
        s.lastHit=n;
        s.response=s.streak>=3?"Зал в такт!  × "+s.streak:"В ритм!";
        if(s.streak>=3)s.cheerUntil=Time.unscaledTime+.66f;
        s.hits++;
        s.crowdSound.PlayOneShot(clapClip,.63f*fxLevel*fxLevel);
        // Leave room for one missed cue in eight, even on the shortest loop.
        int needed=s.targets-s.targets/8;
        s.crowd=s.initial+(Capacity-s.initial)*Math.Min(s.hits,needed)/needed;
    }
    void TourInput(Keyboard k){
        var s=tour;
        bool space=k!=null && k.spaceKey.wasPressedThisFrame;
        if(k!=null && k.escapeKey.wasPressedThisFrame){ReturnFlight();return;}
        s.elapsed+=Time.unscaledDeltaTime;
        switch(s.phase){
            case ShowPhase.Flying:
                if(s.elapsed>=5 || space)Land();
                break;
            case ShowPhase.Soundcheck:
                if(space)StartShow();
                break;
            case ShowPhase.Performing:
                // Read the actual audio playhead, including after a frame hitch.
                if(!stageMusic.isPlaying){
                    if(s.elapsed>.1f)FinishShow();
                    return;
                }
                s.beat=stageMusic.timeSamples/(float)stageMusic.clip.frequency*s.track.song.bpm/60;
                if(space)Clap();
                break;
        }
    }

    void TourScene(){
        var s=tour;
        s.root=new GameObject(Cities[destination]).transform;
        s.crowdSound=s.root.gameObject.AddComponent<AudioSource>();
        s.crowdSound.playOnAwake=false;
        s.crowdSound.spatialBlend=0;
        s.root.position=new Vector3(1800,0,1800);
        view.backgroundColor=s.venueSky=new[]{new Color(.44f,.83f,.97f),new Color(.99f,.79f,.75f),new Color(.21f,.16f,.43f)}[destination];
        FurniturePart(s.root,"TourSea"+destination);
        if(!s.islandFlight)FurniturePart(s.root,VenueModels[destination]);
        s.plane=FurniturePart(s.root,"TourPlane");
        s.prop=FurniturePart(s.plane,"TourProp");
        s.prop.localPosition=new Vector3(0,.1f,2.1f);
        for(int j=0;j<15;j++){
            float side=j%2==0?1:-1;
            var cloud=FurniturePart(s.root,"TourCloud");
            cloud.localPosition=new Vector3(side*(7+j%5),5.2f+j%4,-23+4*j);
            cloud.localScale=Vector3.one*(1.08f+.39f*(j%3));
        }
        if(s.islandFlight)return;
        s.performer=Instantiate(heroes[MySlot],s.root,false);
        s.performer.gameObject.SetActive(true);
        s.performer.localScale=Vector3.one;
        s.dance=s.performer.GetComponentInChildren<Animation>();
        if(s.dance && s.dance.GetClip("Idle"))s.dance.Play("Idle");
        foreach(var r in s.performer.GetComponentsInChildren<Renderer>(true))r.forceRenderingOff=false;
        for(int i=0;i<2;i++){
            var lamp=s.spots[i]=new GameObject("Рампа").AddComponent<Light>();
            lamp.type=LightType.Point;
            lamp.transform.SetParent(s.root,false);
            lamp.transform.localPosition=new Vector3(i==0?-1.85f:1.85f,2.1f,-.58f);
            lamp.range=4.2f;
            lamp.color=colors[(destination*2+i)%colors.Length];
        }
        var line=s.track.song.verse;
        if(line!=null && line.mode==Verse.Singer){
            void Bring(int singer){
                if(singer>=1 && singer<=SingerModels.Length)
                    s.band.Add(FurniturePart(s.root,SingerModels[singer-1]));
            }
            Bring(line.singer);
            if(line.GroupActive){Bring(line.chorusSinger);Bring(line.backingSinger);}
        }
        s.fans=new Transform[Capacity];s.positions=new Vector3[Capacity];
        int columns=Capacity==8?4:8;
        for(int i=0;i<Capacity;i++){
            int seat=i*5%Capacity;
            float x=(seat%columns-(columns-1)*.5f)*(columns==4?1.32f:.95f);
            float z=1.38f+seat/columns*1.04f-.048f*x*x;
            s.positions[i]=new Vector3(x,0,z);
            var fan=s.fans[i]=FurniturePart(s.root,"TourFan"+(i%3));
            fan.localPosition=s.positions[i]+Vector3.forward*3;
            fan.gameObject.SetActive(i<s.crowd);
        }
    }
    void TourCamera(){
        var s=tour;
        var origin=s.root.position;
        if(s.phase==ShowPhase.Flying){
            float u=Mathf.Clamp01(s.elapsed/5);
            float side=(destination-1)*6;
            var pos=new Vector3(side*(1-u),8.6f-4.1f*u+.3f*Mathf.Sin(7*u),38-29*u);
            s.plane.localPosition=pos;
            s.plane.localRotation=Quaternion.Euler(6,180+side*2,11*Mathf.Sin(6*u));
            s.prop.localRotation=Quaternion.Euler(0,0,1250*s.elapsed);
            var offset=new Vector3(6*Mathf.Cos(2.2f*u)+1,2.5f+2*u,5+3*u);
            view.transform.position=origin+pos+offset;
            view.transform.LookAt(origin+pos+Vector3.back*(1+5*u));
            return;
        }
        bool live=s.phase==ShowPhase.Performing;
        float beat=live?s.beat:Time.unscaledTime*1.4f;
        float swing=Mathf.Sin(beat*Mathf.PI),bounce=1-Mathf.Cos(beat*2*Mathf.PI);
        float pan=1.34f*Mathf.Sin(Time.unscaledTime*.36f);
        view.transform.position=origin+new Vector3(pan,6.52f,12.05f);
        view.transform.LookAt(origin+new Vector3(0,1.28f,-.35f));
        if(live && s.dance && s.dance.GetClip("Dance")){
            s.dance["Dance"].normalizedTime=beat%2*.5f;
            s.dance.Sample();
        }
        float cheer=live?Mathf.SmoothStep(0,1,(s.cheerUntil-Time.unscaledTime)*1.6f):0;
        for(int i=0;i<2;i++){
            var lamp=s.spots[i];
            lamp.intensity=live?2.45f+1.6f*(i==0?swing:-swing)+cheer*2:.83f;
            lamp.color=Color.Lerp(colors[(destination*2+i)%colors.Length],new Color(1,.76f,.37f),cheer);
            lamp.transform.localPosition=new Vector3((i==0?-1:1)*(1.85f+.64f*swing),2.1f,-.58f+.62f*cheer);
        }
        s.performer.localPosition=new Vector3(.075f*swing,.67f+.013f*bounce,-1.47f);
        s.performer.localRotation=Quaternion.Euler(0,10*swing,live?4*swing:0);
        for(int j=0;j<s.band.Count;j++){
            var artist=s.band[j];
            artist.localPosition=new Vector3(j==0?-1.35f:j==1?1.35f:-.84f,.74f+.14f*bounce,j==2?-3.09f:-1.84f);
            artist.localRotation=Quaternion.Euler(0,-12*swing,8*swing);
        }
        float dt=Time.unscaledDeltaTime;
        for(int j=0;j<s.crowd;j++){
            var fan=s.fans[j];
            if(!fan.gameObject.activeSelf)fan.gameObject.SetActive(true);
            var target=s.positions[j];
            float hop=Mathf.Max(0,Mathf.Sin((beat+.09f*(j%3))*Mathf.PI*2));
            if(live || s.phase==ShowPhase.Result)target.y=(.18f+.27f*cheer)*hop;
            fan.localPosition=Vector3.MoveTowards(fan.localPosition,target,dt*6.5f);
            fan.localRotation=Quaternion.Euler(12*cheer*swing,180+target.x*7,(8+15*cheer)*Mathf.Sin(j+beat*Mathf.PI));
        }
    }
}
