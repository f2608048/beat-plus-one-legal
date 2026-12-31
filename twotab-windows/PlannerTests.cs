namespace TwoTabDJ;
static class PlannerTests
{
    public static List<string> Run()
    {
        var checks=new List<string>();
        void Check(bool ok,string name){if(!ok)throw new Exception("Planner: "+name);checks.Add(name);}
        MediaState S()=>new(){HasVideo=true,Paused=false,Id="fixture",Ready=4,Duration=180,Time=20,Analysis=true,SampleSeconds=14,Bpm=120,BpmConfidence=.9,BeatConfidence=.9,TempoStability=.95,Rate=1,RecentRms=.05,MidRatio=.7,Density=.3,KeyIndex=-1};
        var a=S();var b=S();
        Check(TransitionPlanner.Choose(a,b).Kind=="short","Stable compatible beats without invented harmony choose a short blend");
        a.KeyIndex=b.KeyIndex=0;a.KeyConfidence=b.KeyConfidence=.8;
        Check(TransitionPlanner.Choose(a,b).Kind=="blend","Measured compatible harmony and stable sparse rhythm choose a longer blend");
        a.KeyIndex=b.KeyIndex=-1;a.BassRatio=b.BassRatio=.7;
        Check(TransitionPlanner.Choose(a,b).Kind=="bass","Two bass-heavy rhythms choose bass exchange");
        a.Density=b.Density=.9;a.MidRatio=b.MidRatio=.7;a.BassRatio=b.BassRatio=.1;
        var dense=TransitionPlanner.Choose(a,b);
        Check(dense.Kind=="filter"&&dense.Filter>0&&dense.MidDuck<0,"Crowded spectra combine filtering and midrange attenuation");
        b.Bpm=150;var echo=TransitionPlanner.Choose(a,b);
        Check(echo.Kind=="echo"&&echo.Echo>0&&echo.Filter>0&&!echo.Sync,"Distant tempos combine filtered echo without excessive time stretching");
        a.Bpm=b.Bpm=0;a.Flatness=.02;a.BassRatio=.1;
        Check(TransitionPlanner.Choose(a,b).Kind=="space","Continuous tonal texture without pulse chooses a short spatial tail");
        a.RecentRms=.0001;Check(TransitionPlanner.Choose(a,b).Kind=="cut","Actual silence permits short click-free entrance");
        a.SampleSeconds=0;Check(TransitionPlanner.Choose(a,b).Kind=="fade","Missing analysis retains executable automatic fade");
        b.Ad=true;Check(!TransitionPlanner.Choose(a,b).Valid,"Advertisements never receive a valid transition plan");b.Ad=false;b.Ready=0;
        Check(!TransitionPlanner.Choose(a,b).Valid,"Unloaded incoming media never receives a valid plan");
        a=S();b=S();b.Bpm=125;a.Rate=1.04;var rate=TransitionPlanner.Choose(a,b);
        Check(rate.Sync&&Math.Abs(rate.Rate-.9984)<.001,"Synchronization accounts for current outgoing playback speed");
        a=S();b=S();a.Duration=300;a.Time=150;var timed=TransitionPlanner.Choose(a,b);
        Check(!TransitionTiming.Decide(a,timed,60).Start,"2:30 is no longer an automatic transition deadline");
        a.Time=270;Check(!TransitionTiming.Decide(a,timed,100).Start,"Long steady content is not cut merely because time elapsed");
        a.Time=299;Check(TransitionTiming.Decide(a,timed,0).Start,"Ending leaves sufficient room for a complete transition");
        a.Time=6;a.LowEnergy=true;a.BoundaryTime=5;
        Check(!TransitionTiming.Decide(a,timed,30).Start,"Low-energy opening is not mistaken for an exit point");
        a.Time=70;a.BoundaryTime=69;
        Check(TransitionTiming.Decide(a,timed,10).Start,"Recent measured sustained energy change can trigger a musical exit");
        a.BoundaryTime=30;Check(!TransitionTiming.Decide(a,timed,10).Start,"Old energy boundaries cannot trigger a later unrelated transition");
        a.LowEnergy=false;a.AccentPeriod=4;a.AccentOrigin=0;a.AccentConfidence=.8;a.Bpm=100;
        var target=TransitionTiming.EndingPoint(a,timed);
        Check(target<300&&target>280&&Math.Abs(target/2.4-Math.Round(target/2.4))<.001,"Ending aligns to an actually measured accent cycle");
        a=S();Check(Math.Abs(TransitionTiming.Snap(a,3.17)-3)<.001,"Quantization snaps to measured beat positions");
        a.TempoStability=0;Check(TransitionTiming.Snap(a,3.17)==3.17,"Unstable rhythm does not invent cue quantization");
        a.TempoStability=.9;a.BeatConfidence=.1;Check(TransitionTiming.Snap(a,3.17)==3.17,"Known tempo alone does not invent a reliable beat phase");
        a=S();b=S();a.BassRatio=b.BassRatio=.7;var ranked=TransitionPlanner.Rank(a,b);
        Check(ranked.Count>=3&&ranked[0].Plan.Kind=="bass"&&ranked.Zip(ranked.Skip(1),(x,y)=>x.Score>=y.Score).All(x=>x),"Executable combinations are compared and sorted with an explicit conservative fallback");
        a=S();b=S();b.RecentRms=.4;Check(TransitionPlanner.Choose(a,b).GainTrim<1,"A louder incoming segment is attenuated");
        a=S();b=S();a.KeyIndex=b.KeyIndex=0;a.KeyConfidence=b.KeyConfidence=.8;b.Duration=24;
        Check(TransitionPlanner.Choose(a,b).Seconds<=3.4,"A short incoming remainder cannot be overrun by a long blend");
        a=S();b=S();b.Bpm=150;b.Time=2.17;b.AnalysisStart=0;b.AnalysisEnd=14;
        var mix=TransitionPlanner.Choose(a,b);var window=TransitionWindowPlanner.Create(a,b,mix,b.Time,14);
        Check(Math.Abs(window.Entry-2.4)<.001,"Incoming entry snaps forward to a measured beat inside analysed audio");
        Check(window.Exit>170,"Partial streaming analysis does not invent a best future phrase after 16 beats");
        double left=TransitionWindowPlanner.Remaining(window,a);a.Time+=2;
        Check(Math.Abs(TransitionWindowPlanner.Remaining(window,a)-(left-2))<.001,"Countdown follows media position instead of wall time");
        a.Rate=2;Check(Math.Abs(TransitionWindowPlanner.Remaining(window,a)-(left-2)/2)<.001,"Countdown accounts for playback speed");
        b.AnalysisStart=10;var outside=TransitionWindowPlanner.Create(a,b,mix,2.17,14);
        Check(outside.Entry==2.17,"An unanalysed incoming cue does not receive fabricated beat alignment");
        b.AnalysisStart=0;outside=TransitionWindowPlanner.Create(a,b,mix,2.17,2.2);
        Check(outside.Entry==2.17,"Entry selection cannot exceed measured coverage");
        Check(TransitionWindowPlanner.Clock(61.1)=="01:02"&&TransitionWindowPlanner.Position(2.4)=="00:02.4","Countdown and marked positions use unambiguous separate formats");
        a=S();b=S();a.Local=b.Local=true;a.FullProgress=b.FullProgress=1;a.FullDuration=b.FullDuration=180;
        TrackSection Section(double t,double boundary,bool low,double density)=>new(){Time=t,AnalysisStart=Math.Max(0,t-30),AnalysisEnd=t,SampleSeconds=t,Bpm=120,BpmConfidence=.9,BeatOrigin=0,BeatConfidence=.9,TempoStability=.95,LowEnergy=low,BoundaryTime=boundary,Density=density,MidRatio=.2,BassRatio=.7,RecentRms=.05};
        a.FullWindows=[Section(80,-1,false,.9),Section(124,120,true,.2),Section(176,-1,false,.9)];
        b.Time=2;b.FullWindows=[Section(16,12,true,.2),Section(40,-1,false,.9),Section(180,-1,false,.9)];
        window=TransitionWindowPlanner.Create(a,b,TransitionPlanner.Choose(a,b),2,14);
        Check(window.Exit==120&&window.Entry==12,"Whole-file measurements compare candidate pairs and select actual low-energy exit and entry");
        Check(window.Mix.BassSwap&&window.Mix.Sync,"Selected segment measurements determine executable bass exchange and tempo sync");
        Check(window.Exit>a.Time&&window.Entry>=b.Time&&window.Exit+window.Mix.Seconds<a.Duration,"Both selected positions leave room for the entire transition");
        var projected=TrackProfiles.At(b,12);Check(projected.BassRatio==.7&&projected.Id==b.Id&&projected.Ready==b.Ready,"Whole-file segment projection preserves actual transport identity and readiness");
        b.Local=false;Check(!TrackProfiles.Complete(b),"Remote audio never inherits the complete-local-file label");
        b.Ad=true;Check(!TransitionPlanner.Choose(a,b).Valid,"A planned transition remains invalid during an incoming ad");
        var queue=new DjQueue();var added=queue.Add("https://youtu.be/abcdefghijk\nhttps://www.youtube.com/watch?v=lmnopqrstuv\nhttps://youtu.be/abcdefghijk\nhttps://evil.example/watch?v=abcdefghijk");
        Check(added.Added==2&&added.Duplicates==1&&added.Rejected==1,"Queue accepts video links, rejects unrelated origins and avoids accidental duplicate songs");
        Check(DjQueue.VideoId("https://www.youtube.com.evil.example/watch?v=abcdefghijk")==""&&DjQueue.VideoId("javascript:alert(1)")=="","Queue URL validation checks exact HTTPS origins");
        queue.ArrangeMeasured=true;queue.Rise=true;a=S();
        Check(queue.Next([],a)?.Id=="abcdefghijk","Unknown queued audio preserves requested order instead of inventing an optimum");
        queue.Tracks[0].Bpm=115;queue.Tracks[0].Confidence=.9;queue.Tracks[1].Bpm=123;queue.Tracks[1].Confidence=.9;
        Check(queue.Next([],a)?.Id=="lmnopqrstuv","Energy-rise ordering favors a small measured tempo increase");
        queue.Complete("lmnopqrstuv");Check(queue.Next([],a)?.Id=="abcdefghijk","Resume excludes previously played tracks");
        Check(queue.Next(["abcdefghijk"],a)==null,"Active/prepared tracks cannot be loaded twice");
        string persisted=Path.Combine(Program.TestPath,"queue-unit.json");queue.Enabled=true;queue.Save(persisted);var restored=DjQueue.Load(persisted);
        Check(!restored.Enabled&&restored.Tracks[1].Played&&restored.Rise,"Restart preserves queue history but never arms autopilot by itself");
        return checks;
    }
}

