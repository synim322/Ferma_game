using UnityEngine;

public partial class Garden {
    bool sequencer=true;
    int padGroup;
    void PreviewPad(int id,bool harvested=false,int grade=-1){
        int group=id/5,k=id%5;
        if(grade<0)grade=room.Tone(group);
        if(!bank[group,k,grade])bank[group,k,grade]=FieldSounds.Create(group,k,grade);
        var lead=harvested && !QuietWorld && fxLevel>0?Take("Pluck"):null;
        sound.Preview(bank[group,k,grade],lead,.21f*fxLevel*fxLevel);
    }
    void SoundGrid(float x,float y){
        Caption(new Rect(x+24,y+12,237,46),"Мой бит    /    16 шагов",21,paper);
        if(room.HomeReady && MenuButton(new Rect(x+272,y+12,170,45),"Текст и голос",true)){
            OpenVoice();return;
        }
        if(MenuButton(new Rect(x+455,y+12,178,45),sound.Paused?"Продолжить":"Пауза",sound.Paused))sound.Toggle(room);
        if(MenuButton(new Rect(x+646,y+12,212,45),"Готовые партии"))sequencer=false;
        if(room.CanManageSongs && MenuButton(new Rect(x+872,y+12,252,45),"Альбом   ·   "+room.SongTotal+"/6",true)){
            album=true;songAction=0;songTitle=albumMessage="";
        }
        if(MenuButton(new Rect(x+979,y+73,145,46),padGroup<7?"Ансамбль  ›":padGroup<11?"Цветы  ›":"К началу  ›",true))
            padGroup=padGroup<7?7:padGroup<11?11:0;
        int first=padGroup<7?0:padGroup<11?7:11,last=first==0?7:first+4;
        for(int i=first;i<last;i++){
            string name=GroupName(i);
            var r=new Rect(x+24+(i-first)*136,y+73,131,46);
            bool selected=i==padGroup;
            Fill(r,selected?colors[i%5]:trackBed);
            int count=0;
            for(int j=0;j<5;j++)if(room.Owns(i*5+j))count++;
            if(Label(r,name+"  "+count,15,selected?ink:paper,true))padGroup=i;
        }
        if(first>=7){
            if(MenuButton(new Rect(x+585,y+73,175,46),"Только эта",sound.Solo==padGroup))sound.Listen(padGroup,true);
            if(MenuButton(new Rect(x+771,y+73,196,46),"Заглушить",(sound.Muted&(1<<padGroup))!=0))sound.Listen(padGroup,false);
        }
        int cursor=(int)(sound.Position*4)%16;
        Color tint=colors[padGroup%5];
        for(int j=0;j<16;j++){
            float left=x+202+53*j;
            if(cursor==j)Round(new Rect(left,y+128,48,325),new Color(1,.93f,.68f,.18f),12);
            Label(new Rect(left,y+125,48,36),(j+1).ToString(),16,cursor==j?amber:paper);
        }
        for(int k=0;k<5;k++){
            int id=padGroup*5+k,bits=room.StepMask(id);
            bool open=room.Owns(id);
            float top=y+166+k*58;
            var name=new Rect(x+24,top,168,50);
            Fill(name,open?tint:panel);
            if(Label(name,open?FieldSounds.PadName(padGroup,k,room.Tone(padGroup)):"Не собрано",16,open?ink:secondary,open))PreviewPad(id);
            for(int j=0;j<16;j++){
                bool on=(bits&(1<<j))!=0;
                var cell=new Rect(x+202+53*j,top,j%4==3?42:48,50);
                Fill(cell,on?tint:!open?blackout:Over(cell)?secondary:j%4==0?trackBed:panel);
                if(on)Round(new Rect(cell.center.x-6,cell.center.y-6,12,12),ink,6);
                if(open && Hit(cell)){
                    room.Act(IslandRoom.Step+id*16+j);
                }
            }
            if(MenuButton(new Rect(x+1055,top,68,50),"×",false,bits!=0))room.Act(IslandRoom.Erase+id);
        }
        string tip=room.SaveFailed?"Ошибка сохранения":room.Complete(padGroup)?"Все звуки этой группы собраны":
            padGroup>=7 || !room.LegacyGarden && IslandRoom.IsBed(padGroup)?
                "Следующий звук   ·   "+FieldSounds.Names[padGroup,room.NextFruit(padGroup)%5]+"   ·   O — заказать саженец":
            IslandRoom.IsBed(padGroup)?"Следующий плод   ·   "+CropHint(padGroup):
            "Вернись к источнику и удерживай E для следующей записи";
        int plant=System.Array.IndexOf(IslandRoom.Rows,padGroup);
        if(plant>=0 && !room.SaveFailed)tip=IslandRoom.Species[plant]+"   ·   Плодов в рюкзаке ×"+room.FruitTotal(plant)+"     /     "+tip;
        bool variants=plant>=0 && room.NextTone(padGroup)!=room.Tone(padGroup);
        if(variants){
            int grade=room.Tone(padGroup);
            string origin=grade==IslandRoom.TourTone?"Гастроли":IslandRoom.Grades[grade];
            if(MenuButton(new Rect(x+798,y+462,326,40),origin+"  ·  "+FieldSounds.ToneName(padGroup,grade)+"  ›",grade>0,room.CanManageSongs)){
                room.CycleTone(padGroup);
                PreviewPad(padGroup*5);
            }
        }
        Label(new Rect(x+22,y+463,variants?768:1104,39),tip,variants?14:16,amber);
        if(!room.StudioUnlocked){
            Label(new Rect(x+22,y+506,1104,42),"Название — слушать    ·    Клетка — играть    ·    × — очистить строку    ·    За студией — к Плюшу, задание «Под одеялом»",16,paper);
            return;
        }
        for(int i=0;i<3;i++){
            int amount=room.Effect(padGroup,i);
            string value=room.Gear(i)<2?" · O":amount==0?"выкл":i==0?(amount%2==1?"Л":"П")+(amount<=2?"45":"85"):
                i==1?Mathf.RoundToInt(100*amount/12f)+"%":Mathf.RoundToInt(amount*11.5f)+"%";
            if(MenuButton(new Rect(x+23+i*190,y+505,183,43),IslandRoom.Effects[i]+"  "+value,amount!=0,room.Gear(i)>=2))
                room.Act(IslandRoom.MixKey(padGroup,i));
        }
        if(room.HomeReady){
            for(int i=0;i<3;i++){
                string op=i==0?"Сдвиг  +1":i==1?"1–8 → 9–16":"Реверс";
                if(MenuButton(new Rect(x+593+i*179,y+505,172,43),op))room.Act(IslandRoom.MixKey(padGroup,i+3));
            }
        }else Label(new Rect(x+595,y+505,530,43),"O  ·  Студия    /    Построй дом для редактирования групп",16,secondary);
    }
}
