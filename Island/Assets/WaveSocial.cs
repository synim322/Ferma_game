using System;
using System.Threading.Tasks;
using UnityEngine;
using Command=WaveNetwork.Command;
using Contact=WaveNetwork.Contact;

public partial class Garden {
    WaveNetwork network;
    Task<string> response;
    Command sent,queued;
    Contact[] contacts=Array.Empty<Contact>();
    IslandRoom.Release[] publicSongs=Array.Empty<IslandRoom.Release>();
    WaveNetwork.Session jam;
    string onlineId="",catalogId="",socialStatus="",sceneId="";
    float nextSync,sceneAt,lastReply;
    int postedRevision;
    bool WaveConnected=>network!=null && onlineId!="" && Time.unscaledTime-lastReply<10;
    bool CanConnect=>!test && !arrivalTest && !studioTest && !dedicated && !profileBlocked && PersonalRoom.LocalAuthority;
    bool SocialBusy=>queued!=null || sent!=null && sent.op!="poll";
    Contact ContactFor(string id)=>Array.Find(contacts,c=>c.id==id);
    int Invitations=>Array.FindAll(contacts,c=>c.status==2).Length;
    void ResumeWaveNetwork(){
        if(CanConnect && profile.waveServer==WaveNetwork.ServerId)ConnectWave();
    }
    void ConnectWave(){
        if(!CanConnect || network!=null)return;
        try{
            network=new WaveNetwork(profile.artist);
            socialStatus="Подключение к «Волне»…";
            sceneAt=nextSync=0;
        }catch(Exception e) when(e is System.IO.IOException || e is UnauthorizedAccessException ||
            e is ArgumentException || e is UriFormatException){
            socialStatus="Проверь адрес сервера и файл ключа профиля.";
        }
    }
    void DisconnectWave(){
        if(network!=null && profile!=null && response==null){
            _=network.Send(new Command("bye"){name=profile.name,island=profile.island});
        }
        if(Visiting){room.Dispose();room=homeRoom;homeRoom=null;}
        ClearVisitors();
        network=null;response=null;sent=queued=null;
        onlineId=catalogId=destinationId=socialStatus=sceneId="";
        contacts=Array.Empty<Contact>();
        publicSongs=Array.Empty<IslandRoom.Release>();
        jam=null;socialOpen=false;selectedArtist=null;
        StopJamPreview();
    }
    void EnqueueSocial(Command cmd){
        if(!WaveConnected || SocialBusy)return;
        if(jam!=null){cmd.session=jam.id;cmd.version=jam.version;}
        queued=cmd;nextSync=0;socialStatus="";
    }
    void NetworkTick(){
        if(network==null)return;
        if(response!=null){
            if(!response.IsCompleted)return;
            var task=response;response=null;
            var request=sent;sent=null;
            WaveNetwork.Reply reply=null;
            if(task.IsCompletedSuccessfully){
                try{reply=JsonUtility.FromJson<WaveNetwork.Reply>(task.Result);}
                catch(ArgumentException){ }
            }else if(task.IsFaulted){_=task.Exception;}
            if(reply==null || string.IsNullOrEmpty(reply.me) && string.IsNullOrEmpty(reply.error)){
                socialStatus="Сервер недоступен. Повтор через 5 секунд.";
                sceneAt=0;queued=null;
                if(!WaveConnected || !Visiting && destinationId!=""){
                    ClearVisitors();FlyHome();jam=null;StopJamPreview();
                    onlineId="";nextSync=Time.unscaledTime+5;
                }else nextSync=Time.unscaledTime+1;
                return;
            }
            if(!string.IsNullOrEmpty(reply.error)){
                socialStatus=reply.error switch {
                    "full"=>"Остров заполнен. За хозяином закреплено одно место.",
                    "busy"=>"Студия занята. Попробуй позже.",
                    "away"=>"Хозяин вне острова или студия ещё не установлена.",
                    "duplicate"=>"Такая запись уже в эфире.",
                    "empty"=>"Сначала добавьте хотя бы по одной партии.",
                    "clash"=>"Звук занят или у этого растения уже выбран другой тембр.",
                    "changed"=>"Данные изменились. Проверь актуальную версию.",
                    "login"=>"Обновляю данные острова…",
                    _=>"Сервер отклонил запрос. Проверь имя и данные трека."
                };
                if(!Visiting)destinationId="";
                sceneAt=0;nextSync=Time.unscaledTime+(request.op=="poll"?2:.1f);
                return;
            }
            AcceptReply(reply,request);
            nextSync=Time.unscaledTime+(Visiting || visitors.Length>0?.22f:socialOpen || waveOpen?1f:2f);
        }
        if(queued==null && Time.unscaledTime<nextSync)return;
        var cmd=queued??new Command("poll");queued=null;
        cmd.name=profile.name;cmd.island=profile.island;cmd.look=profile.look;
        cmd.place=destinationId;cmd.catalog=catalogId;cmd.sceneId=Visiting?sceneId:"";
        var pos=tour!=null && !Visiting?profile.position:insideCabin?doorPosition:heroes[MySlot].position;
        if(!Visiting && destinationId!="")pos=new Vector3(-.4f,0,-3);
        cmd.x=Mathf.RoundToInt(pos.x*100);cmd.z=Mathf.RoundToInt(pos.z*100);cmd.dance=mood>0;
        if(Time.unscaledTime>=sceneAt || postedRevision!=PersonalRoom.Revision){
            cmd.view=PersonalRoom.Postcard();cmd.push=true;
            postedRevision=PersonalRoom.Revision;sceneAt=Time.unscaledTime+6;
        }
        sent=cmd;
        response=network.Send(cmd);
    }
    void AcceptReply(WaveNetwork.Reply r,Command cmd){
        if(!WaveConnected)socialStatus="В сети. Выбери исполнителя в «Волне».";
        onlineId=r.me;lastReply=Time.unscaledTime;
        if(profile.waveServer!=WaveNetwork.ServerId){
            profile.waveServer=WaveNetwork.ServerId;Checkpoint(true);
        }
        contacts=r.links??Array.Empty<Contact>();
        if(r.catalog!=catalogId){
            catalogId=r.catalog;
            publicSongs=Array.FindAll(r.songs??Array.Empty<IslandRoom.Release>(),ValidPublicSong);
            if(waveOpen)CollectWave();
        }
        if(cmd.place!=destinationId)return;
        visitors=Array.FindAll(r.peers??Array.Empty<WaveNetwork.Peer>(),p=>p!=null &&
            !string.IsNullOrEmpty(p.id) && p.look>=0 && Mathf.Abs((float)p.x)<=10000 && Mathf.Abs((float)p.z)<=10000);
        if(destinationId!=""){
            var host=ContactFor(destinationId);
            bool changed=!Visiting || sceneId!=r.sceneId;
            if(host?.status!=3 || r.place!=destinationId || changed && (r.view==null || !r.view.Valid())){
                ClearVisitors();
                FlyHome();socialStatus="Визит недоступен.";return;
            }
            if(!Visiting)ArriveAtFriend(r.view,host.island);
            else if(changed)room.ShowLandscape(r.view);
            sceneId=r.sceneId;
        }
        var previous=jam;
        jam=r.jam?.Valid==true?r.jam:null;
        if(previous?.id!=jam?.id || previous?.version!=jam?.version)StopJamPreview();
        if(jam?.active==true && previous?.active!=true){
            jamTitle=jam.title;
            if(socialOpen)selectedArtist=null;
            socialStatus="Студия открыта. У каждого две партии.";
        }else if(previous!=null && jam==null){
            bool published=Array.Exists(publicSongs,s=>s.lead==previous.host && s.guest==previous.guest && s.song.title==previous.title);
            socialStatus=published?"Совместный трек в эфире «Волны».":"Запрос закрыт или участник вышел.";
            if(Visiting)CloseSocial();
            notice=socialStatus;messageTime=Time.time+4;
        }else if(cmd.op!="poll"){
            socialStatus=cmd.op switch {
                "invite"=>"Заявка отправлена.","accept"=>"Теперь вы друзья.","remove"=>"Контакт удалён.",
                "publish"=>"Трек в эфире «Волны».","ask"=>"Ждём ответа владельца.",
                "part" or "title"=>"Изменения сохранены. Для выпуска нужны два согласия.",
                "vote"=>"Подтверждение обновлено.",_=>""
            };
        }
    }
    static bool ValidPublicSong(IslandRoom.Release release){
        var s=release?.song;
        if(s==null || !Guid.TryParseExact(release.lead,"N",out _) ||
            release.Duo && !Guid.TryParseExact(release.guest,"N",out _) ||
            string.IsNullOrEmpty(s.title) || !IslandRoom.ValidTempo(s.bpm) ||
            s.steps?.Length!=IslandRoom.PadCount || s.mix?.Length!=IslandRoom.Groups ||
            !Array.TrueForAll(s.mix,m=>m>=0 && m<512 && (m&7)<=4 && ((m>>3)&7)<=4 && (m>>6)<=4))return false;
        s.harmony=null;
        if(s.verse!=null){
            s.verse.take="";
            s.verse=s.verse.PublicPart();
        }
        return true;
    }
    void BroadcastSong(WaveTrack track){
        var s=track.song;
        if(s.verse?.mode==Verse.Mic || s.harmony?.mode>0){
            socialStatus="Для эфира выбери сольный трек без записи микрофона.";return;
        }
        var v=s.verse?.PublicPart()??new Verse();
        v.lyrics=Array.Empty<string>();v.customText=v.showLyrics=false;
        var tones=new int[IslandRoom.Groups];
        for(int i=0;i<tones.Length;i++)tones[i]=s.Tone(i);
        var score=new IslandRoom.Song{title=s.title,pattern=s.pattern,bpm=s.bpm,steps=s.steps,mix=s.mix,
            tones=tones,verse=v,soundVersion=s.soundVersion};
        EnqueueSocial(new Command("publish"){song=score});
    }
}
