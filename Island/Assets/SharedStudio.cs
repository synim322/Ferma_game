using UnityEngine;
using Command=WaveNetwork.Command;

public partial class Garden {
    string jamTitle="";
    AudioSource jamPlayer;
    void StopJamPreview(){
        if(!jamPlayer || !jamPlayer.clip)return;
        jamPlayer.Stop();
        Destroy(jamPlayer.clip);
        jamPlayer.clip=null;
        if(sound!=null)sound.Broadcast=WavePlaying;
    }
    void ListenToSession(){
        StopWave();
        if(!jamPlayer)jamPlayer=IslandSource();
        if(jamPlayer.isPlaying){StopJamPreview();return;}
        StopJamPreview();
        var song=new IslandRoom.Song{title=jam.title,bpm=jam.bpm,soundVersion=StudioRender.CurrentSound,
            steps=new int[IslandRoom.PadCount],mix=new int[IslandRoom.Groups],tones=new int[IslandRoom.Groups]};
        foreach(var row in jam.rows){
            if(row.bits==0)continue;
            song.steps[row.pad]|=row.bits;
            song.tones[row.pad/5]=row.tone;
        }
        jamPlayer.clip=WaveClip(new WaveTrack{song=song});
        if(!jamPlayer.clip)return;
        jamPlayer.loop=true;
        jamPlayer.Play();
    }
    int Instrument(int pad,int direction){
        // The studio lends a starter set to new visitors. Their own collection stays on their island.
        for(int i=0;i<IslandRoom.PadCount;i++){
            pad=(pad+direction+IslandRoom.PadCount)%IslandRoom.PadCount;
            if(pad==0 || pad==5 || pad==15 || pad==20 || PersonalRoom.Owns(pad))return pad;
        }
        return 0;
    }
    void JamPanel(float x,float y){
        bool owner=jam.host==onlineId;
        int mine=owner?0:1;
        string partner=ContactFor(owner?jam.guest:jam.host)?.name??"Друг";
        bool edit=!SocialBusy && WaveConnected;
        if(owner){
            jamTitle=NameBox(new Rect(x+34,y+84,288,42),jamTitle,24);
            void Rename(int bpm)=>EnqueueSocial(new Command("title"){title=jamTitle.Trim(),bpm=bpm});
            bool valid=edit && !string.IsNullOrWhiteSpace(jamTitle);
            if(MenuButton(new Rect(x+330,y+84,138,42),"Применить",false,valid && jamTitle.Trim()!=jam.title))Rename(jam.bpm);
            if(MenuButton(new Rect(x+485,y+84,47,42),"−",false,valid && jam.bpm>60))Rename(jam.bpm-1);
            Label(new Rect(x+533,y+84,98,42),jam.bpm+" BPM",16,paper);
            if(MenuButton(new Rect(x+632,y+84,47,42),"+",false,valid && jam.bpm<180))Rename(jam.bpm+1);
        }else Caption(new Rect(x+34,y+84,688,42),jam.title+"    ·    "+jam.bpm+" BPM",20,paper);
        Caption(new Rect(x+701,y+84,346,42),"Вместе с "+ShortWave(partner,18),18,colors[2]);
        Caption(new Rect(x+35,y+144,338,34),"Звук   /   Тембр растения",16,secondary);
        int cursor=jamPlayer && jamPlayer.isPlaying?(int)(jamPlayer.time*jam.bpm/15)%16:-1;
        for(int step=0;step<16;step++)
            Label(new Rect(x+373+42*step,y+144,38,34),(step+1).ToString(),15,cursor==step?amber:paper);
        for(int i=0;i<4;i++){
            var row=jam.rows[i];
            bool editable=i/2==mine && edit;
            float top=y+182+i*66;
            Color tint=i/2==mine?colors[2]:colors[1];
            int pad=row.pad>=0?row.pad:i switch {0=>0,1=>5,2=>15,_=>20};
            int group=pad/5;
            void Part(int id,int bits,int tone){
                EnqueueSocial(new Command("part"){index=i,pad=id,bits=bits,tone=tone});
            }
            void Pick(int direction){
                int next=Instrument(pad,direction);
                int grade=PersonalRoom.Tone(next/5);
                Part(next,row.bits,grade);
                PreviewPad(next,false,grade);
            }
            if(MenuButton(new Rect(x+33,top,41,57),"‹",false,editable))Pick(-1);
            if(MenuButton(new Rect(x+321,top,41,57),"›",false,editable))Pick(1);
            var instrument=new Rect(x+80,top,235,28);
            Caption(instrument,(i/2==mine?"Я":"Друг")+"   ·   "+ShortWave(FieldSounds.PadName(group,pad%5,row.tone),17),15,tint);
            if(Hit(instrument))PreviewPad(pad,false,row.tone);
            int nextTone=row.tone;
            for(int g=1;g<IslandRoom.ToneCount;g++){
                int tone=(row.tone+g)%IslandRoom.ToneCount;
                if(PersonalRoom.HasTone(group,tone)){nextTone=tone;break;}
            }
            bool change=editable && nextTone!=row.tone;
            var toneBox=new Rect(x+80,top+28,235,28);
            Caption(toneBox,FieldSounds.ToneName(group,row.tone)+(change?"   ›":""),14,change?amber:secondary);
            if(change && Hit(toneBox)){Part(pad,row.bits,nextTone);PreviewPad(pad,false,nextTone);}
            for(int n=0;n<16;n++){
                var cell=new Rect(x+373+42*n,top,38,57);
                bool on=(row.bits&(1<<n))!=0;
                Round(cell,on?tint:editable && Over(cell)?secondary:n%4==0?panel:trackBed,7);
                if(on)Round(new Rect(cell.center.x-5,cell.center.y-5,10,10),ink,5);
                if(cursor==n)Fill(new Rect(cell.x,cell.yMax-4,38,4),amber);
                if(editable && Hit(cell))Part(pad,row.bits^(1<<n),row.tone);
            }
        }
        bool complete=(jam.rows[0].bits|jam.rows[1].bits)!=0 && (jam.rows[2].bits|jam.rows[3].bits)!=0;
        bool playing=jamPlayer && jamPlayer.isPlaying;
        if(MenuButton(new Rect(x+34,y+464,177,47),playing?"Стоп":"Слушать",false,
            playing || System.Array.Exists(jam.rows,r=>r.bits!=0)))ListenToSession();
        if(MenuButton(new Rect(x+223,y+464,340,47),jam.votes[mine]?"Отозвать согласие":
            jam.votes[1-mine]?"Подтвердить выпуск":"Согласен на выпуск",true,
            edit && complete && (!owner || jamTitle.Trim()==jam.title)))EnqueueSocial(new Command("vote"));
        Label(new Rect(x+568,y+464,260,47),jam.votes[1-mine]?"Друг согласен":"Ждём согласия друга",16,paper);
        if(MenuButton(new Rect(x+839,y+464,201,47),"Закрыть сессию",false,edit))EnqueueSocial(new Command("end"));
        Caption(new Rect(x+34,y+517,1006,37),"Твои партии выделены мятным цветом. Для выпуска в «Волне» нужны партии и согласие обоих.",16,secondary);
    }
}
