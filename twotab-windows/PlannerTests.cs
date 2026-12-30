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
        return checks;
    }
}
