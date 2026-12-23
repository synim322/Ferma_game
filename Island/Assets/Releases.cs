using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public sealed partial class IslandRoom {
    public const int ListenerReward=4,ReleaseLimit=18;
    [Serializable] public sealed class Release {
        public Song song;
        public string id,lead,guest,artist,partner;
        public int audience;
        public bool Duo=>!string.IsNullOrEmpty(guest);
        public string Credits=>Duo?artist+" × "+partner:artist;
        public bool Own(string who)=>lead==who || guest==who;
    }
    [Serializable] public sealed class Contribution {
        public string id,name;
        public Verse verse;
        public bool Active=>!string.IsNullOrEmpty(id);
    }
    [Serializable] sealed class Studio {
        public List<Release> catalog=new();
        public Contribution[] parts={new(),new()};
        public string proposal="";
    }
    public enum Operation { Share, Withdraw, Propose, Approve, Solo, StartPlay, FinishPlay, Cancel }
    public enum Outcome { None, Shared, Withdrawn, Proposed, Released, Changed, Missing, Unavailable, Duplicate, Full, Failed, Paid, Heard, Cancelled }
    [Serializable] sealed class Request {
        public Operation action;
        public string id,name,title;
        public int stamp,revision,bpm;
        public Verse verse;
    }
    Studio press=new();
    readonly HashSet<string> listeners=new();
    readonly double[] heardAt=new double[2];
    readonly string[] listeningTo=new string[2];
    Song agreement;
    public IReadOnlyList<Release> Catalog=>press.catalog;
    public Contribution MyPart=>press.parts[Host?0:1];
    public Contribution FriendPart=>press.parts[Host?1:0];
    public string Proposal=>press.proposal;
    public bool PairReady=>MyPart.Active && FriendPart.Active;
    public Outcome Result {get;private set;}
    public bool Sending=>studioPending!=null;
    public int StudioStamp {get;private set;}=1;
    public Song Cut(string title,Verse line,Verse harmony=null)=>
        Capture(title,line?.PublicPart(),harmony?.PublicPart());
    Song Capture(string title,Verse line,Verse harmony=null){
        if(PopBand.Enabled(line) && !HasMusic)line.layerBeat=false;
        bool presetOnly=PopBand.Standalone(line);
        var mix=new int[Groups];
        if(!presetOnly)Array.Copy(bank,Expansion+Mixer,mix,0,Groups);
        return new Song{title=title,pattern=presetOnly?0:Next,bpm=RequestedTempo,soundVersion=StudioRender.CurrentSound,
            tones=presetOnly?null:(int[])tones.Clone(),
            steps=presetOnly?new int[PadCount]:(int[])steps.Clone(),mix=mix,verse=line,harmony=harmony};
    }
    public Song Duet(string title)=>Cut(title,press.parts[0].verse,press.parts[1].verse);
    static bool TextOK(string text,int limit)=>!string.IsNullOrWhiteSpace(text) && text.Length<=limit &&
        text.IndexOfAny(new[]{'\r','\n','\t','<','>'})<0;
    static bool Identifier(string text)=>Guid.TryParseExact(text,"N",out var id) && id!=Guid.Empty;
    void LoadReleases(Draft d){
        if(d.singles==null)return;
        foreach(var entry in d.singles){
            Song s=entry?.song;
            if(s==null || !TextOK(s.title,24) || !Identifier(entry.id) || !Identifier(entry.lead) ||
                !ValidTempo(s.bpm) || !ValidPattern(s.pattern,Collected) || !ValidSteps(s.steps,owned) ||
                s.steps.Length!=PadCount || s.mix?.Length!=Groups || !Array.TrueForAll(s.mix,x=>ValidMix(x,bank)))continue;
            s.verse=s.verse?.PublicPart();
            s.harmony=entry.Duo?s.harmony?.PublicPart():null;
            press.catalog.Add(entry);
            if(press.catalog.Count==ReleaseLimit)break;
        }
        if(d.listeners!=null)listeners.UnionWith(d.listeners);
    }
    void ResetStudio(){
        press=new Studio();listeners.Clear();agreement=null;
        Result=Outcome.None;
        Array.Clear(listeningTo,0,2);
        StudioStamp++;
    }
    void CancelProposal(){
        agreement=null;
        press.proposal="";
        StudioStamp++;
    }
    void RemovePart(int slot){
        listeningTo[slot]=null;
        if(!press.parts[slot].Active)return;
        press.parts[slot]=new Contribution();
        CancelProposal();
    }
    void CheckStudio(){
        for(int i=Server?0:1;i<2;i++)if(!players[i].Online)RemovePart(i);
        if(agreement!=null && !SameMusic(agreement))CancelProposal();
    }
    // Farm work also advances Revision. Only musical changes revoke a proposal.
    static bool SameTones(Song a,Song b){
        if(PopBand.Standalone(a.verse))return true;
        for(int i=0;i<PadCount;i++)
            if(a.steps[i]!=0 && a.Tone(i/5)!=b.Tone(i/5))return false;
        return true;
    }
    bool SameMusic(Song song){
        if(song.bpm!=RequestedTempo)return false;
        if(PopBand.Standalone(song.verse))return true;
        if(song.pattern!=Next)return false;
        for(int i=0;i<Groups;i++)if(song.mix[i]!=MixSettings(i) || song.Tone(i)!=Tone(i))return false;
        for(int i=0;i<PadCount;i++)if(song.steps[i]!=steps[i])return false;
        return true;
    }
    public void LeaveStudio(){
        if(LocalAuthority)RemovePart(0);
        else if(Connected && (MyPart.Active || Sending))Submit(Operation.Withdraw,"","",null,"");
    }
    public void Submit(Operation action,string id,string name,Verse line=null,string title=""){
        if(!Connected){Result=Outcome.Unavailable;return;}
        var r=new Request{action=action,id=id,name=name,title=title?.Trim(),stamp=StudioStamp,
            verse=line?.PublicPart(),revision=Revision,bpm=RequestedTempo};
        Result=Outcome.None;
        if(LocalAuthority)Result=Execute(0,r);
        else QueueStudio(r);
    }
    static bool TakeExists(Verse v)=>v==null || v.mode!=Verse.Mic || VocalTake.Exists(v.take,v.bpm);
    Outcome Execute(int slot,Request r){
        if(r==null || protectFiles || !HomeReady)return Outcome.Unavailable;
        if(r.action==Operation.Withdraw){RemovePart(slot);return Outcome.Withdrawn;}
        if(!Identifier(r.id))return Outcome.Unavailable;
        if(r.action is Operation.StartPlay or Operation.FinishPlay)return PlayCredit(slot,r);
        if(r.stamp!=StudioStamp || r.revision!=Revision || r.bpm!=RequestedTempo)return Outcome.Changed;
        if(!TextOK(r.name,14))return Outcome.Unavailable;
        var mine=press.parts[slot];
        var other=press.parts[1-slot];
        if(r.action==Operation.Cancel){CancelProposal();return Outcome.Cancelled;}
        if(r.action==Operation.Share){
            if(!Together || other.id==r.id)return Outcome.Unavailable;
            var part=r.verse?.PublicPart();
            if(part==null || part.mode==0 || !TakeExists(part) || !CanPerform(part))return Outcome.Missing;
            press.parts[slot]=new Contribution{id=r.id,name=r.name,verse=part};
            CancelProposal();
            return Outcome.Shared;
        }
        Verse lead=r.action==Operation.Solo?r.verse:press.parts[0].verse;
        if(!TextOK(r.title,24) || (!HasMusic && !PopBand.Enabled(lead)) || !ValidPattern(Next,Collected))return Outcome.Unavailable;
        if(r.action==Operation.Solo){
            if(mine.Active || other.Active)return Outcome.Changed;
            var line=r.verse?.PublicPart();
            if(line==null)return Outcome.Missing;
            return Publish(Cut(r.title,line),new Contribution{id=r.id,name=r.name},null);
        }
        if(!players[0].Online || !players[1].Online || !PairReady || mine.id!=r.id)return Outcome.Changed;
        if(r.action==Operation.Propose && slot==0){
            agreement=Duet(r.title);
            press.proposal=r.title;
            StudioStamp++;
            return Outcome.Proposed;
        }
        if(r.action!=Operation.Approve || slot!=1 || agreement==null || r.title!=press.proposal ||
            !SameMusic(agreement))return Outcome.Changed;
        return Publish(agreement,other,mine);
    }
    Outcome Publish(Song song,Contribution lead,Contribution guest){
        if(!TakeExists(song.verse) || !TakeExists(song.harmony) ||
            !CanPerform(song.verse) || !CanPerform(song.harmony))return Outcome.Missing;
        string key=MusicKey(song.pattern,song.steps);
        bool Match(Verse a,Verse b){
            if(a==null || a.mode==0)return b==null || b.mode==0;
            return b!=null && a.mode==b.mode && (a.mode==Verse.Mic?a.take==b.take:
                a.singer==b.singer && a.notes==b.notes && a.chorus==b.chorus &&
                a.chorusSinger==b.chorusSinger && a.backingSinger==b.backingSinger);
        }
        foreach(var old in press.catalog)
            if((old.song.verse?.beat??0)==(song.verse?.beat??0) &&
                MusicKey(old.song.pattern,old.song.steps)==key && SameTones(old.song,song) && Match(old.song.verse,song.verse)
                && Match(old.song.harmony,song.harmony))return Outcome.Duplicate;
        if(press.catalog.Count>=ReleaseLimit)return Outcome.Full;
        bool first=!PopBand.Standalone(song.verse) && !rewardedMusic.Contains(key);
        int[] spend=first?TrackIngredients(out _):Array.Empty<int>();
        if(spend==null)return Outcome.Missing;
        foreach(int i in spend)bank[i]--;
        if(first){rewardedMusic.Add(key);bank[2]+=SongReward;}
        var release=new Release{song=song,id=Guid.NewGuid().ToString("N"),lead=lead.id,artist=lead.name,
            guest=guest?.id,partner=guest?.name};
        press.catalog.Add(release);
        Save();
        if(SaveFailed){
            press.catalog.Remove(release);
            foreach(int i in spend)bank[i]++;
            if(first){rewardedMusic.Remove(key);bank[2]-=SongReward;}
            return Outcome.Failed;
        }
        press.parts=new Contribution[]{new(),new()};
        CancelProposal();
        return Outcome.Released;
    }
    Outcome PlayCredit(int slot,Request r){
        var song=press.catalog.Find(x=>x.id==r.title);
        if(song==null)return Outcome.Unavailable;
        string key=song.id+r.id;
        if(r.action==Operation.StartPlay){
            listeningTo[slot]=key;
            heardAt[slot]=Now+240.0*PopBand.Bars(song.song)/song.song.bpm;
            return Outcome.None;
        }
        if(listeningTo[slot]!=key || Now+.25<heardAt[slot])return Outcome.Unavailable;
        listeningTo[slot]=null;
        if(song.Own(r.id) || !listeners.Add(key))return Outcome.Heard;
        song.audience++;bank[2]+=ListenerReward;
        Save();
        if(SaveFailed){
            listeners.Remove(key);song.audience--;bank[2]-=ListenerReward;
            return Outcome.Failed;
        }
        StudioStamp++;
        return Outcome.Paid;
    }
}
