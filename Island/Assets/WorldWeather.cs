using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.Networking;

public partial class Garden {
    [Serializable] sealed class Report {
        public Conditions[] current_condition;
        public ForecastDay[] weather;
    }
    [Serializable] sealed class Conditions {
        public string weatherCode,temp_C,cloudcover,windspeedKmph;
    }
    [Serializable] sealed class ForecastDay {
        public Astronomy[] astronomy;
    }
    [Serializable] sealed class Astronomy {
        public string sunrise,sunset;
    }
    UnityWebRequest forecast;
    IslandClimate pendingClimate;
    float retryAfter;
    bool weatherFailed;
    const int RefreshSeconds=1800,ExpireSeconds=10800;
    static long ClimateAge(IslandClimate c){
        if(c==null || !c.online || c.observed<=0)return long.MaxValue;
        long age=DateTimeOffset.UtcNow.ToUnixTimeSeconds()-c.observed;
        return age<0?long.MaxValue:age;
    }
    static int SeasonIndex(int month,bool south)=>(month/3+(south?2:0))%4;
    static string SeasonName(int month,bool south)=>SeasonIndex(month,south) switch {
        0=>"Зима",1=>"Весна",2=>"Лето",_=>"Осень"
    };
    static int SunMinute(string clock){
        return DateTime.TryParseExact(clock,"hh:mm tt",CultureInfo.InvariantCulture,DateTimeStyles.None,out var t)?
            t.Hour*60+t.Minute:0;
    }
    static bool ReadReport(string json,IslandClimate c){
        if(string.IsNullOrEmpty(json) || json.Length>262144 || !json.TrimStart().StartsWith("{"))return false;
        Report report;
        try{report=JsonUtility.FromJson<Report>(json);}
        catch(ArgumentException){return false;}
        if(report?.current_condition==null || report.current_condition.Length==0)return false;
        Conditions f=report.current_condition[0];
        if(f==null || !int.TryParse(f.weatherCode,out int code) || code<113 || code>395 ||
           !int.TryParse(f.temp_C,out int temp) || temp< -100 || temp>65 ||
           !int.TryParse(f.cloudcover,out int clouds) || clouds<0 || clouds>100 ||
           !int.TryParse(f.windspeedKmph,out int wind) || wind<0 || wind>500)return false;
        c.code=code;c.temperature=temp;c.clouds=clouds;c.wind=wind;
        c.rise=c.set=0;
        if(report.weather?.Length>0 && report.weather[0]?.astronomy?.Length>0){
            var astro=report.weather[0].astronomy[0];
            c.rise=SunMinute(astro?.sunrise);
            c.set=SunMinute(astro?.sunset);
        }
        c.observed=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        return true;
    }
    void StopForecast(){
        if(forecast!=null){
            forecast.Abort();forecast.Dispose();forecast=null;
        }
        pendingClimate=null;
        retryAfter=0;weatherFailed=false;
    }
    void ForecastTick(IslandClimate c){
        if(forecast!=null){
            if(!ReferenceEquals(pendingClimate,c)){StopForecast();return;}
            if(!forecast.isDone)return;
            bool ok=forecast.result==UnityWebRequest.Result.Success &&
                forecast.downloadedBytes<=262144 && ReadReport(forecast.downloadHandler.text,c);
            forecast.Dispose();forecast=null;pendingClimate=null;
            weatherFailed=!ok;
            retryAfter=Time.realtimeSinceStartup+(ok?RefreshSeconds:300);
            if(ok && !Visiting)Checkpoint(true);
        }
        if(c==null || !c.online || !c.Chosen || test || arrivalTest || studioTest ||
            Time.realtimeSinceStartup<retryAfter || ClimateAge(c)<RefreshSeconds)return;
        LoadPlaces();
        var place=Country(c.country);
        retryAfter=Time.realtimeSinceStartup+300;
        if(place==null || !CityName(c.query)){weatherFailed=true;return;}
        // Fixed HTTPS origin. Only the explicit place names go in the path.
        string location=Uri.EscapeDataString(c.query.Trim()+", "+place.english);
        forecast=UnityWebRequest.Get("https://wttr.in/"+location+"?format=j2");
        forecast.timeout=9;
        forecast.redirectLimit=0;
        pendingClimate=c;
        forecast.SendWebRequest();
    }
    static bool Snowing(int code)=>code is 179 or 182 or 227 or 230 or 317 or 320 or
        323 or 326 or 329 or 332 or 335 or 338 or 350 or 362 or 365 or 368 or 371 or 374 or 377 or 392 or 395;
    static bool Wet(int code)=>code is 176 or 185 or 263 or 266 or 281 or 284 or 293 or
        296 or 299 or 302 or 305 or 308 or 311 or 314 or 353 or 356 or 359 or 386 or 389;
    static bool Mist(int code)=>code>=125 && code<=161 || code==248 || code==260;
    static string WeatherName(int code)=>code switch {
        113=>"Ясно",116=>"Облачно",119 or 122=>"Пасмурно",200 or 386 or 389=>"Гроза",
        227 or 230=>"Метель",305 or 308 or 359=>"Ливень",_=>Snowing(code)?"Снег":
            Wet(code)?"Дождь":Mist(code)?"Туман":"Облачно"
    };
    bool WeatherBadge(float x,float y,bool interactive){
        var c=profile?.climate;
        var now=DateTime.Now;
        var r=new Rect(x,y,314,63);
        Round(r,interactive && Over(r)?panel:ink,14);
        var age=ClimateAge(c);
        string info=c?.online!=true?"Погода выкл.":age<ExpireSeconds?
            WeatherName(c.code)+"  "+c.temperature+"°"+(weatherFailed || age>=RefreshSeconds?" · архив":""):
            weatherFailed?"Нет данных":"Обновляем…";
        Caption(new Rect(x+16,y+5,84,29),now.ToString("HH:mm"),21,amber);
        Caption(new Rect(x+104,y+5,201,28),info,16,paper);
        Caption(new Rect(x+16,y+31,291,26),SeasonName(now.Month,c?.southern==true)+"    ·    "+
            ShortWave(c?.city,20)+(interactive?"    ›":""),15,secondary);
        return interactive && Hit(r);
    }
}
