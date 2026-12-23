using UnityEngine;

public partial class Garden {
    void TourHud(float w,float h){
        var s=tour;
        float center=w*.5f;
        Round(new Rect(24,22,370,78),ink,16);
        Caption(new Rect(45,28,338,34),Cities[destination],21,paper);
        Caption(new Rect(45,60,335,29),Venues[destination]+"   /   "+Capacity+" мест",16,secondary);
        if(MenuButton(new Rect(w-237,28,209,46),"Домой   Esc")){ReturnFlight();return;}
        WeatherBadge(w-336,85,false);
        if(s.phase==ShowPhase.Flying){
            Round(new Rect(center-326,h-121,652,94),ink,18);
            Caption(new Rect(center-302,h-114,394,48),profile.island+"   →   "+Cities[destination],17,paper);
            Round(new Rect(center-300,h-58,362,7),blackout,4);
            Round(new Rect(center-300,h-58,Mathf.Max(1,362*s.elapsed/5),7),colors[2],4);
            if(MenuButton(new Rect(center+94,h-97,212,47),"Пропустить   Space"))Land();
            return;
        }
        if(s.phase==ShowPhase.Result){
            float x=center-364,y=h-301;
            Round(new Rect(x,y,728,279),ink,20);
            string headline=s.crowd==Capacity?"Аншлаг!":"Концерт окончен";
            Label(new Rect(x,y+8,728,42),headline,25,amber);
            Label(new Rect(x,y+52,728,34),"Зрители   "+s.crowd+" / "+Capacity+"     •     В ритм   "+s.hits+" / "+s.targets+
                "     •     Рекорд   "+Wave.best[destination],18,paper);
            string news=s.encore?"Новый трек в радио   •   «"+Encores[destination]+"»":
                "Для аншлага нужно "+(s.targets-s.targets/8)+" точных хлопков.";
            if(!s.encore && s.crowd==Capacity)news="Все места заняты. Публика просит на бис!";
            Label(new Rect(x,y+89,728,30),news,17,colors[2]);
            string next=UnreadInvitations>0?"В ноутбуке новые приглашения   •   "+UnreadInvitations:NextMerit();
            Label(new Rect(x,y+119,728,31),profileError??next,16,secondary);
            string gift=s.best==0?"Письмо с семенами   ·   "+WorldFlowers[destination]+"   ·   J":
                s.encore?"Золотой приз и новое приглашение!":"Поклонники   ·   "+FanCount+"     /     Журнал гастролей   J";
            Label(new Rect(x,y+156,728,32),gift,17,amber);
            if(MenuButton(new Rect(x+178,y+206,372,48),"Вернуться домой",true))ReturnFlight();
            return;
        }
        Round(new Rect(center-177,22,354,79),ink,16);
        Label(new Rect(center-177,27,354,38),"В зале   "+s.crowd+" / "+Capacity,22,colors[2]);
        Round(new Rect(center-151,73,302,8),trackBed,4);
        Round(new Rect(center-151,73,302*s.crowd/Capacity,8),colors[2],4);
        if(s.phase==ShowPhase.Soundcheck){
            Round(new Rect(center-455,h-144,910,121),ink,18);
            Caption(new Rect(center-429,h-134,560,38),s.track.song.title+"   /   "+s.track.song.bpm+" BPM",20,amber);
            Caption(new Rect(center-429,h-92,595,28),"Нажимай пробел, когда метка в центре полосы.",17,paper);
            Caption(new Rect(center-429,h-67,600,28),"Каждый точный хлопок помогает собрать зал.",16,secondary);
            if(MenuButton(new Rect(center+171,h-109,253,56),"На сцену   Space",true))StartShow();
            return;
        }
        Round(new Rect(center-441,h-145,882,123),ink,18);
        Caption(new Rect(center-417,h-137,412,39),s.track.song.title,19,paper);
        Label(new Rect(center+189,h-137,227,39),"В ритм   "+s.hits+" / "+s.targets,17,colors[2]);
        if(Time.unscaledTime<s.responseUntil)Label(new Rect(center-102,h-137,211,38),s.response,18,amber);
        float lane=center-414;
        Round(new Rect(lane,h-78,606,12),trackBed,6);
        float window=303*ResponseWindow;
        Round(new Rect(lane+303-window,h-86,window*2,28),colors[2],12);
        Round(new Rect(lane+301,h-92,4,40),paper,2);
        float cursor=lane+303*(s.beat%2);
        Round(new Rect(cursor-10,h-82,20,20),amber,10);
        if(MenuButton(new Rect(center+212,h-96,202,48),"Хлопок   Space",true))Clap();
        Round(new Rect(lane,h-42,606,4),trackBed,2);
        Round(new Rect(lane,h-42,Mathf.Max(1,606*s.beat/(s.targets*2)),4),amber,2);
    }
}
