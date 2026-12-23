using System;
using UnityEngine;

public sealed partial class IslandRoom {
    // All values below are replicated with the island bank. Deadlines are UTC seconds.
    const int House=3, Learned=4, Delivery=5, Letter=6, Crew=7;
    public const int WorkerSlots=7, HomeWood=20, HomeStone=12, BuildMinutes=30;
    const int Mixer=Crew+2*WorkerSlots, Choir=Mixer+Groups, VocalDue=Choir+1, VocalLetter=Choir+2, ExpansionSize=Choir+3;
    public static readonly string[,] Devices={
        {"Наушники","Студийные мониторы","Мониторы с сабвуфером"},
        {"Ноутбук","Рабочая станция","Студийный компьютер"},
        {"Встроенный звук","USB-аудиокарта","Аудиоинтерфейс Pro"}
    };
    public static readonly string[] Effects={"Панорама","Свинг","Эхо"};
    static readonly int[,] PricesOnline={{12,24},{18,32},{14,26}};
    public bool StudioUnlocked=>Paid(StudioJob);
    public int StudioCell=>Array.FindIndex(plots,v=>v>=105 && v<=108);
    public int Gear(int i)=>StudioUnlocked?1+bank[Expansion+i]:0;
    public int GearTotal=>Gear(0)+Gear(1)+Gear(2);
    public int Price(int i)=>Gear(i) is 1 or 2?PricesOnline[i,Gear(i)-1]:0;
    public bool BuildingHome=>bank[Expansion+House]!=0 && HomeSeconds>0;
    public int HomeSeconds=>Math.Max(0,bank[Expansion+House]-UnixNow);
    public bool HomeReady=>bank[Expansion+House]!=0 && HomeSeconds==0;
    public bool CanStartHome=>StudioCell>=0 && GearTotal==6 && bank[Expansion+House]==0;
    public bool CanOrder(int i)=>Gear(i)==1 || Gear(i)==2 && HomeReady;
    public int MixSettings(int row)=>bank[Expansion+Mixer+row];
    public int Effect(int row,int effect)=>(MixSettings(row)>>(3*effect))&7;
    public static int MixKey(int row,int action)=>Mix+6*row+action;
    public static string TimeLeft(int seconds)=>$"{seconds/3600:00}:{seconds/60%60:00}:{seconds%60:00}";

