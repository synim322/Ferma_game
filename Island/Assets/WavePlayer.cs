using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using Song=IslandRoom.Song;
using Op=IslandRoom.Operation;

[Serializable]
public class WaveLibrary {
    [Serializable] public class Invitation {
        public bool arrived,read,accepted,closed,encore;
        public int releases,compositions;
    }
    [Serializable] public class Playlist {
        public string name;
        public List<string> ids=new();
    }
    public List<string> liked=new();
    public List<Playlist> lists=new();
    public int[] best=new int[3];
    public Invitation[] invitations=new Invitation[3];
    public int shows;
    public void Restore(){
        liked??=new();
        lists??=new();
        lists.RemoveAll(p=>p==null || string.IsNullOrWhiteSpace(p.name));
        foreach(var p in lists)p.ids??=new();
        if(best==null || best.Length!=3)Array.Resize(ref best,3);
        if(invitations==null || invitations.Length!=3)Array.Resize(ref invitations,3);
        for(int i=0;i<invitations.Length;i++)invitations[i]??=new Invitation();
    }
}

public partial class Garden {
    enum SourceKind { Release, Album, Radio, Online }
    sealed class WaveTrack {
        public string key,artist;
        public IslandRoom.Release entry;
        public SourceKind source;
        public Song song;
        public int audience;
        public bool perform;
        public int Duration=>Mathf.RoundToInt(PopBand.Bars(song)*240f/song.bpm);
    }
    readonly List<WaveTrack> tracks=new(), waveQueue=new(), waveHistory=new();
    readonly List<WaveTrack> selectionTracks=new();
    WaveLibrary Wave=>profile.wave??=new WaveLibrary();
    WaveTrack waveTrack;
    AudioSource radio;
    bool waveOpen,wavePaused,waveSuspended,waveRepeat,waveCredit;
    string waveNotice="";
    int waveSample;
    bool WavePlaying=>waveTrack!=null && !wavePaused && !waveSuspended;
    static WaveTrack IslandRadio(int beat,string title,int bpm,string verse,string chorus){
        var line=new Verse{beat=beat,mode=Verse.Singer,notes=verse,chorus=chorus,
            singer=beat,chorusSinger=beat%3+1,backingSinger=(beat+1)%3+1};
        return new WaveTrack{key="radio."+beat,artist=IslandRoom.Singers[beat-1]+"  /  "+PopBand.Names[beat],
            source=SourceKind.Radio,
            song=new Song{title=title,bpm=bpm,verse=line.PublicPart(),soundVersion=StudioRender.CurrentSound,
                steps=new int[IslandRoom.PadCount],mix=new int[IslandRoom.Groups]}};
    }

    void CollectWave(){
        Wave.Restore();
        tracks.Clear();
        foreach(var entry in publicSongs)
            tracks.Add(new WaveTrack{key="wave."+entry.id,artist=entry.Credits,entry=entry,
                source=SourceKind.Online,song=entry.song,perform=entry.Own(onlineId)});
        for(int i=room.Catalog.Count-1;i>=0;i--){
            var entry=room.Catalog[i];
            tracks.Add(new WaveTrack{key=entry.id,artist=entry.Credits,entry=entry,source=SourceKind.Release,
                song=entry.song,audience=entry.audience,perform=entry.Own(profile.artist)});
        }
        foreach(var song in room.Songs){
            if(song==null)continue;
            // Keep a snapshot. Older saves can have missing mixer or pad arrays.
            var json=JsonUtility.ToJson(song);
            var copy=JsonUtility.FromJson<Song>(json);
            if(copy.steps?.Length!=IslandRoom.PadCount)Array.Resize(ref copy.steps,IslandRoom.PadCount);
            if(copy.mix?.Length!=IslandRoom.Groups)copy.mix=new int[IslandRoom.Groups];
            // Old playlists identify album tracks by their JSON before the optional timbre field.
            if(song.tones==null || !Array.Exists(song.tones,t=>t!=0)){
                int start=json.LastIndexOf(",\"tones\":",StringComparison.Ordinal);
                if(start>=0)json=json.Substring(0,start)+"}";
            }
            tracks.Add(new WaveTrack{key="album."+Hash128.Compute(json),artist=profile.name,
                source=SourceKind.Album,perform=true,song=copy});
        }
        tracks.Add(IslandRadio(1,"Первый рассвет",96,"43300301","20423010"));
        tracks.Add(IslandRadio(2,"Вечерний причал",88,"24203001","43102301"));
        tracks.Add(IslandRadio(3,"Сады над морем",112,"10023204","31400210"));
        AddEncores();
    }

