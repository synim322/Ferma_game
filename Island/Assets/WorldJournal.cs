using System;
using UnityEngine;

public partial class Garden {
    static readonly string[] WorldFlowers={"Барабан прилива","Струнная сакура","Неоновый лотос"};
    static readonly string[] WorldArt={"TideDrum","KotoBloom","NeonLotus"};
    static readonly string[] FanMail={
        "«С причала до сих пор слышен твой ритм. Лови семена!»  — Мая",
        "«Когда зазвучали струны, зацвёл весь сад!»  — Ая",
        "«Забери свет нашей крыши с собой. До встречи!»  — Лео"
    };
    int FanCount=>profile?.wave?.best?.Length==3?Wave.best[0]+Wave.best[1]+Wave.best[2]:0;
    int journalTab,atlasPage,standCell=-1;
    Transform tourStand,tourPrize;
    readonly Transform[] souvenirs=new Transform[3],prints=new Transform[3];
    void HideStand(){
        standCell=-1;
        if(tourStand)tourStand.gameObject.SetActive(false);
    }
    void UpdateTourStand(float pulse){
        if(Visiting || building || FanCount==0 || !room.CanManageSongs){HideStand();return;}
        if(standCell<0 || room.PlotAt(standCell)!=0 || standCell==room.BenchSlot){
            // A decorative part of the landscape. Never consume a building tile.
            float near=float.PositiveInfinity;
            standCell=-1;
            for(int i=0;i<shown.Length;i++){
                if(room.PlotAt(i)!=0 || i==room.BenchSlot)continue;
                float d=(IslandLand.Point(i)-new Vector3(1.7f,0,-1.7f)).sqrMagnitude;
                if(d<near){near=d;standCell=i;}
            }
        }
        if(standCell<0){HideStand();return;}
        if(!tourStand){
            tourStand=FurniturePart(wildRoot,"TourStand");
            tourStand.localRotation=Quaternion.Euler(0,180,0);
            tourPrize=FurniturePart(tourStand,"TourPrize");
            tourPrize.localPosition=Vector3.up*1.1f;
            for(int i=0;i<3;i++){
                prints[i]=FurniturePart(tourStand,"TourPrint"+i);
                prints[i].localPosition=new Vector3((i-1)*.465f,.527f,.08f);
                souvenirs[i]=FurniturePart(tourStand,WorldArt[i]);
                souvenirs[i].localPosition=new Vector3((i-1)*.465f,.36f,.245f);
            }
            cover.AddRange(tourStand.GetComponentsInChildren<Renderer>(true));
        }
        tourStand.gameObject.SetActive(true);
        tourStand.position=IslandLand.Point(standCell);
        long now=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        bool prize=false;
        for(int i=0;i<3;i++){
            prize|=Wave.best[i]>=Seats[i];
            prints[i].gameObject.SetActive(Wave.best[i]>0);
            long end=room.Planter(i);
            souvenirs[i].gameObject.SetActive(end!=0);
            float growth=end<=now?1:Mathf.Clamp01(1-(end-now)/90f);
            souvenirs[i].localScale=Vector3.one*(.15f+.45f*growth+.045f*pulse);
        }
        tourPrize.gameObject.SetActive(prize);
    }
    void WorldJournal(float w,float h){
        float x=(w-980)/2,y=(h-620)/2;
        Round(new Rect(0,0,w,h),blackout,0);
        Round(new Rect(x,y,980,620),ink,24);
        Caption(new Rect(x+33,y+16,478,54),"Музыка мира",30,paper);
        Caption(new Rect(x+511,y+18,312,48),"Поклонники   "+FanCount+" / 56    ·    Концерты   "+Wave.shows,16,amber);
        if(MenuButton(new Rect(x+844,y+19,110,40),"Esc   ×")){Back();return;}
        if(MenuButton(new Rect(x+28,y+80,450,44),"Письма и подарки",journalTab==0))journalTab=0;
        if(MenuButton(new Rect(x+491,y+80,461,44),"Энциклопедия звуков",journalTab==1))journalTab=1;
        if(journalTab==1){SoundAtlas(x,y);return;}
        long now=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        for(int i=0;i<3;i++){
            float top=y+143+i*132;
            int row=IslandRoom.TourRows[i];
            long end=room.Planter(i);
            bool arrived=Wave.best[i]>0;
            Round(new Rect(x+28,top,924,122),panel,15);
            Caption(new Rect(x+47,top+7,279,34),Cities[i]+"   "+Wave.best[i]+"/"+Seats[i],19,arrived?amber:secondary);
            Caption(new Rect(x+330,top+7,360,34),WorldFlowers[i]+"   ·   "+GroupName(row),17,paper);
            string hint=arrived?FanMail[i]:i==0?"Сохрани песню и проверь приглашения на ноутбуке.":
                "Нужно релизов: "+i+". Зрителей в городе «"+Cities[i-1]+"»: "+(Seats[i-1]*3/4)+".";
            Caption(new Rect(x+47,top+43,662,32),hint,16,secondary);
            string voice=FieldSounds.ToneName(row,IslandRoom.TourTone);
            Caption(new Rect(x+47,top+78,663,29),voice+"    ·    "+
                (Wave.best[i]>=Seats[i]?"Золотой приз за аншлаг":arrived?"Афиша на стенде":"Сыграй концерт, чтобы получить семена"),15,colors[2]);
            string action=end<0?"Слушать":!arrived?"Нет письма":end==0?"Посадить и полить":
                end>now?"Рост   "+(end-now)+" с":"Собрать звук";
            if(MenuButton(new Rect(x+722,top+35,207,50),action,end>=0 && arrived && end<=now,
                end<0 || arrived && room.CanManageSongs && end<=now)){
                if(end<0)PreviewPad(row*5,false,IslandRoom.TourTone);
                else if(room.TendPlanter(i) && end>0)PreviewPad(row*5,true,IslandRoom.TourTone);
            }
        }
        Label(new Rect(x+22,y+550,936,45),room.SaveFailed?"Не удалось записать остров. Проверь место на диске.":
            !room.CanManageSongs?"Посадка доступна на своём острове.":"Рост занимает 90 секунд. Собери звук и открой «Мой бит» на пульте. Поклонники — сумма рекордов.",16,paper);
    }
    void SoundAtlas(float x,float y){
        int kind=atlasPage%IslandRoom.Species.Length;
        int row=IslandRoom.Rows[kind];
        int city=Array.IndexOf(IslandRoom.TourRows,row);
        if(MenuButton(new Rect(x+28,y+149,74,45),"‹"))atlasPage=(kind+IslandRoom.Species.Length-1)%IslandRoom.Species.Length;
        if(MenuButton(new Rect(x+878,y+149,74,45),"›"))atlasPage=(kind+1)%IslandRoom.Species.Length;
        Label(new Rect(x+116,y+144,748,53),(kind+1)+" / "+IslandRoom.Species.Length+"    ·    "+IslandRoom.Species[kind]+
            "    ·    "+IslandLand.Names[IslandRoom.Native(kind)],22,amber);
        for(int grade=0;grade<IslandRoom.ToneCount;grade++){
            bool exotic=grade==IslandRoom.TourTone;
            if(exotic && city<0)continue;
            bool available=room.HasTone(row,grade);
            float top=y+211+grade*55;
            string label=exotic?WorldFlowers[city]:IslandRoom.Grades[grade];
            Caption(new Rect(x+32,top,174,44),label,15,available?paper:secondary);
            Caption(new Rect(x+205,top,171,44),FieldSounds.ToneName(row,grade),15,available?amber:secondary);
            for(int k=0;k<5;k++){
                bool canPlay=available && room.Owns(row*5+k);
                if(MenuButton(new Rect(x+389+112*k,top,107,43),canPlay?FieldSounds.PadName(row,k,grade):"—",false,canPlay))
                    PreviewPad(row*5+k,false,grade);
            }
        }
        Label(new Rect(x+25,y+554,930,42),"Слушай открытые звуки. Редкие тембры появляются после сбора плодов разного качества.",16,secondary);
    }
}
