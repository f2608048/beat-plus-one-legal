using System.Drawing.Imaging;
using System.Text.Json;
namespace TwoTabDJ;
static class DjSelfTest
{
    public static async Task Run(DjForm ui)
    {
        var f=ui.Engine;var checks=new List<string>();string error="";TestServer? server=null;
        void Check(bool condition,string message){if(!condition)throw new Exception(message);checks.Add(message);}
        async Task Wait(Func<bool> predicate,string message,int seconds=12)
        {
            long end=MainForm.Now+seconds*1000;
            while(MainForm.Now<end){if(predicate()){checks.Add(message);return;}await Task.Delay(100);}
            throw new Exception("Timeout: "+message);
        }
        try
        {
            checks.AddRange(PlannerTests.Run());
            var dir=Path.Combine(Program.TestPath,"fixtures");Directory.CreateDirectory(dir);SelfTest.CreateCalibration(Path.Combine(dir,"test.wav"));
            File.WriteAllText(Path.Combine(dir,"watch.html"),"<!doctype html><title>Local DJ calibration</title><video controls preload='auto' src='test.wav'></video>");
            SelfTest.CreateNoise(Path.Combine(dir,"noise.wav"),60);
            File.WriteAllText(Path.Combine(dir,"noise.html"),"<!doctype html><title>Local white-noise filter calibration</title><video controls preload='auto' src='noise.wav'></video>");
            server=new TestServer(dir);
            for(int i=0;i<2;i++){int n=i;await f.Decks[i].Page!.Navigate(server.Url+(i==1?"&deck=b":""));await f.Decks[i].Page!.Focus();await Wait(()=>f.Decks[n].State.Usable,"Deck ready "+i);}
            ui.RefreshState();Check(!ui.AutoButton.Enabled,"AUTO DJ is disabled with both decks paused");
            Check(!f.Auto&&f.Decks.All(d=>!d.State.Controlled),"Opening DJ console does not arm Auto or alter playback");
            ui.Activate();ui.DeckUi[0].Play.PerformClick();
            await Wait(()=>!f.Decks[0].State.Paused&&f.Decks[0].State.Time>1,"Native PLAY button starts A");
            ui.DeckUi[0].Play.PerformClick();await Wait(()=>f.Decks[0].State.Paused,"Native PAUSE button pauses A");
            await ui.Seek(0,3);await Wait(()=>Math.Abs(f.Decks[0].State.Time-3)<.15&&!f.Decks[0].State.Seeking,"Seek follows slider target");
            ui.DeckUi[0].SetCue.PerformClick();await Wait(()=>Math.Abs(ui.Bank(0).Cue-3)<.15,"Native cue-store button saves position");
            await ui.Seek(0,8);await Wait(()=>f.Decks[0].State.Time>7.9,"Moved away from cue");
            ui.DeckUi[0].Cue.PerformClick();await Wait(()=>f.Decks[0].State.Paused&&Math.Abs(f.Decks[0].State.Time-3)<.15,"Native CUE returns to stored position and pauses");
            await ui.HotCue(0,0,true);await ui.Seek(0,8);await Task.Delay(300);
            ui.DeckUi[0].Hot[0].PerformClick();await Wait(()=>!f.Decks[0].State.Paused&&f.Decks[0].State.Time>=3&&f.Decks[0].State.Time<5,"Native HOT CUE jumps and starts playback");
            Check(File.ReadAllText(Path.Combine(Program.TestPath,"dj-cues.json")).Contains("Hot"),"Cue metadata saved to disk without audio");
            await ui.SetTempo(0,1.2);await Wait(()=>Math.Abs(f.Decks[0].State.Rate-1.2)<.001,"Manual tempo controls actual video playback rate");
            Check((await f.Script(0,"document.querySelector('video').preservesPitch"))=="true","Pitch-lock enabled in real browser");
            ui.DeckUi[0].KeyLock.Checked=false;await Wait(()=>f.Decks[0].State.Rate>1,"Key-lock toggle processed");await Task.Delay(300);
            Check((await f.Script(0,"document.querySelector('video').preservesPitch"))=="false","Pitch-lock can be disabled");
            await ui.SetTempo(0,1);ui.DeckUi[0].KeyLock.Checked=true;await Wait(()=>Math.Abs(f.Decks[0].State.Rate-1)<.001,"Pitch-lock toggle preserves selected tempo");
            var b=ui.Bank(0);b.In=3;b.Out=4;await ui.SetLoop(0,true);int cycles=f.Decks[0].State.LoopCycles;
            await Wait(()=>f.Decks[0].State.LoopCycles>=cycles+2,"Loop performs repeated real browser seeks",8);
            Check(f.Decks[0].State.Time>=2.9&&f.Decks[0].State.Time<4.3,"Loop stays within IN/OUT bounds");
            await ui.ResizeLoop(0,2);await Wait(()=>Math.Abs(f.Decks[0].State.LoopEnd-5)<.01,"Loop length doubles");
            await ui.SetLoop(0,false);await Wait(()=>!f.Decks[0].State.LoopEnabled,"Loop exits");
            await ui.SetCrossfader(0);await Wait(()=>f.Decks[0].State.Volume>.99&&f.Decks[1].State.Volume<.001,"Crossfader left keeps A and mutes B");
            await ui.SetCrossfader(1000);await Wait(()=>f.Decks[0].State.Volume<.001&&f.Decks[1].State.Volume>.99,"Crossfader right keeps B and mutes A");
            await ui.SetCrossfader(500);await Wait(()=>f.Decks.All(d=>Math.Abs(d.State.Volume-Math.Sqrt(.5))<.002),"Center crossfader uses equal-power gains");
            await ui.Seek(0,0);await ui.Seek(1,0);await f.Command(0,"play()");await f.Command(1,"play()");
            await Wait(()=>f.Decks.All(d=>d.State.BpmConfidence>=.4&&d.State.TempoStability>.65&&Math.Abs(d.State.Bpm-120)<3),"Both actual Chrome captures measure stable 120 BPM pulses",22);
            await ui.SetTempo(1,1.04);await Task.Delay(500);
            await Wait(()=>f.Decks[1].State.BpmConfidence>=.4&&Math.Abs(f.Decks[1].State.Bpm-120)<3,"Native track BPM stays normalized after changing playback speed",20);
            var rateTrace=new List<object>();for(int j=0;j<22;j++){await Task.Delay(500);var s=f.Decks[1].State;rateTrace.Add(new{s.Time,s.Rate,s.Bpm,s.BpmConfidence,s.BeatConfidence,s.PeriodBpm,s.PeriodConfidence,s.TempoStability});}
            File.WriteAllText(Path.Combine(Program.TestPath,"rate-reanalysis.json"),JsonSerializer.Serialize(rateTrace));
            await Wait(()=>f.Decks[1].State.BpmConfidence>=.4&&Math.Abs(f.Decks[1].State.Bpm-120)<3,"Fresh audio reanalysis still identifies native tempo after a sustained speed change",10);
            await ui.Sync(0);await Wait(()=>Math.Abs(f.Decks[0].State.Rate-1.04)<.01,"SYNC matches other deck effective tempo");
            await ui.SetTempo(0,1);await ui.SetTempo(1,1);
            await f.Command(0,"pause()");await ui.Seek(0,3.17);await Wait(()=>f.Decks[0].State.Paused&&!f.Decks[0].State.Seeking,"Pause for quantized cue and beat jump");
            ui.Quantize[0]=true;await ui.SetCue(0);Check(Math.Abs(ui.Bank(0).Cue-3)<.08,"Quantized CUE uses the measured beat grid");
            await ui.BeatJump(0,4);await Wait(()=>f.Decks[0].State.Paused&&Math.Abs(f.Decks[0].State.Time-5)<.08,"Four-beat jump changes actual browser position without starting a paused deck");
            await ui.HotCue(0,7,true);Check(ui.Bank(0).Hot.Length==8&&Math.Abs(ui.Bank(0).Hot[7]!.Value-5)<.08,"Eighth hot cue is stored and persisted");
            await ui.Seek(0,10);await Task.Delay(300);await ui.HotCue(0,7);await Wait(()=>!f.Decks[0].State.Paused&&f.Decks[0].State.Time>=4.9&&f.Decks[0].State.Time<7,"Eighth hot cue recalls and starts actual media");
            ui.Quantize[0]=false;
            ui.DeckUi[0].Mid.Value=-12;await ui.ApplyFx(0);await Wait(()=>f.Decks[0].State.FxActive&&f.Decks[0].State.FxRms>0,"EQ processes real captured audio",10);
            Check((await f.Script(0,"document.querySelector('video').muted"))=="true","EQ prevents original and processed audio playing twice");
            await ui.ResetFx(0);await Wait(()=>!f.Decks[0].State.FxActive&&!f.Decks[0].State.Muted,"EQ bypass restores original output");
            await f.Decks[0].Page!.Navigate(server.Url.Replace("watch.html?v=local-test","noise.html?v=noise"));await f.Decks[0].Page!.Focus();
            await Wait(()=>f.Decks[0].State.Id=="noise"&&f.Decks[0].State.Usable,"Steady noise fixture loaded for acoustic filter verification");
            await f.Command(0,"play()");await ui.ApplyFx(0);await Wait(()=>f.Decks[0].State.FxActive&&f.Decks[0].State.FxRms>.0001,"Neutral FX output has measurable signal");
            async Task<double> OutputLevel(){double sum=0;for(int j=0;j<10;j++){await Task.Delay(100);sum+=f.Decks[0].State.FxRms;}return sum/10;}
            double flat=await OutputLevel();ui.DeckUi[0].Filter.Value=-100;await ui.ApplyFx(0);await Task.Delay(400);double filtered=await OutputLevel();
            Check(filtered>0&&filtered<flat*.4,"Low-pass filter materially attenuates broadband calibration output");
            await ui.ResetFx(0);await Wait(()=>!f.Decks[0].State.FxActive&&!f.Decks[0].State.Muted,"Filter reset restores unprocessed playback");
            await ui.PerformanceFx(0,.3,.2);await Wait(()=>f.Decks[0].State.FxActive&&Math.Abs(f.Decks[0].State.EchoWet-.3)<.001&&Math.Abs(f.Decks[0].State.ReverbWet-.2)<.001,"Performance controls combine real echo and reverb");
            await Wait(()=>f.Decks[0].State.OutputPeak>0,"Output meter measures the actual processed signal");
            ui.DeckUi[0].Low.Value=-3;await ui.ApplyFx(0);Check(f.Decks[0].State.EchoWet>.2,"Manual EQ does not silently erase performance echo");
            await ui.ResetFx(0);await Wait(()=>!f.Decks[0].State.FxActive&&f.Decks[0].State.EchoWet==0&&f.Decks[0].State.ReverbWet==0,"Reset FX clears all performance effects");
            ui.ShowPerformance();await Task.Delay(500);var performance=Application.OpenForms.OfType<PerformanceForm>().Single();
            Check(performance.Visible&&f.Host!.Pages.Length==2&&!f.Auto,"Performance panel shares the same two pages without arming Auto");
            using(var shot=new Bitmap(performance.Width,performance.Height)){performance.DrawToBitmap(shot,new Rectangle(Point.Empty,performance.Size));shot.Save(Path.Combine(Program.TestPath,"performance.png"),ImageFormat.Png);}performance.Close();
            var pages=f.Host!.Pages.ToArray();double time=f.Decks[0].State.Time;
            await f.Command(1,"seek(5)");await f.Command(1,"play()");
            await Wait(()=>f.Decks.All(d=>!d.State.Paused),"Both decks playing for Auto button guard");ui.RefreshState();
            Check(!ui.AutoButton.Enabled,"AUTO DJ is disabled while both decks play");
            ui.AutoButton.PerformClick();Check(!f.Visible&&!f.Auto,"Disabled AUTO DJ button cannot open or arm automation");
            await f.Command(1,"pause()");await Wait(()=>f.CanArm(out _),"A valid paused incoming deck enables a transition plan");ui.RefreshState();
            Check(ui.AutoButton.Enabled,"AUTO DJ becomes enabled only for a valid prepared pair");
            await f.Script(1,"document.body.classList.add('ad-showing')");await Wait(()=>f.Decks[1].State.Ad,"Ad state observed for button guard");ui.RefreshState();Check(!ui.AutoButton.Enabled,"AUTO DJ disables again for an incoming advertisement");
            await f.Script(1,"document.body.classList.remove('ad-showing')");await Wait(()=>f.CanArm(out _),"Actual content restores button readiness");ui.RefreshState();
            ui.AutoButton.PerformClick();await Task.Delay(600);
            Check(f.Visible&&f.Host.Pages.Length==2&&ReferenceEquals(pages[0],f.Host.Pages[0])&&ReferenceEquals(pages[1],f.Host.Pages[1]),"Auto DJ opens as separate window sharing same two tabs");
            f.Close();await Task.Delay(600);
            Check(!f.Visible&&!f.IsDisposed&&!f.Decks[0].State.Paused&&f.Decks[0].State.Time>time,"Closing Auto window hides it and keeps music/controller running");
            await f.Command(1,"pause()");await ui.Seek(0,4);await ui.Seek(1,2);
            await Wait(()=>!f.Decks[0].State.Paused&&f.Decks[1].State.Paused&&!f.Decks[1].State.Seeking,"Prepared pair for Auto handover");
            Check(await f.StartAutomation(),"Explicit Start arms Auto from DJ console");
            await ui.SetTempo(0,1.05);Check(!f.Auto,"Manual DJ command safely disarms Auto");
            await Wait(()=>Math.Abs(f.Decks[0].State.Rate-1.05)<.001&&!f.Decks[0].State.Paused,"Manual takeover applies requested control and keeps active video playing");
            await ui.SetTempo(0,1);await f.Command(1,"pause()");
            Check(!ui.Engine.PlanSummary.Contains("najkasnije"),"Console no longer enforces a fixed transition ceiling");
            ui.Activate();ui.RefreshState();await Task.Delay(400);
            using(var layoutShot=new Bitmap(ui.Width,ui.Height)){ui.DrawToBitmap(layoutShot,new Rectangle(Point.Empty,ui.Size));layoutShot.Save(Path.Combine(Program.TestPath,"layout-before-check.png"),ImageFormat.Png);}
            File.WriteAllText(Path.Combine(Program.TestPath,"layout.json"),JsonSerializer.Serialize(ui.DeckUi.Select(d=>new{play=d.Play.Visible,hot=d.Hot.Select(h=>h.Visible),low=d.Low.Visible,wave=d.Wave.Height,timeline=d.Timeline.Height,ui.Width,ui.Height})));
            Check(ui.DeckUi.All(d=>d.Play.Visible&&d.Hot.All(h=>h.Visible)&&d.Low.Visible&&d.Wave.Height>=20),"Native DJ layout exposes transport, hot cues, EQ and waveform");
            Check(ui.DeckUi.All(d=>d.ResetEq.Parent!.ClientRectangle.Contains(d.ResetEq.Bounds)&&d.ResetEq.Height>=24),"EQ reset label and full button fit inside the visible control row");
            using(var bmp=new Bitmap(ui.Width,ui.Height)){ui.DrawToBitmap(bmp,new Rectangle(Point.Empty,ui.Size));bmp.Save(Path.Combine(Program.TestPath,"dj-console.png"),ImageFormat.Png);}
            ui.TopMost=true;ui.Activate();await Task.Delay(400);
            try{using var screen=new Bitmap(ui.Width,ui.Height);using var g=Graphics.FromImage(screen);g.CopyFromScreen(ui.Location,Point.Empty,ui.Size);screen.Save(Path.Combine(Program.TestPath,"dj-screen.png"),ImageFormat.Png);}catch{}
            ui.TopMost=false;
            ui.ShowAuto();await Task.Delay(300);using(var bmp=new Bitmap(f.Width,f.Height)){f.DrawToBitmap(bmp,new Rectangle(Point.Empty,f.Size));bmp.Save(Path.Combine(Program.TestPath,"auto-panel.png"),ImageFormat.Png);}f.Close();
        }
        catch(Exception ex){error=ex.ToString();}
        finally
        {
            try{using var shot=new Bitmap(ui.Width,ui.Height);ui.DrawToBitmap(shot,new Rectangle(Point.Empty,ui.Size));shot.Save(Path.Combine(Program.TestPath,"dj-last-state.png"),ImageFormat.Png);}catch{}
            File.WriteAllText(Path.Combine(Program.TestPath,"dj-last-state.json"),JsonSerializer.Serialize(f.Decks.Select(d=>d.State)));
            File.WriteAllText(Path.Combine(Program.TestPath,"dj-result.json"),JsonSerializer.Serialize(new{result=error.Length==0?"PASS":"FAIL",error,checks,runtime=f.Host?.Version,scope="Windows native DJ controls + local nonmusical calibration signals; no real YouTube music or ad QA"},new JsonSerializerOptions{WriteIndented=true}));
            try{await f.Shutdown();}catch{}server?.Dispose();Environment.Exit(error.Length==0?0:1);
        }
    }
}

