using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed partial class IslandRoom {
    public const int Chest=25;
    public int ChestCell=>Array.FindIndex(plots,v=>v>=73 && v<=76);
    public bool HasChest=>InBag(Chest)>0 || ChestCell>=0;
    public const int FruitSlots=SpeciesCount*GradeCount, SeedStart=FruitSlots, DecorStart=SeedStart+SpeciesCount,
        MaterialStart=DecorStart+18, StorageCount=MaterialStart+2;
    static int ProduceSlot(int kind,int grade)=>ProduceOffset+kind*GradeCount+grade;
    public int Produce(int kind,int grade)=>bank[ProduceSlot(kind,grade)];
    public int FruitTotal(int kind){
        int total=0;
        for(int grade=0;grade<GradeCount;grade++)total+=Produce(kind,grade);
        return total;
    }
    static int PocketSlot(int item){
        if(item<SeedStart)return ProduceOffset+item;
        if(item<DecorStart)return StockSlot(item-SeedStart);
        if(item<MaterialStart)return DecorOffset+item-DecorStart;
        return item-MaterialStart;
    }
    public int Pocket(int item)=>bank[PocketSlot(item)];
    public int Stored(int item)=>bank[ChestItem+1+item];
    public static int TransferKey(int item,bool take,bool all)=>TransferItem+4*item+(take?1:0)+(all?2:0);
    bool AtChest(int who){
        int cell=ChestCell;
        return cell>=0 && CloseTo(IslandLand.Point(cell),who,2.7f);
    }
    void MoveGoods(int command,int who){
        if(!AtChest(who))return;
        int item=command/4;
        bool take=(command&1)!=0;
        int bag=PocketSlot(item),box=ChestItem+1+item;
        int from=take?box:bag,to=take?bag:box;
        int limit=take && item>=SeedStart && item<DecorStart?99:int.MaxValue;
        int amount=Math.Min(limit-bank[to],(command&2)!=0?bank[from]:Math.Min(1,bank[from]));
        if(amount<=0)return;
        bank[from]-=amount;bank[to]+=amount;
        Save();
        if(SaveFailed){bank[from]+=amount;bank[to]-=amount;}
    }

    bool UsesPlant(int kind){
        int row=Rows[kind];
        if(row<Lanes && (Next&(15<<(row*4)))!=0)return true;
        for(int i=0;i<5;i++)if(steps[row*5+i]!=0)return true;
        return false;
    }
    // A species costs one fruit per composition, even when both editors use it.
    // First resolve every ingredient. Only SaveSong commits the withdrawals.
    int[] TrackIngredients(out string summary){
        var slots=new List<int>();
        var missing=new List<string>();
        var used=new List<string>();
        for(int kind=0;kind<SpeciesCount;kind++){
            if(!UsesPlant(kind))continue;
            int grade=0;
            while(grade<GradeCount && Produce(kind,grade)==0)grade++;
            if(grade==GradeCount){missing.Add(Species[kind]);continue;}
            slots.Add(ProduceSlot(kind,grade));
            used.Add(Species[kind]+(grade switch {1=>" (ред.)",2=>" (эп.)",3=>" (лег.)",4=>" (супер)",_=>""}));
        }
        if(missing.Count>0){
            summary="Не хватает плодов в рюкзаке   ·   "+string.Join(", ",missing);
            return null;
        }
        summary=slots.Count==0?"Записи диктофона   ·   Без расхода плодов":
            "По 1 плоду   ·   "+string.Join(", ",used);
        return slots.ToArray();
    }
    public bool TrackCost(out string summary,Verse line=null){
        if(HomeReady && !CanPerform(line)){
            summary="Верни декор вокалистов или выбери доступный голос в студии";
            return false;
        }
        if(HomeReady && PopBand.Enabled(line) && (!line.layerBeat || !HasMusic)){
            summary="Бит «"+PopBand.Names[line.beat]+"»   ·   Без расхода плодов. Доход от слушателей.";
            return true;
        }
        if(!HasMusic){summary="Добавь звуки на пульте";return false;}
        if(rewardedMusic.Contains(MusicKey())){summary="Эта музыка уже записана   ·   Без расхода и выплаты";return true;}
        return TrackIngredients(out summary)!=null;
    }
}

