using System.Text.Json;
using System.Drawing.Imaging;
namespace TwoTabDJ;
static class StudioSelfTest
{
    public static async Task Run(DjForm ui)
    {
        var f=ui.Engine;var checks=new List<string>();string error="";TestServer? server=null;
        void Check(bool yes,string text){if(!yes)throw new Exception(text);checks.Add(text);}
        async Task Wait(Func<bool> test,string text,int seconds=12){long end=MainForm.Now+seconds*1000;while(MainForm.Now<end){if(test()){checks.Add(text);return;}await Task.Delay(100);}throw new Exception("Timeout: "+text);}
        try
        {
            var on=MidiEvent.Decode(0x7F3C92)!;Check(on.Channel==2&&on.Kind==0x90&&on.Number==60&&on.Value==127,"MIDI decodes note, value and channel from native packed message");
            Check(MidiEvent.Decode(0x003C82)!.Value==0&&MidiEvent.Decode(0x003C92)!.Value==0,"Note-off and zero-velocity note-on are releases");
            Check(MidiEvent.Decode(0xF8)==null,"MIDI realtime clock cannot trigger mapped transport");
            var map=new MidiMapping();map.Bind("controller",on,"A.Play");Check(map.Resolve("controller",on)==null,"Learning a held pad does not also play the deck");
            var off=on with{Value=0};Check(map.Resolve("controller",off)==null&&map.Resolve("controller",on)=="A.Play"&&map.Resolve("controller",on)==null,"One transport command per physical rising edge");
            var cc=new MidiEvent(0,0xB0,7,0);map.Bind("controller",cc,"Cross");Check(map.Resolve("controller",cc)=="Cross"&&map.Resolve("other",cc)==null,"Continuous CC accepts zero and mapping is device-specific");
            string maps=Path.Combine(Program.TestPath,"map-test.json");map.Save(maps);Check(MidiMapping.Load(maps).Bindings.Count==2,"MIDI mappings survive save and reload");
            Check(MidiInput.Devices()!=null,"Native Windows MIDI device enumeration completes");
            string numeric=Path.Combine(Program.TestPath,"aligned.wav");
            using(var w=new MixWaveWriter(numeric,1000))
            {
                byte[] pcm=new byte[4800*4];for(int i=0;i<4800;i++){BitConverter.GetBytes((short)8192).CopyTo(pcm,i*4);BitConverter.GetBytes((short)-4096).CopyTo(pcm,i*4+2);}
                w.Add(1000,48000,pcm);w.Add(1000,48000,pcm);w.FlushTo(1100);Check(w.WrittenFrames==4800&&w.ClippedSamples==0,"Timestamp alignment sums both deck packets without clipping");
            }
            var data=File.ReadAllBytes(numeric);Check(data.Length==44+4800*4&&BitConverter.ToInt16(data,44)>16370&&BitConverter.ToInt16(data,46)<-8180,"WAV stereo payload contains actual summed left and right samples");
            Check(BitConverter.ToInt32(data,40)==data.Length-44&&System.Text.Encoding.ASCII.GetString(data,0,4)=="RIFF","WAV lengths finalized for standard players");
            var dir=Path.Combine(Program.TestPath,"fixtures");Directory.CreateDirectory(dir);SelfTest.CreateNoise(Path.Combine(dir,"noise.wav"),60);File.WriteAllText(Path.Combine(dir,"watch.html"),"<!doctype html><title>Studio nonmusical calibration</title><video controls preload='auto' src='noise.wav'></video>");server=new(dir);
            for(int i=0;i<2;i++){int n=i;await f.Decks[i].Page!.Navigate(server.Url+(i==0?"":"&deck=b"));await f.Decks[i].Page!.Focus();await Wait(()=>f.Decks[n].State.Usable,"Loaded local stereo-routing calibration "+i);}
            await ui.ExecuteMidi("A.Play",127);await Wait(()=>!f.Decks[0].State.Paused,"Mapped MIDI action starts real browser transport");
            await ui.ExecuteMidi("A.Play",127);await Wait(()=>f.Decks[0].State.Paused,"Mapped MIDI action pauses real browser transport");
            await ui.ExecuteMidi("Cross",0);await Wait(()=>f.Decks[0].State.Volume>.99&&f.Decks[1].State.Volume<.001,"MIDI CC reaches actual equal-power crossfader endpoint");
            await f.Command(0,"play()");await f.Command(1,"play()");await Wait(()=>f.Decks.All(d=>d.State.Analysis&&d.State.Rms>0),"Both local sources have real capture audio");
            string forbidden=await f.Script(0,"(()=>{try{window.__twoTabDJ.studio.configure('','',true,.3);return false}catch{return true}})()");Check(forbidden=="true","Cue monitoring rejects the master/default speaker destination");
            await f.Command(0,"studio.configure('','',false,.3)");await Task.Delay(500);Check((await f.Script(0,"window.__twoTabDJ.studio.status().error"))=="\"\"","Default master output routes successfully in actual Chrome");
            ui.ShowStudio();await Task.Delay(700);var panel=Application.OpenForms.OfType<StudioForm>().Single();Check(panel.Visible&&!f.Auto&&f.Host!.Pages.Length==2,"Audio/MIDI panel preserves exactly two tabs and explicit Auto start");
            using(var bmp=new Bitmap(panel.Width,panel.Height)){panel.DrawToBitmap(bmp,new Rectangle(Point.Empty,panel.Size));bmp.Save(Path.Combine(Program.TestPath,"studio.png"),ImageFormat.Png);}
            panel.Close();Check(!panel.IsDisposed&&!panel.Visible,"Closing studio panel hides it while session continues");
            await ui.SetCrossfader(0);await ui.PerformanceFx(0,.2,.1);await Wait(()=>f.Decks[0].State.FxActive,"Recorder fixture includes actual processed FX output");
            string path=Path.Combine(Program.TestPath,"live-master.wav");await ui.Recorder.Start(path);await Task.Delay(3300);
            await f.SetGain(0,0);await f.SetGain(1,0);await Task.Delay(3300);
            await f.SetGain(1,.7);await Task.Delay(3300);await ui.Recorder.Stop();
            Check(File.Exists(path)&&!ui.Recorder.Active,"Explicit recording writes and closes a real WAV file");
            var recorded=File.ReadAllBytes(path);double Energy(double from,double to){int a=44+(int)(from*48000)*4,b=Math.Min(recorded.Length,44+(int)(to*48000)*4);double sum=0;for(int k=a;k+3<b;k+=4){double x=BitConverter.ToInt16(recorded,k)/32768d;sum+=x*x;}return Math.Sqrt(sum/Math.Max(1,(b-a)/4));}
            double first=Energy(1,2.5),silence=Energy(4.5,5.8),second=Energy(7.8,9);
            File.WriteAllText(Path.Combine(Program.TestPath,"record-levels.json"),JsonSerializer.Serialize(new{first,silence,second,size=recorded.Length}));
            Check(first>.00001&&second>.00001,"Recorded mix contains processed A and direct B audio at different times");
            Check(silence<Math.Min(first,second)*.03,"Recorded master excludes muted channels even while media continues playing");
            Check(recorded.Length>48000*4*8&&BitConverter.ToInt32(recorded,40)==recorded.Length-44,"Live recording has expected duration and a finalized playable header");
            Check((await f.Script(0,"window.__twoTabDJ.studio.status().recording"))=="false"&&(await f.Script(1,"window.__twoTabDJ.studio.status().recording"))=="false","Stop disables capture recording in both browser decks");
            using(var summary=JsonDocument.Parse(File.ReadAllText(path+".json")))Check(summary.RootElement.GetProperty("droppedPackets").GetInt32()==0&&summary.RootElement.GetProperty("lateFrames").GetInt64()==0,"Real recording completes without reported queue loss or late packets");
            await ui.ResetFx(0);await f.Command(1,"pause()");await ui.SetCrossfader(0);await Wait(()=>f.CanArm(out _),"Prepared pair remains eligible for Auto after audio and MIDI use");
            Check(await f.StartAutomation(),"Explicit POČNI still arms after studio operations");await ui.ExecuteMidi("A.Tempo",64);Check(!f.Auto,"MIDI manual takeover safely disarms Auto");
        }
        catch(Exception ex){error=ex.ToString();}
        finally
        {
            try{await ui.Recorder.Stop();}catch{}
            File.WriteAllText(Path.Combine(Program.TestPath,"studio-result.json"),JsonSerializer.Serialize(new{result=error.Length==0?"PASS":"FAIL",error,checks,scope="Actual Windows/Chrome with local nonmusical signals. MIDI packet/mapping/dispatch and enumeration tested; physical controller and separate headphone hardware not present. No YouTube music or sign-in test."},new JsonSerializerOptions{WriteIndented=true}));
            try{await f.Shutdown();}catch{}server?.Dispose();Environment.Exit(error.Length==0?0:1);
        }
    }
}
