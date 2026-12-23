using System;
using System.Collections.Generic;
using UnityEngine;

public partial class Garden {
    const int ListStart=6, WaveRows=5;
    static readonly string[] WaveTabs={"Обзор","Мои записи","Радио острова","Чарт острова","Избранное","Очередь"};
    int waveTab,wavePage,destination;
    string waveSearch="",newListName="";
    WaveTrack picking;
    static string WaveTime(float seconds){
        int n=Mathf.Max(0,Mathf.FloorToInt(seconds));
        return n/60+":"+(n%60).ToString("00");
    }
    static string ShortWave(string s,int max)=>string.IsNullOrEmpty(s)?"—":s.Length<=max?s:s.Substring(0,max-1)+"…";
    static void ToggleId(List<string> list,string id){
        if(!list.Remove(id))list.Add(id);
    }
    void SaveWave(){
        Checkpoint(true);
        waveNotice=profileError??(profileBlocked?"Профиль доступен только для чтения.":"");
    }
    void ShowWaveTab(int tab){
        waveTab=tab;wavePage=0;waveSearch=waveNotice="";
        GUI.FocusControl(null);
        if(tab!=5)CollectWave();
    }
    void WaveResults(){
        selectionTracks.Clear();
        void Add(WaveTrack t){
            if(t!=null && (waveSearch.Length==0 ||
               (t.song.title+" "+t.artist).IndexOf(waveSearch,StringComparison.OrdinalIgnoreCase)>=0))
                selectionTracks.Add(t);
        }
        switch(waveTab){
            case 5:selectionTracks.AddRange(waveQueue);break;
            case 4:
                for(int i=Wave.liked.Count-1;i>=0;i--)Add(tracks.Find(t=>t.key==Wave.liked[i]));
                break;
            case >=ListStart:
                foreach(string id in Wave.lists[waveTab-ListStart].ids)Add(tracks.Find(t=>t.key==id));
                break;
            default:
                foreach(var t in tracks){
                    if(waveTab==1 && (!t.perform || t.source==SourceKind.Radio))continue;
                    if(waveTab==2 && t.source!=SourceKind.Radio)continue;
                    if(waveTab==3 && t.source!=SourceKind.Release)continue;
                    Add(t);
                }
                if(waveTab==3)selectionTracks.Sort((a,b)=>b.audience.CompareTo(a.audience));
                break;
        }
    }
    void WaveCover(Rect r,WaveTrack track){
        int n=track.song.bpm;
        foreach(char ch in track.song.title)n=(n*31+ch)%997;
        Color tint=colors[n%colors.Length];
        Round(r,tint,9);
        float b=r.width/12;
        Round(new Rect(r.x+2*b,r.y+2*b,8*b,8*b),ink,4*b);
        Round(new Rect(r.x+4*b,r.y+4*b,4*b,4*b),tint,2*b);
        Round(new Rect(r.x+5*b,r.y+5*b,2*b,2*b),paper,b);
        Round(new Rect(r.x+9*b,r.y+b,b,5*b),paper,b*.5f);
    }
    bool WaveDock(float w,float h){
        float y=h-148;
        if(AtLaptop){
            if(CanConnect && MenuButton(new Rect(22,y-146,320,42),FriendsCaption(),Invitations>0)){OpenSocial();return true;}
            if(MenuButton(new Rect(22,y-98,320,42),MailCaption(),true)){OpenMailbox();return true;}
        }else if(UnreadInvitations>0){
            Round(new Rect(22,y-98,320,42),ink,10);
            Label(new Rect(22,y-98,320,42),room.StudioCell<0?"Письмо   •   Установи навес":"Приглашение   •   Проверь ноутбук",16,amber);
        }
        if(waveTrack==null){
            if(MenuButton(new Rect(22,y,145,42),"Волна   L")){OpenWave();return true;}
            return false;
        }
        Rect dock=new(22,y-45,320,87);
        Round(dock,ink,14);
        WaveCover(new Rect(32,y-34,40,40),waveTrack);
        Caption(new Rect(82,y-43,245,32),ShortWave(waveTrack.song.title,20),16,paper);
        Caption(new Rect(82,y-17,245,22),ShortWave(waveTrack.artist,23),14,secondary);
        if(Hit(new Rect(22,y-45,320,50))){OpenWave();return true;}
        if(Label(new Rect(26,y+6,91,36),"Волна  L",15,colors[2],true)){OpenWave();return true;}
        if(Label(new Rect(118,y+6,70,36),wavePaused?"Играть":"Пауза",15,amber,true))ToggleWave();
        if(Label(new Rect(191,y+6,59,36),"Далее",15,paper,true))WaveNext();
        if(Label(new Rect(252,y+6,86,36),"Стоп",15,paper,true))StopWave();
        return false;
    }

