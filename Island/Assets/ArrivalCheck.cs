using UnityEngine;
using System.IO;
using System;

public partial class Garden {
    bool arrivalTest;
    int checkStep;
    float checkTime;
    int waitingPlot=-1;
    double growthDeadline;
    double pausedAt;
    void ArrivalCheck(){
        if(Time.unscaledTime<checkTime)return;
        checkTime=Time.unscaledTime+.7f;
        void Require(bool ok,string detail){
            if(!ok){Debug.LogError("ARRIVAL FAIL "+detail);Application.Quit(1);throw new Exception(detail);}
        }
        void WaitForGrowth(int plot){
            Require(!room.Dry(plot),"irrigation "+plot);
            waitingPlot=plot;
            growthDeadline=Time.realtimeSinceStartupAsDouble+6;
        }
        // Crop timers use wall time. Rendering the previous shot can take most of a frame.
        if(waitingPlot>=0 && room.FieldSeconds(waitingPlot)>0){
            Require(Time.realtimeSinceStartupAsDouble<growthDeadline,"growth timeout "+waitingPlot);
            return;
        }
        waitingPlot=-1;
        void Shot(string name){
            ScreenCapture.CaptureScreenshot(Path.Combine(Application.dataPath,"../../"+name+"-screen.png"));
        }
        switch(checkStep++){
            case 0:break;
            case 1:
                Require(intro.Playing && intro.On(0,0),"menu start");
                intro.Flip(0,0);intro.Mute(1);intro.Toggle();
                Require(!intro.Playing && !intro.On(0,0) && intro.Muted(1),"menu controls");
                intro.Reset();intro.Toggle();
                Require(intro.Playing && intro.On(0,0) && !intro.Muted(1),"menu reset");
                ChooseTempo(120);
                Require(intro.Tempo==120,"tempo selection");
                Shot("Home09");break;
            case 2:
                SetRhythm(true);Shot("Rhythm");break;
            case 3:
                Require(intro.ThemePlaying,"title music");
                Creator(false);
                Require(!rhythmOpen,"rhythm closed for creator");
                profile.name="Лея";profile.island="Остров мелодий";
                foreach(int i in new[]{0,2,3,5,7,9,12})profile.look=Cycle(profile.look,i,1);
                Wear(MySlot,profile.look);
                break;
            case 4:Shot("Create09");break;
            case 5:EnterIsland();break;
            case 6:
                Require(!intro.Playing && !intro.ThemePlaying && room.Next==0 && room.Tempo==120,"shared menu tempo");
                TakeRecorder();heroes[0].position=new Vector3(-.4f,-2,-3);break;
            case 7:
                Require(heroes[0].position.y>=0,"ground");
                Require(!islandMusic || theme.volume>0,"walk theme");
                if(room.PlotAt(12)==0){
                    Require(!room.HasBench && !room.LegacyGarden && !desk.gameObject.activeSelf &&
                        !shoots[0].parent.gameObject.activeSelf && !spots[3].gameObject.activeSelf && !spots[2].gameObject.activeSelf &&
                        !relics[0].gameObject.activeSelf && !relics[1].gameObject.activeSelf && historic.TrueForAll(t=>!t.activeInHierarchy),"empty start");
                    CaptureCamera("NewIsland012");
                    var pos=view.transform.position;var rot=view.transform.rotation;
                    bool fog=RenderSettings.fog;RenderSettings.fog=false;
                    view.orthographic=true;view.orthographicSize=29;
                    view.transform.SetPositionAndRotation(new Vector3(0,60,-7),Quaternion.Euler(90,0,0));
                    CaptureCamera("EmptyMap012");
                    RenderSettings.fog=fog;view.orthographic=false;view.transform.SetPositionAndRotation(pos,rot);
                    room.Update(room.Guide,0);room.Act(IslandRoom.Accept);
                    foreach(int n in new[]{0,1,2,3,4,5,8,9,10,11,12,14,16}){
                        room.Update(IslandLand.Nodes[n],0);room.Act(IslandRoom.Forage+n);
                    }
                    room.Update(room.Guide,0);room.Act(IslandRoom.Claim);
                    room.Act(IslandRoom.SetBench+8);
                    room.Update(room.BenchPoint,0);
                    room.Act(IslandRoom.Craft);room.Act(IslandRoom.Craft+1);
                    room.Act(IslandRoom.Order);
                    room.Act(IslandRoom.PlantKey(12,0));
                    Require(room.Dry(12),"seed");
                    room.Update(PlotPosition(12),0);
                    room.Act(IslandRoom.Irrigate+12);
                    checkStep--;WaitForGrowth(12);break;
                }
                room.Update(PlotPosition(12),0);
                room.Act(IslandRoom.Pick+12);Require(room.Owns(0) && !room.Owns(2),"harvest");
                room.Act(IslandRoom.Step);room.Act(IslandRoom.Fill);
                studio=true;break;
            case 8:
                Require(room.Collected==1 && room.Next==15,"record");
                Require(theme.volume==0 && surf.volume==0,"silent studio");
                Checkpoint(true);
                var saved=JamProfiles.Read(profileFile).saves[0];
                Require(saved.recorder && saved.look==profile.look && saved.name=="Лея" && saved.position.y>=0,"profile");
                sound.Toggle(room);pausedAt=sound.Position;break;
            case 9:
                Require(sound.Paused && sound.Position==pausedAt,"pause");
                Shot("Paused09");break;
            case 10:
                sound.Toggle(room);
                Require(!sound.Paused && Math.Abs(sound.Position-pausedAt)<.05,"resume");break;
            case 11:
                Require(sound.Position>pausedAt+.4,"clock");
                studio=false;inventory=true;bagTab=3;libraryPads=true;break;
            case 12:Shot("Recorder09");break;
            case 13:
                inventory=false;
                studio=album=true;
                songTitle="Мелодия сакуры";
                Require(room.SaveSong(0,songTitle),"first song");
                Shot("Album09");break;
            case 14:
                studio=album=false;
                room.Dispose();
                room=new IslandRoom(true,profileFile+".room");
                OpenHome();
                Require(room.Next==0 && library.saves.Count==1,"separate island");
                EnterIsland();
                Require(room.StepMask(0)==1 && room.Collected==1 && room.Next==15 && pageMode==ScreenMode.Play && room.Tempo==120,"continue");
                break;
            case 15:
                Require(room.SongTotal==1 && room.Songs[0].title==songTitle && room.Songs[0].bpm==120,"album continue");
                int[] cells={30,26,32,15,24};
                room.Update(room.BenchPoint,0);
                foreach(int item in new[]{0,1,1,2,2,3,3,3,3})Require(room.CraftDecor(item),"craft decor");
                room.Update(IslandLand.Start,0);
                for(int j=0;j<5;j++)Require(room.Build(cells[j],1+j*4),"build");
                foreach(int tile in new[]{3,10,17,31,38,45,23,25})Require(room.Build(tile,17),"path");
                foreach(int pot in new[]{19,36,40})Require(room.Build(pot,13),"pot");
                Require(room.Build(16,9) && room.Build(22,5),"border");
                ToggleBuild();buildCentre=Lagoon;break;
            case 16:
                Require(view.orthographic && !RenderSettings.fog && shown[30]==1 && shown[24]==17,"building view");
                for(int j=0;j<49;j++)
                    Require(PlotUnderMouse(view.WorldToScreenPoint(PlotPosition(j)))==j,"plot "+j);
                CaptureCamera("MeadowView012");
                float size=view.orthographicSize;view.orthographicSize=29;
                var original=view.transform.position;
                view.transform.position+=Vector3.forward*10;
                CaptureCamera("Land012");
                view.transform.position=original;view.orthographicSize=size;
                Shot("Meadow010");break;
            case 17:
                ToggleBuild();
                Require(!view.orthographic && RenderSettings.fog==walkFog && theme.volume==0 && surf.volume==0,"composition isolation");
                heroes[0].position=Lagoon+Vector3.back*2.6f;
                focus=heroes[0].position+Vector3.up*1.14f;
                break;
            case 18:
                CaptureCamera("WalkView012");
                Require(NewSound && walkHint!=null,"ambient reminder on arrival");
                Shot("AmbientHint");
                sound.Walking=true;
                checkTime=Time.unscaledTime+2.1f;
                break;
            case 19:
                Require(sound.Faded && theme.volume>0 && room.StepMask(0)==1,"local island listening");
                checkTime=Time.unscaledTime+2.1f;
                break;
            case 20:
                Require(NewSound && walkHint==null,"ambient reminder expires");
                Shot("QuietWalk");
                break;
            case 21:
                studio=true;
                break;
            case 22:
                Require(!sound.Walking && theme.volume==0 && !sound.Faded,"grid restored");
                studio=false;
                heroes[0].position=new Vector3(-.4f,0,-3);
                focus=heroes[0].position+Vector3.up*1.14f;
                break;
            case 23:
                CaptureCamera("Garden012");
                Shot("GardenHUD012");break;
            case 24:
                marker=0;Shot("Route");break;
            case 25:
                marker=-1;islandPanel=Panel.Actions;Shot("IslandMenu");break;
            case 26:
                Back();islandPanel=Panel.Jobs;Shot("Jobs012");break;
            case 27:
                Back();heroes[0].position=IslandLand.Nodes[6];break;
            case 28:
                room.Act(IslandRoom.Forage+6);
                heroes[0].position=IslandLand.Nodes[7];break;
            case 29:
                room.Act(IslandRoom.Forage+7);
                heroes[0].position=room.BenchPoint+Vector3.back*1.36f;break;
            case 30:
                Require(room.Done(0) && room.Accepted(0),"jobs");
                Require(room.HasBench && bench.gameObject.activeSelf,"saved bench");
                Require(farmHint!=null && walkHint==farmHint,"nearby action");
                Shot("NearBench");break;
            case 31:
                islandPanel=Panel.Bench;Shot("Bench012");break;
            case 32:
                islandPanel=Panel.Shop;room.Act(IslandRoom.Order+1);
                Shot("Shop012");break;
            case 33:
                Require(room.Stock(1)==1 && room.Tool(1),"shop");
                Back();
                recipe=6;ToggleBuild();BuildInput(null);ToggleBuild();
                room.Act(IslandRoom.PlantKey(33,1));
                heroes[0].position=PlotPosition(33)+new Vector3(1.46f,0,-1.34f);
                focus=heroes[0].position+Vector3.up*1.14f;
                break;
            case 34:
                Require(room.Dry(33) && shown[33]==22 && placed[33] && placed[33].childCount==4,"new field");
                room.Act(IslandRoom.Irrigate+33);
                WaitForGrowth(33);break;
            case 35:
                CaptureCamera("Field012");
                OpenPause();Shot("Pause012");break;
            case 36:
                Require(sound.Paused && islandPanel==Panel.Pause,"pause menu");
                islandPanel=Panel.Settings;Shot("Options012");break;
            case 37:
                Back();GoHome();break;
            case 38:
                Require(InMenu && intro.Playing,"back to home");
                EnterIsland();break;
            case 39:
                Require(room.Accepted(0) && room.Tool(0) && room.PlotAt(33)==22 &&
                    !room.Dry(33) && room.FieldSeconds(33)==0 && !sound.Paused,"continue nursery");
                room.Act(IslandRoom.Pick+33);
                Require(room.Owns(5) && room.PlotAt(33)==0,"new pad");
                break;
            case 40:
                Require(!placed[33] && cover.TrueForAll(r=>r),"no stale camera objects after harvest");
                Debug.Log("ARRIVAL PASS");
                profileBlocked=true;
                string draft=profileFile+".room."+profile.id+".json";
                File.Delete(draft);File.Delete(draft+".bak");
                File.Delete(profileFile);File.Delete(profileFile+".bak");
                Application.Quit(0);break;
        }
    }
}
