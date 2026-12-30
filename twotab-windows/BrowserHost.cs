using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace TwoTabDJ;

// Controls only the separate browser profile created by this application.
// Never attaches to the user's existing Chrome, reads cookies, or inspects login pages.
public sealed class BrowserHost : IAsyncDisposable
{
    readonly string profile;
    readonly string executable;
    readonly HttpClient http = new() { Timeout=TimeSpan.FromSeconds(2) };
    ClientWebSocket? socket;
    CancellationTokenSource? lifetime;
    readonly SemaphoreSlim sendLock=new(1,1);
    readonly ConcurrentDictionary<int,TaskCompletionSource<JsonElement>> pending=new();
    readonly ConcurrentDictionary<string,BrowserPage> sessions=new();
    int serial;
    Process? process;
    public BrowserPage[] Pages {get; private set;}=[];
    public readonly HashSet<string> LocalOrigins=[];
    public bool LoginMode {get;private set;}
    public string Version {get;private set;}="";
    public int Port {get;private set;}
    public string ProfilePath=>profile;
    public string BrowserName=>Path.GetFileName(executable).StartsWith("msedge")?"Edge":"Chrome";
    public BrowserHost(string profile)
    {
        this.profile=profile;
        executable=FindBrowser();
    }
    static string FindBrowser()
    {
        var paths=new[]{
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"Google","Chrome","Application","chrome.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"Google","Chrome","Application","chrome.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Google","Chrome","Application","chrome.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"Microsoft","Edge","Application","msedge.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"Microsoft","Edge","Application","msedge.exe")};
        return paths.FirstOrDefault(File.Exists)??throw new Exception("Potreban je instaliran Google Chrome ili Microsoft Edge.");
    }
    Process Launch(bool controlled)
    {
        Directory.CreateDirectory(profile);
        var info=new ProcessStartInfo(executable){UseShellExecute=false};
        info.ArgumentList.Add("--user-data-dir="+profile);
        info.ArgumentList.Add("--no-first-run");
        info.ArgumentList.Add("--no-default-browser-check");
        info.ArgumentList.Add("--new-window");
        if(controlled)
        {
            info.ArgumentList.Add("--remote-debugging-port="+Port);
            info.ArgumentList.Add("--remote-debugging-address=127.0.0.1");
            info.ArgumentList.Add("--autoplay-policy=no-user-gesture-required");
        }
        info.ArgumentList.Add(controlled||Program.TestMode?"about:blank":"https://www.youtube.com/");
        return Process.Start(info)??throw new Exception("Pregledač nije pokrenut.");
    }
    public async Task Start()
    {
        LoginMode=false;
        using(var listener=new TcpListener(IPAddress.Loopback,0)) { listener.Start();Port=((IPEndPoint)listener.LocalEndpoint).Port; }
        process=Launch(true);
        string? ws=null;
        var until=Environment.TickCount64+90000;
        while(Environment.TickCount64<until)
        {
            try
            {
                using var data=JsonDocument.Parse(await http.GetStringAsync($"http://127.0.0.1:{Port}/json/version"));
                ws=data.RootElement.GetProperty("webSocketDebuggerUrl").GetString();
                Version=data.RootElement.GetProperty("Browser").GetString()??"";
                break;
            }
            catch { await Task.Delay(200); }
        }
        if(ws==null)throw new Exception("Ne mogu da povežem TwoTabDJ pregledač. Zatvori njegov prethodni prozor i pokreni program ponovo.");
        var endpoint=new Uri(ws);
        if(!endpoint.IsLoopback)throw new Exception("Nevažeća lokalna veza sa pregledačem.");
        socket=new ClientWebSocket();lifetime=new CancellationTokenSource();
        await socket.ConnectAsync(endpoint,lifetime.Token);
        _=Receive(socket,lifetime.Token);
        var targets=await Send("Target.getTargets");
        var initial=targets.GetProperty("targetInfos").EnumerateArray().Where(t=>t.GetProperty("type").GetString()=="page"&&t.GetProperty("url").GetString()=="about:blank").Select(t=>t.GetProperty("targetId").GetString()!).FirstOrDefault();
        var pages=new List<BrowserPage>();
        for(int i=0;i<2;i++)
        {
            var target=i==0&&initial!=null?initial:(await Send("Target.createTarget",new{url="about:blank"})).GetProperty("targetId").GetString()!;
            var session=(await Send("Target.attachToTarget",new{targetId=target,flatten=true})).GetProperty("sessionId").GetString()!;
            var page=new BrowserPage(this,target,session);sessions[session]=page;pages.Add(page);
            await Send("Page.enable",session:session);
            await Send("Page.addScriptToEvaluateOnNewDocument",new{source=Program.Resource("analysis.js")+"\n"+Program.Resource("studio-audio.js")+"\n"+Program.Resource("bridge.js").Replace("'__SLOT__'",JsonSerializer.Serialize(i==0?"A":"B"))},session);
        }
        Pages=pages.ToArray();
    }
    async Task Receive(ClientWebSocket current,CancellationToken cancel)
    {
        var buffer=new byte[65536];
        try
        {
            while(!cancel.IsCancellationRequested)
            {
                using var data=new MemoryStream();WebSocketReceiveResult part;
                do
                {
                    part=await current.ReceiveAsync(new ArraySegment<byte>(buffer),cancel);
                    if(part.MessageType==WebSocketMessageType.Close)throw new IOException("Pregledač je zatvoren.");
                    await data.WriteAsync(buffer.AsMemory(0,part.Count),cancel);
                    if(data.Length>16_000_000)throw new IOException("Prevelik odgovor pregledača.");
                }while(!part.EndOfMessage);
                using var doc=JsonDocument.Parse(data.ToArray());var root=doc.RootElement;
                if(root.TryGetProperty("id",out var id)&&pending.TryRemove(id.GetInt32(),out var task))
                {
                    if(root.TryGetProperty("error",out var error))task.TrySetException(new IOException(error.GetProperty("message").GetString()));
                    else task.TrySetResult(root.GetProperty("result").Clone());
                }
                else if(root.TryGetProperty("sessionId",out var sid)&&sessions.TryGetValue(sid.GetString()!,out var page)&&root.TryGetProperty("method",out var method))
                    page.Event(method.GetString()!,root.TryGetProperty("params",out var p)?p:default);
            }
        }
        catch(Exception e)
        {
            foreach(var task in pending.Values)task.TrySetException(new IOException("Veza sa TwoTabDJ pregledačem je prekinuta.",e));
            pending.Clear();
        }
    }
    internal async Task<JsonElement> Send(string method,object? parameters=null,string? session=null)
    {
        if(socket?.State!=WebSocketState.Open)throw new IOException("Pregledač nije povezan.");
        int id=Interlocked.Increment(ref serial);
        var task=new TaskCompletionSource<JsonElement>(TaskCreationOptions.RunContinuationsAsynchronously);pending[id]=task;
        var message=new Dictionary<string,object?>{{"id",id},{"method",method},{"params",parameters??new{}}};
        if(session!=null)message["sessionId"]=session;
        try
        {
            var bytes=JsonSerializer.SerializeToUtf8Bytes(message);
            await sendLock.WaitAsync();
            try{await socket.SendAsync(bytes,WebSocketMessageType.Text,true,CancellationToken.None);}finally{sendLock.Release();}
            return await task.Task.WaitAsync(TimeSpan.FromSeconds(6));
        }
        finally{pending.TryRemove(id,out _);}
    }
    public async Task BeginLogin()
    {
        await CloseControlled();
        LoginMode=true;
        // A real browser window without a control/debugging connection.
        process=Launch(false);
    }
    public async Task FinishLogin()
    {
        if(!LoginMode)return;
        if(process!=null&&!process.HasExited)
        {
            process.Refresh();process.CloseMainWindow();
            try{await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(15));}
            catch{throw new Exception("Zatvori prozor za prijavu pa klikni „Nastavi posle prijave“.");}
        }
        await Start();
    }
    async Task CloseControlled()
    {
        if(socket?.State==WebSocketState.Open)try{await Send("Browser.close");}catch{}
        lifetime?.Cancel();socket?.Dispose();socket=null;sessions.Clear();Pages=[];
        if(process!=null&&!process.HasExited)try{await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(8));}catch{throw new Exception("Zatvori TwoTabDJ prozor pregledača da nastavimo.");}
    }
    public async ValueTask DisposeAsync()
    {
        if(!LoginMode)await CloseControlled(); // Never interrupt an unfinished manual sign-in.
        lifetime?.Dispose();http.Dispose();sendLock.Dispose();
    }
}