    // The concert and the player use the studio master, never the editable room grid.
    AudioClip WaveClip(WaveTrack track){
        AudioClip clip=null;
        try{
            var data=StudioRender.Master(track.song);
            clip=AudioClip.Create(track.song.title,data.Length/2,2,StudioRender.Rate,false);
            if(clip.SetData(data,0))return clip;
            Destroy(clip);
        }catch(Exception e) when(e is IOException || e is UnauthorizedAccessException ||
            e is InvalidDataException || e is ArgumentException || e is UnityException){
            if(clip)Destroy(clip);
            Debug.LogWarning("Волна • "+e.Message);
        }
        waveNotice="Запись недоступна. Выбери другой трек или проверь файлы студии.";
        return null;
    }
    void StopWave(){
        if(radio){
            radio.Stop();
            if(radio.clip)Destroy(radio.clip);
            radio.clip=null;
        }
        waveTrack=null;
        waveCredit=wavePaused=waveSuspended=false;
        waveSample=0;
    }
    void CloseWaveSession(){
        EndTrip();
        StopWave();
        if(clapClip)Destroy(clapClip);
        clapClip=null;
        if(sound!=null)sound.Broadcast=false;
        waveOpen=waveRepeat=mailOpen=false;
        nextMailCheck=0;
        program.Clear();
        waveQueue.Clear();waveHistory.Clear();tracks.Clear();selectionTracks.Clear();
        waveSearch=waveNotice=newListName="";
        picking=null;
        waveTab=wavePage=destination=0;
    }
    bool StartWave(WaveTrack next,bool history=true){
        waveNotice="";
        var clip=WaveClip(next);
        if(!clip)return false;
        if(!radio)radio=IslandSource();
        if(waveTrack!=null && history){
            waveHistory.Add(waveTrack);
            if(waveHistory.Count>40)waveHistory.RemoveAt(0);
        }
        StopWave();
        waveTrack=next;
        radio.clip=clip;
        waveCredit=next.source==SourceKind.Release && ReadyToSend && room.HomeReady;
        if(waveCredit)room.Submit(Op.StartPlay,profile.artist,profile.name,title:next.key);
        radio.Play();
        return true;
    }
    void PlaySelection(int index){
        if(!StartWave(selectionTracks[index]))return;
        waveQueue.Clear();
        for(int i=index+1;i<selectionTracks.Count;i++)waveQueue.Add(selectionTracks[i]);
    }
    void WaveNext(){
        while(waveQueue.Count>0){
            var next=waveQueue[0];waveQueue.RemoveAt(0);
            if(StartWave(next))return;
        }
        StopWave();
    }
    void WavePrevious(){
        if(waveHistory.Count==0)return;
        var last=waveHistory[waveHistory.Count-1];
        var old=waveTrack;
        if(!StartWave(last,false))return;
        waveHistory.RemoveAt(waveHistory.Count-1);
        if(old!=null)waveQueue.Insert(0,old);
    }
    void ToggleWave(){
        if(waveTrack==null)return;
        wavePaused=!wavePaused;
        if(waveSuspended)return;
        if(wavePaused)radio.Pause();else radio.UnPause();
    }
    void WaveTick(){
        bool suspend=tour!=null || mailOpen || insideCabin && !waveOpen || studio || voiceOpen || recording>=0 ||
            islandPanel==Panel.Pause || islandPanel==Panel.Settings || sound.Auditioning;
        if(waveTrack!=null && suspend!=waveSuspended){
            waveSuspended=suspend;
            if(!wavePaused){
                if(suspend)radio.Pause();else radio.UnPause();
            }
        }
        if(WavePlaying){
            if(radio.isPlaying)waveSample=radio.timeSamples;
            else{
                // Only an uninterrupted release reaching its end can earn a listener.
                if(waveCredit && waveSample>=radio.clip.samples-StudioRender.Rate && ReadyToSend)
                    room.Submit(Op.FinishPlay,profile.artist,profile.name,title:waveTrack.key);
                if(waveRepeat){
                    waveCredit=false;waveSample=0;radio.Play();
                }else WaveNext();
            }
        }
        sound.Broadcast=WavePlaying || tour!=null;
    }
    bool UpdateWave(Keyboard k){
        if(profile==null || test)return false;
        if(tour==null && Time.unscaledTime>=nextMailCheck){
            nextMailCheck=Time.unscaledTime+1.5f;
            DeliverInvitations();
        }
        WaveTick();
        if(tour!=null)TourInput(k);
        else if(waveOpen){
            if(mailOpen && !AtLaptop){mailOpen=waveOpen=false;return true;}
            if(k!=null && k.escapeKey.wasPressedThisFrame){
                if(picking!=null)picking=null;
                else waveOpen=mailOpen=false;
            }
        }else if(!PanelOpen && !voiceOpen && !decorating && recording<0 && k!=null){
            if(k.tKey.wasPressedThisFrame && AtLaptop)OpenMailbox();
            else if((!insideCabin || AtLaptop) && k.lKey.wasPressedThisFrame)OpenWave();
            else return false;
        }else return false;
        // The local stage must never become the network or checkpoint position.
        room.Update(insideCabin?doorPosition:heroes[MySlot].position,0);
        sound.Update(room);
        IslandMix();
        return true;
    }
    void OpenWave(){
        EndOrbit();
        sound.StopPreview();
        CollectWave();
        waveOpen=true;
        picking=null;
        waveNotice=waveSearch="";
        waveTab=0;
        wavePage=0;
    }
}
