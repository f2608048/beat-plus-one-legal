using System.Drawing.Imaging;
using System.Text.Json;
namespace TwoTabDJ;
static class SelfTest
{
    static readonly List<string> checks=[];
    static MainForm? current;
    static async Task Wait(Func<bool> predicate,int seconds,string description)
    {
        if(current!=null)current.VerificationStep=checks.Count+1;
        long until=MainForm.Now+seconds*1000;
        while(MainForm.Now<until)
        {
            if(!Program.LocalTest&&current?.Decks.Any(d=>d.State.BlockReason.Length>0)==true)throw new Exception("YOUTUBE AUTHENTICATION REQUIRED");
            if(predicate()){checks.Add(description);return;}
            await Task.Delay(100);
        }
        throw new Exception("TIMEOUT: "+description);
    }
    static void Assert(bool ok,string description){if(!ok)throw new Exception("FAIL: "+description);checks.Add(description);}
    public static async Task<bool> Run(MainForm f,bool interactive=false)
    {
        bool passed=false;string error="";TestServer? server=null;current=f;checks.Clear();
        try
        {
            Assert(!f.Auto&&f.Active==-1,"Application starts in preparation mode with automation disabled");
            string url="https://www.youtube.com/watch?v=txqiwrbYGrs";
            if(Program.LocalTest)
            {
                var dir=Path.Combine(Program.TestPath,"fixtures");Directory.CreateDirectory(dir);CreateCalibration(Path.Combine(dir,"test.wav"));
                File.WriteAllText(Path.Combine(dir,"watch.html"),"<!doctype html><meta charset='utf-8'><title>TwoTabDJ calibration</title><body><h1>Local calibration pulses — not YouTube</h1><video controls preload='auto' src='test.wav'></video></body>");
                CreateNoise(Path.Combine(dir,"noise.wav"));
                CreateNoise(Path.Combine(dir,"limit.wav"),170);
                File.WriteAllText(Path.Combine(dir,"limit.html"),"<!doctype html><meta charset='utf-8'><title>150 second deadline calibration</title><video controls preload='auto' src='limit.wav'></video>");
                File.WriteAllText(Path.Combine(dir,"noise.html"),"<!doctype html><meta charset='utf-8'><title>No-beat calibration</title><video controls preload='auto' src='noise.wav'></video>");
                server=new TestServer(dir);url=server.Url;
            }
            for(int i=0;i<2;i++)
            {
                int n=i;await f.Decks[n].Page!.Navigate(url);await f.Decks[n].Page!.Focus();
                await Wait(()=>f.Decks[n].State.Usable,150,$"Page {n} ready");
                await f.Command(n,"pause()");
                await f.Script(n,$"(()=>{{let v=document.querySelector('video');v.volume={(n==0?"0.42":"0.56")};v.muted=false;v.playbackRate=1;}})()");
            }
            await f.Command(0,"play()");await f.Command(1,"play()");
            await Wait(()=>f.Decks.All(d=>!d.State.Paused&&d.State.Time>1),15,"Both videos can play during preparation");
            await Task.Delay(5500);
            Assert(!f.Auto&&f.Completed==0&&f.Decks.All(d=>!d.State.Controlled),"Preparation never starts a transition or takes playback control");
            Assert(Math.Abs(f.Decks[0].State.Volume-.42)<.01&&Math.Abs(f.Decks[1].State.Volume-.56)<.01,"Preparation preserves both user volumes");
            Assert(!await f.StartAutomation(),"Start is rejected while both videos play");
            await f.Command(0,"pause()");await f.Command(1,"pause()");
            await Wait(()=>f.Decks.All(d=>d.State.Paused),10,"Both videos paused");
            Assert(!await f.StartAutomation(),"Start is rejected while both videos are paused");
            await f.Command(0,"seek(0)");await f.Command(1,"seek(2)");await f.Command(0,"play()");
            await Wait(()=>!f.Decks[0].State.Paused&&f.Decks[1].State.Paused&&!f.Decks[1].State.Seeking,10,"Exactly one video plays and the other is cued");
            if(Program.LocalTest)
            {
                await f.Script(1,"document.body.classList.add('ad-showing')");
                Assert(!await f.StartAutomation(),"Start does not accept an advertisement as the next song");
                Assert(!f.Auto&&f.Decks[0].Gain==1,"Rejected Start leaves preparation untouched");
                await f.Script(1,"document.body.classList.remove('ad-showing')");
            }
            Assert(await f.StartAutomation(),"Explicit Start arms automation");
            if(Program.LocalTest)
            {
                await Wait(()=>f.Stage=="probing",10,"Next video is analysed only after Start");
                await Task.Delay(5200);
                Assert(f.Completed==0,"No arbitrary five-second transition");
                Assert(f.Decks[1].State.Volume==0&&f.Decks[1].State.Muted&&!f.Decks[0].State.Paused,"Analysis of next video is silent while current video continues");
                await Wait(()=>f.Stage=="idle"&&f.Decks[1].State.Paused&&f.Decks[1].AnalysedKey==f.Decks[1].Key,25,"Silent analysis restores paused cue");
                Assert(Math.Abs(f.Decks[1].State.Time-2)<.15,"Silent analysis restores exact user-selected starting time");
                var p=f.Decks[1].Profile!;
                Assert(Math.Abs(p.Bpm-120)<3&&p.BpmConfidence>=.4,"Real muted Chrome capture measures calibration tempo at 120 BPM");
            }
            await Wait(()=>f.Completed==1,160,"Automatic A to B transition without pressing transition-now");
            await Task.Delay(400);
            Assert(f.Auto&&f.Active==1,"Automation remains armed after first transition");
            if(Program.LocalTest)Assert(f.Decks[0].State.Time>=26,"Musical timing waits for sustained energy reduction, not an ordinary gap between beats");
            Assert(f.Decks[0].State.Paused&&f.Decks[0].State.Volume<.01,"Outgoing video is paused and silent");
            Assert(f.CueHistory.Count==1&&Math.Abs(f.CueHistory[0]-2)<.15,"Transition preserves the prepared cue");
            Assert(f.OverlapTicks>1,"Actual browser audio overlaps during the fade");
            if(Program.LocalTest)
            {
                var phase=f.CalibrationPhaseErrors.OrderBy(x=>x).ToArray();
                Assert(phase.Length>0&&phase[phase.Length/2]<35,"Measured calibration beat alignment is within 35 ms during overlap");
            }
            Assert(!f.Ready(0),"Consumed video does not automatically return");
            int epoch=f.Decks[0].Epoch;
            await f.Decks[0].Page!.Navigate(url+"&replacement=1");await f.Decks[0].Page!.Focus();
            await Wait(()=>f.Decks[0].Epoch>epoch&&f.Decks[0].State.Usable,150,"Replacement loads on inactive tab while automation remains armed");
            if(Program.LocalTest)
            {
                await f.Script(0,"document.body.classList.add('ad-showing')");await f.Command(0,"play()");
                await Wait(()=>f.Decks[0].State.Ad&&!f.Decks[0].State.Paused,10,"Advertisement may play during preparation of a replacement");
                await Task.Delay(1200);
                Assert(f.Auto&&f.Active==1&&f.Completed==1,"Advertisement never triggers an automatic switch");
                Assert(f.Decks[0].State.SampleSeconds<.2,"Advertisement audio is excluded from song analysis");
                await f.Command(0,"pause()");await Task.Delay(300);
                Assert(!f.Ready(0),"A paused advertisement is not a ready song");
                await f.Script(0,"document.body.classList.remove('ad-showing')");await f.Command(0,"play()");
                await Task.Delay(1200);
                Assert(f.Auto&&f.Completed==1,"Temporary simultaneous playback does not disarm or switch the mixer");
            }
            await f.Command(0,"pause()");await f.Command(0,"seek(3)");
            await Wait(()=>f.Completed==2,160,"Second automatic transition needs no new Start or transition-now press");
            await Task.Delay(400);
            Assert(f.Auto&&f.Active==0&&f.Decks[1].State.Paused&&f.Decks[1].State.Volume<.01,"A is now active and B is paused and silent");
            Assert(f.CueHistory.Count==2&&Math.Abs(f.CueHistory[1]-3)<.15,"Second prepared cue is preserved");
            await f.StopAutomation();
            await Task.Delay(350);
            Assert(!f.Auto&&!f.Decks[0].State.Paused&&f.Decks.All(d=>!d.State.Controlled),"Stop releases control without stopping the active song");
            if(Program.LocalTest)
            {
                string noiseUrl=url.Replace("watch.html?v=local-test","noise.html?v=noise");
                for(int i=0;i<2;i++)
                {
                    int n=i;await f.Decks[n].Page!.Navigate(noiseUrl);await f.Decks[n].Page!.Focus();
                    await Wait(()=>f.Decks[n].State.Id=="noise"&&f.Decks[n].State.Usable,20,"No-beat fixture loaded "+n);
                    await f.Command(n,"pause()");
                }
                await f.Command(0,"seek(8)");await f.Command(1,"seek(1)");await f.Command(0,"play()");
                await Wait(()=>!f.Decks[0].State.Paused&&f.Decks[1].State.Paused&&!f.Decks[1].State.Seeking,10,"No-beat pair prepared");
                Assert(await f.StartAutomation(),"Start works without a tempo estimate");
                await Wait(()=>f.Completed==3,15,"Automatic ending transition works without rhythm data and without transition-now");
                int endedDeck=f.Active,lateDeck=1-f.Active;
                await f.Command(endedDeck,"seek(11.9)");
                await Wait(()=>f.Decks[endedDeck].State.Ended,10,"Current video can finish while the next one is still being prepared");
                int oldEpoch=f.Decks[lateDeck].Epoch;
                await f.Decks[lateDeck].Page!.Navigate(noiseUrl+"&late=1");await f.Decks[lateDeck].Page!.Focus();
                await Wait(()=>f.Decks[lateDeck].Epoch>oldEpoch&&f.Decks[lateDeck].State.Usable,15,"Late replacement becomes ready after the previous video ended");
                await Wait(()=>f.Completed==4,15,"Late ready video starts automatically without pressing Start again");
                Assert(f.Auto&&f.Active==lateDeck,"Automation stays armed even after a preparation gap");
                await f.StopAutomation();
                string limitUrl=url.Replace("watch.html?v=local-test","limit.html?v=limit");
                for(int i=0;i<2;i++)
                {
                    int n=i;await f.Decks[n].Page!.Navigate(limitUrl);await f.Decks[n].Page!.Focus();
                    await Wait(()=>f.Decks[n].State.Id=="limit"&&f.Decks[n].State.Usable,20,"Long deadline fixture loaded "+n);
                    await f.Command(n,"pause()");
                }
                await f.Command(0,"seek(145)");await f.Command(1,"seek(2)");await f.Command(0,"play()");
                await Wait(()=>!f.Decks[0].State.Paused&&f.Decks[1].State.Paused&&!f.Decks[1].State.Seeking,10,"Deadline pair prepared");
                Assert(await f.StartAutomation(),"Start arms the 2:30 deadline");
                await Task.Delay(1500);
                Assert(f.Completed==4&&f.Stage=="idle"&&f.Decks[1].State.Paused,"No forced transition before 2:30 and no new analysis near the deadline");
                await Wait(()=>f.CueHistory.Count==5,8,"2:30 initiates automatic transition without a rhythm estimate");
                Assert(f.Decks[0].State.Time>=150&&f.Decks[0].State.Time<151,"Deadline fires at media position 2:30 within one second");
                await Wait(()=>f.Completed==5,8,"Deadline transition completes automatically");
                Assert(Math.Abs(f.CueHistory[4]-2)<.15,"Deadline preserves incoming cue");
                int dueActive=f.Active,adNext=1-f.Active;
                await f.Decks[adNext].Page!.Navigate(limitUrl+"&ad-next=1");await f.Decks[adNext].Page!.Focus();
                await Wait(()=>f.Decks[adNext].State.Usable,10,"Replacement prepared for overdue ad guard");
                await f.Script(adNext,"document.body.classList.add('ad-showing')");
                await f.Command(dueActive,"seek(151)");await Task.Delay(1600);
                Assert(f.Auto&&f.Completed==5&&f.Stage=="idle","Deadline does not mix into an advertisement or disable automation");
                await f.Script(adNext,"document.body.classList.remove('ad-showing')");
                await Wait(()=>f.Completed==6,12,"Overdue transition happens as soon as actual paused content becomes ready");
            }
            passed=true;
        }
        catch(Exception e){error=e.ToString();}
        finally
        {
            try{await f.StopAutomation();}catch{}
            for(int i=0;i<2;i++)try
            {
                await f.Command(i,"pause()");
                if(!interactive)
                {
                    await f.Decks[i].Page!.Screenshot(Path.Combine(Program.TestPath,$"page-{i}.png"));
                    File.WriteAllText(Path.Combine(Program.TestPath,$"page-{i}.json"),await f.Script(i,"JSON.stringify({url:location.href,media:window.__twoTabDJ?.state()})"));
                }
            }catch{}
            File.WriteAllText(Path.Combine(Program.TestPath,"result.json"),JsonSerializer.Serialize(new{result=passed?"PASS":"FAIL",scope=Program.LocalTest?"LOCAL WINDOWS CONTROLLER":"REAL YOUTUBE",error,checks,completed=f.Completed,calibrationPhaseErrorsMs=f.CalibrationPhaseErrors,os=Environment.OSVersion.ToString(),runtime=f.Host?.Version},new JsonSerializerOptions{WriteIndented=true}));
            File.WriteAllText(Path.Combine(Program.TestPath,"transition-evidence.json"),JsonSerializer.Serialize(f.Evidence));
            server?.Dispose();
        }
        f.VerificationError=error;f.VerificationChecks=checks.Count;
        if(!interactive){if(f.Host!=null)await f.Host.DisposeAsync();Environment.Exit(passed?0:1);}
        return passed;
    }
    internal static void CreateNoise(string path,int seconds=12)
    {
        const int sr=44100;int count=sr*seconds;using var w=new BinaryWriter(File.Create(path));
        w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));w.Write(36+count*2);w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
        w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(sr);w.Write(sr*2);w.Write((short)2);w.Write((short)16);w.Write(System.Text.Encoding.ASCII.GetBytes("data"));w.Write(count*2);
        var r=new Random(18);for(int i=0;i<count;i++)w.Write((short)r.Next(-1500,1501));
    }
    internal static void CreateCalibration(string path)
    {
        const int sr=44100,count=sr*48;
        using var w=new BinaryWriter(File.Create(path));
        w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));w.Write(36+count*2);w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
        w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(sr);w.Write(sr*2);w.Write((short)2);w.Write((short)16);w.Write(System.Text.Encoding.ASCII.GetBytes("data"));w.Write(count*2);
        var random=new Random(51);
        for(int i=0;i<count;i++)
        {
            double t=(double)i/sr,q=t%.5;
            double click=q<.055?.4*Math.Exp(-q*65)*Math.Sin(t*2*Math.PI*1000):0;
            double envelope=t<26?1:.12;
            double x=click*envelope+(random.NextDouble()-.5)*.004;
            w.Write((short)(x*32767));
        }
    }
}
