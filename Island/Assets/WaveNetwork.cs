using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

// The credential is per profile and per server. No local artist ID, file path or draft goes into the public catalog.
internal sealed class WaveNetwork {
    [Serializable] public sealed class Contact {
        public string id,name,island;
        public int status,count;
        public bool online,full;
    }
    [Serializable] public sealed class Peer {
        public string id,name;
        public int x,z,look;
        public bool dance;
    }
    [Serializable] public sealed class Row {
        public int pad,bits,tone;
    }
    [Serializable] public sealed class Session {
        public string id,host,guest,title;
        public bool active;
        public int version,bpm;
        public Row[] rows;
        public bool[] votes;
        public bool Valid=>!string.IsNullOrEmpty(id) && votes?.Length==2 && rows?.Length==4 &&
            IslandRoom.ValidTempo(bpm) && Array.TrueForAll(rows,r=>r!=null && r.pad>=-1 &&
                r.pad<IslandRoom.PadCount && (r.pad>=0 || r.bits==0) &&
                (r.pad<0?r.tone==0:IslandRoom.ValidTone(r.pad/5,r.tone)));
    }
    [Serializable] public sealed class Command {
        public string op,name,island,to,place,catalog,session,title,sceneId;
        public bool push,dance;
        public int x,z,look,index,pad,bits,tone,bpm,version;
        public IslandRoom.Landscape view;
        public IslandRoom.Song song;
        public Command(string action){op=action;}
    }
    [Serializable] public sealed class Reply {
        public string error,me,place,catalog,sceneId;
        public Contact[] links;
        public Peer[] peers;
        public IslandRoom.Landscape view;
        public IslandRoom.Release[] songs;
        public Session jam;
    }

    static readonly HttpClient http=new(new HttpClientHandler{AllowAutoRedirect=false}){
        Timeout=TimeSpan.FromSeconds(6),MaxResponseContentBufferSize=1024*1024};
    public static string Address=>Environment.GetEnvironmentVariable("ISLAND_WAVE_URL")??"http://127.0.0.1:39850/wave";
    public static string ServerId=>Hash128.Compute(Address).ToString();
    readonly string token;
    readonly Uri endpoint;
    public WaveNetwork(string artist){
        endpoint=new Uri(Address,UriKind.Absolute);
        if(endpoint.Scheme!=Uri.UriSchemeHttps && !(endpoint.Scheme==Uri.UriSchemeHttp && endpoint.Host=="127.0.0.1"))
            throw new ArgumentException("HTTPS");
        if(!Guid.TryParseExact(artist,"N",out _))throw new ArgumentException("Profile");
        string path=Path.Combine(Application.persistentDataPath,artist+"."+ServerId+".wave-key");
        if(!File.Exists(path)){
            using var file=new StreamWriter(new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None));
            file.Write(Guid.NewGuid().ToString("N")+Guid.NewGuid().ToString("N"));
        }
        token=File.ReadAllText(path);
        if(token.Length!=64 || !System.Text.RegularExpressions.Regex.IsMatch(token,"^[a-f0-9]{64}$"))
            throw new IOException("Invalid key");
    }
    public async Task<string> Send(Command cmd){
        using var request=new HttpRequestMessage(HttpMethod.Post,endpoint);
        request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",token);
        request.Content=new StringContent(JsonUtility.ToJson(cmd),Encoding.UTF8,"application/json");
        using var response=await http.SendAsync(request).ConfigureAwait(false);
        return await response.Content.ReadAsStringAsync().ConfigureAwait(false);
    }
}
