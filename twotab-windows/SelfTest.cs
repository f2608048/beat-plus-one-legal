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
        var limit=MainForm.Now+seconds*1000;
        while(MainForm.Now<limit)
        {
            if(!Program.LocalTest&&current?.Decks.Any(d=>d.State.BlockReason.Length>0)==true)throw new Exception("YOUTUBE AUTHENTICATION REQUIRED: "+current.Decks.First(d=>d.State.BlockReason.Length>0).State.BlockReason);
            if(predicate()){checks.Add(description);return;}await Task.Delay(150);
        }
        throw new Exception("TIMEOUT: "+description);
    }
    static void Assert(bool condition,string description)
    {
        if(!condition)throw new Exception("FAIL: "+description);checks.Add(description);
    }
    public static async Task<bool> Run(MainForm f,bool interactive=false)
    {
        string result="FAIL",error="";int code=1;TestServer? server=null;
        try
        {
            checks.Clear();current=f;
            f.Auto=false;
            string url="https://www.youtube.com/watch?v=txqiwrbYGrs";
            if(Program.LocalTest)
            {
                var folder=Path.Combine(Program.TestPath,"fixtures");Directory.CreateDirectory(folder);
                CreateNoise(Path.Combine(folder,"test.wav"));
                File.WriteAllText(Path.Combine(folder,"watch.html"),"<!doctype html><html><meta charset=\"utf-8\"><title>TwoTabDJ local controller test</title><body style='background:#15151b;color:white;font:22px sans-serif'><h1>LOCAL TEST — NOT YOUTUBE</h1><p>Non-musical calibration noise</p><video controls src='test.wav' preload='auto' style='width:100%'></video></body></html>");
                server=new TestServer(folder);url=server.Url;
            }
            // Non-musical spoken video. No music, audio files or video downloads are used.
            await f.Decks[0].Page!.Navigate(url);
            await f.Decks[0].Page!.Focus();
            await Wait(()=>f.Decks[0].State.Usable,150,"Video A loaded");
            await f.Command(0,"pause()");
            await f.Decks[1].Page!.Navigate(url);
            await f.Decks[1].Page!.Focus();
            await Wait(()=>f.Decks[1].State.Usable,150,"Video B loaded");
            await f.Command(1,"pause()");await f.Command(1,"seek(2)");
            await Wait(()=>f.Ready(1)&&Math.Abs(f.Decks[1].State.Time-2)<.1,20,"Paused cue B becomes ready at 2 seconds");
            await f.Command(0,"seek(0)");await f.Command(0,"play()");
            await Wait(()=>f.Active==0 && f.Decks[0].AudioTicks>2,20,"A produces browser audio");
            f.Auto=true;
            await Wait(()=>f.Completed==1,45,"Automatic A to B transition completed");
            await Task.Delay(400);
            Assert(f.Active==1,"B is active after transition");
            Assert(f.Decks[0].State.Paused&&f.Decks[0].Gain==0,"A paused and silent after transition");
            Assert(f.Decks[1].State.Time>2&&f.Decks[1].AudioTicks>2,"B plays from paused cue with browser audio");
            Assert(f.CueHistory.Count==1&&Math.Abs(f.CueHistory[0]-2)<.1,"First transition starts at exact paused cue");
            Assert(f.OverlapTicks>2,"Both browser audio outputs overlap during volume fade");
            Assert(!f.Ready(0),"Consumed A does not automatically re-arm");
            await f.Command(1,"pause()");
            int previousEpoch=f.Decks[0].Epoch;
            await f.Decks[0].Page!.Navigate(url+"&t=3s");
            await f.Decks[0].Page!.Focus();
            await Wait(()=>f.Decks[0].Epoch>previousEpoch&&!f.Decks[0].Navigating&&f.Decks[0].State.Usable,150,"Replacement on inactive A loads");
            await f.Command(0,"pause()");await f.Command(0,"seek(3)");
            await Wait(()=>f.Ready(0)&&Math.Abs(f.Decks[0].State.Time-3)<.1,20,"New paused A becomes ready at 3 seconds");
            await f.Command(1,"seek(0)");await f.Command(1,"play()");
            await Wait(()=>f.Completed==2,45,"Automatic B to A transition completed");
            await Task.Delay(400);
            Assert(f.Active==0&&f.Decks[1].State.Paused&&f.Decks[1].Gain==0,"B paused and silent; A active");
            Assert(f.Decks[0].State.Time>3,"A resumes from new paused cue");
            Assert(f.CueHistory.Count==2&&Math.Abs(f.CueHistory[1]-3)<.1,"Second transition starts at exact paused cue");
            Assert(f.LastFailure=="","No controller failure");
            if(Program.LocalTest)
            {
                f.Auto=false;
                var audioBefore=f.Decks[0].AudioTicks;
                var epochBefore=f.Decks[0].Epoch;
                await f.Decks[0].Page!.Navigate(url);
                await f.Decks[0].Page!.Focus();
                await Wait(()=>f.Decks[0].Epoch>epochBefore&&f.Decks[0].State.Usable,20,"Active page reloads");
                await f.Command(0,"play()");
                await Wait(()=>f.Decks[0].State.Volume>.99&&f.Decks[0].AudioTicks>audioBefore+2,20,"Active audio gain recovers after full page reload");
                await f.Command(1,"seek(1)");
                await Wait(()=>f.Ready(1,true)&&Math.Abs(f.Decks[1].State.Time-1)<.1,20,"Consumed video is available for an explicit manual replay at a new cue");
                Assert(!f.Ready(1),"Consumed video remains unavailable to automatic replay");
                await f.StartTransition(true);
                await Wait(()=>f.Completed==3,20,"Explicit manual replay completes a real browser crossfade");
                await f.Script(0,"localStorage.setItem('twotab-test','profile-kept')");
                await f.SuspendControl();var oldPort=f.Host!.Port;var profile=f.Host.ProfilePath;
                await f.Host.BeginLogin();
                using(var client=new HttpClient{Timeout=TimeSpan.FromSeconds(2)})
                {
                    bool reachable=false;
                    try{using var response=await client.GetAsync($"http://127.0.0.1:{oldPort}/json/version");reachable=response.IsSuccessStatusCode;}catch(HttpRequestException){}catch(TaskCanceledException){}
                    Assert(!reachable,"Browser control endpoint is closed during manual sign-in");
                }
                await Task.Delay(1500);
                await f.Host.FinishLogin();await f.ResumeControl();
                Assert(f.Host.ProfilePath==profile,"Manual sign-in retains the same isolated browser profile");
                await f.Decks[0].Page!.Navigate(url);
            await f.Decks[0].Page!.Focus();
                await Wait(()=>f.Decks[0].State.Usable,20,"Browser reconnects after manual sign-in window closes");
                Assert(await f.Script(0,"localStorage.getItem('twotab-test')")=="\"profile-kept\"","Harmless fixture data persists across normal-browser sign-in mode");
            }
            result="PASS";code=0;
        }
        catch(Exception e){error=e.ToString();}
        finally
        {
            f.Auto=false;
            for(int i=0;i<2;i++)
            {
                try
                {
                    await f.Command(i,"pause()");
                    if(interactive)continue;
                    await f.Decks[i].Page!.Screenshot(Path.Combine(Program.TestPath,$"youtube-{i}.png"));
                    var text=await f.Script(i,"JSON.stringify({url:location.href,text:document.body?.innerText?.slice(0,16000),media:window.__twoTabDJ?.state(),network:document.querySelector('video')?.networkState,source:document.querySelector('video')?.currentSrc,resources:performance.getEntriesByType('resource').map(x=>({name:x.name,duration:x.duration,bytes:x.transferSize}))})");
                    File.WriteAllText(Path.Combine(Program.TestPath,$"page-{i}.json"),text);
                }catch(Exception e){File.WriteAllText(Path.Combine(Program.TestPath,$"capture-error-{i}.txt"),e.Message);}
            }
            if(!interactive)try{using var image=new Bitmap(f.Width,f.Height);using(var g=Graphics.FromImage(image))g.CopyFromScreen(f.Location,Point.Empty,image.Size);image.Save(Path.Combine(Program.TestPath,"program.png"),ImageFormat.Png);}catch{}
            File.WriteAllText(Path.Combine(Program.TestPath,"result.json"),JsonSerializer.Serialize(new{result,scope=Program.LocalTest?"LOCAL WINDOWS CONTROLLER ONLY":"REAL YOUTUBE",error,checks,completed=f.Completed,controllerFailure=f.LastFailure,os=Environment.OSVersion.ToString(),runtime=f.Host?.Version},new JsonSerializerOptions{WriteIndented=true}));
            File.WriteAllText(Path.Combine(Program.TestPath,"transition-evidence.json"),JsonSerializer.Serialize(f.Evidence));
            server?.Dispose();
            if(!interactive)
            {
                if(f.Host!=null)try{await f.Host.DisposeAsync();}catch{}
                Environment.Exit(code);
            }
        }
        f.VerificationError=error;
        f.VerificationChecks=checks.Count;
        return code==0;
    }
    static void CreateNoise(string path)
    {
        const int rate=44100, count=rate*20;
        using var stream=File.Create(path);using var writer=new BinaryWriter(stream);
        writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));writer.Write(36+count*2);writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
        writer.Write(16);writer.Write((short)1);writer.Write((short)1);writer.Write(rate);writer.Write(rate*2);writer.Write((short)2);writer.Write((short)16);writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));writer.Write(count*2);
        var random=new Random(418);for(int i=0;i<count;i++)writer.Write((short)random.Next(-1800,1801));
    }
}

