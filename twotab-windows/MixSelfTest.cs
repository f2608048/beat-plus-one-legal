using System.Text.Json;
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
            Pulse(Path.Combine(dir,"bass.wav"),120,90,false);Pulse(Path.Combine(dir,"fast.wav"),150,90,false);Pulse(Path.Combine(dir,"dense.wav"),120,1000,true);
            SelfTest.CreateNoise(Path.Combine(dir,"noise.wav"),60);
            foreach(var name in new[]{"bass","fast","dense","noise"})File.WriteAllText(Path.Combine(dir,name+".html"),$"<!doctype html><title>Local {name} calibration</title><video preload='auto' controls src='{name}.wav'></video>");
            server=new TestServer(dir);string origin=server.Url[..server.Url.IndexOf("watch.html")];
            foreach(var scenario in new[]{("bass","bass","bass"),("dense","dense","filter"),("bass","fast","echo")})
            {
                await f.StopAutomation();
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
            }
            await f.StopAutomation();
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