public partial class Garden {
    int storageTab,storageKind,boxDecorPage;
    bool storageAll;
    static readonly string[] StorageTabs={"Плоды","Саженцы","Декор","Материалы"};
    void StoragePanel(float w,float h){
        int cell=room.ChestCell;
        if(cell<0 || (heroes[MySlot].position-PlotPosition(cell)).sqrMagnitude>8){Back();return;}
        float x=w*.5f-514,y=h*.5f-300;
        Round(new Rect(0,0,w,h),new Color(.035f,.09f,.14f,.57f),0);
        Fill(new Rect(x,y,1028,600),ink);
        ItemIcon(new Rect(x+20,y+6,64,64),23);
        Caption(new Rect(x+95,y+10,320,55),"Сундук острова",23,paper);
        if(MenuButton(new Rect(x+577,y+17,226,40),storageAll?"Переносить всё":"По одному",storageAll))storageAll=!storageAll;
        if(MenuButton(new Rect(x+818,y+17,186,40),"Закрыть   Esc")){Back();return;}
        for(int i=0;i<4;i++)
            if(MenuButton(new Rect(x+24+i*247,y+79,238,44),StorageTabs[i],storageTab==i))storageTab=i;
        bool fruit=storageTab==0;
        if(fruit){
            for(int i=0;i<IslandRoom.SpeciesCount;i++){
                var r=new Rect(x+24+(i%6)*164,y+132+(i/6)*42,158,39);
                Round(r,storageKind==i?panel:trackBed,10);
                ItemIcon(new Rect(r.x+2,r.y+2,35,35),SeedIcon(i));
                Label(new Rect(r.x+37,r.y,119,39),IslandRoom.Species[i],13,storageKind==i?amber:paper);
                if(Hit(r))storageKind=i;
            }
        }
        if(storageTab==2 && MenuButton(new Rect(x+345,y+17,220,40),boxDecorPage==0?"Декор помощников  ›":"‹  Обычный декор"))boxDecorPage=1-boxDecorPage;
        int first=storageTab==2?boxDecorPage*12:0;
        int count=storageTab switch{0=>5,1=>IslandRoom.SpeciesCount,2=>Mathf.Min(first+12,IslandRoom.DecorRecipes.Length),_=>2};
        int start=storageTab switch{0=>storageKind*5,1=>IslandRoom.SeedStart,2=>IslandRoom.DecorStart,_=>IslandRoom.MaterialStart};
        float top=y+(fruit?230:142);
        bool wide=fruit || storageTab==3;
        for(int i=first;i<count;i++){
            int id=start+i,bag=room.Pocket(id),box=room.Stored(id);
            float left=x+24+(wide?0:i%2*495);
            float line=top+(wide?i:(i-first)/2)*65;
            float width=wide?980:484;
            Round(new Rect(left,line,width,58),trackBed,12);
            string title=storageTab switch{0=>IslandRoom.Grades[i],1=>IslandRoom.Species[i],
                2=>DecorName(IslandRoom.DecorRecipes[i]),_=>i==0?"Дерево":"Камень"};
            if(!wide)ItemIcon(new Rect(left+5,line+4,50,50),storageTab==1?SeedIcon(i):DecorIcon(i));
            Caption(new Rect(left+(wide?20:58),line,wide?273:134,58),title,wide?17:15,fruit?GradeInk[i]:paper);
            float pos=left+width-(wide?662:297);
            float size=wide?320:141;
            bool all=storageAll || Keyboard.current!=null && Keyboard.current.shiftKey.isPressed;
            if(MenuButton(new Rect(pos,line+8,size,42),"Положить  ·  "+bag,false,bag>0 && room.Connected))
                room.Act(IslandRoom.TransferKey(id,false,all));
            bool full=storageTab==1 && bag>=99;
            if(MenuButton(new Rect(pos+size+7,line+8,size,42),"Взять  ·  "+box,false,box>0 && !full && room.Connected))
                room.Act(IslandRoom.TransferKey(id,true,all));
        }
        Label(new Rect(x+24,y+553,980,36),"Слева — в рюкзаке, справа — в сундуке. При записи трека плоды из сундука сохраняются.",16,secondary);
    }
}
