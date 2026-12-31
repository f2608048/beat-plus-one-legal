using System.Text.Json;
using System.Text.RegularExpressions;
namespace TwoTabDJ;

public sealed class QueueTrack
{
    public string Id {get;set;}="";
    public string Url {get;set;}="";
    public string Title {get;set;}="";
    public string Status {get;set;}="ČEKA";
    public double Position {get;set;}
    public bool Played {get;set;}
    public double Bpm {get;set;}
    public double Confidence {get;set;}
    public int KeyIndex {get;set;}=-1;
    public bool Minor {get;set;}
    public double KeyConfidence {get;set;}
    public bool Whole {get;set;}
}

public sealed class DjQueue
{
    public List<QueueTrack> Tracks {get;set;}=[];
    public bool Enabled {get;set;}
    public bool Rise {get;set;}
    public bool ArrangeMeasured {get;set;}
    public static string VideoId(string text)
    {
        if(!Uri.TryCreate(text.Trim(),UriKind.Absolute,out var u)||u.Scheme!="https")return "";
        string id="";
        if(u.Host=="youtu.be")id=u.AbsolutePath.Trim('/');
        else if(u.Host is "youtube.com" or "www.youtube.com" or "m.youtube.com")
        {
            if(u.AbsolutePath=="/watch")id=u.Query.TrimStart('?').Split('&').Where(x=>x.StartsWith("v=")).Select(x=>Uri.UnescapeDataString(x[2..])).FirstOrDefault()??"";
            else if(u.AbsolutePath.StartsWith("/shorts/"))id=u.AbsolutePath[8..].Trim('/');
        }
        return Regex.IsMatch(id,"^[A-Za-z0-9_-]{11}$")?id:"";
    }
    public (int Added,int Rejected,int Duplicates) Add(string input)
    {
        int added=0,rejected=0,duplicates=0;
        foreach(string line in input.Split(['\r','\n'],StringSplitOptions.RemoveEmptyEntries))
        {
            string id=VideoId(line);if(id.Length==0){rejected++;continue;}
            if(Tracks.Any(x=>x.Id==id)){duplicates++;continue;}
            Tracks.Add(new(){Id=id,Url="https://www.youtube.com/watch?v="+id,Title=id});added++;
        }
        return(added,rejected,duplicates);
    }
    public QueueTrack? Find(string id)=>Tracks.FirstOrDefault(x=>x.Id==id);
    public QueueTrack? Next(IEnumerable<string> excluded,MediaState? active=null)
    {
        var skip=excluded.ToHashSet();var pending=Tracks.Where(x=>!x.Played&&x.Status!="GREŠKA"&&!skip.Contains(x.Id)).ToArray();
        // Unknown tracks retain user order. A URL is not a musical analysis.
        if(!ArrangeMeasured||active==null||active.BpmConfidence<.4||pending.Any(x=>x.Confidence<.4||x.Bpm<=0))return pending.FirstOrDefault();
        double target=active.Bpm*active.Rate*(Rise?1.025:1);
        return pending.OrderBy(x=>Math.Abs(Math.Log(x.Bpm/target))*100+(Rise&&x.Bpm<active.Bpm*active.Rate?8:0)+
            (TransitionPlanner.Harmonic(active,new MediaState{KeyIndex=x.KeyIndex,KeyMinor=x.Minor,KeyConfidence=x.KeyConfidence})?0:3)).FirstOrDefault();
    }
    public void Measure(MediaState s)
    {
        var t=Find(s.Id);if(t==null)return;t.Position=s.Time;if(s.Title.Length>0)t.Title=s.Title;
        if(s.BpmConfidence>=.4){t.Bpm=s.Bpm;t.Confidence=s.BpmConfidence;t.KeyIndex=s.KeyIndex;t.Minor=s.KeyMinor;t.KeyConfidence=s.KeyConfidence;}
        t.Whole=TrackProfiles.Complete(s);
    }
    public void Complete(string id){var t=Find(id);if(t!=null){t.Played=true;t.Status="PUŠTENO";}}
    public static DjQueue Load(string path){try{var q=JsonSerializer.Deserialize<DjQueue>(File.ReadAllText(path))??new();q.Enabled=false;foreach(var t in q.Tracks.Where(t=>!t.Played))t.Status="ČEKA";return q;}catch{return new();}}
    public void Save(string path){Directory.CreateDirectory(Path.GetDirectoryName(path)!);string temp=path+".tmp";File.WriteAllText(temp,JsonSerializer.Serialize(this));File.Move(temp,path,true);}
}