    // Match pairs once per layout change. A second ornament cannot serve two nests.
    public static readonly string[] Helpers={"Капля","Жужа","Филин"};
    public static readonly int[] Limits={3,2,2};
    public static int Role(int slot)=>slot<3?0:slot<5?1:2;
    public bool LearnedRecipe(int role)=>(bank[Expansion+Learned]&(1<<role))!=0;
    public int ScrollSeconds=>Math.Max(0,bank[Expansion+Delivery]-UnixNow);
    public bool ScrollWaiting=>bank[Expansion+Delivery]!=0 && ScrollSeconds==0;
    public int ScrollContent=>bank[Expansion+Letter];
    public static readonly string[] Singers={"Риф","Личи","Базальт"};
    public static readonly int[,] VocalDecor={{Brook,Bridge},{Arch,3},{Speaker,StageKit}};
    public int SingerSeconds=>Math.Max(0,bank[Expansion+VocalDue]-UnixNow);
    public bool SingerWaiting=>HomeReady && bank[Expansion+VocalDue]>0 && SingerSeconds==0;
    public bool HasMail=>ScrollWaiting || SingerWaiting;
    public bool KnowsSinger(int index)=>(bank[Expansion+Choir]&(1<<index))!=0;
    public int SingerNest(int index){FindNests();return anchors[WorkerSlots+index];}
    public int SingerMate(int index){FindNests();return partners[WorkerSlots+index];}
    public bool CanSing(int id)=>id==0 || id>=1 && id<=3 && HomeReady && SingerNest(id-1)>=0;
    public bool CanPerform(Verse v)=>v==null || v.mode!=Verse.Singer || CanSing(v.singer) &&
        (!v.GroupActive || CanSing(v.chorusSinger) && CanSing(v.backingSinger));
    void SendSingerScroll(int now){
        int known=CountBits(bank[Expansion+Choir]);
        if(known==3){bank[Expansion+VocalDue]=0;return;}
        int min=known==0?1:known*180;
        int max=known==0?120:2*min;
        bank[Expansion+VocalDue]=now+harvestRandom.Next(min,max+1)*60;
        int pick;
        do{pick=harvestRandom.Next(3);}while(KnowsSinger(pick));
        bank[Expansion+VocalLetter]=pick;
    }
    readonly int[] anchors=new int[WorkerSlots+3],partners=new int[WorkerSlots+3];
    // Transient positions travel with the room state, never with the save.
    readonly int[] workTargets=new int[WorkerSlots];
    public bool Flight(int slot,out Vector3 target,out float phase){
        int i=workTargets[slot]-1;
        target=default;phase=0;
        if(i<0)return false;
        int energy=Expansion+Crew+2*slot;
        int start=bank[energy+1]-(bank[energy]==3?1200:60);
        phase=(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()-start*1000L)/4000f;
        if(phase<0 || phase>=1)return false;
        target=Role(slot)==2?IslandLand.Nodes[i]:IslandLand.Point(i);
        return true;
    }
    int pairedRevision,pairedRecipes,lastWorkCheck;
    public int Anchor(int slot){FindNests();return anchors[slot];}
    public int Partner(int slot){FindNests();return partners[slot];}
    public int Energy(int slot)=>Resting(slot)?0:3-bank[Expansion+Crew+2*slot]%3;
    public int Delay(int slot)=>Math.Max(0,bank[Expansion+Crew+2*slot+1]-UnixNow);
    public bool Resting(int slot)=>bank[Expansion+Crew+2*slot]==3 && Delay(slot)>0;
    public int HelperCount(int role){
        int n=0;
        for(int s=0;s<WorkerSlots;s++)if(Role(s)==role && Anchor(s)>=0)n++;
        return n;
    }
    int HelperTotal=>HelperCount(0)+HelperCount(1)+HelperCount(2);
    void ResetExpansion(){
        lastWorkCheck=0;
        Array.Clear(workTargets,0,WorkerSlots);
        pairedRecipes=-1;
    }
    void FindNests(){
        int known=bank[Expansion+Learned] | (bank[Expansion+Choir]<<3);
        if(pairedRevision==layoutRevision && pairedRecipes==known)return;
        pairedRevision=layoutRevision;pairedRecipes=known;
        Array.Fill(anchors,-1);Array.Fill(partners,-1);
        for(int s=0;s<anchors.Length;s++){
            int singer=s-WorkerSlots,role=Role(s);
            if(singer<0?!LearnedRecipe(role):!KnowsSinger(singer))continue;
            int kind=singer<0?Birdbath+role*2:VocalDecor[singer,0];
            int pair=singer<0?kind+1:VocalDecor[singer,1];
            for(int i=0;i<LandLimit && anchors[s]<0;i++){
                if(Recipe(plots[i])!=kind || Array.IndexOf(anchors,i)>=0)continue;
                for(int j=0;j<LandLimit;j++){
                    if(Recipe(plots[j])!=pair || Array.IndexOf(partners,j)>=0)continue;
                    if((IslandLand.Point(i)-IslandLand.Point(j)).sqrMagnitude>2.01f*IslandLand.Pitch*IslandLand.Pitch)continue;
                    anchors[s]=i;partners[s]=j;break;
                }
            }
        }
    }
    void SendScroll(int now){
        int known=CountBits(bank[Expansion+Learned]);
        int hours=known switch {0=>0,1=>3,2=>6,_=>12};
        int minutes=harvestRandom.Next(Math.Max(1,60*hours),60*(hours==0?2:hours*2)+1);
        bank[Expansion+Delivery]=now+minutes*60;
        int role=3;
        if(known<3)do{role=harvestRandom.Next(3);}while(LearnedRecipe(role));
        bank[Expansion+Letter]=role;
    }
    void ExpansionAction(int key,int who){
        if(key<ReadScroll && who!=0)return;
        // The layout is unchanged by orders. The existing kit becomes the house.
        // Restore the affected state if the atomic snapshot could not be written.
        var oldBank=(int[])bank.Clone();
        var oldSteps=key>=Mix?(int[])steps.Clone():null;
        int oldAt=At;
        if(key<BuildHome){
            int i=key-Upgrade;
            if(!CanOrder(i) || Coins<Price(i))return;
            bank[2]-=Price(i);bank[Expansion+i]++;
        }else if(key==BuildHome){
            if(!CanStartHome || Wood<HomeWood || Stone<HomeStone)return;
            bank[0]-=HomeWood;bank[1]-=HomeStone;
            bank[Expansion+House]=UnixNow+BuildMinutes*60;
        }else if(key==ReadSinger){
            if(!SingerWaiting)return;
            bank[Expansion+Choir]|=1<<bank[Expansion+VocalLetter];
            SendSingerScroll(UnixNow);
        }else if(key==ReadScroll){
            if(!ScrollWaiting)return;
            if(ScrollContent<3)bank[Expansion+Learned]|=1<<ScrollContent;
            else Array.Clear(bank,Expansion+Crew,WorkerSlots*2);
            SendScroll(UnixNow);
        }else{
            int row=(key-Mix)/6,op=(key-Mix)%6;
            if(op<3){
                int level=Gear(op);
                if(level<2)return;
                int value=Effect(row,op),next=(value+1)%(level==2?3:5);
                bank[Expansion+Mixer+row]+=(next-value)<<(3*op);
            }else{
                if(!HomeReady)return;
                for(int i=row*5;i<row*5+5;i++){
                    int mask=steps[i];
                    if(op==3)steps[i]=((mask<<1)&65535)|(mask>>15);
                    if(op==4)steps[i]=(mask&255)*257;
                    if(op==5){
                        steps[i]=0;
                        for(int j=0;j<16;j++)steps[i]|=((mask>>j)&1)<<(15-j);
                    }
                }
                At=NextEditBar;
            }
        }
        Revision++;Save();
        if(!SaveFailed)return;
        Array.Copy(oldBank,bank,bank.Length);
        if(oldSteps!=null)Array.Copy(oldSteps,steps,steps.Length);
        At=oldAt;Revision--;
    }

