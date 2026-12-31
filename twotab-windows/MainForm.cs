using System.Diagnostics;
using System.Text.Json;



namespace TwoTabDJ;

public sealed class MediaState
{
    public MediaState Copy()=>(MediaState)MemberwiseClone();
    public bool RemixBusy {get;set;}
    public string RemixKind {get;set;}="original";
    public string RemixError {get;set;}="";
    public int PitchSemitones {get;set;}
    public bool Local {get;set;}
    public bool Scratching {get;set;}
    public bool ScratchPending {get;set;}
    public double ScratchAt {get;set;}
    public double AnalysisStart {get;set;}
    public double AnalysisEnd {get;set;}
    public TrackSection[] FullWindows {get;set;}=[];
    public bool FullAnalyzing {get;set;}
    public string FullAnalysisError {get;set;}="";
    public double FullProgress {get;set;}
    public double FullDuration {get;set;}
    public double FullBpm {get;set;}
    public string FullKey {get;set;}="";
    public double[] FullWave {get;set;}=[];
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string Error { get; set; } = "";
    public string BlockReason { get; set; } = "";
    public double[] Wave { get; set; } = [];
    public bool LoopEnabled { get; set; }
    public double LoopStart { get; set; }
    public double LoopEnd { get; set; }
    public int LoopCycles { get; set; }
    public bool FxActive { get; set; }
    public double FxRms { get; set; }
    public double OutputPeak { get; set; }
    public bool HasVideo { get; set; }
    public bool Paused { get; set; } = true;
    public bool Ended { get; set; }
    public bool Seeking { get; set; }
    public bool Pending { get; set; }
    public bool Ad { get; set; }
    public int Ready { get; set; }
    public int Revision { get; set; }
    public double SampledAt {get;set;}
    public double RawTime {get;set;}
    public double ReadSkewMs {get;set;}
    public double Time { get; set; }
    public double Duration { get; set; }
    public double Volume { get; set; }
    public double Rms { get; set; }
    public long DecodedAudioBytes { get; set; }
    public bool Audible => !Paused && !Muted && Volume > .01 && Rms > .0001;
    public bool Muted { get; set; }
    public bool Controlled { get; set; }
    public bool Scheduled { get; set; }
    public double Rate { get; set; } = 1;
    public double AnalysisBlockMs { get; set; }
    public double SampleSeconds { get; set; }
    public double Bpm { get; set; }
    public double BpmConfidence { get; set; }
    public double BeatOrigin { get; set; }
    public double BeatConfidence { get; set; }
    public double PeriodBpm { get; set; }
    public double PeriodConfidence { get; set; }
    public string Key { get; set; } = "";
    public int KeyIndex { get; set; } = -1;
    public bool KeyMinor { get; set; }
    public double KeyConfidence { get; set; }
    public double BassRatio { get; set; }
    public double MidRatio { get; set; }
    public double HighRatio { get; set; }
    public double Flatness { get; set; }
    public double Density { get; set; }
    public double RecentRms { get; set; }
    public double TempoStability { get; set; }
    public int AccentPeriod { get; set; }
    public double AccentOrigin { get; set; }
    public double AccentConfidence { get; set; }
    public double TonalActivity { get; set; }
    public double BoundaryTime { get; set; } = -1;
    public double EchoWet { get; set; }
    public double ReverbWet { get; set; }
    public bool LowEnergy { get; set; }
    public string AudioError { get; set; } = "";
    public bool Analysis { get; set; }
    public bool Quiet { get; set; }
    public bool Dip { get; set; }
    public bool Usable => HasVideo && Id.Length > 0 && !RemixBusy && !Pending && !Seeking && !Ad && Error.Length == 0 && BlockReason.Length == 0 && Duration > 2 && Ready >= 2;
}

public sealed class Deck
{
    public BrowserPage? Page;
    public PlanTimeline Timeline=new();
    public Label Label = new() { Dock = DockStyle.Top, Height = 80, Padding = new Padding(8), AutoEllipsis = true, ForeColor = Color.White };
    public TextBox Search = new() { Dock = DockStyle.Fill, PlaceholderText = "Naziv pesme ili YouTube link" };
    public MediaState State = new();
    public string Consumed = "";
    public string LastId = "";
    public long PauseSince;
    public bool Navigating;
    public double Gain;
    public int AudioTicks;
    public MediaState? Profile;
    public string FullRequestedKey="";
    public bool FullPlanReady;
    public string AnalysedKey="";
    public double AnalysedCue;
    public int Epoch => Page?.Epoch ?? 0;
    public string Key => Epoch + ":" + State.Id + (State.Local?":"+State.Revision:"");
}

