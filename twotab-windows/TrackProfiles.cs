namespace TwoTabDJ;

// Measurements from decoded user-selected local files. No remote media download.
public sealed class TrackSection
{
    public double Time {get;set;}
    public double AnalysisStart {get;set;}
    public double AnalysisEnd {get;set;}
    public double SampleSeconds {get;set;}
    public double Bpm {get;set;}
    public double BpmConfidence {get;set;}
    public double BeatOrigin {get;set;}
    public double BeatConfidence {get;set;}
    public double TempoStability {get;set;}
    public double AccentOrigin {get;set;}
    public int AccentPeriod {get;set;}
    public double AccentConfidence {get;set;}
    public string Key {get;set;}="";
    public int KeyIndex {get;set;}=-1;
    public bool KeyMinor {get;set;}
    public double KeyConfidence {get;set;}
    public double BassRatio {get;set;}
    public double MidRatio {get;set;}
    public double HighRatio {get;set;}
    public double Density {get;set;}
    public double Flatness {get;set;}
    public double RecentRms {get;set;}
    public double TonalActivity {get;set;}
    public double BoundaryTime {get;set;}=-1;
    public bool LowEnergy {get;set;}
    public void Apply(MediaState s)
    {
        s.Analysis=true;s.AnalysisStart=AnalysisStart;s.AnalysisEnd=AnalysisEnd;s.SampleSeconds=SampleSeconds;
        s.Bpm=Bpm;s.BpmConfidence=BpmConfidence;s.BeatOrigin=BeatOrigin;s.BeatConfidence=BeatConfidence;s.TempoStability=TempoStability;
        s.AccentOrigin=AccentOrigin;s.AccentPeriod=AccentPeriod;s.AccentConfidence=AccentConfidence;
        s.Key=Key;s.KeyIndex=KeyIndex;s.KeyMinor=KeyMinor;s.KeyConfidence=KeyConfidence;
        s.BassRatio=BassRatio;s.MidRatio=MidRatio;s.HighRatio=HighRatio;s.Density=Density;s.Flatness=Flatness;
        s.RecentRms=RecentRms;s.TonalActivity=TonalActivity;s.BoundaryTime=BoundaryTime;s.LowEnergy=LowEnergy;
    }
}

public static class TrackProfiles
{
    public static bool Complete(MediaState s)=>s.Local&&s.FullProgress>=1&&s.FullDuration>0&&Math.Abs(s.FullDuration-s.Duration)<.5&&s.FullWindows.Length>0;
    public static MediaState At(MediaState source,double time)
    {
        var s=source.Copy();s.Time=time;
        if(Complete(source))
        {
            var window=source.FullWindows.Where(x=>x.SampleSeconds>=8&&x.AnalysisStart<=time+.1&&x.AnalysisEnd>=time-.1)
                .OrderBy(x=>Math.Abs(x.Time-time)).FirstOrDefault();
            window?.Apply(s);
        }
        return s;
    }
    public static string Scope(MediaState s)=>Complete(s)?"Ceo lokalni fajl":s.AnalysisEnd>s.AnalysisStart
        ?$"Analizirano {TransitionWindowPlanner.Position(s.AnalysisStart)}–{TransitionWindowPlanner.Position(s.AnalysisEnd)}"
        :"Zvuk još nije analiziran";
}
