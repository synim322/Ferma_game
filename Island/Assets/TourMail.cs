using UnityEngine;

public partial class Garden {
    static readonly string[] Hosts={"Мая • причал «Парус»","Ая • фестиваль «Цветение»","Лео • клуб «Высота»"};
    bool mailOpen;
    float nextMailCheck;
    bool AtLaptop {
        get{
            if(!room.StudioUnlocked || room.StudioCell<0 || !room.Connected)return false;
            if(insideCabin)return ByDesk && !decorating;
            return !room.HomeReady && (heroes[MySlot].position-PlotPosition(room.StudioCell)).sqrMagnitude<4.41f;
        }
    }
    int UnreadInvitations {
        get{
            int count=0;
            if(profile?.wave?.invitations!=null)
                foreach(var letter in profile.wave.invitations)
                    if(letter!=null && letter.arrived && !letter.read)count++;
            return count;
        }
    }
    string MailCaption()=>UnreadInvitations==0?"Почта ноутбука   T":"Новые письма   •   "+UnreadInvitations+"     T";
    int PersonalReleases(){
        int total=0;
        foreach(var song in room.Catalog)if(song.Own(profile.artist))total++;
        return total;
    }
    bool Invited(int city){
        var offer=Wave.invitations[city];
        return offer.arrived && !offer.closed;
    }
    void OfferShow(int city,bool encore){
        Wave.invitations[city]=new WaveLibrary.Invitation{
            arrived=true,encore=encore,releases=PersonalReleases(),compositions=room.RecordedMusic
        };
    }
    void DeliverInvitations(){
        if(!room.Connected || !room.StudioUnlocked || profileBlocked || string.IsNullOrEmpty(profile?.artist))return;
        Wave.Restore();
        int releases=PersonalReleases();
        bool changes=false;
        for(int i=0;i<3;i++){
            // Only authored recordings count. No radio, passive listening or NPC chart credit.
            bool eligible=i==0?room.SongTotal>0 || releases>0:
                releases>=i && Wave.best[i-1]>=Seats[i-1]*3/4;
            if(!eligible)continue;
            var old=Wave.invitations[i];
            if(old.arrived && (!old.closed ||
                (releases<=old.releases && room.RecordedMusic<=old.compositions)))continue;
            OfferShow(i,old.arrived);
            changes=true;
        }
        if(changes)Checkpoint(true);
    }
    void OpenMailbox(){
        if(!AtLaptop || profile==null)return;
        EndOrbit();sound.StopPreview();
        DeliverInvitations();
        CollectWave();RefreshSet();
        waveOpen=mailOpen=true;
        waveNotice="";
        destination=-1;
        WaveTick();
    }
    void ReadInvitation(int city){
        destination=city;
        var offer=Wave.invitations[city];
        if(!offer.read){offer.read=true;SaveWave();}
        waveNotice="";
    }
    string NextMerit(){
        if(!Wave.invitations[0].arrived)return "Сохрани первую песню в альбом или выпусти свой сингл.";
        if(!Wave.invitations[1].arrived)
            return "Для фестиваля нужны свой релиз и 6 зрителей в порту.";
        if(!Wave.invitations[2].arrived)
            return "Для клуба нужны два своих релиза и 12 зрителей на фестивале.";
        return "Новая композиция или релиз напомнит о тебе организаторам.";
    }
    void TourMailbox(float w,float h){
        float x=(w-1120)/2,y=(h-590)/2;
        Round(new Rect(0,0,w,h),new Color(.018f,.055f,.1f,.62f),0);
        Round(new Rect(x,y,1120,590),ink,22);
        Round(new Rect(x+330,y+79,770,488),paper,16);
        Caption(new Rect(x+28,y+15,875,48),"Ноутбук   /   Почта   •   "+profile.name,23,paper);
        if(MenuButton(new Rect(x+916,y+20,177,40),"Закрыть   Esc")){waveOpen=mailOpen=false;return;}
        Caption(new Rect(x+28,y+82,282,30),"ВХОДЯЩИЕ    /    "+UnreadInvitations+" новых",15,secondary);
        int row=0;
        for(int i=2;i>=0;i--){
            var item=Wave.invitations[i];
            if(!item.arrived)continue;
            Rect card=new(x+16,y+126+100*row++,298,90);
            Round(card,destination==i?panel:trackBed,13);
            if(!item.read)Stripe(card,amber);
            Caption(new Rect(card.x+16,card.y+8,267,32),Cities[i],20,paper);
            string state=item.closed?"Концерт сыгран":item.accepted?"Билет получен":item.encore?"Повторное приглашение":"Приглашение на сцену";
            Caption(new Rect(card.x+16,card.y+44,267,33),state,16,item.read?secondary:amber);
            if(Hit(card)){ReadInvitation(i);return;}
        }
        if(row==0)Caption(new Rect(x+27,y+134,278,45),"Новых писем пока нет",17,paper);
        Caption(new Rect(x+25,y+457,276,36),"Мои релизы   "+PersonalReleases(),16,secondary);
        Caption(new Rect(x+25,y+493,276,36),"Выступления   "+Wave.shows,16,secondary);
        float left=x+359;
        if(destination<0){
            Caption(new Rect(left,y+114,693,46),row==0?"Как получить приглашение":"Выбери письмо организатора",25,ink);
            Caption(new Rect(left,y+182,695,35),"Организаторы слушают твои записи и следят за концертами.",18,ink);
            Caption(new Rect(left,y+226,695,35),NextMerit(),18,ink);
            Caption(new Rect(left,y+301,695,35),"Вылет доступен после ответа на письмо.",18,ink);
            Caption(new Rect(left,y+343,705,35),"Песни из радио и чужие релизы в программу не входят.",17,ink);
            return;
        }
        var offer=Wave.invitations[destination];
        Caption(new Rect(left,y+100,708,34),"От   /   "+Hosts[destination],17,ink);
        Caption(new Rect(left,y+140,708,43),Cities[destination]+"    •    "+Venues[destination]+"    /    "+Capacity+" мест",22,ink);
        Caption(new Rect(left,y+196,685,30),"Привет, "+profile.name+"!",18,ink);
        string reason=destination switch{
            0=>"Мы услышали твою первую запись. Сыграешь на нашем причале?",
            1=>"После концерта в порту мы послушали твой сингл. Ждём тебя в саду!",
            _=>"Твои два релиза и концерт в саду впечатлили нас. Выступишь в клубе?"
        };
        if(offer.encore)reason="Публика помнит твои песни. Приглашаем выступить у нас ещё раз!";
        Caption(new Rect(left,y+233,719,33),reason,16,ink);
        Caption(new Rect(left,y+270,718,32),"Выбирай свою песню. Мы оплатим перелёт и подготовим сцену.",16,ink);
        if(offer.closed){
            Caption(new Rect(left,y+332,718,36),"Концерт сыгран    •    Лучший зал   "+Wave.best[destination]+" / "+Capacity,19,ink);
            Caption(new Rect(left,y+382,710,33),"Для нового приглашения запиши новую композицию или выпусти сингл.",16,ink);
            Caption(new Rect(left,y+430,710,36),NextMerit(),16,ink);
            return;
        }
        if(!offer.accepted){
            Caption(new Rect(left,y+335,708,38),"Можно ответить позже. Приглашение останется в почте.",17,ink);
            if(MenuButton(new Rect(left,y+423,291,54),"Принять приглашение",true)){
                offer.accepted=true;SaveWave();
            }
            if(MenuButton(new Rect(left+309,y+423,185,54),"Позже"))waveOpen=mailOpen=false;
        }else if(program.Count==0){
            Caption(new Rect(left,y+354,712,36),"Сохрани песню в альбом или выпусти сингл, чтобы подготовить программу.",16,ink);
        }else{
            Caption(new Rect(left,y+318,690,31),"Песня на выступление    /    "+(setIndex+1)+" из "+program.Count,16,ink);
            if(MenuButton(new Rect(left,y+363,97,46),"Назад"))setIndex=(setIndex+program.Count-1)%program.Count;
            if(MenuButton(new Rect(left+609,y+363,100,46),"Вперёд"))setIndex=(setIndex+1)%program.Count;
            var song=program[setIndex];
            Label(new Rect(left+109,y+362,484,46),song.song.title+"   /   "+WaveTime(song.Duration),18,ink);
            Caption(new Rect(left,y+438,300,49),"Билет   •   1 выступление",17,ink);
            if(MenuButton(new Rect(left+305,y+438,403,49),"Вылететь   •   "+Cities[destination],true,AtLaptop)){
                if(profileError!=null)SaveWave();
                Depart();return;
            }
        }
        Caption(new Rect(left,y+499,716,37),profileError??waveNotice,15,ink);
    }
}
