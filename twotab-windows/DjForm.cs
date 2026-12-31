using System.Globalization;
using System.Text.Json;
namespace TwoTabDJ;

public sealed class CueBank
{
    public double Cue {get;set;}
    public double?[] Hot {get;set;} = new double?[8];
    public double In {get;set;}
    public double Out {get;set;}
}

public sealed class WaveView : Control
{
    public double[] Samples=[];
    public Color Accent;
    public WaveView(){DoubleBuffered=true;Height=68;Dock=DockStyle.Fill;}
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Color.FromArgb(13,17,25));
        using var grid=new Pen(Color.FromArgb(35,43,56));using var ink=new Pen(Accent,2);
        e.Graphics.DrawLine(grid,0,Height/2,Width,Height/2);
        for(int x=0;x<Width;x+=50)e.Graphics.DrawLine(grid,x,0,x,Height);
        if(Samples.Length>1)for(int i=0;i<Samples.Length;i++)
        {
            float x=i*(Width-1f)/(Samples.Length-1),h=(float)Math.Clamp(Math.Sqrt(Math.Max(0,Samples[i]))*Height*1.6,1,Height*.45);
            e.Graphics.DrawLine(ink,x,Height/2-h,x,Height/2+h);
        }
    }
}

public sealed class DeckUi
{
    public Label Title=new(),Info=new(),Clock=new(),LoopText=new(),TempoText=new(),FxText=new();
    public TextBox Search=new();
    public TrackBar Seek=new(),Tempo=new(),Volume=new(),Low=new(),Mid=new(),High=new(),Filter=new();
    public CheckBox KeyLock=new(){Text="Čuvaj tonalitet",Checked=true,AutoSize=true};
    public Button Play=new(),Cue=new(),SetCue=new(),Loop=new(),Sync=new(),ResetEq=new();
    public Button[] Hot=new Button[4];
    public WaveView Wave=new();
    public PlanTimeline Timeline=new();
    public string Id="";
    public bool DragSeek;
}