public sealed class BrowserPage(BrowserHost host,string target,string session)
{
    public int Epoch;
    public string Url="about:blank";
    public bool Navigating;
    public bool Closed;
    internal void Event(string method,JsonElement args)
    {
        if(method=="Page.frameNavigated"&&args.TryGetProperty("frame",out var frame)&&!frame.TryGetProperty("parentId",out _))
        { Url=frame.GetProperty("url").GetString()??"";Interlocked.Increment(ref Epoch);Navigating=false; }
        if(method=="Inspector.detached")Closed=true;
    }
    public bool Allowed
    {
        get
        {
            if(!Uri.TryCreate(Url,UriKind.Absolute,out var uri))return false;
            return uri.Scheme=="https"&&(uri.Host=="www.youtube.com"||uri.Host=="m.youtube.com"||uri.Host=="youtube.com") || (Program.TestMode||host.LocalOrigins.Contains(uri.GetLeftPart(UriPartial.Authority)))&&uri.IsLoopback&&uri.Scheme=="http";
        }
    }
    public async Task Navigate(string url)
    {
        if(!Uri.TryCreate(url,UriKind.Absolute,out var uri)||!(uri.Scheme=="https"||(Program.TestMode||host.LocalOrigins.Contains(uri.GetLeftPart(UriPartial.Authority)))&&uri.IsLoopback&&uri.Scheme=="http"))throw new Exception("Otvori HTTPS YouTube link.");
        Navigating=true;
        await host.Send("Page.navigate",new{url},session);
    }
    public async Task<string> Evaluate(string code)
    {
        if(Closed)throw new IOException("Kartica je zatvorena. Pokreni TwoTabDJ ponovo.");
        var tree=await host.Send("Page.getFrameTree",session:session);
        Url=tree.GetProperty("frameTree").GetProperty("frame").GetProperty("url").GetString()??"";
        if(!Allowed)return "null";
        try
        {
            var result=await host.Send("Runtime.evaluate",new{expression=code,returnByValue=true,awaitPromise=false},session);
            if(result.TryGetProperty("exceptionDetails",out _))return "null";
            var value=result.GetProperty("result");return value.TryGetProperty("value",out var v)?v.GetRawText():"null";
        }
        catch(IOException) when(Navigating){return "null";}
    }
    public async Task Focus()=>await host.Send("Target.activateTarget",new{targetId=target});
    public async Task Screenshot(string path)
    {
        if(!Allowed)return;
        var result=await host.Send("Page.captureScreenshot",new{format="png",captureBeyondViewport=false},session);
        await File.WriteAllBytesAsync(path,Convert.FromBase64String(result.GetProperty("data").GetString()!));
    }
}
