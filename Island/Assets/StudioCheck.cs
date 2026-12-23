using System;
using UnityEngine;

// Isolated fixture for the editor and -studiotest clients on the test ports.
public sealed partial class IslandRoom {
    public void SeedStudioCheck(bool withPattern=true){
        if(!testing || !LocalAuthority)throw new InvalidOperationException();
        bank[4]=bank[5]=1<<StudioJob;
        for(int i=0;i<3;i++)bank[Expansion+i]=1;
        bank[Expansion+House]=UnixNow-1;
        plots[24]=FurnitureValue(StudioKit,0);
        Collected=32;Next=Current=withPattern?1<<25:0;
        Revision++;Record(0,Discover);
        SendSingerScroll(UnixNow);
        for(int i=0;i<3;i++){
            int due=SingerSeconds;
            if(due<(i==0?59:i*10800-1) || due>(i==0?7200:i*21600))throw new Exception("Vocal timer");
            int role=bank[Expansion+VocalLetter];
            if(KnowsSinger(role))throw new Exception("Repeated scroll");
            int cell=i*2;
            plots[cell]=FurnitureValue(VocalDecor[role,0],0);
            plots[cell+1]=FurnitureValue(VocalDecor[role,1],0);
            layoutRevision++;
            if(CanSing(role+1))throw new Exception("Voice before letter");
            bank[Expansion+VocalDue]=UnixNow;
            Act(ReadSinger);
            if(!CanSing(role+1))throw new Exception("Voice after scroll");
            int tile=plots[cell];plots[cell]=0;layoutRevision++;
            if(CanSing(role+1))throw new Exception("Voice without pair");
            plots[cell]=tile;layoutRevision++;
        }
        WorkTick();
        Save();
        if(SaveFailed || !HomeReady)throw new Exception("Studio fixture");
    }
#if UNITY_EDITOR
    public static void LegacyStudioFixture(string path){
        var d=JsonUtility.FromJson<Draft>(System.IO.File.ReadAllText(path));
        d.format=7;d.singles=null;d.listeners=null;
        Array.Resize(ref d.supplies,BankSize-3);
        System.IO.File.WriteAllText(path,JsonUtility.ToJson(d));
    }
#endif
}

public partial class Garden {
    bool studioTest;
    float studioWait;
    int studioPhase;
    void StudioCheck(){
        void Require(bool ok,string detail){
            if(!ok){Debug.LogError("STUDIO FAIL "+detail);Application.Quit(1);throw new Exception(detail);}
        }
        if(Time.realtimeSinceStartup>100){Require(false,"Timeout "+studioPhase+" "+room.Result+" "+mixStatus);return;}
        if(Time.unscaledTime<studioWait || !room.Connected || !room.HomeReady || room.Sending)return;
        studioWait=Time.unscaledTime+.55f;
        void Shot(string name){
            if(room.Host && Array.Exists(Environment.GetCommandLineArgs(),s=>s=="-studioshots"))
                ScreenCapture.CaptureScreenshot(System.IO.Path.GetFullPath(
                System.IO.Path.Combine(Application.dataPath,"../../Studio-"+name+".png")));
        }
        switch(studioPhase){
            case 0:
                if(!room.Together)return;
                Creator(false);
                profile.name=room.Host?"Лето":"Луна";profile.recorder=true;
                EnterIsland();
                RefreshBuildings();EnterCabin();
                Require(insideCabin && Array.TrueForAll(profile.furnishings,n=>n==0),"empty room");
                Shot("Empty");break;
            case 1:
                for(int i=0;i<Props.Length;i++)PlaceProp(i,i*4+1+i%4);
                for(int i=0;i<fittings.Length;i++)profile.furnishings[PlaceCount+i]=1;
                ExitCabin();EnterCabin();
                Require(equipment && equipment.parent==cabin && equipment.childCount>=4,"equipment after re-entry");
                for(int i=0;i<Props.Length;i++)Require(furnitureSlots[i] && profile.furnishings[i]==i*4+1+i%4,"prop restore");
                Require(Array.TrueForAll(fittings,t=>t.gameObject.activeSelf),"fittings");
                Shot("Cabin");break;
            case 2:
                OpenVoice();Line.notes="";
                for(int j=0;j<8;j++)PickWord((j+MySlot)%5);
                Line.beat=room.Host?1:2;Line.layerBeat=true;
                Line.singer=room.Host?1:3;ChooseVocal(Verse.Singer);
                Require(sound.Vocals.Active && Line.mode==Verse.Singer,"word game");
                SwitchMix(1);Shot("Singers");break;
            case 3:
                SwitchMix(2);Line.pan=room.Host?-2:2;Line.shift=-20;Line.beatDb=-4;Line.voiceDb=-1;
                RefreshMix();Shot("Levels");break;
            case 4:
                SwitchMix(3);
                if(!room.Host && !room.FriendPart.Active)return;
                SendStudio(IslandRoom.Operation.Share,"",Line);break;
            case 5:
                if(!room.PairReady)return;
                Require(room.FriendPart.verse.pan==-Line.pan && room.MyPart.verse.shift==-20,"duet mix");
                Shot("Duet");
                if(room.Host)SendStudio(IslandRoom.Operation.Propose,"Летняя волна");
                break;
            case 6:
                SwitchMix(4);Shot("Publish");
                if(!room.Host){
                    if(string.IsNullOrEmpty(room.Proposal))return;
                    SendStudio(IslandRoom.Operation.Approve,room.Proposal);
                }
                break;
            case 7:
                if(room.Catalog.Count==0)return;
                var song=room.Catalog[0];
                Require(song.Duo && room.Coins==IslandRoom.SongReward && song.song.harmony.singer==3,"release");
                SwitchMix(5);Shot("Release");
                if(!room.Host){
                    // An independent listener on the second client, using a fresh temporary profile.
                    CloseVoice();ExitCabin();OpenHome();Creator(false);
                    profile.name="Слушатель";profile.recorder=true;
                    EnterIsland();EnterCabin();OpenVoice();SwitchMix(5);
                    Require(!song.Own(profile.artist),"profile identity");
                    ListenTo(song.song,song.id);
                    Require(master && song.song.verse.beat==1 && Math.Abs(master.length-3840f/song.song.bpm)<.02f,"16-bar master");
                }
                break;
            case 8:
                if(room.Catalog[0].audience!=1)return;
                Require(room.Coins==IslandRoom.SongReward+IslandRoom.ListenerReward,"payout");
                Shot("Audience");
                Debug.Log("STUDIO DUO PASS slot="+MySlot+" "+room.Catalog[0].Credits+" coins="+room.Coins);
                studioWait=Time.unscaledTime+1.5f;break;
            default:Application.Quit();return;
        }
        Debug.Log("Studio phase "+studioPhase+" "+room.Result);
        studioPhase++;
    }
}
