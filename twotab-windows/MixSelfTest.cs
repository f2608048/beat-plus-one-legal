using System.Text.Json;
using System.Drawing.Imaging;
namespace TwoTabDJ;
static class MixSelfTest
{
    public static async Task Run(MainForm f)
    {
        var checks=new List<string>();string error="";TestServer? server=null;
        void Check(bool ok,string name){if(!ok)throw new Exception(name);checks.Add(name);}
        async Task Wait(Func<bool> condition,string name,int seconds=15){long end=MainForm.Now+seconds*1000;while(MainForm.Now<end){if(condition()){checks.Add(name);return;}await Task.Delay(80);}throw new Exception("Timeout: "+name);}
        try
        {
            checks.AddRange(PlannerTests.Run());
            var dir=Path.Combine(Program.TestPath,"fixtures");Directory.CreateDirectory(dir);
            Pulse(Path.Combine(dir,"bass.wav"),120,90,false);Pulse(Path.Combine(dir,"fast.wav"),150,90,false);Pulse(Path.Combine(dir,"rise.wav"),123,90,false);Pulse(Path.Combine(dir,"dense.wav"),120,1000,true);
            SelfTest.CreateNoise(Path.Combine(dir,"noise.wav"),60);
            foreach(var name in new[]{"bass","fast","rise","dense","noise"})File.WriteAllText(Path.Combine(dir,name+".html"),$"<!doctype html><title>Local {name} calibration</title><video preload='auto' controls src='{name}.wav'></video>");
            server=new TestServer(dir);string origin=server.Url[..server.Url.IndexOf("watch.html")];
            // Verify the actual displayed plan survives polling and is executed at its marked entry.
            for(int i=0;i<2;i++){int n=i;string name=i==0?"bass":"fast";await f.Decks[i].Page!.Navigate(origin+name+".html?v="+name+"&schedule=1");await f.Decks[i].Page!.Focus();await Wait(()=>f.Decks[n].State.Id==name&&f.Decks[n].State.Usable,"Countdown fixture ready "+i);await f.Command(i,"play()");}
            await Wait(()=>f.Decks.All(d=>d.State.SampleSeconds>=12&&d.State.BeatConfidence>=.4),"Both countdown fixtures measured",20);
            await f.Command(1,"pause()");await f.Command(1,"seek(2.17)");await Wait(()=>f.CanArm(out _),"Countdown pair prepared");
            Check(await f.StartAutomation(),"Countdown requires explicit Start");
            await Wait(()=>f.Scheduled!=null&&f.SecondsToTransition>4,"Visible future plan and countdown created");
            var marked=f.Scheduled!;double count=f.SecondsToTransition!.Value;
            Check(marked.Entry>=2.17&&marked.Entry<2.8&&marked.Mix.Kind=="echo","Actual measured incoming grid and echo plan selected");
            await Task.Delay(1500);
            Check(f.Scheduled!.Exit==marked.Exit&&f.Scheduled.Entry==marked.Entry&&f.SecondsToTransition<count-.5,"Repeated polls retain marked points while countdown decreases");
            using(var shot=new Bitmap(f.Width,f.Height)){f.DrawToBitmap(shot,new Rectangle(Point.Empty,f.Size));shot.Save(Path.Combine(Program.TestPath,"scheduled-transition.png"),ImageFormat.Png);}
            await f.Command(0,"seek("+(marked.Exit-.7).ToString(System.Globalization.CultureInfo.InvariantCulture)+")");
            int countBefore=f.Completed;await Wait(()=>f.Completed==countBefore+1,"Marked transition executes automatically after media seeks to its exit",20);
            Check(Math.Abs(f.CueHistory.Last()-marked.Entry)<.1,"Executed incoming cue matches the displayed marker");
            Check(f.Scheduled==null&&f.SecondsToTransition==null,"Completed transition clears old countdown and markers");
            foreach(var scenario in new[]{("bass","bass","bass"),("dense","dense","filter"),("bass","fast","echo"),("bass","rise","bass")})
            {
                await f.StopAutomation();f.Queue.Rise=scenario.Item2=="rise";
                for(int i=0;i<2;i++){int n=i;string name=i==0?scenario.Item1:scenario.Item2;await f.Decks[i].Page!.Navigate(origin+name+".html?v="+name);await f.Decks[i].Page!.Focus();await Wait(()=>f.Decks[n].State.Id==name&&f.Decks[n].State.Usable,"Scene ready "+name+" "+n);await f.Command(i,"pause()");await f.Command(i,$"seek({(i==0?40:0)})");}
                await Wait(()=>f.Decks.All(d=>!d.State.Seeking),"Scenario cues settled");
                await f.Command(0,"play()");await f.Command(1,"play()");
                await Wait(()=>f.Decks.All(d=>d.State.SampleSeconds>=12&&d.State.BpmConfidence>=.4&&d.State.TempoStability>.65),"Live spectral/tempo measurements available for "+scenario.Item3,20);
                await f.Command(1,"pause()");await f.Command(1,"seek(2)");
                await Wait(()=>f.CanArm(out _),"Valid plan enables Start for "+scenario.Item3);
                var selected=TransitionPlanner.Choose(f.Decks[0].State,f.Decks[1].State);
                Check(selected.Kind==scenario.Item3,"Actual calibration features choose "+scenario.Item3+" (observed "+selected.Kind+")");
                int before=f.Completed;Check(await f.StartAutomation(),"Start accepts valid measured pair "+scenario.Item3);
                await Wait(()=>f.Stage=="fading","Automatic ending starts "+scenario.Item3+" without transition-now",20);
                await Wait(()=>f.Decks.All(d=>d.State.FxActive),"Both real audio graphs active during "+scenario.Item3,5);
                await Task.Delay(300);
                Check(f.Plan?.Kind==scenario.Item3,"Executed strategy matches selected "+scenario.Item3);
                if(scenario.Item3=="bass")Check((await f.Script(1,"window.__twoTabDJ.state().eq.low"))!="0","Incoming bass is actually attenuated");
                if(scenario.Item3=="filter")Check((await f.Script(0,"window.__twoTabDJ.state().eq.filter"))!="0","Outgoing filter actually changes");
                if(scenario.Item3=="echo")Check(f.Decks[0].State.EchoWet>0,"Echo amount reaches the real audio graph");
                await Wait(()=>f.Completed==before+1,"Automatic "+scenario.Item3+" transition completes",15);
                await Wait(()=>f.Decks.All(d=>!d.State.FxActive),"Transition effects are removed after "+scenario.Item3);
                Check(f.Auto&&f.Active==1&&f.Decks[0].State.Paused,"Auto stays armed after "+scenario.Item3);
                if(scenario.Item2=="rise")
                {
                    double initial=f.Decks[1].State.Rate;await Task.Delay(9000);
                    Check(initial<1&&f.Decks[1].State.Rate>initial+.005&&f.Decks[1].State.Rate<=1.001,"Energy mode gradually restores the higher native tempo after beat-matched handover");
                    Check((await f.Script(1,"document.querySelector('video').preservesPitch"))=="true","Gentle tempo rise preserves pitch rather than shifting the song key");
                }
            }
            await f.StopAutomation();f.Queue.Rise=false;
            for(int i=0;i<2;i++){int n=i;await f.Decks[i].Page!.Navigate(origin+"bass.html?v=bass&bridge=1");await f.Decks[i].Page!.Focus();await Wait(()=>f.Decks[n].State.Id=="bass"&&f.Decks[n].State.Usable,"Bridge fixture ready "+i);await f.Command(i,$"seek({(i==0?40:0)})");await f.Command(i,"play()");}
            await Wait(()=>f.Decks.All(d=>d.State.SampleSeconds>=12&&d.State.BpmConfidence>.55&&d.State.TempoStability>.7),"Sparse bass rhythm measured for emergency bridge",20);
            await f.Command(1,"pause()");await f.Command(1,"seek(2)");await Wait(()=>f.CanArm(out _),"Bridge pair ready to arm");Check(await f.StartAutomation(),"Bridge automation explicitly armed");
            await f.Command(1,"play()");await Wait(()=>f.Decks[0].State.LoopEnabled,"Sparse outgoing tail loops while next deck is being prepared",12);
            int loopCount=f.Decks[0].State.LoopCycles;await Wait(()=>f.Decks[0].State.LoopCycles>loopCount,"Emergency bridge executes an actual browser loop",5);
            int bridgeCompleted=f.Completed;await f.Command(1,"pause()");await f.Command(1,"seek(2)");
            await Wait(()=>f.Completed==bridgeCompleted+1,"Bridge switches automatically when next actual content is paused",15);
            Check(!f.Decks[0].State.LoopEnabled&&f.Auto,"Bridge loop is removed and automation remains armed");
            await f.StopAutomation();
            await f.Decks[0].Page!.Navigate(origin+"noise.html?v=noise");await f.Decks[0].Page!.Focus();await Wait(()=>f.Decks[0].State.Id=="noise"&&f.Decks[0].State.Usable,"Noise fixture ready for effect tails");
            await f.Command(0,"play()");await f.Command(0,"mixFx(0,0,0,0,0.4,0,0.25,1,true)");
            await Wait(()=>f.Decks[0].State.FxActive&&f.Decks[0].State.FxRms>.001,"Echo graph receives actual signal");await Task.Delay(900);
            await f.Command(0,"pause()");await Task.Delay(120);
            Check((await f.Script(0,"document.querySelector('video').paused"))=="true"&&double.Parse(await f.Script(0,"window.__twoTabDJ.state().fxRms"),System.Globalization.CultureInfo.InvariantCulture)>.0001,"Echo tail remains audible after source pauses");
            await f.Command(0,"mixFx(0,0,0,0,0,0,0.5,1,false)");await Wait(()=>!f.Decks[0].State.FxActive&&f.Decks[0].State.EchoWet==0,"Effect cancellation clears feedback and output");
            await f.Command(0,"play()");await f.Command(0,"mixFx(0,0,0,0,0,0.3,0.5,1,true)");await Wait(()=>f.Decks[0].State.FxActive&&f.Decks[0].State.FxRms>.001,"Reverb graph receives signal");await Task.Delay(900);
            await f.Command(0,"pause()");await Task.Delay(120);Check((await f.Script(0,"document.querySelector('video').paused"))=="true"&&double.Parse(await f.Script(0,"window.__twoTabDJ.state().fxRms"),System.Globalization.CultureInfo.InvariantCulture)>.00001,"Convolution reverb produces a measurable tail");
            await f.Command(0,"release()");await Wait(()=>!f.Decks[0].State.FxActive&&f.Decks[0].State.ReverbWet==0,"Release clears all effect state");
            // Queue transport is verified on local nonmusical pages, not fetched YouTube songs.
            f.Queue.Tracks.Clear();
            for(int i=1;i<=4;i++)f.Queue.Tracks.Add(new(){Id="localq0000"+i,Url=origin+"bass.html?v=localq0000"+i,Title="Queue calibration "+i});
            await f.PrepareQueue();await Wait(()=>f.Queue.Tracks.Take(2).All(t=>t.Status=="SPREMNO")&&f.Decks.All(d=>d.State.Paused),"Queue prepares two real pages without arming playback",20);
            Check(!f.Auto&&f.Queue.Tracks.All(t=>!t.Played),"Preparation does not mark silent previews as played");
            await f.Command(0,"play()");await Wait(()=>f.CanArm(out _),"Prepared first queued track can be played normally");
            Check(await f.StartAutomation(),"Explicit Start arms queued autopilot");int queueBefore=f.Completed;
            await f.Command(0,"seek(54)");await Wait(()=>f.Completed==queueBefore+1,"Queued pair overlaps and hands over automatically",20);
            await Wait(()=>f.Decks[0].State.Id=="localq00003"&&f.Decks[0].State.Paused&&f.Queue.Tracks[2].Status=="SPREMNO","Freed tab automatically prepares third queue item",20);
            Check(f.Queue.Tracks[0].Played&&f.Queue.Tracks[1].Played&&!f.Queue.Tracks[2].Played,"Played and unplayed statuses follow actual transport");
            await f.StopAutomation();string untouched=f.Decks[0].State.Id;await Task.Delay(700);
            Check(!f.Auto&&f.Decks[0].State.Id==untouched,"Manual mode leaves queue history intact and performs no navigation");
            await f.Command(1,"pause()");await f.Command(0,"release()");await f.Command(0,"play()");await Wait(()=>f.CanArm(out _),"Manual handover leaves a resumable pair");
            Check(await f.StartAutomation(),"One explicit resume uses the actually playing deck");
            await Wait(()=>f.Decks[1].State.Id=="localq00004"&&f.Decks[1].State.Paused,"Resume prepares next unplayed item instead of replaying the previous song",20);
            Check(f.Active==0&&f.Auto,"Autopilot resumes on the deck selected manually");
            await f.StopAutomation();
        }
        catch(Exception ex){error=ex.ToString();}
        finally
        {
            File.WriteAllText(Path.Combine(Program.TestPath,"mix-result.json"),JsonSerializer.Serialize(new{result=error.Length==0?"PASS":"FAIL",error,checks,plans=f.AppliedPlans,decks=f.Decks.Select(d=>d.State),scope="Local nonmusical calibration through real Chrome and native automatic controller"},new JsonSerializerOptions{WriteIndented=true}));
            try{await f.Shutdown();}catch{}server?.Dispose();Environment.Exit(error.Length==0?0:1);
        }
    }
    static void Pulse(string path,int bpm,double frequency,bool dense)
    {
        const int sr=44100,count=sr*60;using var w=new BinaryWriter(File.Create(path));
        w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));w.Write(36+count*2);w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(sr);w.Write(sr*2);w.Write((short)2);w.Write((short)16);w.Write(System.Text.Encoding.ASCII.GetBytes("data"));w.Write(count*2);
        for(int i=0;i<count;i++){double t=(double)i/sr,q=t%(60d/bpm);double envelope=(dense?.04:0)+(q<.075?(dense?.12:.4)*Math.Exp(-q*45):0);w.Write((short)(envelope*Math.Sin(2*Math.PI*frequency*t)*32767));}
    }
}

