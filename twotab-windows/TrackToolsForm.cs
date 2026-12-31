using System.Text.Json;
namespace TwoTabDJ;
public sealed class TrackToolsForm : Form
{
    readonly DjForm owner;
    readonly Label[] info=[new(),new()];
    readonly Panel[] platters=[new(),new()];
    readonly bool[] held=[false,false];readonly int[] lastX=[0,0];
    readonly System.Windows.Forms.Timer timer=new(){Interval=300};
    readonly CancellationTokenSource cancel=new();
    bool busy;
    public TrackToolsForm(DjForm owner)
    {
        this.owner=owner;Text="TwoTabDJ — Fajlovi, analiza i vokali";Size=new(960,690);MinimumSize=new(860,650);BackColor=Color.FromArgb(16,20,28);ForeColor=Color.White;Font=new("Segoe UI",9);
        var root=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,Padding=new Padding(12)};root.ColumnStyles.Add(new(SizeType.Percent,50));root.ColumnStyles.Add(new(SizeType.Percent,50));Controls.Add(root);
        for(int i=0;i<2;i++)
        {
            int n=i;var p=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=9,Padding=new Padding(8)};
            foreach(int h in new[]{35,40,50,40,40,140,0,44,44})p.RowStyles.Add(h==0?new(SizeType.Percent,100):new(SizeType.Absolute,h));
            p.Controls.Add(new Label{Text=(i==0?"A":"B")+" · LOKALNI FAJL",Dock=DockStyle.Fill,Font=new("Segoe UI",14,FontStyle.Bold)},0,0);
            p.Controls.Add(Row(Btn("Otvori fajl",()=>owner.ChooseFile(n)),Btn("Analiziraj ceo fajl",()=>owner.AnalyzeFile(n))),0,1);
            p.Controls.Add(new Label{Text="WAV · MP3 · FLAC · M4A/AAC · OGG/Opus · WebM/MP4\nPodrška zavisi i od kodeka unutar fajla.",Dock=DockStyle.Fill},0,2);
            p.Controls.Add(Row(Btn("Razdvoji vokal",()=>Separate(n)),Btn("Otkaži razdvajanje",()=>{owner.Stems[n].Cancel();return Task.CompletedTask;})),0,3);
            p.Controls.Add(Row(Btn("Original",()=>owner.SelectStem(n,"original")),Btn("Vokal",()=>owner.SelectStem(n,"vocals")),Btn("Instrumental",()=>owner.SelectStem(n,"instrumental"))),0,4);
            var platter=platters[i];platter.Dock=DockStyle.Fill;platter.BackColor=Color.FromArgb(30,42,58);platter.Cursor=Cursors.Hand;
            platter.Paint+=(_,e)=>{using var pen=new Pen(Color.FromArgb(67,207,221),3);int size=Math.Min(platter.Height-24,platter.Width-24);e.Graphics.DrawEllipse(pen,(platter.Width-size)/2,12,size,size);TextRenderer.DrawText(e.Graphics,"SCRATCH  ←  DRŽI I POMERAJ  →",Font,platter.ClientRectangle,Color.White,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);};
            platter.MouseDown+=async(_,e)=>{held[n]=true;lastX[n]=e.X;platter.Capture=true;await Safe(()=>owner.BeginScratch(n));};
            platter.MouseMove+=async(_,e)=>{if(held[n]){double speed=Math.Clamp((e.X-lastX[n])*.12,-4,4);lastX[n]=e.X;await Safe(()=>owner.ScratchRate(n,speed));}};
            platter.MouseUp+=async(_,_)=>{held[n]=false;platter.Capture=false;await Safe(()=>owner.EndScratch(n));};
            platter.MouseCaptureChanged+=async(_,_)=>{if(held[n]&&!platter.Capture){held[n]=false;await Safe(()=>owner.EndScratch(n));}};
            p.Controls.Add(platter,0,5);info[n].Dock=DockStyle.Fill;p.Controls.Add(info[n],0,6);
            p.Controls.Add(Btn("Otvori folder izdvojenih kanala",()=>{var folder=owner.Stems[n].ResultFolder;if(folder!=null)System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(folder){UseShellExecute=true});return Task.CompletedTask;}),0,7);p.Controls.Add(Row(Btn("Tonalitet −1",()=>owner.PitchLocal(n,-1)),Btn("Tonalitet +1",()=>owner.PitchLocal(n,1)),Btn("Isečak 4 otkucaja",()=>owner.RollLocal(n)),Btn("Vrati original",()=>owner.RestoreLocal(n))),0,8);root.Controls.Add(p,i,0);
        }
        timer.Tick+=async(_,_)=>{if(busy)return;busy=true;try{for(int i=0;i<2;i++){var s=owner.Engine.Decks[i].State;string remix=await owner.Engine.Script(i,"window.localRemix?.status()");string raw=await owner.Engine.Script(i,"window.localAudio?.status()");if(raw=="null"){info[i].Text="Ova kartica koristi YouTube. Pult i Auto DJ ostaju dostupni.\nZa celu analizu, izdvajanje vokala i scratch otvori lokalni fajl.";continue;}using var doc=JsonDocument.Parse(raw);var r=doc.RootElement;info[i].Text=$"{s.Title}\nAnaliza: {r.GetProperty("progress").GetDouble():P0} · {s.FullBpm:0.0} BPM · {s.FullKey}\n"+owner.Stems[i].Message+"\n"+r.GetProperty("error").GetString()+"\n"+(remix!="null"?RemixStatus(remix):"")+"\n"+(s.Scratching?"SCRATCH aktivan":"Drži površinu i pomeraj levo/desno. Po puštanju se nastavlja sa nove pozicije.");}}catch{}finally{busy=false;}};timer.Start();
        FormClosing+=async(_,_)=>{timer.Stop();cancel.Cancel();for(int i=0;i<2;i++)if(held[i])await Safe(()=>owner.EndScratch(i));};FormClosed+=(_,_)=>{timer.Dispose();cancel.Dispose();};
    }
    static string RemixStatus(string raw){using var j=JsonDocument.Parse(raw);var r=j.RootElement;return r.GetProperty("busy").GetBoolean()?"Pripremam lokalnu obradu…":r.GetProperty("error").GetString() is {Length:>0} e?e:$"Lokalna obrada: {r.GetProperty("kind").GetString()} · pomeraj {r.GetProperty("semitones").GetInt32()} polustepena. PLAY pokreće preslušavanje.";}
    async Task Separate(int i){await owner.SeparateFile(i,cancel.Token);}
    async Task Safe(Func<Task> action){try{await action();}catch(Exception e){MessageBox.Show(this,e.Message,"TwoTabDJ");}}
    Button Btn(string text,Func<Task> action){var b=new Button{Text=text,Dock=DockStyle.Fill,FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(36,44,59),ForeColor=Color.White};b.Click+=async(_,_)=>await Safe(action);return b;}
    static TableLayoutPanel Row(params Control[] controls){var p=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=controls.Length,RowCount=1};foreach(var c in controls){p.ColumnStyles.Add(new(SizeType.Percent,100f/controls.Length));c.Dock=DockStyle.Fill;p.Controls.Add(c);}return p;}
}