    void WavePanel(float w,float h){
        if(mailOpen){TourMailbox(w,h);return;}
        float x=(w-1200)/2,y=(h-668)/2;
        Round(new Rect(0,0,w,h),new Color(.018f,.055f,.1f,.64f),0);
        Round(new Rect(x,y,1200,668),ink,22);
        Round(new Rect(x+242,y+12,946,550),blackout,16);
        WaveMark(x+31,y+40,.95f,colors[2]);
        Caption(new Rect(x+76,y+13,156,53),"ВОЛНА",26,paper);
        for(int i=0;i<WaveTabs.Length+Wave.lists.Count;i++){
            int index=i;
            bool list=i>=ListStart;
            if(i==ListStart)Caption(new Rect(x+25,y+334,201,30),"ПЛЕЙЛИСТЫ",14,secondary);
            Rect r=new(x+16,y+75+i*43+(list?34:0),211,38);
            if(i==waveTab || Over(r))Round(r,i==waveTab?colors[2]:trackBed,10);
            Caption(new Rect(r.x+14,r.y,190,38),list?ShortWave(Wave.lists[i-ListStart].name,16):WaveTabs[i],
                17,i==waveTab?ink:paper);
            if(Hit(r)){picking=null;ShowWaveTab(index);return;}
        }
        if(MenuButton(new Rect(x+1050,y+25,119,38),"Выйти  Esc")){
            GUI.FocusControl(null);waveOpen=false;picking=null;return;
        }
        if(picking!=null)PlaylistPanel(x+266,y+27);
        else WaveBrowser(x+264,y+24);
        if(!waveOpen)return;
        WaveBar(x,y+570);
    }
    void PlaylistPanel(float x,float y){
        Caption(new Rect(x,y,708,42),"В плейлист   /   "+ShortWave(picking.song.title,25),22,paper);
        Caption(new Rect(x,y+62,820,34),"Выбери подборку. Повторное нажатие убирает песню.",17,secondary);
        for(int i=0;i<Wave.lists.Count;i++){
            var list=Wave.lists[i];
            bool added=list.ids.Contains(picking.key);
            if(MenuButton(new Rect(x,y+113+55*i,575,44),list.name+(added?"    •    В списке":"    +"),added)){
                ToggleId(list.ids,picking.key);
                SaveWave();picking=null;return;
            }
        }
        if(Wave.lists.Count<4){
            newListName=NameBox(new Rect(x,y+355,375,44),newListName,16);
            string clean=newListName.Trim();
            bool valid=clean.Length>0 && !Wave.lists.Exists(p=>string.Equals(p.name,clean,StringComparison.OrdinalIgnoreCase));
            if(MenuButton(new Rect(x+388,y+355,233,44),"Создать и добавить",true,valid)){
                var list=new WaveLibrary.Playlist{name=clean};
                list.ids.Add(picking.key);
                Wave.lists.Add(list);
                SaveWave();newListName="";picking=null;GUI.FocusControl(null);return;
            }
            Caption(new Rect(x,y+403,600,30),"Название нового плейлиста",15,secondary);
        }
        if(MenuButton(new Rect(x,y+459,165,42),"Назад   Esc"))picking=null;
    }
    void WaveBrowser(float x,float y){
        string header=waveTab>=ListStart?Wave.lists[waveTab-ListStart].name:WaveTabs[waveTab];
        Caption(new Rect(x,y,336,42),header,22,paper);
        if(waveTab==5){
            if(MenuButton(new Rect(x+536,y,224,40),"Очистить очередь",false,waveQueue.Count>0))waveQueue.Clear();
        }else{
            Caption(new Rect(x+340,y,74,40),"Поиск",16,secondary);
            string q=NameBox(new Rect(x+410,y,CanConnect?194:350,40),waveSearch,28);
            if(q!=waveSearch){waveSearch=q;wavePage=0;}
        }
        if(CanConnect && waveTab!=5 && MenuButton(new Rect(x+614,y,155,40),Invitations>0?"Заявки · "+Invitations:"Друзья",Invitations>0)){
            OpenSocial();return;
        }
        WaveResults();
        int last=Math.Max(0,(selectionTracks.Count-1)/WaveRows);
        wavePage=Math.Min(wavePage,last);
        string sub=waveTab switch{
            0=>"Релизы, альбом и эфир   /   "+profile.island,
            1=>"Собственные релизы и сохранённые треки альбома",
            2=>"Песни острова и бонусные записи за полные залы",
            3=>"По числу уникальных слушателей   •   NPC и авторы не учитываются",
            4=>"Любимые записи этого профиля",
            5=>"Дальше прозвучат   •   "+waveQueue.Count,
            _=>"Добавляй песни из обзора кнопкой «В список»"
        };
        Caption(new Rect(x,y+49,895,31),waveNotice.Length>0?waveNotice:sub,16,waveNotice.Length>0?amber:secondary);
        if(selectionTracks.Count==0){
            string empty=waveSearch.Length>0?"Совпадений нет":waveTab switch{
                1=>"Сохрани бит в альбом или выпусти сингл в домашней студии.",
                3=>"Здесь появятся первые релизы острова.",
                4=>"Нажми «Люблю» рядом с песней.",
                5=>"Нажми «Далее +» рядом с песней.",
                _=>"В этой подборке ещё нет доступных песен."
            };
            Label(new Rect(x,y+218,894,48),empty,19,paper);
            if(waveTab>=ListStart && Wave.lists[waveTab-ListStart].ids.Count==0 &&
               MenuButton(new Rect(x+309,y+285,275,44),"Удалить пустой плейлист")){
                Wave.lists.RemoveAt(waveTab-ListStart);SaveWave();ShowWaveTab(0);return;
            }
        }
        for(int i=0;i<WaveRows;i++){
            int n=WaveRows*wavePage+i;
            if(n>=selectionTracks.Count)break;
            var t=selectionTracks[n];
            float top=y+86+77*i;
            bool active=t.key==waveTrack?.key;
            bool liked=Wave.liked.Contains(t.key);
            Rect row=new(x,top,900,70);
            Round(row,active?panel:trackBed,12);
            WaveCover(new Rect(x+10,top+9,52,52),t);
            Caption(new Rect(x+76,top+5,302,31),ShortWave(t.song.title,23),18,active?colors[2]:paper);
            string tag=t.source==SourceKind.Release?"  •  "+t.audience+" слуш.":t.source==SourceKind.Radio?"  •  Эфир":"  •  Альбом";
            bool artist=t.source==SourceKind.Online;
            bool publish=CanConnect && t.perform && (t.source==SourceKind.Album || t.source==SourceKind.Release && !t.entry.Duo);
            var credit=new Rect(x+76,top+34,295,31);
            if(artist || publish){
                Caption(credit,ShortWave(t.artist,16)+(artist?"  ·  Исполнитель  ›":"  ·  В эфир  ›"),15,Over(credit)?amber:colors[2]);
                if(Hit(credit)){OpenSocial(t);return;}
            }else Caption(credit,ShortWave(t.artist,17)+tag,14,secondary);
            Label(new Rect(x+370,top,66,70),WaveTime(t.Duration),16,paper);
            if(MenuButton(new Rect(x+445,top+13,98,44),active&&!wavePaused?"Пауза":"Играть",true)){
                if(active)ToggleWave();else PlaySelection(n);
                return;
            }
            if(MenuButton(new Rect(x+549,top+13,101,44),liked?"Люблю ✓":"Люблю",liked)){
                ToggleId(Wave.liked,t.key);SaveWave();return;
            }
            if(MenuButton(new Rect(x+656,top+13,113,44),"В список")){
                picking=t;newListName="";GUI.FocusControl(null);return;
            }
            if(MenuButton(new Rect(x+775,top+13,114,44),waveTab==5?"Убрать":"Далее +",false,waveTab==5 || waveQueue.Count<60)){
                if(waveTab==5)waveQueue.RemoveAt(n);
                else {waveQueue.Add(t);waveNotice="В очереди   •   "+waveQueue.Count;}
                return;
            }
        }
        if(MenuButton(new Rect(x,y+478,127,42),"Вразброс",false,selectionTracks.Count>0)){
            for(int i=selectionTracks.Count-1;i>0;i--){
                int j=UnityEngine.Random.Range(0,i+1);
                (selectionTracks[i],selectionTracks[j])=(selectionTracks[j],selectionTracks[i]);
            }
            PlaySelection(0);return;
        }
        if(waveTab==0)Caption(new Rect(x+145,y+478,408,42),CanConnect?"Нажми имя под треком  ·  Друзья на ноутбуке":"Приглашения на концерты приходят на ноутбук",15,secondary);
        if(MenuButton(new Rect(x+569,y+478,97,42),"Назад",false,wavePage>0))wavePage--;
        Label(new Rect(x+670,y+478,118,42),(wavePage+1)+"  /  "+(last+1),17,secondary);
        if(MenuButton(new Rect(x+790,y+478,108,42),"Вперёд",false,wavePage<last))wavePage++;
    }
    void WaveBar(float x,float y){
        if(waveTrack!=null){
            WaveCover(new Rect(x+20,y+19,57,57),waveTrack);
            Caption(new Rect(x+89,y+13,288,33),ShortWave(waveTrack.song.title,21),17,paper);
            var artist=new Rect(x+89,y+46,246,29);
            bool online=waveTrack.source==SourceKind.Online;
            Caption(artist,ShortWave(waveTrack.artist,21)+(online?"  ›":""),15,online?colors[2]:secondary);
            if(online && Hit(artist)){OpenSocial(waveTrack);return;}
            float progress=radio.time/radio.clip.length;
            Round(new Rect(x+407,y+68,420,5),trackBed,2);
            if(progress>.001f)Round(new Rect(x+407,y+68,420*progress,5),colors[2],2);
            Label(new Rect(x+343,y+53,62,33),WaveTime(radio.time),14,paper);
            Label(new Rect(x+829,y+53,62,33),WaveTime(waveTrack.Duration),14,paper);
        }else Caption(new Rect(x+22,y+12,332,58),"Выбери песню в «Обзоре»",17,secondary);
        if(MenuButton(new Rect(x+407,y+14,117,40),"Назад",false,waveHistory.Count>0))WavePrevious();
        if(MenuButton(new Rect(x+536,y+14,155,40),wavePaused?"Продолжить":"Пауза",true,waveTrack!=null))ToggleWave();
        if(MenuButton(new Rect(x+703,y+14,124,40),"Далее",false,waveQueue.Count>0))WaveNext();
        if(MenuButton(new Rect(x+886,y+14,137,40),"Повтор",waveRepeat))waveRepeat=!waveRepeat;
        if(MenuButton(new Rect(x+1035,y+14,136,40),"Стоп",false,waveTrack!=null))StopWave();
    }
}
