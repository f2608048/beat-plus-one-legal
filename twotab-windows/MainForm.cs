using System.Diagnostics;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace TwoTabDJ;

public sealed class MediaState
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string Error { get; set; } = "";
    public string BlockReason { get; set; } = "";
    public bool HasVideo { get; set; }
    public bool Paused { get; set; } = true;
    public bool Ended { get; set; }
    public bool Seeking { get; set; }
    public bool Pending { get; set; }
    public bool Ad { get; set; }
    public int Ready { get; set; }
    public int Revision { get; set; }
    public double Time { get; set; }
    public double Duration { get; set; }
    public double Volume { get; set; }
    public bool Analysis { get; set; }
    public bool Quiet { get; set; }
    public bool Dip { get; set; }
    public bool Usable => HasVideo && Id.Length > 0 && !Pending && !Seeking && !Ad && Error.Length == 0 && BlockReason.Length == 0 && Duration > 2 && Ready >= 2;
}

public sealed class Deck
{
    public WebView2 View = new() { Dock = DockStyle.Fill, DefaultBackgroundColor = Color.FromArgb(18,18,22) };
    public Label Label = new() { Dock = DockStyle.Top, Height = 45, Padding = new Padding(8), AutoEllipsis = true, ForeColor = Color.White };
    public TextBox Search = new() { Dock = DockStyle.Fill, PlaceholderText = "Naziv pesme ili YouTube link" };
    public MediaState State = new();
    public string Consumed = "";
    public string LastId = "";
    public long PauseSince;
    public bool Navigating;
    public double Gain;
    public int AudioTicks;
    public int Epoch;
    public string Key => Epoch + ":" + State.Id;
}

public sealed class MainForm : Form
{
    public readonly Deck[] Decks = [new(),new()];
    public int Active = -1;
    public int Completed;
    public int OverlapTicks;
    public readonly List<double> CueHistory = [];
    public bool Auto = true;
    public bool Busy;
    public string Stage = "idle";
    public string LastFailure = "";
    public readonly List<object> Evidence = [];
    readonly System.Windows.Forms.Timer timer = new() { Interval = 120 };
    readonly Label status = new() { AutoSize = false, Dock = DockStyle.Bottom, Height = 48, Padding = new Padding(12), ForeColor = Color.White };
    readonly Button autoButton = new() { Text = "AUTO UKLJUČEN", Width = 165, Height = 38 };
    readonly ComboBox mode = new() { Width = 225, DropDownStyle = ComboBoxStyle.DropDownList };
    readonly NumericUpDown seconds = new() { Minimum = 1, Maximum = 12, Value = 5, Width = 48 };
    readonly JsonSerializerOptions json = new() { PropertyNameCaseInsensitive = true };
    long armedAt, phaseAt, lastEvidence;
    int incoming;
    string nextKey = "";
    double cue, fadeSeconds;
    bool readyOnce, closing;
    public static long Now => Environment.TickCount64;

