using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class IslandRoom {
    [Serializable]
    public sealed class Version {
        public int revision, pattern, author, command;
        public long time;
    }
    [Serializable]
    public sealed class Song {
        public string title;
        public Verse verse,harmony;
        public int pattern,bpm,soundVersion;
        public int[] steps,mix,tones;
        public int Tone(int row)=>tones?.Length==Groups && ValidTone(row,tones[row])?tones[row]:0;
    }
    public const int SongCount=6;
    public const int SongReward=8;
    readonly HashSet<string> rewardedMusic=new();
    public int RecordedMusic=>rewardedMusic.Count;
    // Temporary island income. Titles, slots, tempo and unused styles do not change the composition.
    string MusicKey()=>MusicKey(Next,steps);
    static string MusicKey(int active,int[] grid){
        for(int i=0;i<Lanes;i++)if((active&(15<<(i*4)))==0)active&=~(1<<(20+i));
        var key=new System.Text.StringBuilder().Append(active);
        for(int i=0;i<grid.Length;i++)if(grid[i]!=0)key.Append('/').Append(i).Append('=').Append(grid[i]);
        return key.ToString();
    }
    Song[] songs=new Song[SongCount];
    public IReadOnlyList<Song> Songs=>songs;
    public int SongTotal {
        get { int count=0;foreach(var song in songs)if(song!=null)count++;return count; }
    }
    public bool HasMusic=>HasSteps || (Next&0x60fffff)!=0;
    public bool CanManageSongs=>LocalAuthority && !Server && !protectFiles;
    public bool SaveSong(int slot,string title,Verse verse=null){
        title=title?.Trim();
        bool preset=HomeReady && PopBand.Enabled(verse);
        bool original=HasMusic && !(preset && !verse.layerBeat);
        if(!CanManageSongs || (HomeReady && !CanPerform(verse)) || (!original && !preset) || slot<0 || slot>=SongCount || string.IsNullOrEmpty(title) ||
            title.Length>24 || title.IndexOfAny(new[]{'\r','\n','\t'})>=0 || !ValidPattern(Next,Collected))return false;
        var old=songs[slot];
        string key=MusicKey();
        int[] spend=!original || rewardedMusic.Contains(key)?Array.Empty<int>():TrackIngredients(out _);
        if(spend==null)return false;
        foreach(int index in spend)bank[index]--;
        bool first=original && rewardedMusic.Add(key);
        if(first)bank[2]+=SongReward;
        songs[slot]=Capture(title,HomeReady?verse?.Copy():null);
        Save();
        if(SaveFailed){
            songs[slot]=old;
            foreach(int index in spend)bank[index]++;
            if(first){rewardedMusic.Remove(key);bank[2]-=SongReward;}
        }
        return !SaveFailed;
    }
    public void OpenSong(int slot){
        if(!CanManageSongs || slot<0 || slot>=SongCount)return;
        var song=songs[slot];
        if(song==null)return;
        if(PopBand.Standalone(song.verse)){
            if(RequestedTempo!=song.bpm)RequestTempo(song.bpm);
            return;
        }
        var grid=ValidSteps(song.steps,owned)?song.steps:new int[PadCount];
        if(grid.Length!=PadCount)Array.Resize(ref grid,PadCount);
        var mix=song.mix?.Length==Groups && Array.TrueForAll(song.mix,v=>ValidMix(v,bank))?song.mix:new int[Groups];
        bool same=true;
        for(int i=0;i<Groups;i++)same&=mix[i]==MixSettings(i) && SavedTone(song.tones,i)==tones[i];
        if(same && Next==song.pattern && RequestedTempo==song.bpm && System.Linq.Enumerable.SequenceEqual(grid,steps))return;
        Array.Copy(mix,0,bank,Expansion+Mixer,Groups);
        Array.Copy(grid,steps,PadCount);
        for(int i=0;i<Groups;i++)tones[i]=SavedTone(song.tones,i);
        Next=song.pattern;
        At=NextEditBar;
        undoMask[0]=undoMask[1]=0;
        Revision++;
        Record(0,SongCommand);
        if(RequestedTempo!=song.bpm)RequestTempo(song.bpm);
        else Save();
    }
    [Serializable]
    sealed class Draft {
        public List<Release> singles;
        public List<string> listeners;
        public int[] supplies,fieldTimes,plots,owned,crops,steps,stepsA,stepsB;
        public int[] tones,tonesA,tonesB;
        public long[] tourPlanter;
        public Song[] songs;
        public List<string> rewardedMusic;
        public int format, tempo, revision, collected, ready, tapeA, tapeB;
        public List<Version> versions;
        public string end;
    }
    const int Capacity=32;
    List<Version> versions=new();
    public IReadOnlyList<Version> History=>versions;
    public bool SaveFailed {get;private set;}
    public bool FromBackup {get;private set;}
    bool protectFiles;
    string Snapshot=>file+".json";

    static bool ValidPattern(int value,int collected){
        if(value<0 || value>=1<<27)return false;
        for(int i=0;i<Lanes;i++)
            if((collected&(1<<i))==0 && (value&((15<<(4*i))|(1<<(20+i))))!=0)return false;
        return ((value>>25)&~(collected>>5))==0;
    }
    // Formats 2–6 predate four new crops and six new decorations. Chest item IDs
    // also moved, so copying the old bank wholesale would swap seeds for fruit.
    static bool ExpandFarm(Draft d){
        int oldProduce=96+PlotCount+5,oldBox=oldProduce+41;
        int length=d.format switch {2=>40,3=>44,4=>56,5=>oldProduce,6=>oldBox+62,_=>-1};
        var old=d.supplies;
        if(old?.Length!=length)return false;
        var next=new int[BankSize];
        Array.Copy(old,next,Math.Min(44,length));
        if(d.format>=4)Array.Copy(old,44,next,DecorOffset,12);
        if(d.format>=5){
            Array.Copy(old,56,next,HarvestOffset,40);
            Array.Copy(old,96,next,GradeOffset,PlotCount+5);
            Array.Copy(old,d.format==5?56:oldProduce,next,ProduceOffset,40);
        }
        if(d.format==6){
            next[ChestItem]=old[oldBox-1];
            int box=ChestItem+1;
            Array.Copy(old,oldBox,next,box,40);
            Array.Copy(old,oldBox+40,next,box+SeedStart,8);
            Array.Copy(old,oldBox+48,next,box+DecorStart,12);
            Array.Copy(old,oldBox+60,next,box+MaterialStart,2);
        }
        d.supplies=next;
        return true;
    }
    bool LoadSnapshot(string path){
        if(!File.Exists(path))return false;
        try{
            var d=JsonUtility.FromJson<Draft>(File.ReadAllText(path));
            if(d==null || d.format<1 || d.format>8)return false;
            if(d.format==7){
                if(d.supplies?.Length!=BankSize-3)return false;
                Array.Resize(ref d.supplies,BankSize);
            }
            if(d.format>=2 && d.format<7 && !ExpandFarm(d))return false;
            if(d.format>=2 && !ValidFarm(d.supplies,d.fieldTimes,d.plots) || d.end!="jam" || d.revision<0 || d.revision==int.MaxValue ||
                d.collected<0 || d.collected>127 || d.ready<0 || d.versions==null ||
                d.versions.Count<1 || d.versions.Count>Capacity ||
                (d.tapeA!=-1 && !ValidPattern(d.tapeA,d.collected)) ||
                (d.tapeB!=-1 && !ValidPattern(d.tapeB,d.collected)))return false;
            int last=-1;
            foreach(var v in d.versions){
                if(v==null || v.revision<=last || v.revision>d.revision || !ValidPattern(v.pattern,d.collected)
                    || v.time<0 || v.time>253402300799L)return false;
                last=v.revision;
            }
            if(d.songs!=null && d.songs.Length==SongCount){
                for(int i=0;i<SongCount;i++){
                    var s=d.songs[i];
                    if(s!=null && !string.IsNullOrWhiteSpace(s.title) && s.title.Length<=24 &&
                        s.title.IndexOfAny(new[]{'\r','\n','\t'})<0 && ValidTempo(s.bpm) && ValidPattern(s.pattern,d.collected))songs[i]=s;
                }
            }
            LoadTempo(d.tempo);
            if(d.rewardedMusic!=null)rewardedMusic.UnionWith(d.rewardedMusic);
            if(d.format==1)bank[39]=1;
            if(d.format>=2){
                Array.Copy(d.plots,plots,PlotCount);
                Array.Copy(d.supplies,bank,BankSize);
                Array.Copy(d.fieldTimes,ready,PlotCount);
            }else if(d.plots?.Length==49 && Array.TrueForAll(d.plots,x=>x>=0 && x<=20))
                Array.Copy(d.plots,plots,49);
            versions=d.versions;
            Current=Next=versions[versions.Count-1].pattern;
            Revision=d.revision; Collected=d.collected; ReadyAt=d.ready;LoadGarden(d);
            LoadReleases(d);
            if(d.format<6)foreach(var song in songs)
                if(song!=null)rewardedMusic.Add(MusicKey(song.pattern,ValidSteps(song.steps,owned)?song.steps:Array.Empty<int>()));
            Tapes[0]=d.tapeA; Tapes[1]=d.tapeB;
            return true;
        }catch(Exception e) when(e is IOException || e is UnauthorizedAccessException || e is ArgumentException){
            Debug.LogWarning("Cannot read draft: "+e.Message);
            return false;
        }
    }
    void Load(){
        ResetStudio();
        songs=new Song[SongCount];
        rewardedMusic.Clear();
        Array.Clear(plots,0,PlotCount);ResetFarm();
        if(LoadSnapshot(Snapshot))return;
        if(LoadSnapshot(Snapshot+".bak")){FromBackup=true;return;}
        protectFiles=SaveFailed=File.Exists(Snapshot) || File.Exists(Snapshot+".bak");
        if(!testing){LoadLegacy();if(File.Exists(file))bank[39]=1;}
        LoadGarden(null);
        Record(-1,-1);
    }
    void Record(int author,int command){
        versions.Add(new Version{revision=Revision,pattern=Next,author=author,command=command,
            time=DateTimeOffset.UtcNow.ToUnixTimeSeconds()});
        if(versions.Count>Capacity)versions.RemoveAt(0);
    }
    void Save(){
        if(protectFiles || (testing && !persistTest))return;
        try{
            var d=new Draft{format=8,tourPlanter=planter,supplies=bank,fieldTimes=ready,tempo=RequestedTempo,revision=Revision,collected=Collected,ready=ReadyAt,
                rewardedMusic=new List<string>(rewardedMusic),
                singles=press.catalog,listeners=new List<string>(listeners),
                // Unity serializes empty array cells as inline objects. Keep the live album separate.
                tapeA=Tapes[0],tapeB=Tapes[1],versions=versions,songs=(Song[])songs.Clone(),plots=plots,owned=owned,crops=crops,steps=steps,
                stepsA=tapeSteps[0],stepsB=tapeSteps[1],tones=tones,tonesA=tapeTones[0],tonesB=tapeTones[1],end="jam"};
            string temp=Snapshot+".tmp";
            File.WriteAllText(temp,JsonUtility.ToJson(d));
            if(File.Exists(Snapshot))File.Replace(temp,Snapshot,FromBackup?null:Snapshot+".bak");
            else File.Move(temp,Snapshot);
            SaveFailed=FromBackup=false;
        }catch(Exception e) when(e is IOException || e is UnauthorizedAccessException){
            if(!SaveFailed)Debug.LogWarning("Draft save failed: "+e.Message);
            SaveFailed=true;
        }
    }
    public void Restore(int revision){
        if(!Host)return;
        if(remoteClient){
            if(Connected && revision>=0 && revision<=Revision)pending.Enqueue((End+MaxTempo+1+revision,Revision));
            return;
        }
        var selected=versions.Find(v=>v.revision==revision);
        if(selected==null || selected.pattern==Next)return;
        Next=selected.pattern;
        At=NextEditBar;
        undoMask[0]=undoMask[1]=0;
        Revision++;
        Record(0,RestoreCommand);
        Save();
    }
    const int RestoreCommand=-2,SongCommand=-3;
    public static string Describe(Version v){
        int key=v.command;
        if(key==SongCommand)return "Из библиотеки";
        if(key==RestoreCommand)return "Восстановление";
        if(key<0)return "Начало";
        if(key==Undo)return "Отмена";
        if(key>=Move)return "Перенос";
        if(key>=Place || key<Collect)return "Такт";
        if(key>=Layer)return "Берег";
        if(key>=Swap)return "Кассета";
        return key>=Fill?"Дорожка":"Стиль";
    }
}
