using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Command=WaveNetwork.Command;

public partial class Garden {
    bool socialOpen;
    int friendPage;
    string removeId;
    WaveTrack selectedArtist;
    string FriendsCaption()=>jam!=null?"Совместная студия   F":Invitations>0?"Заявки в друзья  ·  "+Invitations+"   F":"Друзья на ноутбуке   F";
    void OpenSocial(WaveTrack track=null){
        EndOrbit();sound.StopPreview();
        selectedArtist=track;socialOpen=true;removeId=null;friendPage=0;
        if(jam?.active==true){StopWave();jamTitle=jam.title;}
        if(WaveConnected)socialStatus="";
    }
    void CloseSocial(){
        StopJamPreview();
        socialOpen=false;selectedArtist=null;
    }
    bool SocialInput(Keyboard k){
        if(!Visiting && !CanConnect)return false;
        if(tour?.islandFlight==true){
            tour.elapsed+=Time.unscaledDeltaTime;
            if(k!=null && k.escapeKey.wasPressedThisFrame)FlyHome();
            else if(tour.elapsed>=5 || k!=null && k.spaceKey.wasPressedThisFrame)EndTrip();
            return true;
        }
        if(!socialOpen && k!=null && !PanelOpen && !voiceOpen && !decorating && tour==null &&
           recording<0 && !mailOpen && !waveOpen && k.fKey.wasPressedThisFrame &&
           (Visiting || AtLaptop || jam!=null)){
            OpenSocial();
        }
        if(!socialOpen){
            if(Visiting && k!=null && k.escapeKey.wasPressedThisFrame){FlyHome();return true;}
            return false;
        }
        if(k!=null && k.escapeKey.wasPressedThisFrame){
            if(!Visiting)destinationId="";
            CloseSocial();return true;
        }
        if(!Visiting)WaveTick();
        if(jamPlayer && jamPlayer.isPlaying)sound.Broadcast=true;
        room.Update(insideCabin?doorPosition:heroes[MySlot].position,0);
        sound.Update(room);
        IslandMix();
        return true;
    }
    bool SocialUI(float w,float h){
        if(tour?.islandFlight==true){
            float left=w*.5f-350;
            Round(new Rect(left,h-135,700,99),ink,16);
            Caption(new Rect(left+25,h-126,415,50),profile.island+"   →   "+visitingName,19,paper);
            Round(new Rect(left+25,h-67,396,7),blackout,4);
            Round(new Rect(left+25,h-67,Mathf.Max(1,396*tour.elapsed/5),7),colors[2],4);
            if(MenuButton(new Rect(left+445,h-109,230,47),"Пропустить   Space"))EndTrip();
            return true;
        }
        if(socialOpen){
            float x=(w-1080)*.5f,y=(h-618)*.5f;
            Round(new Rect(0,0,w,h),new Color(.018f,.055f,.1f,.68f),0);
            Round(new Rect(x,y,1080,618),ink,22);
            WaveMark(x+36,y+43,1,colors[2]);
            string heading=jam?.active==true?"Общая студия":selectedArtist==null?"Друзья и острова":"Волна   /   "+ShortWave(selectedArtist.song.title,28);
            Caption(new Rect(x+84,y+17,800,52),heading,26,paper);
            if(MenuButton(new Rect(x+900,y+22,154,42),"Назад   Esc")){
                if(!Visiting)destinationId="";
                CloseSocial();return true;
            }
            if(!WaveConnected)ConnectionPanel(x,y);
            else if(jam?.active==true)JamPanel(x,y);
            else if(selectedArtist!=null)ArtistPanel(x,y);
            else FriendsPanel(x,y);
            Caption(new Rect(x+32,y+560,1018,38),SocialBusy?"Отправляю…":socialStatus,16,amber);
            return true;
        }
        if(!waveOpen && tour==null && !PanelOpen && !insideCabin && !voiceOpen)VisitorNames(w,h);
        if(Visiting){
            Round(new Rect(w*.5f-417,16,834,65),ink,14);
            WeatherBadge(w-336,96,false);
            Caption(new Rect(w*.5f-395,22,430,51),visitingName+"  ·  В гостях  ·  "+(visitors.Length+1)+"/"+IslandCapacity,20,paper);
            if(MenuButton(new Rect(w*.5f+14,26,190,44),jam==null?"В студию   F":jam.active?"Студия   F":"Запрос   F",true))OpenSocial();
            if(MenuButton(new Rect(w*.5f+214,26,189,44),"Домой   Esc"))FlyHome();
            Label(new Rect(0,h-67,w,38),"WASD   Прогулка      ·      Пробел   Танец      ·      Менять остров может только хозяин",17,paper);
            return true;
        }
        if(!waveOpen && tour==null && !PanelOpen && !voiceOpen && !decorating && recording<0){
            if(jam!=null){
                var guest=ContactFor(jam.guest);
                if(MenuButton(new Rect(w*.5f-240,86,480,45),jam.active?"Открыть общую студию   F":
                    (guest?.name??"Друг")+" хочет записать трек   F",true)){OpenSocial();return true;}
            }else if(visitors.Length>0 && !insideCabin){
                Round(new Rect(w-235,h-179,211,38),ink,10);
                Label(new Rect(w-235,h-179,211,38),"На острове   "+(1+visitors.Length)+"/"+IslandCapacity,16,paper);
            }
        }
        return false;
    }
    void ConnectionPanel(float x,float y){
        Caption(new Rect(x+54,y+121,960,57),"Острова в «Волне»",28,paper);
        Caption(new Rect(x+54,y+194,967,42),"На сервер отправятся имя, облик, позиция и вид острова. Посещать его смогут только друзья.",18,paper);
        Caption(new Rect(x+54,y+239,967,42),"Треки попадают в эфир после подтверждения. Записи микрофона и черновики остаются у тебя.",18,paper);
        Caption(new Rect(x+54,y+302,958,38),WaveNetwork.Address,16,secondary);
        if(MenuButton(new Rect(x+54,y+373,329,54),network==null?"Подключить профиль":"Повторить подключение",true,
            CanConnect && response==null)){
            if(network==null)ConnectWave();else nextSync=0;
        }
        if(network!=null && MenuButton(new Rect(x+402,y+373,253,54),"Остаться офлайн")){
            if(Visiting)FlyHome();
            profile.waveServer="";Checkpoint(true);DisconnectWave();
            if(waveOpen)CollectWave();
        }
    }
    void ArtistPanel(float x,float y){
        var t=selectedArtist;
        WaveCover(new Rect(x+43,y+107,134,134),t);
        Caption(new Rect(x+211,y+109,820,45),ShortWave(t.artist,43),25,paper);
        Caption(new Rect(x+211,y+160,813,38),t.song.bpm+" BPM    /    "+WaveTime(t.Duration),18,secondary);
        if(!AtLaptop){
            Caption(new Rect(x+45,y+303,950,44),"Подойди к ноутбуку и открой «Волну» клавишей L.",20,amber);
            return;
        }
        if(t.source!=SourceKind.Online){
            Caption(new Rect(x+45,y+267,970,46),"Эту версию услышат все игроки сервера. Голос с микрофона и личный текст не передаются.",18,paper);
            if(MenuButton(new Rect(x+45,y+340,313,54),"Опубликовать в «Волне»",true,!SocialBusy))BroadcastSong(t);
            return;
        }
        void Artist(string id,string name,int offset){
            float top=y+278+offset*72;
            var f=ContactFor(id);
            Caption(new Rect(x+47,top,410,50),name+"   ·   "+id.Substring(0,6),20,paper);
            string text=id==onlineId?"Это ты":f==null?"Добавить в друзья":f.status==1?"Заявка отправлена":f.status==2?"Принять заявку":"Вы друзья";
            if(MenuButton(new Rect(x+595,top,424,50),text,true,!SocialBusy && id!=onlineId && (f==null || f.status==2)))
                EnqueueSocial(new Command(f==null?"invite":"accept"){to=id});
        }
        Artist(t.entry.lead,t.entry.artist,0);
        if(t.entry.Duo)Artist(t.entry.guest,t.entry.partner,1);
        if(MenuButton(new Rect(x+45,y+460,270,45),"Перейти к друзьям"))selectedArtist=null;
    }
    void FriendsPanel(float x,float y){
        if(jam!=null){
            string other=ContactFor(Visiting?jam.host:jam.guest)?.name??"Друг";
            Caption(new Rect(x+46,y+145,975,50),Visiting?"Запрос отправлен. Ждём ответа.":other+" приглашает записать общий трек",24,paper);
            Caption(new Rect(x+46,y+210,975,44),"Общая студия откроет новый проект. Домашние треки и остров останутся без изменений.",18,secondary);
            if(!Visiting && MenuButton(new Rect(x+46,y+322,312,51),"Принять и начать",true,!SocialBusy)){
                StopWave();EnqueueSocial(new Command("allow"));
            }
            if(MenuButton(new Rect(x+375,y+322,270,51),Visiting?"Отозвать запрос":"Отклонить",false,!SocialBusy))
                EnqueueSocial(new Command("end"));
            return;
        }
        if(Visiting){
            bool here=ContactFor(destinationId)?.online==true;
            bool available=room.StudioUnlocked && room.StudioCell>=0;
            Caption(new Rect(x+46,y+139,930,50),"Записать трек с хозяином острова",26,paper);
            Caption(new Rect(x+46,y+204,975,44),!here?"Хозяин сейчас не на острове.":!available?"На острове ещё нет студии.":
                "После согласия у каждого будет по две партии. Выпуск подтверждают оба музыканта.",18,secondary);
            if(MenuButton(new Rect(x+46,y+324,327,52),"Отправить запрос",true,available && here && !SocialBusy))
                EnqueueSocial(new Command("ask"));
            return;
        }
        if(!AtLaptop){
            Caption(new Rect(x+46,y+162,950,45),"Друзья, заявки и полёты доступны на ноутбуке в студии. Подойди к нему и нажми F.",19,paper);
            return;
        }
        Caption(new Rect(x+32,y+77,996,36),"Дружба даёт право на визит. Для общей студии нужно отдельное приглашение.",17,secondary);
        if(contacts.Length==0)Label(new Rect(x+28,y+244,1020,44),"Открой «Волну» и нажми имя исполнителя под треком, чтобы добавить его в друзья.",19,paper);
        int lastPage=Math.Max(0,(contacts.Length-1)/5);
        friendPage=Math.Min(friendPage,lastPage);
        for(int i=0;i<5 && friendPage*5+i<contacts.Length;i++){
            var f=contacts[friendPage*5+i];
            float top=y+123+70*i;
            Round(new Rect(x+26,top,1028,63),blackout,9);
            Caption(new Rect(x+42,top+3,323,31),ShortWave(f.name,18)+"   ·   "+f.id.Substring(0,6),17,paper);
            Caption(new Rect(x+42,top+32,322,24),ShortWave(f.island,24),15,secondary);
            string status=f.status==1?"Заявка отправлена":f.status==2?"Хочет дружить":(f.online?"Дома":"Не дома")+"  ·  "+f.count+"/"+IslandCapacity;
            Caption(new Rect(x+370,top+7,230,46),status,16,f.status==2 || f.online?colors[2]:secondary);
            bool ready=!SocialBusy && destinationId=="";
            if(f.status==2 && MenuButton(new Rect(x+605,top+9,201,45),"Принять",true,ready))
                EnqueueSocial(new Command("accept"){to=f.id});
            if(f.status==3 && MenuButton(new Rect(x+605,top+9,201,45),f.full?"Нет мест":"Лететь в гости",true,ready && !f.full)){
                destinationId=f.id;socialStatus="Вылетаем…";nextSync=0;
            }
            string text=f.status==1?"Отозвать":f.status==2?"Отклонить":removeId==f.id?"Точно удалить?":"Убрать из друзей";
            if(MenuButton(new Rect(x+816,top+9,224,45),text,false,ready)){
                if(f.status==3 && removeId!=f.id)removeId=f.id;
                else {EnqueueSocial(new Command("remove"){to=f.id});removeId=null;}
            }
        }
        if(MenuButton(new Rect(x+33,y+491,175,44),"Волна   L")){
            CloseSocial();if(!waveOpen)OpenWave();return;
        }
        if(MenuButton(new Rect(x+225,y+491,190,44),"Выйти из сети",false,!SocialBusy && destinationId=="")){
            profile.waveServer="";Checkpoint(true);DisconnectWave();StopWave();
            waveQueue.Clear();waveHistory.Clear();if(waveOpen)CollectWave();return;
        }
        if(MenuButton(new Rect(x+674,y+491,113,44),"Назад",false,friendPage>0))friendPage--;
        Label(new Rect(x+791,y+491,129,44),(friendPage+1)+" / "+(lastPage+1),17,paper);
        if(MenuButton(new Rect(x+925,y+491,120,44),"Дальше",false,friendPage<lastPage))friendPage++;
    }
}