public sealed class MainForm : Form
{
    public readonly Deck[] Decks = [new(),new()];
    public DjQueue Queue {get;}
    readonly string queueFile;
    readonly string?[] queuePending=[null,null];
    readonly long[] queueAt=[0,0];
    QueueForm? queueForm;
    long riseAt;double riseFrom,riseSeconds;string riseKey="";
    public void ShowQueue(){if(queueForm==null||queueForm.IsDisposed)queueForm=new QueueForm(this);queueForm.Show();queueForm.BringToFront();}
    public void SaveQueue()=>Queue.Save(queueFile);
    public void CancelQueuePreparation(){for(int i=0;i<2;i++)if(queuePending[i] is {} id){var t=Queue.Find(id);if(t!=null&&!t.Played)t.Status="ČEKA";queuePending[i]=null;}}
    public async Task PrepareQueue()
    {
        await StopAutomation();if(Host==null||Host.LoginMode)throw new InvalidOperationException("Sačekaj otvaranje dve kartice.");
        while(Busy)await Task.Delay(20);Busy=true;
        try{Queue.Enabled=true;var chosen=new List<string>();for(int i=0;i<2;i++){var t=Queue.Next(chosen);if(t==null)break;chosen.Add(t.Id);await Command(i,"pause()");await LoadQueued(i,t);}SaveQueue();}
        finally{Busy=false;}
    }
    async Task LoadQueued(int i,QueueTrack track)
    {
        queuePending[i]=track.Id;queueAt[i]=Now;track.Status="UČITAVA";
        await Decks[i].Page!.Navigate(track.Url);
    }
    async Task QueueTick()
    {
        bool changed=false;
        for(int i=0;i<2;i++)
        {
            var d=Decks[i];var s=d.State;Queue.Measure(s);
            if(queuePending[i] is {} id)
            {
                var t=Queue.Find(id)!;
                if(s.Id==id&&s.HasVideo)
                {
                    await SetGain(i,0);
                    if(s.Ad){t.Status="REKLAMA";continue;}
                    if(s.Usable){await Command(i,"pause()");if(s.Time>.1)await Command(i,"seek(0)");if(!Auto)await Command(i,"release()");t.Status="SPREMNO";queuePending[i]=null;changed=true;}
                    else if(s.BlockReason.Length>0||s.Error.Length>0){t.Status="GREŠKA";queuePending[i]=null;LastFailure="Lista: "+(s.BlockReason.Length>0?s.BlockReason:s.Error);changed=true;}
                }
                if(queuePending[i]!=null&&Now-queueAt[i]>60000&&!s.Ad){t.Status="GREŠKA";queuePending[i]=null;LastFailure="Snimak sa liste nije spreman. Proveri njegovu karticu.";changed=true;}
                continue;
            }
            var current=Queue.Find(s.Id);
            if(current!=null&&s.Usable&&!s.Ad&&!s.Paused&&s.Volume>.01&&!s.Muted)
            {
                string status=Auto&&Active==i?"SVIRA":"RUČNO SVIRA";
                if(!current.Played||current.Status!=status){current.Played=true;current.Status=status;changed=true;}
            }
            else if(current!=null&&s.Paused&&(current.Status=="SVIRA"||current.Status=="RUČNO SVIRA")){current.Status="PAUZIRANO";changed=true;}
        }
        if(Auto&&Queue.Enabled&&Stage=="idle"&&Active>=0)
        {
            int free=1-Active;var d=Decks[free];
            if(queuePending[free]==null&&d.State.Paused&&d.Key==d.Consumed)
            {
                var next=Queue.Next(Decks.Select(x=>x.State.Id),Decks[Active].State);
                if(next!=null){await LoadQueued(free,next);changed=true;}
            }
        }
        if(changed)SaveQueue();
    }
    async Task AdvanceEnergyRise()
    {
        if(!Auto||!Queue.Rise||riseAt==0||Active<0||Decks[Active].Key!=riseKey||Stage!="idle")return;
        var s=Decks[Active].State;if(s.Paused||s.Ad||!s.Usable){riseAt=0;return;}
        double f=Math.Clamp((Now-riseAt)/1000d/riseSeconds,0,1),rate=riseFrom+(1-riseFrom)*f;
        if(Math.Abs(s.Rate-rate)>.001||f>=1)await Command(Active,$"rate({Number(rate)})");
        if(f>=1)riseAt=0;
    }
    public int Active = -1;
    public int Completed;
    public int OverlapTicks;
    public readonly List<double> CueHistory = [];
    public bool Auto = false;
    public bool VerificationRunning;
    public int VerificationStep,VerificationChecks;
    public string VerificationError="";
    string verificationSummary="";
    readonly Button verify=new(){Text="Test signala",Width=145,Height=38};
    readonly Button copyResult=new(){Text="Kopiraj stanje",Width=145,Height=38};
    public bool Busy;
    public string Stage = "idle";
    public string LastFailure = "";
    public readonly List<object> Evidence = [];
    readonly System.Windows.Forms.Timer timer = new() { Interval = 120 };
    readonly Label status = new() { AutoSize = false, Dock = DockStyle.Bottom, Height = 120, Padding = new Padding(12), ForeColor = Color.White };
    readonly Button autoButton = new() { Text = "POČNI", Width = 165, Height = 38 };
    readonly JsonSerializerOptions json = new() { PropertyNameCaseInsensitive = true };
    long armedAt, phaseAt, lastEvidence;
    int incoming;
    string nextKey = "";
    double cue, fadeSeconds, probeSamples, outputGain=1;
    bool probeAd;
    int syncCorrections;
    double syncRate=1;
    MediaState? syncA,syncB;
    public TransitionPlan? Plan;
    public TransitionWindow? Scheduled {get;private set;}
    string scheduledKey="";double scheduledCue,scheduledRate=1,lastMediaTime;long lastMediaAt;
    public string PlanSummary => AutoStatus();
    public string PlanDetails=>Plan==null?"":TransitionPlanner.Describe(Plan);
    public double? SecondsToTransition=>Auto&&Stage=="idle"&&Scheduled!=null&&Active>=0&&!Decks[Active].State.Paused&&Decks[Active].State.Usable&&Decks[Active].State.Ready>=3&&Ready(1-Active)?TransitionWindowPlanner.Remaining(Scheduled,Decks[Active].State):null;
    void ClearSchedule(){Scheduled=null;scheduledKey="";lastMediaAt=0;}
    string AutoStatus()
    {
        if(!Auto)return "PRIPREMA — pritisni POČNI kada je jedna kartica spremna i pauzirana.";
        if(Decks.Any(d=>d.State.BlockReason.Length>0))return "YouTube traži prijavu. Otvori YouTube prijava.";
        if(Decks.Any(d=>d.State.Ad))return "Čekam završetak reklame — prelaz nije zakazan.";
        if(Stage=="idle"&&Decks.Any(d=>d.State.FullAnalyzing))return "Analiza celih lokalnih fajlova: "+string.Join(" · ",Decks.Select((d,i)=>$"{(i==0?"A":"B")} {d.State.FullProgress:P0}"));
        if(Stage=="probing")return "Analiziram sledeći snimak bez zvuka; biram ulaznu tačku.";
        if(Stage=="restoring")return "Vraćam sledeći snimak na pripremljenu poziciju…";
        if(Stage=="starting")return "Pokrećem sledeći snimak i usklađujem prelaz…";
        if(Stage=="fading")return $"PRELAZ U TOKU · preostalo {TransitionWindowPlanner.Clock(fadeSeconds-(Now-phaseAt)/1000d)} · {Plan?.Name}";
        if(Active<0)return "Čekam aktivnu karticu.";
        if(Decks[Active].State.Paused&&!Decks[Active].State.Ended)return "Aktivna kartica je pauzirana — odbrojavanje je zaustavljeno.";
        if(!Decks[Active].State.Usable||Decks[Active].State.Ready<3)return "Čekam učitavanje aktivnog snimka — odbrojavanje je zaustavljeno.";
        if(SecondsToTransition is double left&&Scheduled is {} w)
            return $"PRELAZ ZA {TransitionWindowPlanner.Clock(left)} · {Plan?.Name} · trajanje {Plan?.Seconds:0.0} s\n{(Active==0?"A":"B")} izlaz {TransitionWindowPlanner.Position(w.Exit)} → {(Active==0?"B":"A")} ulaz {TransitionWindowPlanner.Position(w.Entry)} · {w.ExitReason}\n{TransitionPlanner.Describe(w.Mix)}";
        return LastFailure.Length>0?LastFailure:planText.Length>0?planText:"Čekam sledeći snimak: učitaj ga i pauziraj posle reklame.";
    }
    public readonly List<string> AppliedPlans=[];
    double incomingGain=1,outgoingGain=1;
    bool effectsReady,effectsRequested,bridgeLoop;
    long effectsAt;
    long bridgeAt;
    string bridgeKey="",bridgeUsedKey="";
    public double PhaseErrorMs;
    double previousPhaseError,previousNudge;
    public readonly List<double> CalibrationPhaseErrors=[];
    string activeKey="", planText="";
    bool readyOnce, closing;
    public BrowserHost? Host;
    readonly Button login = new() { Text="YouTube prijava", Width=185, Height=38 };
    public static long Now => Environment.TickCount64;

