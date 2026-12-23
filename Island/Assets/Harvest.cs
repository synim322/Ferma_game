using System;
using UnityEngine;

public sealed partial class IslandRoom {
    public const int BaseGroups=7, Groups=BaseGroups+SpeciesCount-4, PadCount=Groups*5;
    public const int Seed=Move+Collect*4, Water=Seed+5, Step=Water+5, Erase=Step+PadCount*16;
    readonly int[] crops=new int[5],owned=new int[Groups];
    readonly int[] steps=new int[PadCount],playing=new int[PadCount];
    readonly int[][] tapeSteps={new int[PadCount],new int[PadCount]};
    readonly int[] tones=new int[Groups];
    readonly int[][] tapeTones={new int[Groups],new int[Groups]};
    public int Tone(int row)=>tones[row];
    // Guest instruments use an extra tone, never a fruit quality or inventory slot.
    public const int TourTone=GradeCount, ToneCount=GradeCount+1;
    public static readonly int[] TourRows={0,3,4};
    public static bool ValidTone(int row,int tone)=>tone>=0 &&
        (tone<GradeCount || tone==TourTone && Array.IndexOf(TourRows,row)>=0);
    readonly long[] planter=new long[3];
    public long Planter(int city)=>planter[city];
    public bool TendPlanter(int city){
        if(!CanManageSongs || city<0 || city>=planter.Length)return false;
        long now=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        if(planter[city]<0 || planter[city]>now)return false;
        if(planter[city]==0)planter[city]=now+90;
        else{
            int row=TourRows[city];
            planter[city]=-1;
            if(!Owns(row*5))Grant(row);
            tones[row]=TourTone;
        }
        Revision++;Save();
        return true;
    }
    public bool HasTone(int row,int grade){
        if(grade==TourTone){
            int city=Array.IndexOf(TourRows,row);
            return city>=0 && planter[city]==-1;
        }
        int kind=Array.IndexOf(Rows,row);
        return grade==0 || kind>=0 && grade>0 && grade<GradeCount && Harvested(kind,grade)>0;
    }
    int SavedTone(int[] saved,int row)=>saved?.Length==Groups && HasTone(row,saved[row])?saved[row]:0;
    public int NextTone(int row){
        for(int i=1;i<ToneCount;i++){
            int grade=(Tone(row)+i)%ToneCount;
            if(HasTone(row,grade))return grade;
        }
        return Tone(row);
    }
    public void CycleTone(int row){
        if(!CanManageSongs || NextTone(row)==Tone(row))return;
        tones[row]=NextTone(row);
        Revision++;Save();
    }
    static int UnixNow=>(int)DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    public static bool IsBed(int i)=>i>=0 && i<5 && i!=2;
    public int Stage(int i)=>crops[i];
    public int Seconds(int i)=>Math.Max(0,crops[i]-UnixNow);
    public bool Owns(int id)=>id>=0 && id<PadCount && (owned[id/5]&(1<<(id%5)))!=0;
    public bool Complete(int row)=>owned[row]==31;
    static readonly int[] YieldOrder={0,2,1,4,3};
    public int NextFruit(int row){
        foreach(int k in YieldOrder)if(!Owns(row*5+k))return row*5+k;
        return -1;
    }
    public int StepMask(int id)=>steps[id];
    public int BarSteps(int id,int bar)=>bar>=At?steps[id]:playing[id];
    public bool HasSteps=>Array.Exists(steps,v=>v!=0);
    public bool PlayingSteps=>Array.Exists(playing,v=>v!=0);
    void Grant(int row){
        int id=NextFruit(row);
        if(id<0)return;
        owned[row]|=1<<(id%5);
        // The original seven bits also control the ready-made backing tracks.
        if(row<BaseGroups)Collected|=1<<row;
    }
    void GrowOrEdit(int key){
        if(key>=Step){
            int id=key>=Erase?key-Erase:(key-Step)/16;
            if(!Owns(id))return;
            steps[id]=key>=Erase?0:steps[id]^(1<<((key-Step)%16));
            At=NextEditBar;
        }else{
            int row=key>=Water?key-Water:key-Seed;
            if(!IsBed(row))return;
            if(key<Water && crops[row]==0)crops[row]=-1;
            else if(key>=Water && crops[row]==-1){
                RollGrade(PlotCount+row);
                crops[row]=UnixNow+(testing?2:LegacyDuration(row));
            }
            else return;
        }
        Revision++;Save();
    }
    void Gather(int row){
        if(!IsBed(row) && Complete(row))return;
        if(IsBed(row)){
            if(crops[row]<=0 || Seconds(row)>0)return;
            KeepHarvest(PlotCount+row,Array.IndexOf(Rows,row));
            crops[row]=0;
        }
        Grant(row);Revision++;Save();
    }
    static bool ValidSteps(int[] values,int[] bank){
        if(values==null || (values.Length!=35 && values.Length!=55 && values.Length!=PadCount))return false;
        for(int i=0;i<values.Length;i++)
            if(values[i]<0 || values[i]>65535 || values[i]!=0 && (bank[i/5]&(1<<(i%5)))==0)return false;
        return true;
    }
    void LoadGarden(Draft d){
        Array.Clear(planter,0,planter.Length);
        if(d?.tourPlanter?.Length==planter.Length)Array.Copy(d.tourPlanter,planter,planter.Length);
        int oldReady=ReadyAt;
        Array.Clear(crops,0,5);
        if(d?.crops?.Length==5 && Array.TrueForAll(d.crops,x=>x>=-1))Array.Copy(d.crops,crops,5);
        else crops[4]=oldReady;
        for(int i=0;i<Groups;i++){
            tones[i]=SavedTone(d?.tones,i);
            tapeTones[0][i]=SavedTone(d?.tonesA,i);
            tapeTones[1][i]=SavedTone(d?.tonesB,i);
            int mask=d?.owned!=null && d.owned.Length>i?d.owned[i]:0;
            if(i>=BaseGroups)owned[i]=mask>=0 && mask<=31?mask:0;
            else owned[i]=(Collected&(1<<i))==0?0:mask>0 && mask<=31?mask:31;
        }
        void Read(int[] data,int[] dst){
            Array.Clear(dst,0,dst.Length);
            if(ValidSteps(data,owned))Array.Copy(data,dst,data.Length);
        }
        Read(d?.steps,steps);Array.Copy(steps,playing,PadCount);
        Read(d?.stepsA,tapeSteps[0]);Read(d?.stepsB,tapeSteps[1]);
    }
    void TransferGarden(int[] packet,bool receive){
        int offset=27+PlotCount;
        void Transfer(int[] data){
            if(receive)Array.Copy(packet,offset,data,0,data.Length);
            else Array.Copy(data,0,packet,offset,data.Length);
            offset+=data.Length;
        }
        Transfer(crops);Transfer(owned);Transfer(steps);Transfer(playing);Transfer(tones);
        Transfer(bank);Transfer(ready);Transfer(workTargets);
        if(receive)Guide=new Vector3(packet[offset]*.01f,0,packet[offset+1]*.01f);
        else{packet[offset]=Mathf.RoundToInt(Guide.x*100);packet[offset+1]=Mathf.RoundToInt(Guide.z*100);}
    }
}