public sealed class DjForm : Form
{
    public MainForm Engine {get;}=new(true);
    public DeckUi[] DeckUi {get;}=[new(),new()];
    public Button AutoButton {get;}=new();
    readonly Label status=new(){Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true};
    readonly TrackBar cross=new(){Minimum=0,Maximum=1000,Value=500,TickStyle=TickStyle.None,AutoSize=false,Dock=DockStyle.Fill};
    readonly TrackBar master=new(){Minimum=0,Maximum=100,Value=100,TickStyle=TickStyle.None,AutoSize=false,Dock=DockStyle.Fill};
    readonly Label mixLabel=new(){Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleCenter};
    readonly System.Windows.Forms.Timer refresh=new(){Interval=150};
    readonly SemaphoreSlim commands=new(1,1);
    readonly Dictionary<string,CueBank> cues;
    readonly string cueFile;
    bool updating,closing,ready;
    static readonly Color Surface=Color.FromArgb(27,33,45),Ink=Color.FromArgb(228,234,244);
    public string LastAction {get;private set;}="";
    public bool[] Quantize {get;}=[false,false];
    public double[] Echo {get;}=[0,0];
    public double[] Reverb {get;}=[0,0];
    PerformanceForm? performance;
    StudioForm? studio;
    TrackToolsForm? tracks;
    LocalMediaServer? media;
    public LocalMediaServer LocalMedia=>media??=new LocalMediaServer();
    public StemService[] Stems {get;}=[new(),new()];
    readonly string[] localIds=["",""];
    public string LocalId(int i)=>localIds[i];
    readonly Dictionary<string,string>[] stemUrls=[new(),new()];
    public void ShowTracks(){if(tracks==null||tracks.IsDisposed)tracks=new TrackToolsForm(this);tracks.Show(this);tracks.BringToFront();}
    public Task ChooseFile(int i){using var picker=new OpenFileDialog{Filter="Audio/video|*.wav;*.mp3;*.flac;*.m4a;*.aac;*.ogg;*.opus;*.webm;*.mp4|Svi fajlovi|*.*",CheckFileExists=true};return picker.ShowDialog(this)==DialogResult.OK?OpenFile(i,picker.FileName):Task.CompletedTask;}
    public async Task OpenFile(int i,string path){await Manual();await EndScratch(i);string id=LocalMedia.Register(path);Engine.Host!.LocalOrigins.Add(LocalMedia.Origin);localIds[i]=id;stemUrls[i].Clear();await Engine.Decks[i].Page!.Navigate(LocalMedia.DeckUrl(id));await Engine.Decks[i].Page!.Focus();}
    void RequireLocal(int i){if(!Engine.Decks[i].State.Local||localIds[i]!=Engine.Decks[i].State.Id)throw new InvalidOperationException("Otvori lokalni audio fajl u ovom kanalu.");}
    public async Task AnalyzeFile(int i){RequireLocal(i);await Engine.Script(i,"window.localAudio.analyze()");}
    public async Task PitchLocal(int i,int semitones){RequireLocal(i);await Manual();await EndScratch(i);await Engine.Command(i,"pause()");await Engine.Script(i,$"void window.localRemix.pitch({semitones})");}
    public async Task RollLocal(int i){RequireLocal(i);await Manual();await EndScratch(i);var s=Engine.Decks[i].State;double bpm=s.FullBpm>0?s.FullBpm:s.Bpm;if(bpm<=0)throw new InvalidOperationException("Prvo analiziraj tempo lokalnog fajla.");await Engine.Command(i,"pause()");await Engine.Script(i,$"void window.localRemix.roll(document.querySelector('video').currentTime,{N(bpm)})");}
    public async Task RestoreLocal(int i){RequireLocal(i);await Manual();await EndScratch(i);await Engine.Script(i,"window.localRemix.restore()");}
    public async Task BeginScratch(int i){RequireLocal(i);await Manual();await Engine.Command(i,"scratchStart()");}
    public Task ScratchRate(int i,double rate)=>Engine.Command(i,"scratchRate("+N(rate)+")");
    public Task EndScratch(int i)=>Engine.Command(i,"scratchStop()");
    public async Task SeparateFile(int i,CancellationToken token=default)
    {
        RequireLocal(i);string id=localIds[i];await Engine.Script(i,"window.localAudio.prepare()");
        long until=MainForm.Now+180000;
        while(!File.Exists(LocalMedia.InputPath(id))){token.ThrowIfCancellationRequested();if(Engine.Decks[i].State.Id!=id)throw new IOException("Promenjen fajl tokom pripreme.");if(MainForm.Now>until)throw new IOException("Priprema audio fajla nije završena.");await Task.Delay(250,token);}
        string folder=Path.Combine(LocalMedia.Work,id+"-stems");await Stems[i].Run(LocalMedia.InputPath(id),folder,token);
        if(localIds[i]!=id)return;foreach(string stem in new[]{"vocals","instrumental"})stemUrls[i][stem]=LocalMedia.FileUrl(LocalMedia.Register(Path.Combine(folder,stem+".wav")));
    }
    public async Task SelectStem(int i,string stem)
    {
        RequireLocal(i);await Manual();await EndScratch(i);string? url=null;if(stem!="original"&&!stemUrls[i].TryGetValue(stem,out url))throw new IOException("Prvo pokreni razdvajanje i sačekaj oba kanala.");
        await Engine.Script(i,$"window.localAudio.select({JsonSerializer.Serialize(url)},{JsonSerializer.Serialize(stem)})");
    }
    public MixRecorder Recorder {get;}
    public void ShowStudio(){if(studio==null||studio.IsDisposed)studio=new StudioForm(this);studio.Show(this);studio.BringToFront();}
    public void ShowPerformance(){if(performance==null||performance.IsDisposed)performance=new PerformanceForm(this);performance.Show(this);performance.BringToFront();}
    public DjForm()
    {
        Recorder=new MixRecorder(this);
        Text="TwoTabDJ Studio — 0.9.1";BackColor=Color.FromArgb(16,20,28);ForeColor=Ink;Font=new Font("Segoe UI",9);
        AutoScaleMode=AutoScaleMode.Dpi;MinimumSize=new Size(980,690);
        Size=new Size(Math.Min(1180,Screen.PrimaryScreen!.WorkingArea.Width),Math.Min(800,Screen.PrimaryScreen.WorkingArea.Height));
        StartPosition=FormStartPosition.CenterScreen;
        cueFile=Path.Combine(Program.TestMode?Program.TestPath:Program.Data,"dj-cues.json");
        try{cues=JsonSerializer.Deserialize<Dictionary<string,CueBank>>(File.ReadAllText(cueFile))??new();}catch{cues=new();}
        var root=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=4,Padding=new Padding(14)};
        root.RowStyles.Add(new(SizeType.Absolute,55));root.RowStyles.Add(new(SizeType.Percent,100));root.RowStyles.Add(new(SizeType.Absolute,88));root.RowStyles.Add(new(SizeType.Absolute,30));
        var top=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=8};top.ColumnStyles.Add(new(SizeType.Percent,100));foreach(int w in new[]{95,95,95,95,100,70,90})top.ColumnStyles.Add(new(SizeType.Absolute,w));
        top.Controls.Add(new Label{Text="TwoTabDJ  /  STUDIO",Font=new Font("Segoe UI",17,FontStyle.Bold),Dock=DockStyle.Fill},0,0);
        Style(AutoButton,"AUTO DJ ↗");AutoButton.Enabled=false;AutoButton.Click+=(_,_)=>ShowAuto();top.Controls.Add(AutoButton,1,0);
        top.Controls.Add(Button("PERFORMANS",()=>{ShowPerformance();return Task.CompletedTask;}),2,0);
        top.Controls.Add(Button("AUDIO / MIDI",()=>{ShowStudio();return Task.CompletedTask;}),3,0);
        top.Controls.Add(Button("FAJLOVI / DJ",()=>{ShowTracks();return Task.CompletedTask;}),4,0);
        top.Controls.Add(Button("YouTube prijava",async()=>await Engine.Login()),5,0);
        top.Controls.Add(Button("Uputstvo",()=>{MessageBox.Show("1. Otvori pesme u karticama A i B.\n2. Ručno koristi PLAY, CUE, tempo, petlje i mikser.\n3. Za automatiku otvori AUTO DJ, ostavi jednu pesmu da svira, drugu pauziraj i stisni POČNI.\n\nHOT CUE: prvi klik pamti poziciju, sledeći je pušta. Desni klik nudi izmenu/brisanje. CUE vraća i pauzira.\n\nRučna komanda prekida automatiku. Zatvaranje AUTO DJ prozora je samo sakriva.\n\nPERFORMANS otvara 8 hot cue tačaka, skokove po ritmu, kvantizaciju, echo/reverb i pregled plana. Auto nema ograničenje 2:30.\n\nTalasi prikazuju poslednji analizirani deo. BPM/tonalitet su procene. YouTube petlje i Sync zavise od baferovanja. AUDIO / MIDI otvara izbor izlaza, preslušavanje, snimanje master miksa i povezivanje kontrolera. Snimanje je isključeno dok ga sam ne pokreneš.","TwoTabDJ — uputstvo");return Task.CompletedTask;}),6,0);
        top.Controls.Add(Button("LISTA / AUTO",()=>{Engine.ShowQueue();return Task.CompletedTask;}),7,0);
        var decks=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1};decks.ColumnStyles.Add(new(SizeType.Percent,50));decks.ColumnStyles.Add(new(SizeType.Percent,50));
        for(int i=0;i<2;i++)decks.Controls.Add(BuildDeck(i),i,0);
        var mixer=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=3,RowCount=2,BackColor=Surface,Padding=new Padding(8)};
        mixer.ColumnStyles.Add(new(SizeType.Absolute,110));mixer.ColumnStyles.Add(new(SizeType.Percent,100));mixer.ColumnStyles.Add(new(SizeType.Absolute,180));
        mixer.RowStyles.Add(new(SizeType.Absolute,23));mixer.RowStyles.Add(new(SizeType.Percent,100));
        mixer.Controls.Add(new Label{Text="MIKSER",Dock=DockStyle.Fill},0,0);mixer.Controls.Add(mixLabel,1,0);mixer.Controls.Add(new Label{Text="MASTER",Dock=DockStyle.Fill},2,0);
        mixer.Controls.Add(Button("A  /  B",async()=>{cross.Value=500;await ApplyMix();}),0,1);mixer.Controls.Add(cross,1,1);mixer.Controls.Add(master,2,1);
        cross.Scroll+=async(_,_)=>{if(!updating)await Act(ApplyMix);};master.Scroll+=async(_,_)=>{if(!updating)await Act(ApplyMix);};
        root.Controls.Add(top,0,0);root.Controls.Add(decks,0,1);root.Controls.Add(mixer,0,2);root.Controls.Add(status,0,3);Controls.Add(root);
        status.Text="Otvaranje dve YouTube kartice…";
        refresh.Tick+=(_,_)=>RefreshState();
        Shown+=async(_,_)=>{await Engine.Initialize();ready=Engine.Host?.Pages.Length==2;if(!ready)LastAction="Pokretanje nije uspelo: "+Engine.LastFailure;Activate();BringToFront();refresh.Start();if(Program.DjTest)await DjSelfTest.Run(this);if(Program.StudioTest)await StudioSelfTest.Run(this);if(Program.FileTest)await FileSelfTest.Run(this);};
        FormClosing+=async(_,e)=>{if(closing)return;e.Cancel=true;closing=true;refresh.Stop();studio?.Shutdown();await Recorder.Stop();foreach(var service in Stems)service.Cancel();media?.Dispose();await Engine.Shutdown();Close();};
    }
    static void Style(Button b,string text){b.Text=text;b.Dock=DockStyle.Fill;b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderColor=Color.FromArgb(63,75,95);b.BackColor=Color.FromArgb(36,44,59);b.ForeColor=Ink;b.Margin=new Padding(3);b.UseVisualStyleBackColor=false;}
    Button Button(string text,Func<Task> action){var b=new Button();Style(b,text);b.Click+=async(_,_)=>await Act(action);return b;}
    async Task Act(Func<Task> action)
    {
        await commands.WaitAsync();try{if(!ready){LastAction="Sačekaj povezivanje pregledača.";return;}await action();}catch(Exception e){LastAction=e.Message;}finally{commands.Release();RefreshState();}
    }
    TableLayoutPanel Row(params Control[] controls)
    {
        var p=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=controls.Length,RowCount=1,Margin=Padding.Empty};
        p.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        foreach(var c in controls){p.ColumnStyles.Add(new(SizeType.Percent,100f/controls.Length));c.Dock=DockStyle.Fill;p.Controls.Add(c);}return p;
    }
    static Label Label(string text)=>new(){Text=text,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft};
    static void Slider(TrackBar b,int min,int max,int value){b.AutoSize=false;b.Minimum=min;b.Maximum=max;b.Value=value;b.TickStyle=TickStyle.None;b.Dock=DockStyle.Fill;b.Margin=Padding.Empty;}
    Control BuildDeck(int i)
    {
        var u=DeckUi[i];var accent=i==0?Color.FromArgb(67,207,221):Color.FromArgb(255,164,88);
        var p=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=13,BackColor=Surface,Padding=new Padding(10),Margin=new Padding(i==0?0:6,0,i==0?6:0,10)};
        foreach(int h in new[]{28,34,24,0,24,28,38,34,34,30,34,38,30})p.RowStyles.Add(h==0?new(SizeType.Percent,100):new(SizeType.Absolute,h));
        u.Title.Text=(i==0?"A":"B")+"  /  Otvori YouTube snimak";u.Title.ForeColor=accent;u.Title.Font=new Font("Segoe UI",12,FontStyle.Bold);u.Title.AutoEllipsis=true;u.Title.Dock=DockStyle.Fill;p.Controls.Add(u.Title,0,0);
        u.Search.PlaceholderText="Pretraži YouTube ili nalepi link";u.Search.Dock=DockStyle.Fill;
        var search=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=3};search.ColumnStyles.Add(new(SizeType.Percent,100));search.ColumnStyles.Add(new(SizeType.Absolute,65));search.ColumnStyles.Add(new(SizeType.Absolute,70));
        search.Controls.Add(u.Search,0,0);search.Controls.Add(Button("Traži",async()=>await Search(i)),1,0);search.Controls.Add(Button("Kartica",async()=>{if(Engine.Decks[i].Page!=null)await Engine.Decks[i].Page!.Focus();}),2,0);
        u.Search.KeyDown+=async(_,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;await Act(()=>Search(i));}};p.Controls.Add(search,0,1);
        u.Info.Dock=DockStyle.Fill;u.Info.AutoEllipsis=true;p.Controls.Add(u.Info,0,2);
        u.Wave.Accent=accent;u.Timeline.Accent=accent;var visual=new Panel{Dock=DockStyle.Fill};visual.Controls.Add(u.Wave);visual.Controls.Add(u.Timeline);p.Controls.Add(visual,0,3);u.Clock.Dock=DockStyle.Fill;p.Controls.Add(u.Clock,0,4);
        Slider(u.Seek,0,10000,0);u.Seek.MouseDown+=(_,_)=>u.DragSeek=true;u.Seek.MouseUp+=async(_,_)=>{u.DragSeek=false;await Act(()=>Seek(i,Engine.Decks[i].State.Duration*u.Seek.Value/10000));};u.Seek.KeyUp+=async(_,_)=>await Act(()=>Seek(i,Engine.Decks[i].State.Duration*u.Seek.Value/10000));p.Controls.Add(u.Seek,0,5);
        Style(u.Play,"▶ PLAY");u.Play.BackColor=Color.FromArgb(23,94,82);u.Play.Click+=async(_,_)=>await Act(()=>TogglePlay(i));
        Style(u.Cue,"CUE");u.Cue.Click+=async(_,_)=>await Act(()=>RecallCue(i));Style(u.SetCue,"U PAMTI CUE");u.SetCue.Text="Zapamti CUE";u.SetCue.Click+=async(_,_)=>await Act(()=>SetCue(i));
        Style(u.Sync,"SYNC");u.Sync.Click+=async(_,_)=>await Act(()=>Sync(i));p.Controls.Add(Row(u.Play,u.Cue,u.SetCue,u.Sync),0,6);
        for(int k=0;k<4;k++)
        {
            int n=k;u.Hot[k]=Button("HOT "+(k+1),()=>HotCue(i,n));
            var menu=new ContextMenuStrip();menu.Items.Add("Zapamti trenutnu poziciju",null,async(_,_)=>await Act(()=>HotCue(i,n,true)));menu.Items.Add("Obriši",null,(_,_)=>{Bank(i).Hot[n]=null;SaveCues();});u.Hot[k].ContextMenuStrip=menu;
        }
        p.Controls.Add(Row(u.Hot),0,7);
        Style(u.Loop,"LOOP");u.Loop.Click+=async(_,_)=>await Act(()=>ToggleLoop(i));
        p.Controls.Add(Row(Button("IN",()=>SetLoopIn(i)),Button("OUT",()=>SetLoopOut(i)),u.Loop,Button("4 BEATS",()=>BeatLoop(i,4)),Button("8 BEATS",()=>BeatLoop(i,8))),0,8);
        u.LoopText.Dock=DockStyle.Fill;u.LoopText.AutoEllipsis=true;p.Controls.Add(Row(u.LoopText,Button("½ PETLJE",()=>ResizeLoop(i,.5)),Button("2× PETLJA",()=>ResizeLoop(i,2))),0,9);
        Slider(u.Tempo,-50,100,0);u.Tempo.Scroll+=async(_,_)=>{if(!updating)await Act(()=>SetTempo(i,1+u.Tempo.Value/100d));};u.KeyLock.CheckedChanged+=async(_,_)=>{if(!updating)await Act(()=>SetKeyLock(i));};u.TempoText.Text="TEMPO";
        p.Controls.Add(Row(u.TempoText,u.Tempo,u.KeyLock,Button("RESET",()=>SetTempo(i,1))),0,10);
        foreach(var b in new[]{u.Low,u.Mid,u.High})Slider(b,-12,12,0);Slider(u.Filter,-100,100,0);
        foreach(var b in new[]{u.Low,u.Mid,u.High,u.Filter})b.Scroll+=async(_,_)=>{if(!updating)await Act(()=>ApplyFx(i));};
        var resetEq=Button("RESET EQ",()=>ResetFx(i));u.ResetEq=resetEq;
        resetEq.Paint+=(_,e)=>TextRenderer.DrawText(e.Graphics,resetEq.Text,resetEq.Font,resetEq.ClientRectangle,resetEq.ForeColor,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine);
        var fx=Row(EqColumn("LOW",u.Low),EqColumn("MID",u.Mid),EqColumn("HIGH",u.High),EqColumn("FILTER",u.Filter),resetEq);p.Controls.Add(fx,0,11);
        Slider(u.Volume,0,100,100);u.Volume.Scroll+=async(_,_)=>{if(!updating)await Act(ApplyMix);};u.FxText.AutoEllipsis=true;
        p.Controls.Add(Row(Label("KANAL"),u.Volume,u.FxText),0,12);return p;
    }
    Control EqColumn(string name,TrackBar b){var p=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2,Margin=Padding.Empty};p.RowStyles.Add(new(SizeType.Absolute,15));p.RowStyles.Add(new(SizeType.Percent,100));var l=Label(name);l.Font=new Font("Segoe UI",7);p.Controls.Add(l,0,0);p.Controls.Add(b,0,1);return p;}
    public CueBank Bank(int i)
    {
        string key=Engine.Decks[i].State.Id;
        if(!cues.TryGetValue(key,out var bank)){bank=new();cues[key]=bank;}if(bank.Hot.Length<8){var hot=bank.Hot;Array.Resize(ref hot,8);bank.Hot=hot;}return bank;
    }
    void SaveCues(){var tmp=cueFile+".tmp";File.WriteAllText(tmp,JsonSerializer.Serialize(cues));File.Move(tmp,cueFile,true);}
    static string N(double value)=>value.ToString("0.#####",CultureInfo.InvariantCulture);
    void RequireContent(int i){var s=Engine.Decks[i].State;if(!s.HasVideo||s.Id.Length==0||s.Pending||s.Ad||s.Error.Length>0||s.BlockReason.Length>0||s.Duration<=2)throw new InvalidOperationException("Sačekaj da se otvori snimak i završi reklama.");}
    async Task Manual(){Engine.CancelQueuePreparation();if(Engine.Auto){await Engine.StopAutomation();LastAction="Ručna kontrola — Auto DJ je zaustavljen.";}}
    public async Task Search(int i){Engine.Decks[i].Search.Text=DeckUi[i].Search.Text;await Engine.NavigateInput(i);}
    public void ShowAuto(){if(!Engine.Visible)Engine.Show(this);Engine.BringToFront();}
    public async Task TogglePlay(int i){await Manual();await Engine.Command(i,"togglePlay()");}
    public async Task Seek(int i,double at){RequireContent(i);await Manual();await Engine.Command(i,"seek("+N(Math.Clamp(at,0,Engine.Decks[i].State.Duration-.1))+")");}
    public Task SetCue(int i){RequireContent(i);Bank(i).Cue=CuePosition(i);SaveCues();LastAction="CUE zapamćen.";return Task.CompletedTask;}
    public async Task RecallCue(int i){RequireContent(i);await Manual();await Engine.Command(i,"loop(0,0,false)");await Engine.Command(i,"pause()");await Seek(i,Bank(i).Cue);}
    public async Task HotCue(int i,int slot,bool replace=false)
    {
        RequireContent(i);var bank=Bank(i);if(replace||bank.Hot[slot]==null){bank.Hot[slot]=CuePosition(i);SaveCues();LastAction="HOT "+(slot+1)+" zapamćen.";return;}
        await Manual();await Engine.Command(i,"loop(0,0,false)");await Seek(i,bank.Hot[slot]!.Value);await Engine.Command(i,"play()");
    }
    public Task SetLoopIn(int i){RequireContent(i);Bank(i).In=CuePosition(i);SaveCues();return Task.CompletedTask;}
    public async Task SetLoopOut(int i){RequireContent(i);Bank(i).Out=CuePosition(i);SaveCues();await SetLoop(i,true);}
    public async Task SetLoop(int i,bool enabled)
    {
        RequireContent(i);var b=Bank(i);if(enabled&&(b.Out-b.In<.2||b.Out>Engine.Decks[i].State.Duration))throw new InvalidOperationException("OUT mora da bude najmanje 0,2 s posle IN i unutar snimka.");
        await Manual();await Engine.Command(i,$"loop({N(b.In)},{N(b.Out)},{(enabled?"true":"false")})");
    }
    public Task ToggleLoop(int i)=>SetLoop(i,!Engine.Decks[i].State.LoopEnabled);
    public async Task BeatLoop(int i,int beats){RequireContent(i);var s=Engine.Decks[i].State;if(s.BpmConfidence<.4||s.Bpm<=0)throw new InvalidOperationException("Za petlju u taktovima prvo pusti deo snimka da se izmeri BPM. IN/OUT radi odmah.");var b=Bank(i);b.In=Quantize[i]?TransitionTiming.Snap(s,s.Time):s.Time;b.Out=b.In+beats*60/s.Bpm;SaveCues();await SetLoop(i,true);}
    public async Task ResizeLoop(int i,double scale){var b=Bank(i);b.Out=b.In+(b.Out-b.In)*scale;SaveCues();await SetLoop(i,true);}
    double CuePosition(int i)=>Quantize[i]?TransitionTiming.Snap(Engine.Decks[i].State,Engine.Decks[i].State.Time):Engine.Decks[i].State.Time;
    public async Task BeatJump(int i,int beats)
    {
        RequireContent(i);var s=Engine.Decks[i].State;
        if(s.Bpm<=0||s.BpmConfidence<.4||s.TempoStability<.65)throw new InvalidOperationException("Skok po ritmu čeka izmeren stabilan tempo.");
        double at=s.Time+beats*60/s.Bpm;if(Quantize[i])at=TransitionTiming.Snap(s,at);
        await Manual();await Engine.Command(i,"loop(0,0,false)");await Seek(i,at);LastAction=$"Skok {beats:+0;-0} otkucaja.";
    }
    public Task ClearHotCue(int i,int slot){Bank(i).Hot[slot]=null;SaveCues();return Task.CompletedTask;}
    public async Task PerformanceFx(int i,double echo,double reverb)
    {
        RequireContent(i);Echo[i]=Math.Clamp(echo,0,.5);Reverb[i]=Math.Clamp(reverb,0,.4);await Manual();await SendFx(i);
    }
    async Task SendFx(int i)
    {
        var u=DeckUi[i];var s=Engine.Decks[i].State;double beat=s.Bpm>0?60/(s.Bpm*s.Rate):.5;
        await Engine.Command(i,$"mixFx({u.Low.Value},{u.Mid.Value},{u.High.Value},{N(u.Filter.Value/100d)},{N(Echo[i])},{N(Reverb[i])},{N(beat)},1,true)");
    }
    public async Task SetKeyLock(int i){RequireContent(i);await Manual();await Engine.Command(i,$"pitchLock({(DeckUi[i].KeyLock.Checked?"true":"false")})");}
    public async Task SetTempo(int i,double rate){RequireContent(i);await Manual();await Engine.Command(i,$"manualRate({N(Math.Clamp(rate,.5,2))},{(DeckUi[i].KeyLock.Checked?"true":"false")})");}
    public async Task Sync(int i){RequireContent(i);RequireContent(1-i);var s=Engine.Decks[i].State;var other=Engine.Decks[1-i].State;if(s.Bpm<=0||other.Bpm<=0||s.BpmConfidence<.4||other.BpmConfidence<.4)throw new InvalidOperationException("SYNC čeka izmeren BPM obe kartice. Pusti deo oba snimka.");double rate=other.Bpm*other.Rate/s.Bpm;if(rate<.5||rate>2)throw new InvalidOperationException("Razlika tempa je van opsega 50–200%.");await SetTempo(i,rate);LastAction="Tempo usklađen sa drugom karticom.";}
    public async Task SetCrossfader(int value){cross.Value=Math.Clamp(value,0,1000);await ApplyMix();}
    public async Task ApplyMix(){await Manual();double x=cross.Value/1000d,m=master.Value/100d;await Engine.SetGain(0,m*DeckUi[0].Volume.Value/100d*Math.Cos(x*Math.PI/2));await Engine.SetGain(1,m*DeckUi[1].Volume.Value/100d*Math.Sin(x*Math.PI/2));LastAction="Ručni mikser.";}
    public async Task ApplyFx(int i){RequireContent(i);await Manual();await SendFx(i);}
    public async Task ResetFx(int i){var u=DeckUi[i];u.Low.Value=u.Mid.Value=u.High.Value=u.Filter.Value=0;Echo[i]=Reverb[i]=0;await Manual();await Engine.Command(i,"fx(0,0,0,0,false)");}
    public Task ExecuteMidi(string action,int value)=>Act(async()=>
    {
        double x=Math.Clamp(value,0,127)/127d;
        if(action=="Cross"){await SetCrossfader((int)Math.Round(x*1000));return;}
        if(action=="Master"){master.Value=(int)Math.Round(x*100);await ApplyMix();return;}
        if(action=="StopAuto"){await Engine.StopAutomation();return;}
        if(action.Length<3||action[1]!='.')return;int i=action[0]=='A'?0:1;string control=action[2..];var u=DeckUi[i];
        if(control.StartsWith("Hot")&&int.TryParse(control[3..],out int hot)&&hot>=1&&hot<=8){await HotCue(i,hot-1);return;}
        switch(control)
        {
            case "Play":await TogglePlay(i);break;case "Cue":await RecallCue(i);break;case "Sync":await Sync(i);break;
            case "Volume":u.Volume.Value=(int)Math.Round(x*100);await ApplyMix();break;
            case "Tempo":await SetTempo(i,.92+x*.16);break;
            case "Low":u.Low.Value=(int)Math.Round(x*24-12);await ApplyFx(i);break;
            case "Mid":u.Mid.Value=(int)Math.Round(x*24-12);await ApplyFx(i);break;
            case "High":u.High.Value=(int)Math.Round(x*24-12);await ApplyFx(i);break;
            case "Filter":u.Filter.Value=(int)Math.Round(x*200-100);await ApplyFx(i);break;
            case "Loop4":await BeatLoop(i,4);break;case "Loop8":await BeatLoop(i,8);break;case "LoopOff":await SetLoop(i,false);break;
            case "CueMonitor":ShowStudio();await studio!.ToggleCue(i);break;
        }
    });
    static string Time(double t)=>TimeSpan.FromSeconds(Math.Max(0,t)).ToString(@"mm\:ss");
    public void RefreshState()
    {
        if(IsDisposed||closing)return;updating=true;
        for(int i=0;i<2;i++)
        {
            var u=DeckUi[i];var s=Engine.Decks[i].State;
            if(u.Id!=s.Id){u.Id=s.Id;u.Low.Value=u.Mid.Value=u.High.Value=u.Filter.Value=0;Echo[i]=Reverb[i]=0;}
            u.Title.Text=(i==0?"A":"B")+"  /  "+(s.Title.Length>0?s.Title.Replace("[A] ","").Replace("[B] ",""):"Otvori YouTube snimak");
            u.Info.Text=s.Ad?"REKLAMA — pripremi snimak posle reklame":$"{(s.BpmConfidence>=.4?$"≈ {s.Bpm:0.0} BPM":"BPM: čeka zvuk")}    ·    {(s.KeyConfidence>=.15?s.Key:"Tonalitet: —")}    ·    {(s.Paused?"PAUZA":"SVIRA")}";
            u.Clock.Text=$"{Time(s.Time)}  /  {Time(s.Duration)}    ·    Preostalo {Time(s.Duration-s.Time)}    ·    {(s.FullDuration>0?"ceo lokalni fajl":"poslednjih 6 s zvuka")}";
            if(!u.DragSeek)u.Seek.Value=(int)Math.Clamp(s.Duration>0?s.Time/s.Duration*10000:0,0,10000);
            u.Play.Text=s.Paused?"▶ PLAY":"Ⅱ PAUZA";u.Tempo.Value=(int)Math.Clamp(Math.Round((s.Rate-1)*100),-50,100);u.TempoText.Text=$"TEMPO {(s.Rate-1)*100:+0.0;-0.0;0.0}%";
            u.Timeline.Visible=Engine.Auto||TrackProfiles.Complete(s);u.Wave.Visible=!u.Timeline.Visible;
            u.Timeline.State=Engine.Auto&&i!=Engine.Active?MainForm.ProfileAtCue(Engine.Decks[i]):s;u.Timeline.Marker=Engine.Auto&&Engine.Scheduled!=null?(i==Engine.Active?Engine.Scheduled.Exit:Engine.Scheduled.Entry):null;u.Timeline.MarkerName=i==Engine.Active?"IZLAZ":"ULAZ";u.Timeline.Invalidate();
            u.Wave.Samples=s.FullDuration>0?s.FullWave:s.Wave;u.Wave.Invalidate();u.FxText.Text=s.FxActive?"EQ uključen":(u.Low.Value!=0||u.Mid.Value!=0||u.High.Value!=0||u.Filter.Value!=0?"EQ čeka zvuk":"EQ isključen");
            var b=Bank(i);for(int k=0;k<4;k++){u.Hot[k].Text=b.Hot[k].HasValue?$"{k+1} · {Time(b.Hot[k]!.Value)}":"HOT "+(k+1);u.Hot[k].ForeColor=b.Hot[k].HasValue?u.Wave.Accent:Ink;}
            u.LoopText.Text=$"{Time(b.In)} — {Time(b.Out)}";u.Loop.BackColor=s.LoopEnabled?Color.FromArgb(23,112,91):Color.FromArgb(36,44,59);
        }
        bool canArm=Engine.CanArm(out var armReason);AutoButton.Enabled=Engine.Auto||canArm;
        AutoButton.Text=Engine.Auto?"AUTO DJ • ON ↗":"AUTO DJ ↗";
        mixLabel.Text=$"A  ◀    CROSSFADE    ▶  B       Izlaz A {Engine.Decks[0].State.Volume:P0}  /  B {Engine.Decks[1].State.Volume:P0}";
        status.Text=Engine.Auto?Engine.PlanSummary.Replace("\n"," · "):("AUTO DJ: "+armReason+(LastAction.Length>0?" · "+LastAction:""));
        updating=false;
    }
}

