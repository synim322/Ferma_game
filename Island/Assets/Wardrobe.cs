using System;
using UnityEngine;

public partial class Garden {
    readonly Wardrobe[] outfits=new Wardrobe[AvatarSlots];
    sealed class Wardrobe {
        public readonly SkinnedMeshRenderer[] skins;
        public readonly Material[][] original;
        public int code=-1;
        public Wardrobe(GameObject obj){
            skins=obj.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            original=Array.ConvertAll(skins,s=>s.sharedMaterials);
        }
    }
    static readonly string[] fabric={"EF604E","388FE9","27AB89","9E70D3","F6A73D","394462"};
    static readonly string[] shadow={"AD3647","3255A8","146453","634389","B76426","23283F"};
    static readonly string[] hairColors={"402943","221C32","935537","EAA847","A17BCB","5C98AA"};
    static readonly string[] skinColors={"FFBD90","FFE1C1","E59868","BD7249","87472F","61342A"};
    static readonly string[] eyes={"252039","366991","437957","864B30","65408D","354452"};
    static readonly string[] options={"Толстовка","Кожа","Волосы","Причёска","Глаза","Форма глаз","Выражение","Головной убор","Наушники","Верх","Брюки","Кеды","Рюкзак"};
    static readonly int[] sizes={6,6,6,2,6,2,2,3,2,2,6,6,3};
    static readonly string[][] choices={
        new[]{"Коралл","Небо","Мята","Сирень","Манго","Сумерки"},
        new[]{"Персик","Сливки","Мёд","Карамель","Каштан","Какао"},
        new[]{"Слива","Ночь","Орех","Золото","Лаванда","Волна"},
        new[]{"Чёлка","Кудри"},new[]{"Тёмные","Голубые","Зелёные","Карие","Аметист","Сталь"},
        new[]{"Овал","Круг"},new[]{"Улыбка","Пою"},new[]{"Кепка","Шапка","Без шапки"},
        new[]{"Есть","Нет"},new[]{"Худи","Куртка"},null,null,new[]{"Кассета","Сумка","Нет"}
    };
    public static int Choice(int code,int field){
        for(int i=0;i<field;i++)code/=sizes[i];
        return code%sizes[field];
    }
    public static int Cycle(int code,int field,int direction){
        int unit=1;
        for(int i=0;i<field;i++)unit*=sizes[i];
        int old=Choice(code,field);
        return code+unit*((old+direction+sizes[field])%sizes[field]-old);
    }
    void Wear(int slot,int code){
        var outfit=outfits[slot];
        if(outfit.code==code)return;
        outfit.code=code;
        int Pick(int field)=>Choice(code,field);
        for(int i=0;i<outfit.skins.Length;i++){
            var r=outfit.skins[i];
            r.enabled=r.name switch{
                "Cap"=>Pick(7)==0,"Beanie"=>Pick(7)==1,"Phones"=>Pick(8)==0,
                "Bangs"=>Pick(3)==0,"Curls"=>Pick(3)==1,"Eyes"=>Pick(5)==0,
                "RoundEyes"=>Pick(5)==1,"Smile"=>Pick(6)==0,"Song"=>Pick(6)==1,
                "Cassette"=>Pick(12)==0,"Satchel"=>Pick(12)==1,"Jacket"=>Pick(9)==1,_=>true};
            var mats=(Material[])outfit.original[i].Clone();
            for(int j=0;j<mats.Length;j++){
                string hex=mats[j].name.Substring(5,6);
                mats[j]=Tint(hex switch{
                    "EF604E"=>fabric[Pick(0)],"AE3342" or "AD3647"=>shadow[Pick(0)],
                    "402943"=>hairColors[Pick(2)],"FFBD90"=>skinColors[Pick(1)],
                    "252039" when r.name=="Eyes" || r.name=="RoundEyes"=>eyes[Pick(4)],
                    "395077" when r.name=="PicoMesh" && Pick(10)>0=>fabric[Pick(10)],
                    "EE604E"=>fabric[Pick(11)],_=>hex});
            }
            r.sharedMaterials=mats;
        }
    }
}
