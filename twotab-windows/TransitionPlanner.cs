namespace TwoTabDJ;

public sealed record TransitionPlan(
    string Kind,string Name,string Reason,double Seconds,double Rate,bool Sync,
    bool BassSwap,double Filter,double MidDuck,double Echo,double Reverb,double GainTrim,bool Valid=true)
{
    public static TransitionPlan Invalid(string reason)=>new("invalid","Nije spremno",reason,0,1,false,false,0,0,0,0,1,false);
}

public static class TransitionPlanner
{
    public static string Describe(TransitionPlan p)
    {
        var stages=new List<string>();
        stages.Add(p.Sync?$"Uskladi tempo ({(p.Rate-1)*100:+0.0;-0.0;0.0}%)":"Zadrži tempo");
        if(p.BassSwap)stages.Add("smeni basove");
        if(p.MidDuck<0)stages.Add($"EQ srednji opseg {p.MidDuck:0} dB");
        if(p.Filter>0)stages.Add("filter");
        if(p.Echo>0)stages.Add("ritmički echo rep");
        if(p.Reverb>0)stages.Add("reverb rep");
        stages.Add("uskladi nivoe i završi prelaz");
        return string.Join(" → ",stages);
    }
    public static bool Harmonic(MediaState a,MediaState b)
    {
        if(a.KeyIndex<0||b.KeyIndex<0||a.KeyConfidence<.15||b.KeyConfidence<.15)return false;
        int d=(b.KeyIndex-a.KeyIndex+12)%12;
        return a.KeyMinor==b.KeyMinor?d is 0 or 5 or 7:(!a.KeyMinor&&d==9||a.KeyMinor&&d==3);
    }
    public static TransitionPlan Choose(MediaState a,MediaState b)=>Rank(a,b)[0].Plan;
    public static List<TransitionOption> Rank(MediaState a,MediaState b)
    {
        TransitionPlan? invalid=null;
        if(a.Ad||b.Ad)invalid=TransitionPlan.Invalid("Sačekaj završetak reklame.");
        else if(!a.HasVideo||!b.HasVideo||a.Pending||b.Pending||a.Seeking||b.Seeking||a.Error.Length>0||b.Error.Length>0||a.BlockReason.Length>0||b.BlockReason.Length>0||a.Ready<2||b.Ready<2||a.Duration<=2||b.Duration-b.Time<=3)
            invalid=TransitionPlan.Invalid("Sledeći stvarni snimak mora biti učitan i spreman.");
        if(invalid!=null)return [new(invalid,0)];
        var options=new List<TransitionOption>();
        void Add(TransitionPlan plan,double score)
        {
            double remaining=(b.Duration-b.Time)/Math.Max(.5,plan.Rate)-.6;
            var bounded=plan with{Seconds=Math.Min(plan.Seconds,Math.Max(.18,remaining))};
            // Long blends lose preference if the incoming cue cannot accommodate them.
            options.Add(new(bounded,score-(plan.Seconds-bounded.Seconds)*3));
        }
        double period=a.Bpm>0?60/(a.Bpm*Math.Max(.5,a.Rate)):.5;
        bool measured=a.SampleSeconds>=8&&b.SampleSeconds>=8&&a.Analysis&&b.Analysis;
        Add(new("fade","Kratko pretapanje","Direktno pretapanje bez oslanjanja na nepotpune muzičke podatke.",1.5,1,false,false,0,0,0,0,1),20);
        if(!measured)return options;
        bool pulse=a.Bpm>0&&b.Bpm>0&&a.BpmConfidence>=.4&&b.BpmConfidence>=.4;
        double ratio=pulse?a.Bpm*a.Rate/b.Bpm:1;
        bool sync=pulse&&ratio>=.94&&ratio<=1.06;
        bool stable=a.TempoStability>.65&&b.TempoStability>.65;
        bool harmonic=Harmonic(a,b);
        bool conflict=a.KeyIndex>=0&&b.KeyIndex>=0&&a.KeyConfidence>=.15&&b.KeyConfidence>=.15&&!harmonic;
        bool bass=a.BassRatio>.22&&b.BassRatio>.22;
        bool crowded=a.Density>.6&&b.Density>.6;
        double midDuck=crowded&&a.MidRatio>.3&&b.MidRatio>.3?-4:0;
        double trim=a.RecentRms>.002&&b.RecentRms>.002?Math.Clamp(a.RecentRms/b.RecentRms,.5,1):1;
        Add(new("short","Kratko ritmičko pretapanje","Kratko preklapanje čuva energiju i smanjuje sudar različitih aranžmana.",sync?Math.Clamp(period*4,1.2,4):1.5,sync?ratio:1,sync,bass&&sync,conflict?.55:0,midDuck,0,0,trim),50+(sync?10:0));
        if(a.RecentRms<.001&&b.RecentRms>.004)
            Add(new("cut","Ulazak iz tišine","Prethodni deo je tih; novi snimak ulazi kratkim rampama bez klika.",.18,1,false,false,0,0,0,0,trim),110);
        if(sync&&stable&&harmonic&&!crowded&&a.BeatConfidence>=.4&&b.BeatConfidence>=.4)
            Add(new("blend","Dugo ritmičko pretapanje","Stabilan blizak tempo, kompatibilna harmonija i dovoljno prostora u aranžmanu.",Math.Clamp(period*16,3,10),ratio,true,bass,0,0,0,0,trim),100);
        if(sync&&bass&&!conflict)
            Add(new("bass","Zamena basa + pretapanje","Obe kartice imaju jak niski opseg; basovi se smenjuju umesto sabiranja.",Math.Clamp(period*8,2,8),ratio,true,true,crowded?.3:0,midDuck,0,0,trim),88);
        if(sync&&(conflict||crowded))
            Add(new("filter","Filter + EQ prelaz",conflict?"Tonaliteti se ne uklapaju: kraće preklapanje uz uklanjanje konkurentnih frekvencija.":"Oba aranžmana su gusta: filter i srednji opseg prave prostor sledećem snimku.",Math.Clamp(period*4,1.5,4),ratio,true,bass,.78,midDuck,conflict?.18:0,0,trim),conflict?96:82);
        if(pulse&&!sync)
            Add(new("echo","Echo + filter",Math.Abs(ratio-2)<.1||Math.Abs(ratio-.5)<.05?"Polovičan/dvostruk ritmički odnos; izbegava se dugo sudaranje bubnjeva.":"Različit tempo; prva kartica izlazi kroz filtrirani odjek, bez nasilnog razvlačenja.",Math.Clamp(period*4,1.5,3),1,false,false,.7,-3,.38,0,trim),92);
        if(!pulse&&a.Density>.65&&a.Flatness<.15&&a.BassRatio<.3)
            Add(new("space","Prostorni prelaz","Kontinuiran tonski deo bez pouzdanog zajedničkog pulsa: kratak prostorni rep.",2,1,false,false,.45,midDuck,0,.22,trim),88);
        return options.OrderByDescending(x=>x.Score).ToList();
    }
}

// Scores compare executable alternatives; they are not probabilities or claims of DJ quality.
public sealed record TransitionOption(TransitionPlan Plan,double Score);

