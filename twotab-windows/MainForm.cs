using System.Diagnostics;
using System.Text.Json;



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
    public double Rms { get; set; }
    public long DecodedAudioBytes { get; set; }
    public bool Audible => !Paused && Volume > .01 && Rms > .0001;
    public bool Analysis { get; set; }
    public bool Quiet { get; set; }
    public bool Dip { get; set; }
    public bool Usable => HasVideo && Id.Length > 0 && !Pending && !Seeking && !Ad && Error.Length == 0 && BlockReason.Length == 0 && Duration > 2 && Ready >= 2;
}

public sealed class Deck
{
    public BrowserPage? Page;
    public Label Label = new() { Dock = DockStyle.Top, Height = 45, Padding = new Padding(8), AutoEllipsis = true, ForeColor = Color.White };
    public TextBox Search = new() { Dock = DockStyle.Fill, PlaceholderText = "Naziv pesme ili YouTube link" };
    public MediaState State = new();
    public string Consumed = "";
    public string LastId = "";
    public long PauseSince;
    public bool Navigating;
    public double Gain;
    public int AudioTicks;
    public int Epoch => Page?.Epoch ?? 0;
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
    public bool VerificationRunning;
    public int VerificationStep,VerificationChecks;
    public string VerificationError="";
    string verificationSummary="";
    readonly Button verify=new(){Text="Proveri ponovo",Width=145,Height=38};
    readonly Button copyResult=new(){Text="Kopiraj rezultat",Width=145,Height=38};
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
    public BrowserHost? Host;
    readonly Button login = new() { Text="YouTube prijava", Width=185, Height=38 };
    public static long Now => Environment.TickCount64;