    public MainForm()
    {
        Text = "TwoTabDJ — dve YouTube kartice";
        Width = 1360; Height = 850; MinimumSize = new Size(900,600);
        WindowState = FormWindowState.Maximized;
        BackColor = Color.FromArgb(22,23,29); ForeColor = Color.White;
        Font = new Font("Segoe UI", 10);
        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(10), WrapContents = true };
        var name = new Label { Text = "TwoTabDJ", AutoSize = true, Font = new Font("Segoe UI",17,FontStyle.Bold), Margin = new Padding(3,2,20,3) };
        var next = new Button { Text = "Prelaz sada", Width = 125, Height = 38 };
        var cancel = new Button { Text = "Otkaži prelaz", Width = 125, Height = 38 };
        foreach(var b in new[]{autoButton,next,cancel}) { b.BackColor=Color.FromArgb(43,46,57); b.ForeColor=Color.White; b.FlatStyle=FlatStyle.Flat; }
        autoButton.Click += (_,_) => { Auto=!Auto; armedAt=0; autoButton.Text=Auto?"AUTO UKLJUČEN":"AUTO ISKLJUČEN"; };
        next.Click += async (_,_) => { if (Stage=="idle" && Active>=0 && Ready(1-Active)) await StartTransition(); };
        cancel.Click += async (_,_) => { Auto=false; autoButton.Text="AUTO ISKLJUČEN"; if(Stage!="idle") await Abort("Prelaz otkazan"); };
        mode.Items.AddRange(["Kad pripremim sledeću", "Pred kraj trenutne"]); mode.SelectedIndex=0;
        bar.Controls.AddRange([name,autoButton,next,cancel,mode,new Label{Text="Prelaz (s)",AutoSize=true,Margin=new Padding(10,9,2,0)},seconds]);
        var split = new TableLayoutPanel { Dock=DockStyle.Fill, ColumnCount=2, RowCount=1, Padding=new Padding(8) };
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50)); split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
        for(int i=0;i<2;i++)
        {
            int n=i; var d=Decks[i];
            var panel=new Panel{Dock=DockStyle.Fill,Margin=new Padding(4)};
            var searchbar=new TableLayoutPanel{Dock=DockStyle.Top,Height=40,ColumnCount=2,RowCount=1,Padding=new Padding(0,3,0,3)};
            searchbar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100)); searchbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,80));
            var go=new Button{Text="Otvori",Dock=DockStyle.Fill,BackColor=Color.FromArgb(43,46,57),ForeColor=Color.White};
            go.Click+=(_,_)=>NavigateInput(n);
            d.Search.KeyDown+=(_,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;NavigateInput(n);}};
            searchbar.Controls.Add(d.Search,0,0);searchbar.Controls.Add(go,1,0);
            panel.Controls.Add(d.View); panel.Controls.Add(searchbar); panel.Controls.Add(d.Label); split.Controls.Add(panel,i,0);
        }
        Controls.Add(split); Controls.Add(status); Controls.Add(bar);
        status.Text="Pokretanje YouTube-a…";
        Shown+=async(_,_)=>await Initialize();
        FormClosing+=(_,_)=>{closing=true;timer.Stop();foreach(var d in Decks)if(d.View.CoreWebView2!=null)d.View.CoreWebView2.IsMuted=true;};
        timer.Tick+=async(_,_)=>await Poll();
    }
    void NavigateInput(int i)
    {
        var value=Decks[i].Search.Text.Trim(); if(value.Length==0)return;
        string url;
        if(Uri.TryCreate(value,UriKind.Absolute,out var uri) && uri.Scheme=="https" && (uri.Host=="www.youtube.com"||uri.Host=="youtube.com"||uri.Host=="m.youtube.com"||uri.Host=="youtu.be")) url=value;
        else url="https://www.youtube.com/results?search_query="+Uri.EscapeDataString(value);
        Decks[i].View.CoreWebView2?.Navigate(url);
    }
    async Task Initialize()
    {
        try
        {
            try { CoreWebView2Environment.GetAvailableBrowserVersionString(); }
            catch(WebView2RuntimeNotFoundException)
            {
                status.Text="Prvo pokretanje: instaliram Microsoft komponentu za YouTube…";
                var installer=Path.Combine(Program.Data,"MicrosoftEdgeWebview2Setup.exe");
                using(var resource=typeof(Program).Assembly.GetManifestResourceStream("TwoTabDJ.MicrosoftEdgeWebview2Setup.exe"))
                {
                    if(resource==null)throw new Exception("Nedostaje Microsoft WebView2. Instalacija programa nije potpuna.");
                    using var output=File.Create(installer); await resource.CopyToAsync(output);
                }
                using var p=Process.Start(new ProcessStartInfo(installer,"/silent /install"){UseShellExecute=false})!;
                await p.WaitForExitAsync().WaitAsync(TimeSpan.FromMinutes(5));
                CoreWebView2Environment.GetAvailableBrowserVersionString();
            }
            string profile=Program.TestMode ? Path.Combine(Program.TestPath,"profile") : Path.Combine(Program.Data,"YouTube");
            var env=await CoreWebView2Environment.CreateAsync(null,profile,new CoreWebView2EnvironmentOptions("--autoplay-policy=no-user-gesture-required"));
            for(int i=0;i<2;i++)
            {
                var d=Decks[i];
                await d.View.EnsureCoreWebView2Async(env);
                d.View.CoreWebView2.IsMuted=true;
                d.View.CoreWebView2.Settings.AreDevToolsEnabled=false;
                d.View.CoreWebView2.Settings.IsStatusBarEnabled=false;
                d.View.CoreWebView2.Settings.AreBrowserAcceleratorKeysEnabled=false;
                d.View.CoreWebView2.NavigationStarting+=(_,e)=>{d.Navigating=true;d.Epoch++;d.PauseSince=0;d.State=new();};
                d.View.CoreWebView2.NavigationCompleted+=(_,e)=>{d.Navigating=false;if(!e.IsSuccess)status.Text="Stranica nije učitana. Proveri internet i ponovo otvori video.";};
                d.View.CoreWebView2.NewWindowRequested+=(_,e)=>{e.Handled=true;if(Uri.TryCreate(e.Uri,UriKind.Absolute,out var u)&&u.Scheme=="https"&&(u.Host=="youtube.com"||u.Host.EndsWith(".youtube.com")))d.View.CoreWebView2.Navigate(e.Uri);};
                d.View.CoreWebView2.PermissionRequested+=(_,e)=>e.State=CoreWebView2PermissionState.Deny;
                d.View.CoreWebView2.ProcessFailed+=(_,e)=>{Auto=false;LastFailure="YouTube pregledač je prekinut: "+e.ProcessFailedKind;status.Text=LastFailure;};
                await d.View.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync(Program.Resource("bridge.js"));
                if(!Program.TestMode)d.View.CoreWebView2.Navigate("https://www.youtube.com/");
            }
            readyOnce=true;timer.Start();
            if(Program.TestMode)await SelfTest.Run(this);
        }
        catch(Exception e)
        {
            File.WriteAllText(Path.Combine(Program.TestPath,"startup-error.txt"),e.ToString());
            status.Text="Pokretanje nije uspelo: "+e.Message;
            if(Program.TestMode)Environment.Exit(1);
        }
    }
    public async Task<string> Script(int i,string code) => await Decks[i].View.CoreWebView2.ExecuteScriptAsync(code).WaitAsync(TimeSpan.FromSeconds(5));
    public async Task Command(int i,string code) => await Script(i,"window.__twoTabDJ?."+code);
    public async Task SetGain(int i,double value)
    {
        var d=Decks[i]; d.Gain=Math.Clamp(value,0,1);
        if(value==0)d.View.CoreWebView2.IsMuted=true;
        await Command(i,"gain("+d.Gain.ToString("F4",System.Globalization.CultureInfo.InvariantCulture)+")");
        if(value>0)d.View.CoreWebView2.IsMuted=false;
    }
    public bool Ready(int i)
    {
        var d=Decks[i]; var s=d.State;
        return !d.Navigating && s.Usable && s.Paused && !s.Ended && s.Duration-s.Time>3 && d.Key!=d.Consumed && d.PauseSince>0 && Now-d.PauseSince>1200;
    }
    public async Task Poll()
    {
        if(Busy||closing||!readyOnce)return;Busy=true;
        try
        {
            for(int i=0;i<2;i++)
            {
                var d=Decks[i];
                var raw=await Script(i,"window.__twoTabDJ?.state() || null");
                d.State=JsonSerializer.Deserialize<MediaState>(raw,json)??new();
                if(d.LastId!=d.State.Id){d.LastId=d.State.Id;d.PauseSince=0;}
                if(d.State.Paused&&d.State.Usable&&!d.Navigating){if(d.PauseSince==0)d.PauseSince=Now;}else d.PauseSince=0;
                if(d.View.CoreWebView2.IsDocumentPlayingAudio && d.Gain>.05)d.AudioTicks++;
            }
            if(Active<0)
            {
                for(int i=0;i<2;i++)if(Decks[i].State.Usable&&!Decks[i].State.Paused&&!Decks[i].State.Ended){Active=i;await SetGain(i,1);break;}
            }
            else if(Stage!="idle")await AdvanceTransition();
            else
            {
                var a=Decks[Active].State;var b=Decks[1-Active];
                if(Auto && a.Usable && (!a.Paused||a.Ended) && Ready(1-Active))
                {
                    if(armedAt==0||nextKey!=b.Key){armedAt=Now;nextKey=b.Key;}
                    var elapsed=(Now-armedAt)/1000d;var remain=a.Duration-a.Time;
                    bool window=mode.SelectedIndex==0||remain<=18;
                    if(window && (remain<7 || elapsed>=35 || (elapsed>=6&&a.Analysis&&(a.Dip||a.Quiet))))await StartTransition();
                }
                else armedAt=0;
            }
            DrawStatus();
            if(Stage=="fading"&&Decks.All(d=>d.Gain>.05&&d.Gain<.95&&!d.State.Paused&&d.View.CoreWebView2.IsDocumentPlayingAudio))OverlapTicks++;
            if(Program.TestMode&&Now-lastEvidence>400)
            {
                lastEvidence=Now; Evidence.Add(new{ms=Now,active=Active,stage=Stage,completed=Completed,decks=Decks.Select(d=>new{d.State.Id,d.State.Time,d.State.Paused,d.State.Volume,d.Gain,audio=d.View.CoreWebView2.IsDocumentPlayingAudio,d.Navigating}).ToArray()});
            }
        }
        catch(Exception e)
        {
            LastFailure=e.Message;Auto=false;autoButton.Text="AUTO ISKLJUČEN";status.Text="Prekinuta veza sa plejerom. "+e.Message;
            if(Stage!="idle")try{await Abort(LastFailure);}catch{}
        }
        finally{Busy=false;}
    }
    public async Task StartTransition()
    {
        if(Stage!="idle"||Active<0||!Ready(1-Active))return;
        incoming=1-Active;cue=Decks[incoming].State.Time;nextKey=Decks[incoming].Key;phaseAt=Now;Stage="starting";
        CueHistory.Add(cue);
        await SetGain(incoming,0);await Command(incoming,"play()");
    }
    async Task AdvanceTransition()
    {
        var a=Decks[Active];var b=Decks[incoming];
        if(!b.State.Usable||b.Navigating||b.Key!=nextKey||a.Navigating||a.State.Ad){await Abort("Sledeći video nije spreman ili je promenjen.");return;}
        if(Stage=="starting")
        {
            if(!b.State.Paused && b.State.Ready>=3 && b.State.Time>cue+.15)
            {
                fadeSeconds=Math.Min((double)seconds.Value,Math.Max(.6,a.State.Duration-a.State.Time-.25));
                phaseAt=Now;Stage="fading";
            }
            else if(Now-phaseAt>12000)await Abort("Sledeći video nije počeo. Trenutna pesma ostaje aktivna.");
            return;
        }
        if(b.State.Paused||b.State.Ready<3){await Abort("Sledeći video je zastao.");return;}
        var f=Math.Clamp((Now-phaseAt)/1000d/fadeSeconds,0,1);
        await SetGain(incoming,f);await SetGain(Active,1-f);
        if(f>=1)
        {
            int old=Active;Active=incoming;Stage="idle";armedAt=0;Completed++;Decks[old].Consumed=Decks[old].Key;
            await Command(old,"pause()");
        }
    }
    async Task Abort(string reason)
    {
        Stage="idle";armedAt=0;LastFailure=reason;
        await SetGain(incoming,0);await Command(incoming,"pause()");await SetGain(Active,1);
        Decks[incoming].Consumed=Decks[incoming].Key;
    }
    void DrawStatus()
    {
        for(int i=0;i<2;i++)
        {
            var d=Decks[i];string label=i==Active?"SVIRA":Ready(i)?"SPREMNA":d.State.Ad?"REKLAMA":"PRIPREMA";
            d.Label.Text=$"{(i==0?"A":"B")}  ·  {label}  ·  {d.State.Title}";
            d.Label.BackColor=i==Active?Color.FromArgb(16,100,70):Color.FromArgb(37,40,49);
        }
        if(Decks.Any(d=>d.State.BlockReason.Length>0))status.Text="YouTube zahteva prijavu. Prijavi se dugmetom „Sign in“ unutar kartice.";
        else if(Stage!="idle")status.Text=Stage=="starting"?"Pokrećem sledeću — čekam reprodukciju…":"Prelaz je u toku…";
        else if(Active<0)status.Text="Pusti prvi video. U drugoj kartici pronađi sledeći, namesti početak i pauziraj.";
        else if(armedAt>0)status.Text=mode.SelectedIndex==1?"Sledeća je spremna. Prelaz pred kraj trenutne.":$"Sledeća je spremna. Tražim trenutak za prelaz — najviše {Math.Max(0,35-(Now-armedAt)/1000)} s.";
        else if(LastFailure.Length>0)status.Text=LastFailure;
        else status.Text=Auto?"AUTO radi. Na neaktivnoj kartici otvori sledeću pesmu, namesti početak i pauziraj.":"Automatika je isključena. Dugme „Prelaz sada“ ostaje dostupno.";
    }
}
