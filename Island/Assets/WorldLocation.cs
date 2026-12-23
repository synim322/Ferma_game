using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class IslandClimate {
    public string country,city,query;
    public bool southern,online;
    // Keep only the fields needed to draw the island. Never store raw service replies.
    public long observed;
    public int code,temperature,clouds,wind,rise,set;
    public bool Chosen=>!string.IsNullOrEmpty(country) && !string.IsNullOrEmpty(city);
}

public partial class Garden {
    sealed class Place {
        public string code,country,english,city,query;
        public bool southern;
        public IslandClimate Choice()=>new IslandClimate{
            country=code,city=city,query=query,southern=southern
        };
    }
    readonly List<Place> gazetteer=new(),countries=new(),matches=new();
    IslandClimate choice;
    string regionSearch="";
    bool locationStep,cityList;
    int locationPage;
    const int PlacePage=5;
    void LoadPlaces(){
        if(countries.Count!=0)return;
        // Natural Earth, 1:50m Populated Places. The table contains names and hemisphere only.
        foreach(string line in Resources.Load<TextAsset>("WorldCities").text.Split('\n')){
            var v=line.Trim().Split('|');
            if(v.Length!=6)continue;
            var place=new Place{code=v[0],country=v[1],english=v[2],city=v[3],query=v[4],southern=v[5]=="S"};
            gazetteer.Add(place);
            if(countries.Count==0 || countries[countries.Count-1].code!=place.code)countries.Add(place);
        }
    }
    Place Country(string code)=>countries.Find(p=>p.code==code);
    void BeginLocation(){
        LoadPlaces();
        var current=profile.climate;
        choice=current!=null && current.Chosen && Country(current.country)!=null?
            JsonUtility.FromJson<IslandClimate>(JsonUtility.ToJson(current)):new IslandClimate();
        locationStep=true;
        SwitchPlaceList(!string.IsNullOrEmpty(choice.country));
    }
    void SwitchPlaceList(bool cities){
        GUI.FocusControl(null);
        cityList=cities;
        FilterPlaces("");
    }
    void FilterPlaces(string term){
        regionSearch=term;
        term=term.Trim();
        matches.Clear();
        locationPage=0;
        bool Contains(string text)=>text.IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0;
        foreach(var p in cityList?gazetteer:countries){
            if(cityList?p.code==choice.country && (Contains(p.city)||Contains(p.query)):
                Contains(p.country)||Contains(p.english)||Contains(p.code))matches.Add(p);
        }
    }
    static bool CityName(string value){
        if(string.IsNullOrWhiteSpace(value) || value.Length>56 || value.Trim().Length<2)return false;
        int letters=0;
        foreach(char c in value){
            if(char.IsLetter(c))letters++;
            else if(" -'.’".IndexOf(c)<0)return false;
        }
        return letters>=2;
    }
    void ConfirmLocation(bool online){
        bool playing=islandPanel==Panel.Region;
        StopForecast();
        choice.online=online;
        if(!online)choice.observed=0;
        profile.climate=choice;
        locationStep=false;
        if(playing){Back();Checkpoint(true);}
        else EnterIsland();
    }
    void LocationCard(float x,float y){
        bool playing=islandPanel==Panel.Region;
        var zone=Country(choice.country);
        Round(new Rect(x,y,685,632),ink,22);
        Caption(new Rect(x+30,y+14,598,37),"Где ты живёшь?",26,paper);
        Caption(new Rect(x+30,y+54,640,27),"Время на устройстве   "+DateTime.Now.ToString("HH:mm")+"     ·     Сезон зависит от полушария",16,secondary);
        if(MenuButton(new Rect(x+30,y+92,303,46),zone==null?"Выбери страну":ShortWave(zone.country,25),!cityList))SwitchPlaceList(false);
        if(MenuButton(new Rect(x+344,y+92,309,46),choice.Chosen?ShortWave(choice.city,25):"Город",cityList,zone!=null))SwitchPlaceList(true);
        var field=new Rect(x+30,y+150,443,41);
        string term=NameBox(field,regionSearch,44);
        if(term!=regionSearch)FilterPlaces(term);
        if(term.Length==0)Label(field,cityList?"Поиск города или ввод вручную":"Поиск страны по названию или коду",16,ink);
        int pageCount=Mathf.Max(1,(matches.Count+PlacePage-1)/PlacePage);
        if(MenuButton(new Rect(x+485,y+150,43,41),"‹",false,locationPage>0))locationPage--;
        Label(new Rect(x+529,y+150,80,41),(locationPage+1)+" / "+pageCount,15,paper);
        if(MenuButton(new Rect(x+610,y+150,43,41),"›",false,locationPage<pageCount-1))locationPage++;
        for(int i=0;i<PlacePage;i++){
            int index=PlacePage*locationPage+i;
            if(index>=matches.Count)break;
            var p=matches[index];
            string value=cityList?p.city+(p.city!=p.query?"   ·   "+p.query:""):p.country+"    /    "+p.code;
            bool selected=p.code==choice.country && (!cityList || p.query==choice.query);
            if(MenuButton(new Rect(x+30,y+201+41*i,623,37),ShortWave(value,51),selected)){
                choice=p.Choice();
                SwitchPlaceList(true);
                return;
            }
        }
        if(cityList && term.Trim().Length>0){
            if(MenuButton(new Rect(x+30,y+412,623,37),"Мой город   ·   "+ShortWave(term.Trim(),36),false,CityName(term))){
                choice=new IslandClimate{country=zone.code,city=term.Trim(),query=term.Trim(),southern=zone.southern};
                SwitchPlaceList(true);return;
            }
        }else Label(new Rect(x+30,y+410,623,37),"При выборе страны предлагаем город. Его можно изменить.",16,secondary);
        if(choice.Chosen && MenuButton(new Rect(x+30,y+456,623,37),
            (choice.southern?"Южное":"Северное")+" полушарие   ·   "+SeasonName(DateTime.Now.Month,choice.southern)+"    ›"))
            choice.southern=!choice.southern;
        Label(new Rect(x+17,y+500,651,24),"Для погоды wttr.in получит название города и страны, без GPS.",15,paper);
        Label(new Rect(x+17,y+523,651,24),"Часы и сезоны работают без погоды. Чтобы изменить выбор, нажми на часы на острове.",14,secondary);
        if(MenuButton(new Rect(x+30,y+558,122,50),"Назад")){
            locationStep=false;
            if(playing)Back();
            return;
        }
        if(MenuButton(new Rect(x+162,y+558,200,50),"Без погоды",false,choice.Chosen)){
            ConfirmLocation(false);return;
        }
        if(MenuButton(new Rect(x+372,y+558,281,50),playing?"Включить погоду":"Играть с погодой",true,choice.Chosen))ConfirmLocation(true);
    }
}