public partial class Garden {
    readonly Transform[] shoots=new Transform[5],fruits=new Transform[5];
    void PrepareBeds(){
        plot.gameObject.SetActive(false);
        for(int i=0;i<5;i++){
            if(!IslandRoom.IsBed(i))continue;
            var bed=new GameObject("Seed bed "+i).transform;
            historic.Add(bed.gameObject);
            bed.position=i==4?plot.position:spots[i].position;
            Model(bed,"SeedBed",Vector3.zero,1);
            shoots[i]=FurniturePart(bed,"NewLeaves");
            fruits[i]=FurniturePart(bed,"SoundFruit");
        }
        UpdateBeds(0);
    }
    Transform FurniturePart(Transform parent,string name){
        var root=new GameObject(name).transform;
        root.SetParent(parent,false);Model(root,name,Vector3.zero,1);
        return root;
    }
    void UpdateBeds(float pulse){
        for(int row=0;row<5;row++){
            if(!IslandRoom.IsBed(row))continue;
            int stage=room.Stage(row);
            bool ripe=stage>0 && room.Seconds(row)==0;
            var crop=row==4?plant:spots[row];
            bool grown=room.LegacyGarden && stage>0;
            crop.gameObject.SetActive(grown);
            if(grown)crop.localScale=Vector3.one*(ripe?1+.05f*pulse:
                Mathf.Lerp(.16f,.86f,1-room.Seconds(row)/(float)IslandRoom.LegacyDuration(row)));
            shoots[row].gameObject.SetActive(stage==-1);
            ShowFruit(fruits[row],ripe,room.Grade(IslandRoom.PlotCount+row));
        }
    }
    string CropHint(int row){
        int id=room.NextFruit(row);
        string name=id<0?"Плод для трека":FieldSounds.Names[row,id%5];
        return room.Stage(row)==0?"E   Посадить   ·   "+sources[row]+"   /   "+name:
            room.Stage(row)<0?"E   Полить   ·   "+sources[row]:
            room.Seconds(row)>0?"Растёт   ·   "+name+"   /   "+IslandRoom.GrowTime(room.Seconds(row)):
            "E   Собрать плод   ·   "+name+"   ·   "+IslandRoom.Grades[room.Grade(IslandRoom.PlotCount+row)];
    }
    void Tend(int row){
        int id=room.NextFruit(row);
        if(id<0)id=row*5;
        if(room.Stage(row)==0){room.Act(IslandRoom.Seed+row);Foley("Dig");}
        else if(room.Stage(row)<0){room.Act(IslandRoom.Water+row);Foley("Pour");}
        else if(room.Seconds(row)==0){
            int grade=room.Grade(IslandRoom.PlotCount+row);
            room.Act(IslandRoom.Collect+row);
            PreviewPad(id,true,grade);
            notice=IslandRoom.Grades[grade]+" урожай   ·   "+FieldSounds.Names[row,id%5]+"   ·   "+FieldSounds.Timbres[grade]+"   /   Tab — в бит";
            messageTime=Time.time+3;
            padGroup=row;
        }
    }
}
