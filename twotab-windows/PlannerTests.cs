namespace TwoTabDJ;
static class PlannerTests
{
    public static List<string> Run()
    {
        var checks=new List<string>();
        void Check(bool ok,string name){if(!ok)throw new Exception("Planner: "+name);checks.Add(name);}
        MediaState S()=>new(){HasVideo=true,Id="fixture",Ready=4,Duration=180,Time=20,Analysis=true,SampleSeconds=14,Bpm=120,BpmConfidence=.9,TempoStability=.95,Rate=1,RecentRms=.05,MidRatio=.7,Density=.3,KeyIndex=-1};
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
        a.AccentPeriod=4;a.AccentOrigin=0;a.AccentConfidence=.8;a.Bpm=100;
        var point=TransitionPlanner.DeadlinePoint(a);
        Check(point<=150&&point>142&&Math.Abs(point/(4*.6)-Math.Round(point/(4*.6)))<.001,"Deadline may align earlier to a measured accent but never moves past 2:30");
        a.AccentConfidence=.1;Check(TransitionPlanner.DeadlinePoint(a)==150,"No unsupported accent grid is fabricated");
        a=S();b=S();b.RecentRms=.4;Check(TransitionPlanner.Choose(a,b).GainTrim<1,"A louder incoming segment is attenuated");
        a=S();b=S();a.KeyIndex=b.KeyIndex=0;a.KeyConfidence=b.KeyConfidence=.8;b.Duration=24;
        Check(TransitionPlanner.Choose(a,b).Seconds<=3.4,"A short incoming remainder cannot be overrun by a long blend");
        return checks;
    }
}