    // Fatigue follows the role slot, so packing up the nest cannot reset it.
    // Time away restores stamina but never queues a backlog of unattended harvests.
    void WorkTick(){
        int now=UnixNow;
        if(now==lastWorkCheck || protectFiles)return;
        lastWorkCheck=now;
        bool dirty=bank[Expansion+Delivery]==0;
        if(dirty)SendScroll(now);
        if(HomeReady && bank[Expansion+VocalDue]==0 && bank[Expansion+Choir]!=7){
            SendSingerScroll(bank[Expansion+House]);
            dirty=true;
        }
        FindNests();
        for(int s=0;s<WorkerSlots;s++){
            int energy=Expansion+Crew+2*s;
            if(anchors[s]<0 || bank[energy+1]>now)continue;
            Vector3 p=(IslandLand.Point(anchors[s])+IslandLand.Point(partners[s]))*.5f;
            int target=Work(Role(s),p,now);
            if(target<0)continue;
            workTargets[s]=target+1;
            bank[energy]=bank[energy]%3+1;
            bank[energy+1]=now+(bank[energy]==3?1200:60);
            dirty=true;
        }
        if(dirty){Revision++;Save();}
    }
    int Work(int role,Vector3 centre,int now){
        if(role==2){
            for(int i=0;i<IslandLand.Nodes.Length;i++){
                if(!Available(i) || (IslandLand.Nodes[i]-centre).sqrMagnitude>49)continue;
                // Leave manual gathering more productive, including for Plush's first job.
                bank[i%2]+=2;bank[14+i]=now+RefillSeconds;
                return i;
            }
        }else{
            for(int i=0;i<LandLimit;i++){
                if(!IsCrop(plots[i]) || (IslandLand.Point(i)-centre).sqrMagnitude>49)continue;
                if(role==0 && Tool(1) && Dry(i)){
                    RollGrade(i);ready[i]=now+Duration(i);return i;
                }
                if(role==1 && ready[i]>0 && ready[i]<=now && Stock(CropKind(plots[i]))<99){
                    CollectField(i);return i;
                }
            }
        }
        return -1;
    }

    static bool ValidMix(int value,int[] b){
        if(value<0 || value>=512)return false;
        for(int i=0;i<3;i++)if(((value>>(3*i))&7)>b[Expansion+i]*2)return false;
        return true;
    }
    static bool ValidExpansion(int[] b,int[] layout){
        int e=Expansion;
        if(b[e+Learned]>7 || b[e+Letter]>3)return false;
        if(b[e+Choir]>7 || b[e+VocalLetter]>2 ||
            b[e+VocalDue]!=0 && (b[e+Choir]&(1<<b[e+VocalLetter]))!=0)return false;
        int kits=0;
        foreach(int tile in layout)if(Recipe(tile)==StudioKit)kits++;
        bool unlocked=(b[5]&(1<<StudioJob))!=0,house=b[e+House]!=0;
        if(kits>(unlocked?1:0) || house && kits!=1)return false;
        for(int i=0;i<3;i++)
            if(b[e+i]>(house?2:unlocked?1:0) || house && b[e+i]<1)return false;
        for(int s=0;s<WorkerSlots;s++)if(b[e+Crew+2*s]>3)return false;
        for(int i=0;i<Groups;i++)if(!ValidMix(b[e+Mixer+i],b))return false;
        return true;
    }
}
