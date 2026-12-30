namespace TwoTabDJ;

public sealed record TimingDecision(bool Start,string Reason,double Target);

public static class TransitionTiming
{
    // Media positions, never an elapsed-time deadline. Accent estimates are not song phrases.
    public static double Snap(MediaState s,double time)
    {
        if(s.Bpm<=0||s.BpmConfidence<.4||s.BeatConfidence<.4||s.TempoStability<.65)return time;
        double beat=60/s.Bpm;
        return Math.Clamp(s.BeatOrigin+Math.Round((time-s.BeatOrigin)/beat)*beat,0,Math.Max(0,s.Duration-.1));
    }
    public static double EndingPoint(MediaState a,TransitionPlan plan)
    {
        double rate=Math.Clamp(a.Rate,.5,2),target=Math.Max(0,a.Duration-(plan.Seconds+1.8)*rate);
        if(a.AccentPeriod>=3&&a.AccentConfidence>=.5&&a.Bpm>0&&a.TempoStability>=.65)
        {
            double cycle=a.AccentPeriod*60/a.Bpm;
            double aligned=a.AccentOrigin+Math.Floor((target-a.AccentOrigin)/cycle)*cycle;
            if(aligned>=0&&target-aligned<=8*rate)target=aligned;
        }
        return target;
    }
    public static TimingDecision Decide(MediaState a,TransitionPlan plan,double readySeconds,bool bridge=false)
    {
        if(!plan.Valid||a.Ad||!a.Usable)return new(false,"Čekam spremne stvarne snimke.",0);
        double end=EndingPoint(a,plan);
        if(a.Ended)return new(true,"Prethodni snimak je završen.",a.Time);
        if(a.Paused)return new(false,"Aktivna kartica je pauzirana.",end);
        if(bridge)return new(true,"Sledeći snimak je spreman; izlazak iz pomoćne petlje.",a.Time);
        if(a.Time>=end)return new(true,"Završni deo snimka; ostavljen prostor za ceo prelaz.",end);
        // Avoid chopping the opening or reacting to normal gaps between individual beats.
        double earliest=Math.Min(20,a.Duration*.35);
        double cycleSeconds=a.Bpm>0?4*60/(a.Bpm*Math.Max(.5,a.Rate)):3;
        bool recentBoundary=a.BoundaryTime>=0&&a.Time>=a.BoundaryTime&&a.Time-a.BoundaryTime<=4*a.Rate;
        bool dip=a.Analysis&&a.SampleSeconds>=8&&a.LowEnergy&&a.BpmConfidence>=.4;
        if(a.Time>=earliest&&readySeconds>=cycleSeconds&&dip&&recentBoundary)
            return new(true,"Izmereno smanjenje energije; pogodan trenutak za prelaz.",a.Time);
        return new(false,"Čekam muzičku promenu ili završni deo — bez vremenskog limita.",end);
    }
}
