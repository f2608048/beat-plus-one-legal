using System.Text.Json;
namespace TwoTabDJ;
public record AudioOutput(string Id,string Name,string Group){public override string ToString()=>Name;}
public sealed class AudioStatus
{
    public AudioOutput[] Outputs {get;set;}=[];
    public string Permission {get;set;}="";
    public string Error {get;set;}="";
    public string Master {get;set;}="";
    public string CueId {get;set;}="";
    public bool CueOn {get;set;}
    public bool CueReady {get;set;}
}
public sealed class StudioForm : Form
{
    readonly DjForm owner;
    readonly ComboBox master=new(),headphones=new(),devices=new(),actions=new();
    readonly CheckBox cueA=new(){Text="Slušalice A"},cueB=new(){Text="Slušalice B"};
    readonly TrackBar cueLevel=new(){Minimum=0,Maximum=100,Value=30,TickStyle=TickStyle.None,AutoSize=false};
    readonly Label audioInfo=new(),midiInfo=new(),recordInfo=new();
    readonly ListBox bindings=new();
    readonly MidiInput midi=new();
    readonly MidiMapping mapping;
    readonly string mapFile;
    readonly System.Windows.Forms.Timer timer=new(){Interval=450};
    readonly Dictionary<string,(string Action,int Value)> midiQueue=[];
    readonly Queue<(string Action,int Value)> buttons=[];
    readonly JsonSerializerOptions json=new(){PropertyNameCaseInsensitive=true};
    readonly int[] epochs=[-1,-1];
    bool busy,learning,pumping,shutting,loading;
    string device="",selectedMaster="",selectedCue="";
    public StudioForm(DjForm owner)
    {
        this.owner=owner;Text="TwoTabDJ — Audio, snimanje i MIDI";Size=new(850,700);MinimumSize=new(780,650);Font=new("Segoe UI",9);BackColor=Color.FromArgb(16,20,28);ForeColor=Color.White;StartPosition=FormStartPosition.CenterParent;
        mapFile=Path.Combine(Program.TestMode?Program.TestPath:Program.Data,"midi-map.json");mapping=MidiMapping.Load(mapFile);
        var tabs=new TabControl{Dock=DockStyle.Fill};Controls.Add(tabs);
        var audio=Page(tabs,"AUDIO I SNIMANJE");
        audio.Controls.Add(Copy("IZLAZI · zvučnici i odvojeno preslušavanje",35));
        audio.Controls.Add(Copy("Poveži slušalice na drugi audio izlaz, npr. USB interfejs. Dozvola pregledača otkriva listu uređaja; mikrofon se odmah zatvara i ne snima se.",48));
        audio.Controls.Add(Row(Btn("Prikaži audio uređaje",RequestDevices),Btn("Osveži listu",ReadAudio),Btn("Primeni izlaze",ApplyRouting)));
        Setup(master);Setup(headphones);audio.Controls.Add(Row(Copy("MASTER · publika"),master));audio.Controls.Add(Row(Copy("SLUŠALICE · drugi izlaz"),headphones));
        audio.Controls.Add(Row(cueA,cueB,cueLevel));cueA.CheckedChanged+=async(_,_)=>{if(!loading)await Safe(ApplyRouting);};cueB.CheckedChanged+=async(_,_)=>{if(!loading)await Safe(ApplyRouting);};cueLevel.Scroll+=async(_,_)=>await Safe(ApplyRouting);
        audioInfo.Height=100;audioInfo.Dock=DockStyle.Top;audio.Controls.Add(audioInfo);
        audio.Controls.Add(Copy("SNIMANJE MASTER MIKSA · stereo WAV, 48 kHz / 16-bit",35));
        audio.Controls.Add(Row(Btn("● Snimi miks",ChooseRecording),Btn("■ Zaustavi i sačuvaj",()=>owner.Recorder.Stop()),Btn("Otvori folder snimka",()=>{var path=owner.Recorder.FilePath;if(File.Exists(path))System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe","/select,\""+path+"\""){UseShellExecute=true});return Task.CompletedTask;})));
        recordInfo.Height=80;recordInfo.Dock=DockStyle.Top;audio.Controls.Add(recordInfo);
        audio.Controls.Add(Copy("Snimanje se pokreće samo ovim dugmetom. Snima se master dva kanala, bez preslušavanja i mikrofona. Koristi materijal za koji imaš dozvolu za snimanje. Zatvaranje ovog prozora ne zaustavlja snimanje.",64));
        var midiPage=Page(tabs,"MIDI KONTROLER");
        midiPage.Controls.Add(Copy("1. Poveži kontroler · 2. Izaberi komandu · 3. Nauči i pomeri kontrolu",44));Setup(devices);Setup(actions);
        midiPage.Controls.Add(Row(devices,Btn("Osveži",()=>{RefreshMidi();return Task.CompletedTask;}),Btn("Poveži",()=>{if(devices.SelectedItem is not MidiDevice d)throw new Exception("Nema izabranog MIDI uređaja.");midi.Open(d.Id);device=d.Name;learning=false;midiInfo.Text="Povezan: "+d.Name;DrawBindings();return Task.CompletedTask;}),Btn("Isključi",()=>{midi.Close();device="";learning=false;buttons.Clear();midiQueue.Clear();midiInfo.Text="MIDI isključen.";return Task.CompletedTask;})));
        foreach(var a in new[]{"Cross","Master","StopAuto"})actions.Items.Add(a);
        for(int i=0;i<2;i++)foreach(var a in new[]{"Play","Cue","Sync","Volume","Tempo","Low","Mid","High","Filter","Loop4","Loop8","LoopOff","CueMonitor","Hot1","Hot2","Hot3","Hot4","Hot5","Hot6","Hot7","Hot8"})actions.Items.Add((i==0?"A.":"B.")+a);
        actions.SelectedIndex=0;midiPage.Controls.Add(Row(actions,Btn("Nauči",()=>{if(device.Length==0)throw new Exception("Prvo poveži MIDI uređaj.");learning=true;midiInfo.Text="Pomeri taster ili klizač za: "+actions.Text;return Task.CompletedTask;}),Btn("Otkaži",()=>{learning=false;midiInfo.Text="Učenje otkazano.";return Task.CompletedTask;})));
        midiInfo.Height=70;midiInfo.Dock=DockStyle.Top;midiPage.Controls.Add(midiInfo);bindings.Height=240;bindings.Dock=DockStyle.Top;midiPage.Controls.Add(bindings);
        midiPage.Controls.Add(Row(Btn("Obriši izabranu vezu",()=>{if(bindings.SelectedItem is Binding b){mapping.Bindings.Remove(b.Key);mapping.Save(mapFile);DrawBindings();}return Task.CompletedTask;})));
        midiPage.Controls.Add(Copy("Podržani su Note i apsolutni CC (0–127). Komande se čuvaju za uređaj. Taster reaguje jednom na pritisak; puštanje ne pokreće ponovo. Ručne komande zaustavljaju Auto DJ. Jog/HID, relativni enkoderi i DVS još nisu podržani.",80));
        midi.Message+=ReceiveMidi;RefreshMidi();timer.Tick+=async(_,_)=>{if(busy||shutting)return;busy=true;try{await ReadAudio();recordInfo.Text=(owner.Recorder.Active?$"● REC  {TimeSpan.FromSeconds(owner.Recorder.Seconds):hh\\:mm\\:ss}\n":"")+owner.Recorder.Message;}catch(Exception e){audioInfo.Text=e.Message;}finally{busy=false;}};timer.Start();
        FormClosing+=(_,e)=>{if(!shutting){e.Cancel=true;Hide();}};
    }
    sealed record Binding(string Key,string Action){public override string ToString()=>Key.Split('|').Last()+"  →  "+Action;}
    static FlowLayoutPanel Page(TabControl tabs,string title){var page=new TabPage(title){BackColor=Color.FromArgb(27,33,45)};tabs.TabPages.Add(page);var flow=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true,Padding=new Padding(16)};page.Controls.Add(flow);flow.SizeChanged+=(_,_)=>{foreach(Control c in flow.Controls)c.Width=Math.Max(300,flow.ClientSize.Width-38);};flow.ControlAdded+=(_,e)=>e.Control!.Width=Math.Max(300,flow.ClientSize.Width-38);return flow;}
    static Label Copy(string value,int height=32)=>new(){Text=value,Height=height,TextAlign=ContentAlignment.MiddleLeft};
    static void Setup(ComboBox c){c.DropDownStyle=ComboBoxStyle.DropDownList;c.Dock=DockStyle.Fill;}
    static TableLayoutPanel Row(params Control[] controls){var p=new TableLayoutPanel{Height=40,ColumnCount=controls.Length,RowCount=1};foreach(var c in controls){p.ColumnStyles.Add(new(SizeType.Percent,100f/controls.Length));c.Dock=DockStyle.Fill;p.Controls.Add(c);}return p;}
    Button Btn(string label,Func<Task> action){var b=new Button{Text=label,BackColor=Color.FromArgb(46,56,74),ForeColor=Color.White,FlatStyle=FlatStyle.Flat};b.Click+=async(_,_)=>await Safe(action);return b;}
    async Task Safe(Func<Task> action){try{await action();}catch(Exception e){audioInfo.Text=midiInfo.Text=e.Message;}}
    async Task RequestDevices(){await owner.Engine.Decks[0].Page!.Focus();await owner.Engine.Command(0,"studio.requestDevices()");audioInfo.Text="Dozvoli pristup uređajima u TwoTabDJ pregledaču. Mikrofon se odmah zatvara.";}
    void FillOutputs(ComboBox box,AudioOutput[] outputs,string desired)
    {
        string prior=(box.SelectedItem as AudioOutput)?.Id??desired;
        if(box.Items.Cast<AudioOutput>().Select(x=>x.Id+x.Name).SequenceEqual(outputs.Select(x=>x.Id+x.Name)))return;
        box.Items.Clear();box.Items.AddRange(outputs.Cast<object>().ToArray());box.SelectedItem=outputs.FirstOrDefault(d=>d.Id==prior)??outputs.FirstOrDefault();
    }
    public async Task ReadAudio()
    {
        string raw=await owner.Engine.Script(0,"window.__twoTabDJ?.studio.status()");if(raw=="null"){audioInfo.Text="Otvori snimak u kartici A za audio podešavanja.";return;}
        var state=JsonSerializer.Deserialize<AudioStatus>(raw,json)!;
        var outputs=new[]{new AudioOutput("","Podrazumevani Windows izlaz","")}.Concat(state.Outputs.Where(x=>x.Id!="default"&&x.Id!="communications")).ToArray();
        FillOutputs(master,outputs,selectedMaster);FillOutputs(headphones,outputs,selectedCue);
        for(int i=0;i<2;i++)if(owner.Engine.Decks[i].Page?.Allowed==true&&epochs[i]!=owner.Engine.Decks[i].Epoch){await SendRoute(i,false);epochs[i]=owner.Engine.Decks[i].Epoch;}
        string second=await owner.Engine.Script(1,"window.__twoTabDJ?.studio.status()");var b=second=="null"?null:JsonSerializer.Deserialize<AudioStatus>(second,json);
        loading=true;cueA.Checked=state.CueOn;cueB.Checked=b?.CueOn??false;loading=false;
        audioInfo.Text=state.Error.Length>0?state.Error:b?.Error.Length>0?b.Error:$"Master: {(master.SelectedItem as AudioOutput)?.Name}\nSlušalice A: {(state.CueReady?"aktivne":state.CueOn?"čeka audio":"isključene")} · B: {(b?.CueReady==true?"aktivne":b?.CueOn==true?"čeka audio":"isključene")}\n"+(state.Permission=="pending"?"Čeka se dozvola u pregledaču.":"Za preslušavanje pusti kanal i spusti njegov nivo prema publici.");
    }
    async Task SendRoute(int i,bool cue)
    {
        string code=$"window.__twoTabDJ.studio.configure({JsonSerializer.Serialize(selectedMaster)},{JsonSerializer.Serialize(selectedCue)},{(cue?"true":"false")},{(cueLevel.Value/100d).ToString(System.Globalization.CultureInfo.InvariantCulture)})";
        string result=await owner.Engine.Script(i,"(()=>{try{"+code+";return {ok:true}}catch(e){return {ok:false,error:e.message}}})()");
        if(result=="null")throw new IOException("Audio kontrola još nije dostupna u kartici "+(i==0?"A":"B")+".");
        using var doc=JsonDocument.Parse(result);if(!doc.RootElement.GetProperty("ok").GetBoolean())throw new IOException(doc.RootElement.GetProperty("error").GetString());
    }
    public async Task ApplyRouting()
    {
        selectedMaster=(master.SelectedItem as AudioOutput)?.Id??"";selectedCue=(headphones.SelectedItem as AudioOutput)?.Id??"";
        var m=master.SelectedItem as AudioOutput;var c=headphones.SelectedItem as AudioOutput;
        if((cueA.Checked||cueB.Checked)&&(selectedCue.Length==0||selectedCue==selectedMaster||m?.Group.Length>0&&m.Group==c?.Group))throw new Exception("Za preslušavanje izaberi drugi fizički audio izlaz.");
        bool a=cueA.Checked,b=cueB.Checked;await SendRoute(0,a);await SendRoute(1,b);
    }
    public async Task ToggleCue(int i){if(i==0)cueA.Checked=!cueA.Checked;else cueB.Checked=!cueB.Checked;await ApplyRouting();}
    async Task ChooseRecording(){using var dialog=new SaveFileDialog{Filter="Stereo WAV|*.wav",FileName="TwoTabDJ-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".wav",InitialDirectory=Environment.GetFolderPath(Environment.SpecialFolder.MyMusic)};if(dialog.ShowDialog(this)==DialogResult.OK)await owner.Recorder.Start(dialog.FileName);}
    void RefreshMidi(){devices.Items.Clear();devices.Items.AddRange(MidiInput.Devices().Cast<object>().ToArray());if(devices.Items.Count>0)devices.SelectedIndex=0;else midiInfo.Text="Nema priključenih MIDI ulaza. Poveži USB kontroler i klikni Osveži.";}
    void DrawBindings(){bindings.Items.Clear();foreach(var item in mapping.Bindings.Where(x=>x.Key.StartsWith(device+"|")))bindings.Items.Add(new Binding(item.Key,item.Value));}
    void ReceiveMidi(MidiEvent e)
    {
        if(learning&&e.Value>0){mapping.Bind(device,e,actions.Text);mapping.Save(mapFile);learning=false;midiInfo.Text="Zapamćeno: "+actions.Text;DrawBindings();return;}
        string? action=mapping.Resolve(device,e);if(action==null)return;
        bool continuous=action is "Cross" or "Master"||new[]{"Volume","Tempo","Low","Mid","High","Filter"}.Any(x=>action.EndsWith(x));
        if(continuous)midiQueue[action]=(action,e.Value);else if(buttons.Count<32)buttons.Enqueue((action,e.Value));
        _=PumpMidi();
    }
    async Task PumpMidi()
    {
        if(pumping)return;pumping=true;try{while(!shutting&&(buttons.Count>0||midiQueue.Count>0)){(string Action,int Value) next;if(buttons.Count>0)next=buttons.Dequeue();else{var pair=midiQueue.First();next=pair.Value;midiQueue.Remove(pair.Key);}await owner.ExecuteMidi(next.Action,next.Value);midiInfo.Text="MIDI: "+next.Action;}}catch(Exception e){midiInfo.Text=e.Message;buttons.Clear();midiQueue.Clear();}finally{pumping=false;}
    }
    public void Shutdown(){shutting=true;timer.Stop();timer.Dispose();midi.Dispose();Close();}
}
