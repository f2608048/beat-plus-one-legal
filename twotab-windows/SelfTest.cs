using System.Drawing.Imaging;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;

namespace TwoTabDJ;

static class SelfTest
{
    static readonly List<string> checks=[];
    static async Task Wait(Func<bool> predicate,int seconds,string description)
    {
        var limit=MainForm.Now+seconds*1000;
        while(MainForm.Now<limit){if(predicate()){checks.Add(description);return;}await Task.Delay(150);}
        throw new Exception("TIMEOUT: "+description);
    }
    static void Assert(bool condition,string description)
    {
        if(!condition)throw new Exception("FAIL: "+description);checks.Add(description);
    }
    public static async Task Run(MainForm f)
    {
        string result="FAIL",error="";int code=1;
        try
        {
            f.Auto=false;
            const string url="https://www.youtube.com/watch?v=jNQXAC9IVRw";
            // Non-musical spoken video. No music, audio files or video downloads are used.
            f.Decks[0].View.CoreWebView2.Navigate(url);
            await Wait(()=>f.Decks[0].State.Usable,150,"Real YouTube video A loaded");
            await f.Command(0,"pause()");
            f.Decks[1].View.CoreWebView2.Navigate(url);
            await Wait(()=>f.Decks[1].State.Usable,150,"Real YouTube video B loaded");
            await f.Command(1,"pause()");await f.Command(1,"seek(2)");
            await Wait(()=>f.Ready(1),20,"Paused cue B becomes ready");
            await f.Command(0,"seek(0)");await f.Command(0,"play()");
            await Wait(()=>f.Active==0 && f.Decks[0].AudioTicks>2,20,"A produces browser audio");
            f.Auto=true;
            await Wait(()=>f.Completed==1,45,"Automatic A to B transition completed");
            await Task.Delay(400);
            Assert(f.Active==1,"B is active after transition");
            Assert(f.Decks[0].State.Paused&&f.Decks[0].Gain==0,"A paused and silent after transition");
            Assert(f.Decks[1].State.Time>2&&f.Decks[1].AudioTicks>2,"B plays from paused cue with browser audio");
            Assert(!f.Ready(0),"Consumed A does not automatically re-arm");
            await f.Command(1,"pause()");
            f.Decks[0].View.CoreWebView2.Navigate(url+"&t=3s");
            await Wait(()=>!f.Decks[0].Navigating&&f.Decks[0].State.Usable,150,"Replacement on inactive A loads");
            await f.Command(0,"pause()");await f.Command(0,"seek(3)");
            await Wait(()=>f.Ready(0),20,"New paused A becomes ready");
            await f.Command(1,"seek(0)");await f.Command(1,"play()");
            await Wait(()=>f.Completed==2,45,"Automatic B to A transition completed");
            await Task.Delay(400);
            Assert(f.Active==0&&f.Decks[1].State.Paused&&f.Decks[1].Gain==0,"B paused and silent; A active");
            Assert(f.Decks[0].State.Time>3,"A resumes from new paused cue");
            Assert(f.LastFailure=="","No controller failure");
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
                    using var image=File.Create(Path.Combine(Program.TestPath,$"youtube-{i}.png"));
                    await f.Decks[i].View.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,image);
                    var text=await f.Script(i,"JSON.stringify({url:location.href,text:document.body?.innerText?.slice(0,16000),media:window.__twoTabDJ?.state()})");
                    File.WriteAllText(Path.Combine(Program.TestPath,$"page-{i}.json"),text);
                }catch(Exception e){File.WriteAllText(Path.Combine(Program.TestPath,$"capture-error-{i}.txt"),e.Message);}
            }
            try{using var image=new Bitmap(f.Width,f.Height);using(var g=Graphics.FromImage(image))g.CopyFromScreen(f.Location,Point.Empty,image.Size);image.Save(Path.Combine(Program.TestPath,"program.png"),ImageFormat.Png);}catch{}
            File.WriteAllText(Path.Combine(Program.TestPath,"result.json"),JsonSerializer.Serialize(new{result,error,checks,completed=f.Completed,controllerFailure=f.LastFailure,os=Environment.OSVersion.ToString(),runtime=CoreWebView2Environment.GetAvailableBrowserVersionString()},new JsonSerializerOptions{WriteIndented=true}));
            File.WriteAllText(Path.Combine(Program.TestPath,"transition-evidence.json"),JsonSerializer.Serialize(f.Evidence));
            Environment.Exit(code);
        }
    }
}