    public bool Hosted { get; }
    bool initialized;
    public MainForm(bool hosted=false)
    {
        Hosted=hosted;
        queueFile=Path.Combine(Program.TestMode?Program.TestPath:Program.Data,"dj-queue.json");Queue=DjQueue.Load(queueFile);
        Text = "TwoTabDJ — Auto DJ 0.9.1";
        Width = 1100; Height = 590; MinimumSize = new Size(840,560);
        BackColor = Color.FromArgb(22,23,29); ForeColor = Color.White;
        Font = new Font("Segoe UI", 10);
        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(10), WrapContents = true };
        var name = new Label { Text = "TwoTabDJ", AutoSize = true, Font = new Font("Segoe UI",17,FontStyle.Bold), Margin = new Padding(3,2,20,3) };
        var next = new Button { Text = "Prelaz sada", Width = 125, Height = 38 };
        var cancel = new Button { Text = "Otkaži prelaz", Width = 125, Height = 38 };
        foreach(var b in new[]{autoButton,next,cancel,login,verify,copyResult}) { b.BackColor=Color.FromArgb(43,46,57); b.ForeColor=Color.White; b.FlatStyle=FlatStyle.Flat; }
        autoButton.Click += async (_,_) => { if(Auto)await StopAutomation();else await StartAutomation(); };
        next.Click += async (_,_) => { if (Stage=="idle" && Active>=0 && Ready(1-Active,true)) await StartTransition(true); };
        cancel.Click += async (_,_) => await StopAutomation();
        login.Click+=async(_,_)=>await Login();
        verify.Click+=async(_,_)=>{if(!VerificationRunning)await RunVerification();};
        copyResult.Click+=(_,_)=>{
            var snapshot=$"TwoTabDJ 0.9.1 | AUTO={Auto} | stanje={Stage} | aktivna={Active} | prelazi={Completed} | {Host?.Version}\r\n"+
                string.Join("\r\n",Decks.Select((d,i)=>$"{(i==0?"A":"B")}: pauza={d.State.Paused}, reklama={d.State.Ad}, vreme={d.State.Time:0.0}/{d.State.Duration:0.0}, BPM={d.State.Bpm:0.0}, analiza={d.State.SampleSeconds:0.0}s, zvuk={d.State.Volume:0.00}, spremna={Ready(i)}"))+"\r\n"+AutoStatus()+"\r\n"+LastFailure;
            Clipboard.SetText(snapshot+(verificationSummary.Length>0?"\r\n"+verificationSummary:""));MessageBox.Show("Stanje je kopirano. Možeš ga nalepiti u razgovor.","TwoTabDJ");
        };
        autoButton.Enabled=false;
        autoButton.BackColor=Color.FromArgb(16,100,70);
        bar.Controls.AddRange([name,autoButton,next,cancel,login,verify,copyResult]);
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
            d.Timeline.Dock=DockStyle.Top;d.Timeline.Height=90;panel.Controls.Add(focus);panel.Controls.Add(d.Timeline); panel.Controls.Add(searchbar); panel.Controls.Add(d.Label); split.Controls.Add(panel,i,0);
        }
        Controls.Add(split); Controls.Add(status); Controls.Add(bar);
        status.Text="Pokretanje YouTube-a…";
        Shown+=async(_,_)=>await Initialize();
        FormClosing+=async(_,e)=>{
            if(closing)return;
            if(Hosted){e.Cancel=true;Hide();return;}
            e.Cancel=true;closing=true;timer.Stop();
            try{if(Host!=null)await Host.DisposeAsync();}catch{}
            Close();
        };
        timer.Tick+=async(_,_)=>await Poll();
    }
    public async Task NavigateInput(int i)
    {
        var value=Decks[i].Search.Text.Trim(); if(value.Length==0)return;
        string url;
        if(Uri.TryCreate(value,UriKind.Absolute,out var uri) && uri.Scheme=="https" && (uri.Host=="www.youtube.com"||uri.Host=="youtube.com"||uri.Host=="m.youtube.com"||uri.Host=="youtu.be")) url=value;
        else url="https://www.youtube.com/results?search_query="+Uri.EscapeDataString(value);
        try{if(Decks[i].Page!=null){await Decks[i].Page!.Navigate(url);await Decks[i].Page!.Focus();}}catch(Exception e){status.Text=e.Message;}
    }
    public async Task Initialize()
    {
        if(initialized)return;initialized=true;
        try
        {
            string profile=Program.TestMode ? Path.Combine(Program.TestPath,"profile") : Path.Combine(Program.Data,"BrowserProfile");
            Host=new BrowserHost(profile);await Host.Start();
            await BindPages();
            readyOnce=true;timer.Start();
            if(Program.MixTest)await MixSelfTest.Run(this);
            else if(Program.TestMode&&!Program.InteractiveTest&&!Program.DjTest&&!Program.StudioTest&&!Program.FileTest)await SelfTest.Run(this);
            else if(Program.InteractiveTest)
            {
                bool passed=await RunVerification();
                if(Program.InteractiveTest)
                {
                    bool ui=verify.Enabled&&copyResult.Enabled&&!VerificationRunning&&!Auto&&verificationSummary.Length>0;
                    File.WriteAllText(Path.Combine(Program.TestPath,"interactive-result.json"),JsonSerializer.Serialize(new{passed,ui,VerificationChecks,verificationSummary}));
                    if(Host!=null)await Host.DisposeAsync();
                    Environment.Exit(passed&&ui?0:1);
                }
            }
        }
        catch(Exception e)
        {
            File.WriteAllText(Path.Combine(Program.TestPath,"startup-error.txt"),e.ToString());
            LastFailure=e.Message;status.Text="Pokretanje nije uspelo: "+e.Message;
            if(Program.TestMode)Environment.Exit(1);
        }
    }
    public async Task Shutdown()
    {
        closing=true;timer.Stop();while(Busy)await Task.Delay(20);
        if(Host!=null)await Host.DisposeAsync();Dispose();
    }
    async Task BindPages()
    {
        Auto=false;Active=-1;Stage="idle";armedAt=0;ClearSchedule();autoButton.Text="POČNI";
        for(int i=0;i<2;i++)
        {
            var d=Decks[i];d.Page=Host!.Pages[i];d.State=new();d.Consumed="";d.LastId="";d.PauseSince=0;d.Gain=1;d.Profile=null;d.AnalysedKey="";
            if(!Program.TestMode)await d.Page.Navigate("https://www.youtube.com/");
        }
    }
    public async Task Login()
    {
        if(Host==null)return;
        login.Enabled=false;
        try
        {
            if(!Host.LoginMode)
            {
                await SuspendControl();
                await Host.BeginLogin();
                login.Text="Nastavi posle prijave";
                status.Text="Prijavi se na YouTube u otvorenom običnom pregledaču, pa klikni „Nastavi posle prijave“.";
            }
            else
            {
                await Host.FinishLogin();await ResumeControl();
                login.Text="YouTube prijava";
                status.Text="Pripremi obe kartice, ostavi jednu da svira i pritisni POČNI.";
            }
        }
        catch(Exception e){status.Text=e.Message;}
        finally{login.Enabled=true;}
    }
    public async Task<bool> RunVerification()
    {
        if(VerificationRunning||Host==null||Host.LoginMode)return false;
        if(!Program.TestMode)return await RunIsolatedVerification();
        VerificationRunning=true;verificationSummary="";VerificationError="";VerificationStep=1;VerificationChecks=0;
        foreach(Control c in Controls)if(c!=status)c.Enabled=false;
        bool passed=false;
        try
        {
            await SuspendControl();
            Auto=false;Active=-1;Stage="idle";Completed=0;OverlapTicks=0;LastFailure="";CueHistory.Clear();Evidence.Clear();CalibrationPhaseErrors.Clear();
            foreach(var d in Decks){d.AudioTicks=0;d.Consumed="";d.PauseSince=0;}
            await ResumeControl();
            passed=await SelfTest.Run(this,true);
        }
        catch(Exception ex){VerificationError=ex.Message;}
        finally
        {
            VerificationRunning=false;
            foreach(Control c in Controls)c.Enabled=true;
            await StopCore("");
            var reason=VerificationError.Contains("AUTHENTICATION REQUIRED") ? "YouTube traži prijavu. Klikni „YouTube prijava“, prijavi se, pa „Nastavi posle prijave“." : "Provera nije prošla. Klikni „Kopiraj rezultat“ i pošalji rezultat u razgovor.";
            verificationSummary="TwoTabDJ 0.9.1 — "+(passed?"PROVERA USPEŠNA":"PROVERA NIJE PROŠLA")+"\r\n"+
                "Provere: "+VerificationChecks+"; prelazi: "+Completed+"; pregledač: "+Host.Version+"\r\n"+
                (passed?"Automatski prelazi u obe strane, pauzirane početne tačke i preklapanje zvuka su potvrđeni.":reason)+
                (VerificationError.Length>0?"\r\nDetalj: "+VerificationError.Split('\n')[0]:"");
            File.WriteAllText(Path.Combine(Program.TestPath,"rezultat.txt"),verificationSummary);
            status.Text=passed?"PROVERA USPEŠNA — možeš da biraš svoje snimke u karticama A i B.":reason;
            if(!Program.TestMode)MessageBox.Show(passed?"YouTube provera je prošla.\nOba automatska prelaza su potvrđena.\nSada možeš da biraš svoje snimke u karticama A i B.":reason,"TwoTabDJ — rezultat provere",MessageBoxButtons.OK,passed?MessageBoxIcon.Information:MessageBoxIcon.Warning);
        }
        return passed;
    }
    async Task<bool> RunIsolatedVerification()
    {
        VerificationRunning=true;verify.Enabled=false;verificationSummary="Lokalna provera testnih signala je u toku; tvoje kartice ostaju otvorene.";
        string folder=Path.Combine(Program.Data,"Verification",DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N")[..6]);
        Directory.CreateDirectory(folder);
        try
        {
            var start=new ProcessStartInfo(Environment.ProcessPath!){UseShellExecute=false};
            start.ArgumentList.Add("--self-test-interactive-local");start.ArgumentList.Add(folder);
            using var process=Process.Start(start)??throw new Exception("Test nije mogao da se pokrene.");
            await process.WaitForExitAsync();
            verificationSummary=File.Exists(Path.Combine(folder,"rezultat.txt"))?await File.ReadAllTextAsync(Path.Combine(folder,"rezultat.txt")):"Test nije završen. Pogledaj dijagnostiku u "+folder;
            verificationSummary+="\r\nOpseg: lokalni kalibracioni signali; ovo nije potvrda rada YouTube muzike/reklama.";
            MessageBox.Show(verificationSummary,"TwoTabDJ — lokalna provera",MessageBoxButtons.OK,process.ExitCode==0?MessageBoxIcon.Information:MessageBoxIcon.Warning);
            return process.ExitCode==0;
        }
        catch(Exception e){verificationSummary=e.Message;MessageBox.Show(e.Message,"Provera nije završena");return false;}
        finally{VerificationRunning=false;verify.Enabled=true;DrawStatus();}
    }
    public async Task SuspendControl()
    {
        readyOnce=false;while(Busy)await Task.Delay(50);
        await StopCore("");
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
    async Task ReadStates()
    {
        for(int i=0;i<2;i++)
        {
            var d=Decks[i];d.Navigating=d.Page?.Navigating??false;
            var raw=await Script(i,"window.__twoTabDJ?.state() || null");
            d.State=JsonSerializer.Deserialize<MediaState>(raw,json)??new();
            if(d.LastId!=d.Key){d.LastId=d.Key;d.PauseSince=0;d.Profile=null;d.AnalysedKey="";d.FullRequestedKey="";d.FullPlanReady=false;}
            bool full=TrackProfiles.Complete(d.State);if(full!=d.FullPlanReady){d.FullPlanReady=full;d.Profile=null;d.AnalysedKey="";if(Auto)ClearSchedule();}
            if(d.State.Paused&&d.State.Usable&&!d.Navigating){if(d.PauseSince==0)d.PauseSince=Now;}else d.PauseSince=0;
            if(d.State.Audible)d.AudioTicks++;
        }
        MediaClock.Align(Decks.Select(d=>d.State).ToArray());
    }
    public bool CanArm(out string reason)
    {
        reason="";
        if(Host==null||Host.LoginMode||Decks.Any(d=>d.Navigating)){reason="Čekam povezivanje i učitavanje kartica.";return false;}
        if(Decks.Any(d=>d.State.Ad)){reason="Sačekaj završetak reklame.";return false;}
        var playing=Enumerable.Range(0,2).Where(i=>Decks[i].State.Usable&&!Decks[i].State.Paused&&!Decks[i].State.Ended&&!Decks[i].State.Muted&&Decks[i].State.Volume>.01).ToArray();
        if(playing.Length!=1){reason="Jedna kartica treba da svira sa zvukom, a druga da bude pauzirana.";return false;}
        int a=playing[0],b=1-a;
        if(!Decks[b].State.Usable||!Decks[b].State.Paused||Decks[b].State.Ended){reason="Pauziraj učitan sledeći snimak na željenom početku.";return false;}
        var candidate=TransitionPlanner.Choose(Decks[a].State,Decks[b].State);
        if(!candidate.Valid){reason=candidate.Reason;return false;}
        reason="Spremno: "+candidate.Name;return true;
    }
    public async Task<bool> StartAutomation()
    {
        if(Auto)return true;
        while(Busy)await Task.Delay(20);Busy=true;
        try
        {
            await ReadStates();
            if(!CanArm(out var readiness)){LastFailure=readiness;return false;}
            if(Decks.Any(d=>d.State.Ad)){LastFailure="Sačekaj da se reklame završe. Zatim jedan snimak pauziraj i pritisni POČNI.";return false;}
            var playing=Enumerable.Range(0,2).Where(i=>Decks[i].State.Usable&&!Decks[i].State.Paused&&!Decks[i].State.Ended).ToArray();
            if(playing.Length!=1){LastFailure="Za POČNI jedna kartica mora da svira, a druga da bude pauzirana. Pripremu nastavi slobodno.";return false;}
            int a=playing[0],b=1-a;
            if(!Decks[b].State.Usable||!Decks[b].State.Paused){LastFailure="Otvori stvarni sledeći snimak i pauziraj ga na željenom početku.";return false;}
            if(Decks[a].State.Muted||Decks[a].State.Volume<.01){LastFailure="Uključi zvuk kartice koja svira, pa pritisni POČNI.";return false;}
            for(int i=0;i<2;i++){await Command(i,"loop(0,0,false)");await Command(i,"fx(0,0,0,0,false)");}
            Plan=null;ClearSchedule();bridgeLoop=false;bridgeUsedKey="";
            if(Queue.Enabled&&Queue.Find(Decks[b].State.Id)?.Played==true)Decks[b].Consumed=Decks[b].Key;
            Active=a;activeKey=Decks[a].Key;outputGain=Decks[a].State.Volume;Auto=true;Stage="idle";armedAt=0;LastFailure="";
            await SetGain(a,outputGain);await SetGain(b,0);autoButton.Text="ZAUSTAVI";return true;
        }
        finally{Busy=false;DrawStatus();}
    }
    public async Task StopAutomation()
    {
        while(Busy)await Task.Delay(20);Busy=true;
        try{await StopCore("Automatika je zaustavljena. Kartice pripremaš slobodno.");}
        finally{Busy=false;DrawStatus();}
    }
    async Task EnsureLocalAnalysis()
    {
        for(int i=0;i<2;i++)
        {
            var d=Decks[i];if(!d.State.Local||!d.State.Usable||TrackProfiles.Complete(d.State)||d.FullRequestedKey==d.Key||d.State.Duration>1800)continue;
            d.FullRequestedKey=d.Key;await Script(i,"void window.localAudio.analyze()");
        }
    }
    async Task StopCore(string reason)
    {
        riseAt=0;CancelQueuePreparation();SaveQueue();
        if(Stage!="idle"&&Active>=0)
        {
            if(Decks[incoming].Key==nextKey){await Command(incoming,"pause()");if(!Decks[incoming].State.Ad)await Command(incoming,$"seek({Number(cue)})");}
            await SetGain(Active,outputGain);
        }
        for(int i=0;i<2;i++)if(Decks[i].Page!=null)await Command(i,"release()");
        bridgeLoop=false;Plan=null;ClearSchedule();Auto=false;Active=-1;Stage="idle";armedAt=0;LastFailure=reason;autoButton.Text="POČNI";
    }
    static string Number(double n)=>n.ToString("F5",System.Globalization.CultureInfo.InvariantCulture);
    static double Mod(double x,double y)=>(x%y+y)%y;
    public async Task Poll()
    {
        if(Busy||closing||!readyOnce)return;Busy=true;
        try
        {
            await ReadStates();
            await QueueTick();await AdvanceEnergyRise();
            if(Auto&&Active>=0)
            {
                var a=Decks[Active];var b=Decks[1-Active];
                await EnsureLocalAnalysis();
                if(a.Key!=activeKey&&a.State.Id.Length>0){await StopCore("Aktivna kartica je promenjena. Pripremi kartice i pritisni POČNI.");}
                else if(Stage=="probing"||Stage=="restoring")await AdvanceProbe();
                else if(Stage!="idle")await AdvanceTransition();
                else if(Decks.Any(d=>d.State.FullAnalyzing)&&a.State.Duration-a.State.Time>8*a.State.Rate){ClearSchedule();planText="Analiziram cele lokalne fajlove…";}
                else if(a.State.Usable&&(!a.State.Paused||a.State.Ended))
                {
                    if(Math.Abs(a.State.Volume-a.Gain)>.01)await SetGain(Active,a.Gain);
                    if(Ready(1-Active))
                    {
                        bool urgent=a.State.Ended||bridgeLoop||a.State.Duration-a.State.Time<=22*a.State.Rate;
                        if(b.AnalysedKey!=b.Key||Math.Abs(b.AnalysedCue-b.State.Time)>.2)
                        {
                            if(urgent)CacheProfile(1-Active,b.State.Time);
                            else if(TrackProfiles.Complete(b.State)||(b.State.SampleSeconds>=12&&b.State.Analysis&&b.State.AnalysisStart<=b.State.Time+.25&&b.State.AnalysisEnd>=b.State.Time+8))CacheProfile(1-Active,b.State.Time);
                            else if(a.State.Duration-a.State.Time>22*a.State.Rate){await BeginProbe();}
                            else CacheProfile(1-Active,b.State.Time);
                        }
                        if(Stage=="idle")
                        {
                            if(armedAt==0){armedAt=Now;}
                            Plan=Scheduled?.Mix??TransitionPlanner.Choose(a.State,ProfileAtCue(b));
                            if(!Plan.Valid){ClearSchedule();planText=Plan.Reason;}
                            else
                            {
                                bool jumped=lastMediaAt>0&&Math.Abs(a.State.Time-lastMediaTime-(Now-lastMediaAt)/1000d*a.State.Rate)>1.5;
                                if(Scheduled==null||scheduledKey!=b.Key||Math.Abs(scheduledCue-b.State.Time)>.2||Math.Abs(scheduledRate-a.State.Rate)>.004||jumped)
                                {
                                    Plan=TransitionPlanner.Choose(a.State,ProfileAtCue(b));
                                    Scheduled=TransitionWindowPlanner.Create(a.State,ProfileAtCue(b),Plan,b.State.Time,b.Profile?.AnalysisEnd??b.State.AnalysisEnd);
                                    scheduledKey=b.Key;scheduledCue=b.State.Time;scheduledRate=a.State.Rate;Plan=Scheduled.Mix;
                                }
                                
                                // A newly measured energy drop may advance the plan, with a visible lead-in.
                                var timing=TransitionTiming.Decide(a.State,Plan,(Now-armedAt)/1000d,bridgeLoop);
                                double ending=TransitionTiming.EndingPoint(a.State,Plan);
                                if(!TrackProfiles.Complete(a.State)&&timing.Start&&a.State.Time<ending&&!a.State.Ended&&!bridgeLoop&&a.State.Time+2*a.State.Rate<Scheduled.Exit)
                                    Scheduled=Scheduled with{Exit=Math.Min(ending,a.State.Time+2*a.State.Rate),ExitReason="Izmereno smanjenje energije"};
                                if(Scheduled.Exit>ending)Scheduled=Scheduled with{Exit=ending,ExitReason="Završni deo snimka"};
                                Plan=Scheduled.Mix;lastMediaTime=a.State.Time;lastMediaAt=Now;planText="";
                                if(a.State.Ended||bridgeLoop||a.State.Time>=Scheduled.Exit)await StartTransition();
                            }
                        }
                    }
                    else
                    {
                        ClearSchedule();await MaintainBridge();
                        armedAt=0;if(!bridgeLoop)planText=b.State.Ad?"Čekam završetak reklame.":b.Navigating||!b.State.Usable?"Sledeći snimak još nije učitan.":!b.State.Paused?"Pauziraj sledeći snimak na željenom početku.":b.Key==b.Consumed?"Otvori novu pesmu u oslobođenoj kartici.":"Sledeći snimak se priprema…";
                        if(!b.State.Paused&&b.State.Controlled)await Command(1-Active,"release()");
                    }
                }
                else {ClearSchedule();planText=a.State.Ad?"Čekam završetak reklame aktivne kartice.":a.State.Paused?"Aktivna kartica je pauzirana.":"Čekam učitavanje aktivnog snimka.";}
            }
            DrawStatus();
            if(Stage=="fading"&&Decks.All(d=>d.State.Audible&&d.State.Volume>.03&&d.State.Volume<outputGain*.97))OverlapTicks++;
            if(Program.LocalTest&&Stage=="fading"&&Decks.All(d=>d.State.Id=="local-test"&&!d.State.Seeking&&!d.State.Paused))
                CalibrationPhaseErrors.Add(Math.Abs(Mod(Decks[0].State.Time-Decks[1].State.Time+.25,.5)-.25)*1000);
            if(Program.TestMode&&Now-lastEvidence>350)
            {
                lastEvidence=Now;Evidence.Add(new{ms=Now,Auto,active=Active,Stage,Completed,PhaseErrorMs,scheduled=Scheduled,countdown=SecondsToTransition,decks=Decks.Select(d=>new{d.State.Id,d.State.Time,d.State.RawTime,d.State.SampledAt,d.State.ReadSkewMs,d.State.Paused,d.State.Volume,d.State.Muted,d.State.Ad,d.State.Bpm,d.State.BeatOrigin,d.State.BeatConfidence,d.State.AnalysisBlockMs,d.State.Key,d.State.SampleSeconds}).ToArray()});
            }
        }
        catch(Exception e)
        {
            LastFailure=e.Message;
            try{await StopCore("Veza je prekinuta: "+e.Message);}catch{Auto=false;autoButton.Text="POČNI";}
        }
        finally{Busy=false;}
    }
    void CacheProfile(int i,double at)
    {
        var d=Decks[i];d.Profile=d.State;d.AnalysedKey=d.Key;d.AnalysedCue=at;
    }
    async Task BeginProbe()
    {
        ClearSchedule();incoming=1-Active;cue=Decks[incoming].State.Time;nextKey=Decks[incoming].Key;probeSamples=Decks[incoming].State.SampleSeconds;phaseAt=Now;probeAd=false;
        Stage="probing";await SetGain(incoming,0);await Command(incoming,"play()");
    }
    async Task AdvanceProbe()
    {
        var b=Decks[incoming];
        if(b.Key!=nextKey||b.Navigating){await Command(incoming,"release()");Stage="idle";armedAt=0;return;}
        if(Stage=="restoring")
        {
            if(b.State.Paused&&!b.State.Seeking&&Math.Abs(b.State.Time-cue)<.25){Stage="idle";armedAt=0;}
            else if(Now-phaseAt>10000)await Abort("Sledeći snimak nije završio učitavanje početne tačke; čeka se ponovna priprema.");
            return;
        }
        if(b.State.Ad){probeAd=true;return;}
        if(probeAd){probeAd=false;probeSamples=b.State.SampleSeconds;phaseAt=Now;await Command(incoming,$"seek({Number(cue)})");return;}
        if(!b.State.Usable)return;
        if(b.State.Paused&&!b.State.Ended&&Now-phaseAt>1500){Stage="idle";await Command(incoming,"release()");return;}
        bool enough=b.State.SampleSeconds-probeSamples>=Math.Min(14,Math.Max(1,b.State.Duration-cue-.5));
        bool urgent=Decks[Active].State.Duration-Decks[Active].State.Time<7*Decks[Active].State.Rate;
        bool noCapture=Now-phaseAt>18000&&b.State.SampleSeconds-probeSamples<1;
        if(enough||urgent||noCapture||b.State.Ended)
        {
            CacheProfile(incoming,cue);await Command(incoming,"pause()");await Command(incoming,$"seek({Number(cue)})");Stage="restoring";phaseAt=Now;
        }
    }
    public static MediaState ProfileAtCue(Deck deck)
    {
        if(deck.Profile==null)return deck.State;
        var p=deck.Profile.Copy();
        p.Time=deck.State.Time;p.Duration=deck.State.Duration;p.Ad=deck.State.Ad;p.Ready=deck.State.Ready;
        p.Seeking=deck.State.Seeking;p.Pending=deck.State.Pending;p.Error=deck.State.Error;p.BlockReason=deck.State.BlockReason;
        return TrackProfiles.At(p,p.Time);
    }
    async Task MaintainBridge()
    {
        var a=Decks[Active];var s=a.State;
        if(bridgeLoop){if(a.Key!=bridgeKey||Now-bridgeAt>20000){await Command(Active,"loop(0,0,false)");bridgeLoop=false;}return;}
        // Short emergency bridge only in a sparse rhythmic tail. Never loops advertisements.
        if(bridgeUsedKey==a.Key||s.Ad||s.Ended||s.Paused||s.Bpm<60||s.BpmConfidence<.55||s.Density>.3||s.BassRatio<.45||s.MidRatio>.4||s.TempoStability<.7||s.Duration-s.Time>2||s.Time<8)return;
        double length=4*60/s.Bpm,start=Math.Max(0,s.Time-length),end=s.Time;
        await Command(Active,$"loop({Number(start)},{Number(end)},true)");bridgeLoop=true;bridgeAt=Now;bridgeKey=a.Key;bridgeUsedKey=a.Key;
        planText="Kratka ritmička petlja dok sledeći snimak ne bude spreman.";
    }
    async Task ResetEffects()
    {
        for(int i=0;i<2;i++)await Command(i,"mixFx(0,0,0,0,0,0,0.5,1,false)");
        effectsReady=false;
    }
    public async Task StartTransition(bool manual=false)
    {
        if(!Auto||Stage!="idle"||Active<0||!Ready(1-Active,manual))return;
        incoming=1-Active;cue=!manual&&Scheduled!=null&&scheduledKey==Decks[incoming].Key?Scheduled.Entry:Decks[incoming].State.Time;nextKey=Decks[incoming].Key;phaseAt=Now;Stage="starting";
        var a=Decks[Active].State;var b=Decks[incoming].Profile??Decks[incoming].State;
        b=TrackProfiles.At(ProfileAtCue(Decks[incoming]),cue);b.Time=cue;
        var actual=TransitionPlanner.Choose(a,b);
        Plan=!actual.Valid?actual:!manual&&Scheduled!=null?Scheduled.Mix:actual;
        a=TrackProfiles.At(a,a.Time);
        if(!Plan.Valid){Stage="idle";LastFailure=Plan.Reason;return;}
        if(bridgeLoop){await Command(Active,"loop(0,0,false)");bridgeLoop=false;}
        outgoingGain=a.Volume;incomingGain=Math.Clamp(outputGain*Plan.GainTrim,0,1);
        fadeSeconds=Math.Min(Plan.Seconds,Math.Max(.18,(a.Duration-a.Time)/Math.Max(.5,a.Rate)-.4));
        effectsReady=false;effectsRequested=false;double rate=Plan.Rate,delay=0;
        syncA=a;syncB=b;syncRate=rate;syncCorrections=0;PhaseErrorMs=0;previousPhaseError=previousNudge=0;
        if(Plan.Sync&&a.BeatConfidence>=.4&&b.BeatConfidence>=.4)
        {
            double p=60/a.Bpm;delay=Mod(a.BeatOrigin-a.Time,p)/a.Rate-Mod(b.BeatOrigin-cue,60/b.Bpm)/rate;
            while(delay<.15)delay+=p/a.Rate;
            delay=Math.Min(delay,Math.Max(0,(a.Duration-a.Time)/Math.Max(.5,a.Rate)-fadeSeconds-.3));
        }
        CueHistory.Add(cue);await SetGain(incoming,0);if(Math.Abs(Decks[incoming].State.Time-cue)>.08)await Command(incoming,$"seek({Number(cue)})");await Command(incoming,$"rate({Number(rate)})");await Command(incoming,$"playAfter({Number(delay*1000)})");
    }
    async Task AdvanceTransition()
    {
        var a=Decks[Active];var b=Decks[incoming];
        if(b.Key!=nextKey||b.Navigating){await ResetEffects();await SetGain(Active,outputGain);Stage="idle";armedAt=0;return;}
        if(b.State.Ad)
        {
            await ResetEffects();await SetGain(incoming,0);await SetGain(Active,outputGain);probeAd=true;probeSamples=b.State.SampleSeconds;Stage="probing";return;
        }
        if(a.State.Ad){await Abort("Čekam završetak reklame na aktivnoj kartici.");return;}
        if(Stage=="starting")
        {
            if(!b.State.Paused&&!b.State.Seeking&&b.State.Ready>=3&&b.State.Time>cue+.12)
            {
                if(!effectsRequested&&Plan?.Sync==true&&syncA?.Bpm>0&&syncB?.Bpm>0&&syncA.BeatConfidence>=.4&&syncB.BeatConfidence>=.4)
                {
                    double p=60/(syncA.Bpm*syncA.Rate);
                    double phaseA=Mod(a.State.Time-syncA.BeatOrigin,60/syncA.Bpm)/syncA.Rate;
                    double phaseB=Mod(b.State.Time-syncB.BeatOrigin,60/syncB.Bpm)/syncRate;
                    double error=Mod(phaseA-phaseB+p/2,p)-p/2;PhaseErrorMs=error*1000;
                    if(Math.Abs(error)>.02&&syncCorrections<3)
                    {
                        double seekDelay=syncCorrections>0?Mod(error-previousPhaseError+previousNudge/syncRate+p/2,p)-p/2:0;
                        seekDelay=Math.Clamp(seekDelay,0,.15);
                        double correction=Math.Clamp((error+seekDelay)*syncRate,-.25,.25);
                        correction=Math.Max(correction,cue-b.State.Time);
                        previousPhaseError=error;previousNudge=correction;syncCorrections++;
                        await Command(incoming,$"nudge({Number(correction)})");return;
                    }
                }
                if(Plan!=null&&(Plan.BassSwap||Plan.Filter>0||Plan.MidDuck!=0||Plan.Echo>0||Plan.Reverb>0))
                {
                    if(!effectsRequested){await Command(Active,"mixFx(0,0,0,0,0,0,0.5,1,true)");await Command(incoming,"mixFx(0,0,0,0,0,0,0.5,1,true)");effectsRequested=true;effectsAt=Now;}
                    await ReadStates();effectsReady=a.State.FxActive&&b.State.FxActive;
                    if(!effectsReady&&Now-effectsAt<1200&&a.State.Duration-a.State.Time>.6)return;
                    if(!effectsReady){await ResetEffects();Plan=Plan with{Kind="fade",Name="Kratko pretapanje",Reason="Direktno pretapanje bez dodatne audio obrade.",Seconds=1.5,BassSwap=false,Filter=0,MidDuck=0,Echo=0,Reverb=0};fadeSeconds=Math.Min(fadeSeconds,1.5);}
                }
                AppliedPlans.Add((effectsReady?"fx:":"gain:")+(Plan?.Kind??"fade"));
                phaseAt=Now;Stage="fading";
            }
            else if(Now-phaseAt>12000)await Abort("Sledeći snimak nije krenuo. Trenutni nastavlja; automatika čeka.");
            return;
        }
        if(!b.State.Usable||b.State.Paused||b.State.Ready<3){await Abort("Sledeći snimak je zastao; trenutni ostaje aktivan.");return;}
        var f=Math.Clamp((Now-phaseAt)/1000d/fadeSeconds,0,1);
        if(effectsReady&&Plan!=null)
        {
            double curve=f*f*(3-2*f),p=syncA?.Bpm>0?60/(syncA.Bpm*syncA.Rate):.5;
            double swap=Math.Clamp((f-.25)*2,0,1);
            double lowA=Plan.BassSwap?-24*swap:0,lowB=Plan.BassSwap?-24*(1-swap):0;
            double dry=Plan.Echo>0||Plan.Reverb>0?Math.Max(0,1-f*1.5):1;
            await Command(Active,$"mixFx({Number(lowA)},{Number(Plan.MidDuck*curve)},0,{Number(Plan.Filter*curve)},{Number(Plan.Echo)},{Number(Plan.Reverb)},{Number(p)},{Number(dry)},true)");
            await Command(incoming,$"mixFx({Number(lowB)},{Number(Plan.MidDuck*(1-curve))},0,{Number(-Plan.Filter*(1-curve))},0,0,{Number(p)},1,true)");
        }
        await SetGain(incoming,incomingGain*Math.Sin(f*Math.PI/2));await SetGain(Active,outgoingGain*Math.Cos(f*Math.PI/2));
        if(f>=1)
        {
            int old=Active;Active=incoming;activeKey=Decks[Active].Key;Stage="idle";armedAt=0;ClearSchedule();Completed++;Decks[old].Consumed=Decks[old].Key;Queue.Complete(Decks[old].State.Id);SaveQueue();
            if(Queue.Rise&&Plan?.Sync==true&&Plan.Rate<.999){riseAt=Now;riseFrom=Plan.Rate;riseSeconds=Math.Clamp(32*60/Math.Max(60,Decks[Active].State.Bpm),8,32);riseKey=activeKey;}
            await Command(old,"pause()");await ResetEffects();LastFailure="";
        }
    }
    async Task Abort(string reason)
    {
        await ResetEffects();
        await SetGain(incoming,0);await Command(incoming,"pause()");
        if(Decks[incoming].Key==nextKey&&!Decks[incoming].State.Ad)await Command(incoming,$"seek({Number(cue)})");
        await SetGain(Active,outputGain);Stage="idle";armedAt=0;LastFailure=reason;
    }
    void DrawStatus()
    {
        autoButton.Enabled=Auto||CanArm(out _);
        for(int i=0;i<2;i++)
        {
            var d=Decks[i];var profile=d.Profile??d.State;
            string label=d.State.Ad?"REKLAMA":Auto&&i==Active?"SVIRA":Ready(i)?"SPREMNA":d.State.Paused?"PAUZA":"PRIPREMA";
            string bpm=profile.Bpm>0?$"≈{profile.Bpm:0} BPM":"tempo se analizira";
            string key=profile.Key.Length>0?"≈"+profile.Key:"tonalitet se analizira";
            d.Label.Text=$"{(i==0?"A":"B")} · {label} · {d.State.Title}\n{bpm} · {key}";
            d.Timeline.State=Auto&&i!=Active?ProfileAtCue(d):d.State;
            d.Timeline.Marker=Auto&&Scheduled!=null?(i==Active?Scheduled.Exit:Scheduled.Entry):null;
            d.Timeline.MarkerName=i==Active?"IZLAZ":"ULAZ";d.Timeline.Invalidate();
            d.Label.BackColor=Auto&&i==Active?Color.FromArgb(16,100,70):Color.FromArgb(37,40,49);
        }
        if(VerificationRunning){status.Text=$"TEST SIGNALA — korak {VerificationStep}. Sačekaj rezultat.";return;}
        if(!Auto){status.Text=LastFailure.Length>0?LastFailure:"PRIPREMA — obe kartice smeju da rade. Kada jedna svira, a druga je pauzirana posle reklame, pritisni POČNI.";return;}
        if(Decks.Any(d=>d.State.BlockReason.Length>0)){status.Text="YouTube traži prijavu. Otvori „YouTube prijava“.";return;}
        status.Text=AutoStatus();
    }
}