    public MainForm()
    {
        Text = "TwoTabDJ — PROVERA YouTube prelaza";
        Width = 1100; Height = 410; MinimumSize = new Size(840,380);
        BackColor = Color.FromArgb(22,23,29); ForeColor = Color.White;
        Font = new Font("Segoe UI", 10);
        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(10), WrapContents = true };
        var name = new Label { Text = "TwoTabDJ", AutoSize = true, Font = new Font("Segoe UI",17,FontStyle.Bold), Margin = new Padding(3,2,20,3) };
        var next = new Button { Text = "Prelaz sada", Width = 125, Height = 38 };
        var cancel = new Button { Text = "Otkaži prelaz", Width = 125, Height = 38 };
        foreach(var b in new[]{autoButton,next,cancel,login,verify,copyResult}) { b.BackColor=Color.FromArgb(43,46,57); b.ForeColor=Color.White; b.FlatStyle=FlatStyle.Flat; }
        autoButton.Click += (_,_) => { Auto=!Auto; armedAt=0; autoButton.Text=Auto?"AUTO UKLJUČEN":"AUTO ISKLJUČEN"; };
        next.Click += async (_,_) => { if (Stage=="idle" && Active>=0 && Ready(1-Active,true)) await StartTransition(true); };
        cancel.Click += async (_,_) => { Auto=false; autoButton.Text="AUTO ISKLJUČEN"; if(Stage!="idle") await Abort("Prelaz otkazan"); };
        mode.Items.AddRange(["Kad pripremim sledeću", "Pred kraj trenutne"]); mode.SelectedIndex=0;
        login.Click+=async(_,_)=>await Login();
        verify.Click+=async(_,_)=>{if(!VerificationRunning)await RunVerification();};
        copyResult.Click+=(_,_)=>{if(verificationSummary.Length>0){Clipboard.SetText(verificationSummary);MessageBox.Show("Rezultat je kopiran. Možeš ga nalepiti u razgovor.","TwoTabDJ");}};
        bar.Controls.AddRange([name,verify,copyResult,login,autoButton,next,cancel,mode,new Label{Text="Prelaz (s)",AutoSize=true,Margin=new Padding(10,9,2,0)},seconds]);
        var split = new TableLayoutPanel { Dock=DockStyle.Fill, ColumnCount=2, RowCount=1, Padding=new Padding(8) };
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50)); split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
        for(int i=0;i<2;i++)
        {
            int n=i; var d=Decks[i];
            var panel=new Panel{Dock=DockStyle.Fill,Margin=new Padding(4)};
            var searchbar=new TableLayoutPanel{Dock=DockStyle.Top,Height=40,ColumnCount=2,RowCount=1,Padding=new Padding(0,3,0,3)};
            searchbar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100)); searchbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,80));
            var go=new Button{Text="Otvori",Dock=DockStyle.Fill,BackColor=Color.FromArgb(43,46,57),ForeColor=Color.White};
            go.Click+=async(_,_)=>await NavigateInput(n);
            d.Search.KeyDown+=async(_,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;await NavigateInput(n);}};
            searchbar.Controls.Add(d.Search,0,0);searchbar.Controls.Add(go,1,0);
            var focus=new Button{Text="Otvori karticu "+(i==0?"A":"B"),Dock=DockStyle.Fill,BackColor=Color.FromArgb(43,46,57),ForeColor=Color.White};
            focus.Click+=async(_,_)=>{try{if(d.Page!=null)await d.Page.Focus();}catch(Exception ex){status.Text=ex.Message;}};
            panel.Controls.Add(focus); panel.Controls.Add(searchbar); panel.Controls.Add(d.Label); split.Controls.Add(panel,i,0);
        }
        Controls.Add(split); Controls.Add(status); Controls.Add(bar);
        status.Text="Pokretanje YouTube-a…";
        Shown+=async(_,_)=>await Initialize();
        FormClosing+=async(_,e)=>{
            if(closing)return;
            e.Cancel=true;closing=true;timer.Stop();
            try{if(Host!=null)await Host.DisposeAsync();}catch{}
            Close();
        };
        timer.Tick+=async(_,_)=>await Poll();
    }
    async Task NavigateInput(int i)
    {
        var value=Decks[i].Search.Text.Trim(); if(value.Length==0)return;
        string url;
        if(Uri.TryCreate(value,UriKind.Absolute,out var uri) && uri.Scheme=="https" && (uri.Host=="www.youtube.com"||uri.Host=="youtube.com"||uri.Host=="m.youtube.com"||uri.Host=="youtu.be")) url=value;
        else url="https://www.youtube.com/results?search_query="+Uri.EscapeDataString(value);
        try{if(Decks[i].Page!=null){await Decks[i].Page!.Navigate(url);await Decks[i].Page!.Focus();}}catch(Exception e){status.Text=e.Message;}
    }
    async Task Initialize()
    {
        try
        {
            string profile=Program.TestMode ? Path.Combine(Program.TestPath,"profile") : Path.Combine(Program.Data,"BrowserProfile");
            Host=new BrowserHost(profile);await Host.Start();
            await BindPages();
            readyOnce=true;timer.Start();
            if(Program.TestMode&&!Program.InteractiveTest)await SelfTest.Run(this);
            else
            {
                bool passed=await RunVerification();
                if(Program.InteractiveTest)
                {
                    bool ui=verify.Enabled&&copyResult.Enabled&&!VerificationRunning&&Auto==passed&&verificationSummary.Length>0;
                    File.WriteAllText(Path.Combine(Program.TestPath,"interactive-result.json"),JsonSerializer.Serialize(new{passed,ui,VerificationChecks,verificationSummary}));
                    if(Host!=null)await Host.DisposeAsync();
                    Environment.Exit(passed&&ui?0:1);
                }
            }
        }
        catch(Exception e)
        {
            File.WriteAllText(Path.Combine(Program.TestPath,"startup-error.txt"),e.ToString());
            status.Text="Pokretanje nije uspelo: "+e.Message;
            if(Program.TestMode)Environment.Exit(1);
        }
    }
    async Task BindPages()
    {
        Active=-1;Stage="idle";armedAt=0;
        for(int i=0;i<2;i++)
        {
            var d=Decks[i];d.Page=Host!.Pages[i];d.State=new();d.Consumed="";d.LastId="";d.PauseSince=0;d.Gain=0;
            if(!Program.TestMode)await d.Page.Navigate("https://www.youtube.com/");
        }
    }
    async Task Login()
    {
        if(Host==null)return;
        login.Enabled=false;
        try
        {
            if(!Host.LoginMode)
            {
                Auto=false;autoButton.Text="AUTO ISKLJUČEN";await SuspendControl();
                await Host.BeginLogin();
                login.Text="Nastavi posle prijave";
                status.Text="Prijavi se na YouTube u otvorenom običnom pregledaču, pa klikni „Nastavi posle prijave“.";
            }
            else
            {
                await Host.FinishLogin();await ResumeControl();
                login.Text="YouTube prijava";
                await RunVerification();
            }
        }
        catch(Exception e){status.Text=e.Message;}
        finally{login.Enabled=true;}
    }
    public async Task<bool> RunVerification()
    {
        if(VerificationRunning||Host==null||Host.LoginMode)return false;
        VerificationRunning=true;verificationSummary="";VerificationError="";VerificationStep=1;VerificationChecks=0;
        foreach(Control c in Controls)if(c!=status)c.Enabled=false;
        bool passed=false;
        try
        {
            await SuspendControl();
            Auto=false;Active=-1;Stage="idle";Completed=0;OverlapTicks=0;LastFailure="";CueHistory.Clear();Evidence.Clear();
            foreach(var d in Decks){d.AudioTicks=0;d.Consumed="";d.PauseSince=0;}
            await ResumeControl();
            passed=await SelfTest.Run(this,true);
        }
        catch(Exception ex){VerificationError=ex.Message;}
        finally
        {
            VerificationRunning=false;
            foreach(Control c in Controls)c.Enabled=true;
            Auto=passed;autoButton.Text=Auto?"AUTO UKLJUČEN":"AUTO ISKLJUČEN";
            var reason=VerificationError.Contains("AUTHENTICATION REQUIRED") ? "YouTube traži prijavu. Klikni „YouTube prijava“, prijavi se, pa „Nastavi posle prijave“." : "Provera nije prošla. Klikni „Kopiraj rezultat“ i pošalji rezultat u razgovor.";
            verificationSummary="TwoTabDJ 0.3.1 — "+(passed?"PROVERA USPEŠNA":"PROVERA NIJE PROŠLA")+"\r\n"+
                "Provere: "+VerificationChecks+"; prelazi: "+Completed+"; pregledač: "+Host.Version+"\r\n"+
                (passed?"Automatski prelazi u obe strane, pauzirane početne tačke i preklapanje zvuka su potvrđeni.":reason)+
                (VerificationError.Length>0?"\r\nDetalj: "+VerificationError.Split('\n')[0]:"");
            File.WriteAllText(Path.Combine(Program.TestPath,"rezultat.txt"),verificationSummary);
            status.Text=passed?"PROVERA USPEŠNA — možeš da biraš svoje snimke u karticama A i B.":reason;
            if(!Program.TestMode)MessageBox.Show(passed?"YouTube provera je prošla.\nOba automatska prelaza su potvrđena.\nSada možeš da biraš svoje snimke u karticama A i B.":reason,"TwoTabDJ — rezultat provere",MessageBoxButtons.OK,passed?MessageBoxIcon.Information:MessageBoxIcon.Warning);
        }
        return passed;
    }
    public async Task SuspendControl()
    {
        readyOnce=false;while(Busy)await Task.Delay(50);
        foreach(var d in Decks)if(d.Page!=null)try{await d.Page.Evaluate("window.__twoTabDJ?.pause()");}catch{}
    }
    public async Task ResumeControl(){await BindPages();readyOnce=true;}
    public async Task<string> Script(int i,string code) => Decks[i].Page==null?"null":await Decks[i].Page!.Evaluate(code);
    public async Task Command(int i,string code) => await Script(i,"window.__twoTabDJ?."+code);
    public async Task SetGain(int i,double value)
    {
        var d=Decks[i];d.Gain=Math.Clamp(value,0,1);
        await Command(i,"gain("+d.Gain.ToString("F4",System.Globalization.CultureInfo.InvariantCulture)+")");
    }
    public bool Ready(int i,bool allowConsumed=false)
    {
        var d=Decks[i]; var s=d.State;
        return !d.Navigating && s.Usable && s.Paused && !s.Ended && s.Duration-s.Time>3 && (allowConsumed || d.Key!=d.Consumed) && d.PauseSince>0 && Now-d.PauseSince>1200;
    }
    public async Task Poll()
    {
        if(Busy||closing||!readyOnce)return;Busy=true;
        try
        {
            for(int i=0;i<2;i++)
            {
                var d=Decks[i];
                d.Navigating=d.Page?.Navigating??false;
                var raw=await Script(i,"window.__twoTabDJ?.state() || null");
                d.State=JsonSerializer.Deserialize<MediaState>(raw,json)??new();
                if(d.LastId!=d.State.Id){d.LastId=d.State.Id;d.PauseSince=0;}
                if(d.State.Paused&&d.State.Usable&&!d.Navigating){if(d.PauseSince==0)d.PauseSince=Now;}else d.PauseSince=0;
                if(d.State.Audible && d.Gain>.05)d.AudioTicks++;
            }
            if(Active<0)
            {
                for(int i=0;i<2;i++)if(Decks[i].State.Usable&&!Decks[i].State.Paused&&!Decks[i].State.Ended){Active=i;await SetGain(i,1);break;}
            }
            else if(Stage!="idle")await AdvanceTransition();
            else
            {
                var a=Decks[Active].State;var b=Decks[1-Active];
                if(a.Usable && !a.Paused && Math.Abs(a.Volume-Decks[Active].Gain)>.01)await SetGain(Active,Decks[Active].Gain);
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
            if(Stage=="fading"&&Decks.All(d=>d.Gain>.05&&d.Gain<.95&&!d.State.Paused&&d.State.Audible))OverlapTicks++;
            if(Program.TestMode&&Now-lastEvidence>400)
            {
                lastEvidence=Now; Evidence.Add(new{ms=Now,active=Active,stage=Stage,completed=Completed,decks=Decks.Select(d=>new{d.State.Id,d.State.Time,d.State.Paused,d.State.Volume,d.Gain,audio=d.State.Audible,d.Navigating}).ToArray()});
            }
        }
        catch(Exception e)
        {
            LastFailure=e.Message;Auto=false;autoButton.Text="AUTO ISKLJUČEN";status.Text="Prekinuta veza sa plejerom. "+e.Message;
            if(Stage!="idle")try{await Abort(LastFailure);}catch{}
        }
        finally{Busy=false;}
    }
    public async Task StartTransition(bool manual=false)
    {
        if(Stage!="idle"||Active<0||!Ready(1-Active,manual))return;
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
        Decks[incoming].Consumed=nextKey;
    }
    void DrawStatus()
    {
        for(int i=0;i<2;i++)
        {
            var d=Decks[i];string label=i==Active?"SVIRA":Ready(i)?"SPREMNA":d.State.Ad?"REKLAMA":"PRIPREMA";
            d.Label.Text=$"{(i==0?"A":"B")}  ·  {label}  ·  {d.State.Title}";
            d.Label.BackColor=i==Active?Color.FromArgb(16,100,70):Color.FromArgb(37,40,49);
        }
        if(VerificationRunning){status.Text=$"AUTOMATSKA PROVERA — korak {VerificationStep}. Test koristi govorni snimak. Sačekaj rezultat; ne menjaj kartice tokom provere.";return;}
        if(Decks.Any(d=>d.State.BlockReason.Length>0))status.Text="YouTube zahteva prijavu. Klikni „YouTube prijava“ u ovom prozoru.";
        else if(Stage!="idle")status.Text=Stage=="starting"?"Pokrećem sledeću — čekam reprodukciju…":"Prelaz je u toku…";
        else if(Active<0)status.Text="Pusti prvi video. U drugoj kartici pronađi sledeći, namesti početak i pauziraj.";
        else if(armedAt>0)status.Text=mode.SelectedIndex==1?"Sledeća je spremna. Prelaz pred kraj trenutne.":$"Sledeća je spremna. Tražim trenutak za prelaz — najviše {Math.Max(0,35-(Now-armedAt)/1000)} s.";
        else if(LastFailure.Length>0)status.Text=LastFailure;
        else status.Text=Auto?"AUTO radi. Na neaktivnoj kartici otvori sledeću pesmu, namesti početak i pauziraj.":"Automatika je isključena. Dugme „Prelaz sada“ ostaje dostupno.";
    }
}

