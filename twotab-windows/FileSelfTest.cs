using System.Text.Json;
using System.Drawing.Imaging;
namespace TwoTabDJ;
static class FileSelfTest
{
    public static async Task Run(DjForm ui)
    {
        var f=ui.Engine;var checks=new List<string>();string error="";
        void Check(bool yes,string text){if(!yes)throw new Exception(text);checks.Add(text);}
        async Task Wait(Func<bool> test,string text,int seconds=20){long end=MainForm.Now+seconds*1000;while(MainForm.Now<end){if(test()){checks.Add(text);return;}await Task.Delay(120);}throw new Exception("Timeout: "+text);}
        try
        {
            string path=Path.Combine(Program.TestPath,"pulse.wav");SelfTest.CreateCalibration(path);await ui.OpenFile(0,path);
            await Wait(()=>f.Decks[0].State.Id==ui.LocalId(0)&&f.Decks[0].State.Local&&f.Decks[0].State.Usable,"Authorized local WAV opens in the existing A tab");
            Check(f.Host!.Pages.Length==2&&!f.Auto,"Local loading preserves two decks and preparation mode");
            await ui.AnalyzeFile(0);await Wait(()=>f.Decks[0].State.FullProgress>=1&&f.Decks[0].State.FullDuration>40,"Full-file analysis reaches the end of the real decoded file",80);
            Check(f.Decks[0].State.Paused&&f.Decks[0].State.Time<.1,"Whole-file analysis never starts or seeks playback");
            Check(Math.Abs(f.Decks[0].State.FullBpm-120)<3&&f.Decks[0].State.FullWave.Length>500,"Whole-file overview and measured 120 BPM cover the calibration file");
            Check(TrackProfiles.Complete(f.Decks[0].State)&&f.Decks[0].State.FullWindows.Length>8,"Whole-file segment measurements reach the native planning engine");
            await ui.TogglePlay(0);await Wait(()=>f.Decks[0].State.Analysis&&f.Decks[0].State.Time>1,"Local file participates in existing live capture/analysis");
            await ui.Seek(0,8);await Task.Delay(300);await ui.BeginScratch(0);await Wait(()=>f.Decks[0].State.Scratching,"Scratch creates a real AudioWorklet playback path");
            double at=f.Decks[0].State.ScratchAt;await ui.ScratchRate(0,-1);await Wait(()=>f.Decks[0].State.ScratchAt<at-.4,"Negative scratch rate moves the actual PCM playhead backwards");
            await Wait(()=>f.Decks[0].State.OutputPeak>.00001,"Scratch reverse path produces measurable processed audio");
            double reverse=f.Decks[0].State.ScratchAt;await ui.ScratchRate(0,1);await Wait(()=>f.Decks[0].State.ScratchAt>reverse+.4,"Positive scratch rate moves PCM playhead forwards");
            await ui.EndScratch(0);await Wait(()=>!f.Decks[0].State.Scratching&&!f.Decks[0].State.Paused,"Scratch release resumes ordinary playback from the new position");
            await ui.PitchLocal(0,1);await Wait(()=>!f.Decks[0].State.RemixBusy&&f.Decks[0].State.PitchSemitones==1&&f.Decks[0].State.RemixKind=="pitch","Local pitch processing creates a real +1 semitone variant",90);
            Check(f.Decks[0].State.RemixError==""&&Math.Abs(f.Decks[0].State.Duration-48)<.1&&f.Decks[0].State.Paused,"Pitch render preserves duration and never starts playback");
            await ui.AnalyzeFile(0);await Wait(()=>TrackProfiles.Complete(f.Decks[0].State)&&f.Decks[0].State.RemixKind=="pitch","Complete analysis follows the actual processed source",80);
            Check(Math.Abs(f.Decks[0].State.FullBpm-120)<3,"Pitch change preserves the measured pulse tempo");
            await f.Command(0,"play()");await Wait(()=>!f.Decks[0].State.Paused&&f.Decks[0].State.Rms>.0001,"Rendered pitch variant plays through the normal deck");
            await ui.RestoreLocal(0);await Wait(()=>f.Decks[0].State.RemixKind=="original"&&f.Decks[0].State.Usable,"Original remains available after pitch processing");
            await ui.Seek(0,2);await Wait(()=>Math.Abs(f.Decks[0].State.Time-2)<.1,"Source cue ready for roll");await ui.AnalyzeFile(0);await Wait(()=>f.Decks[0].State.FullProgress>=1,"Original analysis available for beat roll");
            await ui.RollLocal(0);await Wait(()=>f.Decks[0].State.RemixKind=="roll"&&!f.Decks[0].State.RemixBusy,"Four-beat variation is assembled from authorized local PCM");
            Check(Math.Abs(f.Decks[0].State.Duration-2)<.1&&f.Decks[0].State.Paused,"Beat roll has the measured four-beat duration and awaits explicit playback");
            await ui.RestoreLocal(0);await Wait(()=>f.Decks[0].State.RemixKind=="original"&&Math.Abs(f.Decks[0].State.Time-2)<.2,"Restoring original after roll returns to its original source cue");
            await f.Script(0,"""
                window.__pitchResult=null;(async()=>{try{const results=[];for(const shift of [-1,1]){const sr=48000,input=new AudioBuffer({length:sr*4,sampleRate:sr,numberOfChannels:2});for(let c=0;c<2;c++){const a=input.getChannelData(c);for(let i=0;i<a.length;i++)a[i]=.1*Math.sin(2*Math.PI*1000*i/sr);}const b=await TwoTabPitch.processOffline({input,processorUrl:window.localAudio.base+'vendor/soundtouch-processor.js',pitchSemitones:shift,playbackRate:1,stretchParameters:{quickSeek:false,overlapMs:12}});const x=b.getChannelData(0);let crossings=0,peak=0;for(let i=0;i<x.length;i++){if(!Number.isFinite(x[i]))throw Error('Nonfinite PCM');peak=Math.max(peak,Math.abs(x[i]));if(i>sr&&i<sr*3&&x[i-1]<=0&&x[i]>0)crossings++;}const hz=crossings/2,expected=1000*Math.pow(2,shift/12);if(Math.abs(hz-expected)>4||b.length!==input.length||peak>.2||peak<.01)throw Error('Pitch/duration/level verification failed '+JSON.stringify({hz,expected,peak,length:b.length}));results.push({shift,hz,expected,peak,length:b.length});}window.__pitchResult={ok:true,results};}catch(e){window.__pitchResult={ok:false,error:e.message};}})();
                """);
            string pitchResult="null";long pitchUntil=MainForm.Now+30000;while(MainForm.Now<pitchUntil&&(pitchResult=await f.Script(0,"window.__pitchResult"))=="null")await Task.Delay(150);
            File.WriteAllText(Path.Combine(Program.TestPath,"pitch-result.json"),pitchResult);
            using(var result=JsonDocument.Parse(pitchResult))Check(result.RootElement.GetProperty("ok").GetBoolean(),"Actual offline audio worklet shifts both directions by one semitone without changing frame length or clipping isolated test tones");
            var fixtures=Path.Combine(AppContext.BaseDirectory,"formats");
            foreach(string file in Directory.GetFiles(fixtures).Where(p=>new[]{".mp3",".flac",".m4a",".aac",".ogg",".opus",".webm",".mp4"}.Contains(Path.GetExtension(p))))
            {
                await ui.OpenFile(1,file);await Wait(()=>f.Decks[1].State.Id==ui.LocalId(1)&&f.Decks[1].State.Local&&f.Decks[1].State.Usable,"Format opens: "+Path.GetExtension(file));await ui.TogglePlay(1);await Wait(()=>!f.Decks[1].State.Paused&&f.Decks[1].State.Time>.2,"Format plays: "+Path.GetExtension(file));await f.Command(1,"pause()");
            }
            string speech=Path.Combine(fixtures,"voice-mixture.wav");await ui.OpenFile(1,speech);await Wait(()=>f.Decks[1].State.Id==ui.LocalId(1)&&f.Decks[1].State.Local&&f.Decks[1].State.Usable,"Local speech/noise mixture prepared for real model inference");
            await ui.SeparateFile(1);Check(ui.Stems[1].ResultFolder!=null,"Bundled Spleeter inference completes without user-installed Python or a network download");
            string folder=ui.Stems[1].ResultFolder!;using(var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(folder,"separation.json")))){Check(doc.RootElement.GetProperty("stems").GetArrayLength()==2,"Neural model returns two finite stereo stems");File.Copy(Path.Combine(folder,"separation.json"),Path.Combine(Program.TestPath,"model-result.json"));}
            byte[] vocals=File.ReadAllBytes(Path.Combine(folder,"vocals.wav")),instrumental=File.ReadAllBytes(Path.Combine(folder,"instrumental.wav"));
            Check(vocals.Length>100000&&instrumental.Length==vocals.Length&&!vocals.SequenceEqual(instrumental),"Separated outputs have matching durations and different real PCM data");
            await ui.SelectStem(1,"vocals");await Wait(()=>f.Decks[1].State.Usable,"Vocal stem loads in the same deck");await f.Command(1,"play()");await Wait(()=>!f.Decks[1].State.Paused&&f.Decks[1].State.Time>.2,"Separated vocal can be played by the normal pult");
            await ui.SelectStem(1,"instrumental");await Task.Delay(600);await Wait(()=>f.Decks[1].State.Usable&&!f.Decks[1].State.Paused,"Switching to instrumental preserves playback state");
            await ui.SelectStem(1,"original");await Task.Delay(600);await Wait(()=>f.Decks[1].State.Usable,"Original file remains available after separation");await f.Command(1,"pause()");
            using var http=new HttpClient();var blocked=await http.GetAsync(ui.LocalMedia.Origin+"/media/"+f.Decks[0].State.Id);Check((int)blocked.StatusCode==404,"Local server rejects file access without the session token");
            ui.ShowTracks();await Task.Delay(500);var panel=Application.OpenForms.OfType<TrackToolsForm>().Single();using(var shot=new Bitmap(panel.Width,panel.Height)){panel.DrawToBitmap(shot,new Rectangle(Point.Empty,panel.Size));shot.Save(Path.Combine(Program.TestPath,"file-tools.png"),ImageFormat.Png);}panel.Close();
            await ui.OpenFile(0,path);await ui.OpenFile(1,path);await Wait(()=>Enumerable.Range(0,2).All(i=>f.Decks[i].State.Id==ui.LocalId(i)&&f.Decks[i].State.Local&&f.Decks[i].State.Usable&&f.Decks[i].State.Paused),"Two local files prepared for Auto integration");await ui.TogglePlay(0);await Wait(()=>f.CanArm(out _),"Local files satisfy the original Auto readiness rules");Check(await f.StartAutomation(),"Explicit POČNI arms Auto for local files: "+f.LastFailure);await f.Command(0,"seek(45)");await Wait(()=>f.Completed>=1,"Actual automatic transition completes between local files",35);
        }
        catch(Exception e){error=e.ToString();}
        finally
        {
            for(int i=0;i<2;i++)try{File.WriteAllText(Path.Combine(Program.TestPath,$"file-page-{i}.json"),await f.Script(i,"JSON.stringify({url:location.href,html:document.documentElement.outerHTML,media:window.__twoTabDJ?.state(),local:window.localAudio?.status()})"));await f.Decks[i].Page!.Screenshot(Path.Combine(Program.TestPath,$"file-page-{i}.png"));}catch{}
            File.WriteAllText(Path.Combine(Program.TestPath,"file-native.json"),JsonSerializer.Serialize(f.Decks.Select(d=>d.State)));
            File.WriteAllText(Path.Combine(Program.TestPath,"file-result.json"),JsonSerializer.Serialize(new{result=error.Length==0?"PASS":"FAIL",error,checks,scope="Local calibration files, generated spoken test voice/noise, real Spleeter inference and AudioWorklet reverse PCM. No protected music downloaded. No claim of all-song stem quality or YouTube full-track access."},new JsonSerializerOptions{WriteIndented=true}));
            try{await f.Shutdown();}catch{}Environment.Exit(error.Length==0?0:1);
        }
    }
}

