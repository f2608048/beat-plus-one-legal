namespace TwoTabDJ;

public sealed record TransitionWindow(double Exit,double Entry,string ExitReason,string EntryReason,bool Rhythmic,TransitionPlan Mix,double Score=0);

public static class TransitionWindowPlanner
{
    public static bool HasGrid(MediaState s)=>s.Analysis&&s.SampleSeconds>=8&&s.Bpm>0&&s.BpmConfidence>=.4&&s.BeatConfidence>=.4&&s.TempoStability>=.65;
    public static double NextGrid(double earliest,double origin,double period)=>origin+Math.Ceiling((earliest-origin)/period)*period;
    public static TransitionWindow Create(MediaState a,MediaState b,TransitionPlan plan,double preparedCue,double analysedEnd)
    {
        double end=TransitionTiming.EndingPoint(a,plan),entry=preparedCue;
        string entryReason="Pripremljena početna tačka";
        if(HasGrid(b)&&b.AnalysisStart<=preparedCue+.1&&analysedEnd>preparedCue+.25)
        {
            double limit=Math.Min(b.Duration-Math.Max(3,plan.Seconds),analysedEnd-.25);
            double beat=60/b.Bpm,near=b.BeatOrigin+Math.Round((preparedCue-b.BeatOrigin)/beat)*beat;
            double aligned=Math.Abs(near-preparedCue)<=.08?Math.Max(preparedCue,near):NextGrid(preparedCue,b.BeatOrigin,beat);
            if(aligned<=limit){entry=aligned;entryReason="Izmereni otkucaj uz pripremljenu tačku";}
        }
        // Unknown future audio is never presented as a fully analysed arrangement.
        var fallback=new TransitionWindow(Math.Max(a.Time,end),entry,"Završni deo; ranije ako se izmeri promena energije",entryReason,HasGrid(a),plan);
        if(!TrackProfiles.Complete(a)||!TrackProfiles.Complete(b))return fallback;
        var exits=Candidates(a,Math.Max(a.Time+5*a.Rate,Math.Min(20,a.Duration*.35)),a.Duration-2,true);
        var entries=Candidates(b,preparedCue,b.Duration-5,false);
        TransitionWindow? best=null;
        foreach(var x in exits)
        foreach(var y in entries)
        {
            var sa=TrackProfiles.At(a,x.Time);var sb=TrackProfiles.At(b,y.Time);
            var option=TransitionPlanner.Rank(sa,sb)[0];var mix=option.Plan;
            if(!mix.Valid||(a.Duration-x.Time)/Math.Max(.5,a.Rate)<mix.Seconds+1.8||
                (b.Duration-y.Time)/Math.Max(.5,mix.Rate)<mix.Seconds+1.8)continue;
            double score=option.Score+x.Score+y.Score;
            if(sa.TonalActivity>.55&&sb.TonalActivity>.55)score-=16;
            score-=Math.Abs(sa.RecentRms-sb.RecentRms)*30;
            if(best==null||score>best.Score)best=new(x.Time,y.Time,x.Reason,y.Reason,HasGrid(sa),mix,score);
        }
        return best??fallback;
    }
    sealed record Candidate(double Time,double Score,string Reason);
    static List<Candidate> Candidates(MediaState s,double earliest,double latest,bool outgoing)
    {
        var list=new List<Candidate>();
        foreach(var w in s.FullWindows.Where(x=>x.SampleSeconds>=8))
        {
            double at=w.LowEnergy&&w.BoundaryTime>=w.AnalysisStart?w.BoundaryTime:w.Time;
            var measured=TrackProfiles.At(s,at);
            if(HasGrid(measured))at=NextGrid(at,measured.BeatOrigin,60/measured.Bpm);
            if(at<earliest||at>latest)continue;
            double score=(w.LowEnergy?35:0)+(1-w.Density)*12+(1-w.TonalActivity)*8;
            score+=outgoing?15*at/s.Duration:-15*(at-earliest)/Math.Max(1,s.Duration);
            string reason=w.LowEnergy?"Promena energije iz analize celog fajla":"Analiziran deo sa manje gustim aranžmanom";
            if(!list.Any(x=>Math.Abs(x.Time-at)<.3))list.Add(new(at,score,reason));
        }
        return list.OrderByDescending(x=>x.Score).Take(16).ToList();
    }
    public static double Remaining(TransitionWindow window,MediaState a)=>Math.Max(0,(window.Exit-a.Time)/Math.Clamp(a.Rate,.5,2));
    public static string Clock(double seconds){int value=(int)Math.Ceiling(Math.Max(0,seconds));return $"{value/60:00}:{value%60:00}";}
    public static string Position(double seconds){int tenths=(int)Math.Round(Math.Max(0,seconds)*10);return $"{tenths/600:00}:{tenths/10%60:00}.{tenths%10}";}
}
