using System.Globalization;
namespace TwoTabDJ;

public sealed class PerformanceForm : Form
{
    readonly DjForm owner;
    readonly Label[] info=[new(),new()],meters=[new(),new()];
    readonly ProgressBar[] levels=[new(),new()];
    readonly Button[][] pads=[new Button[8],new Button[8]];
    readonly TrackBar[] echo=[new(),new()],space=[new(),new()];
    readonly CheckBox[] quantize=[new(),new()];
    readonly Label plans=new(){Dock=DockStyle.Fill,Padding=new Padding(10)};
    readonly System.Windows.Forms.Timer refresh=new(){Interval=180};
    readonly SemaphoreSlim actions=new(1,1);
    bool updating;
    string notice="";long noticeUntil;
    public PerformanceForm(DjForm owner)
    {
        this.owner=owner;Text="TwoTabDJ — Performans i plan prelaza";Size=new Size(970,740);MinimumSize=new Size(860,740);
        StartPosition=FormStartPosition.CenterParent;BackColor=Color.FromArgb(16,20,28);ForeColor=Color.White;Font=new Font("Segoe UI",9);
        var root=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=2,Padding=new Padding(12)};
        root.ColumnStyles.Add(new(SizeType.Percent,50));root.ColumnStyles.Add(new(SizeType.Percent,50));
        root.RowStyles.Add(new(SizeType.Percent,100));root.RowStyles.Add(new(SizeType.Absolute,210));
        for(int i=0;i<2;i++)root.Controls.Add(Deck(i),i,0);
        root.Controls.Add(plans,0,1);root.SetColumnSpan(plans,2);Controls.Add(root);
        refresh.Tick+=(_,_)=>Draw();Shown+=(_,_)=>{Draw();refresh.Start();};FormClosed+=(_,_)=>refresh.Dispose();
    }
    Button Button(string text,Func<Task> action)
    {
        var b=new Button{Text=text,Dock=DockStyle.Fill,FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(36,44,59),ForeColor=Color.White,Margin=new Padding(3)};
        b.FlatAppearance.BorderColor=Color.FromArgb(63,75,95);b.Click+=async(_,_)=>await Act(action);return b;
    }
    async Task Act(Func<Task> action)
    {
        await actions.WaitAsync();try{await action();}catch(Exception e){notice=e.Message;noticeUntil=MainForm.Now+5000;plans.Text=notice;}finally{actions.Release();}
    }
    static TableLayoutPanel Row(params Control[] controls)
    {
        var row=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=controls.Length,RowCount=1};row.RowStyles.Add(new(SizeType.Percent,100));
        foreach(var c in controls){row.ColumnStyles.Add(new(SizeType.Percent,100f/controls.Length));c.Dock=DockStyle.Fill;row.Controls.Add(c);}return row;
    }
    Control Deck(int i)
    {
        var p=new TableLayoutPanel{Dock=DockStyle.Fill,RowCount=11,ColumnCount=1,BackColor=Color.FromArgb(27,33,45),Padding=new Padding(8),Margin=new Padding(5)};
        foreach(int h in new[]{52,28,28,36,36,36,36,32,45,45})p.RowStyles.Add(new(SizeType.Absolute,h));
        p.RowStyles.Add(new(SizeType.Percent,100));
        info[i].Dock=DockStyle.Fill;p.Controls.Add(info[i],0,0);levels[i].Dock=DockStyle.Fill;levels[i].Maximum=100;p.Controls.Add(levels[i],0,1);
        meters[i].Dock=DockStyle.Fill;p.Controls.Add(meters[i],0,2);
        for(int k=0;k<8;k++)
        {
            int n=k;pads[i][k]=Button("HOT "+(k+1),()=>owner.HotCue(i,n));
            var menu=new ContextMenuStrip();menu.Items.Add("Zapamti trenutnu tačku",null,async(_,_)=>await Act(()=>owner.HotCue(i,n,true)));menu.Items.Add("Obriši tačku",null,async(_,_)=>await Act(()=>owner.ClearHotCue(i,n)));pads[i][k].ContextMenuStrip=menu;
        }
        p.Controls.Add(Row(pads[i].Take(4).ToArray()),0,3);p.Controls.Add(Row(pads[i].Skip(4).ToArray()),0,4);
        p.Controls.Add(Row(Button("−16",()=>owner.BeatJump(i,-16)),Button("−4",()=>owner.BeatJump(i,-4)),Button("+4",()=>owner.BeatJump(i,4)),Button("+16",()=>owner.BeatJump(i,16))),0,5);
        p.Controls.Add(Row(Button("PETLJA 16",()=>owner.BeatLoop(i,16)),Button("PETLJA 32",()=>owner.BeatLoop(i,32)),Button("IZLAZ IZ PETLJE",()=>owner.SetLoop(i,false))),0,6);
        quantize[i].Dock=DockStyle.Fill;quantize[i].Text="KVANTIZACIJA CUE / PETLJE";quantize[i].Checked=owner.Quantize[i];quantize[i].CheckedChanged+=(_,_)=>{if(!updating)owner.Quantize[i]=quantize[i].Checked;};p.Controls.Add(quantize[i],0,7);
        for(int k=0;k<2;k++)
        {
            var slider=k==0?echo[i]:space[i];slider.Minimum=0;slider.Maximum=k==0?50:40;slider.TickStyle=TickStyle.None;slider.AutoSize=false;
            slider.Scroll+=async(_,_)=>{if(!updating){double e=echo[i].Value/100d,r=space[i].Value/100d;await Act(()=>owner.PerformanceFx(i,e,r));}};
            p.Controls.Add(Row(new Label{Text=k==0?"ECHO · po ritmu":"REVERB",TextAlign=ContentAlignment.MiddleLeft},slider,Button("RESET FX",()=>owner.ResetFx(i))),0,8+k);
        }
        return p;
    }
    public void Draw()
    {
        updating=true;
        for(int i=0;i<2;i++)
        {
            var s=owner.Engine.Decks[i].State;
            info[i].Text=$"{(i==0?"A":"B")} · {s.Title}\n{(s.Bpm>0?$"≈ {s.Bpm:0.0} BPM":"Tempo: —")} · {(s.KeyIndex>=0?s.Key:"Tonalitet: —")} · {(s.FxActive?"Obrada zvuka aktivna":"Direktan izlaz")}";
            double db=20*Math.Log10(Math.Max(1e-6,s.OutputPeak));levels[i].Value=(int)Math.Clamp((db+60)/60*100,0,100);
            meters[i].Text=$"Vrh izlaza: {(s.OutputPeak>0?db.ToString("0.0",CultureInfo.InvariantCulture):"−∞")} dBFS · {(db>-.5?"SMANJI NIVO":"")} ";
            var bank=owner.Bank(i);for(int k=0;k<8;k++)pads[i][k].Text=bank.Hot[k].HasValue?$"{k+1} · {TimeSpan.FromSeconds(bank.Hot[k]!.Value):mm\\:ss}":"HOT "+(k+1);
            quantize[i].Checked=owner.Quantize[i];echo[i].Value=(int)Math.Clamp(Math.Round(owner.Echo[i]*100),0,50);space[i].Value=(int)Math.Clamp(Math.Round(owner.Reverb[i]*100),0,40);
        }
        var f=owner.Engine;int active=f.Active>=0?f.Active:Array.FindIndex(f.Decks,d=>!d.State.Paused&&d.State.Usable);
        if(active>=0)
        {
            var a=f.Decks[active].State;var b=MainForm.ProfileAtCue(f.Decks[1-active]);
            var options=TransitionPlanner.Rank(a,b);
            plans.Text="PLAN PRELAZA · "+(f.Auto?"AUTO uključen":"PRIPREMA — bez automatskih promena")+"\n"+
                string.Join("\n",options.Take(3).Select((x,i)=>$"{i+1}. {x.Plan.Name} · {x.Plan.Seconds:0.0} s — {x.Plan.Reason}"))+"\n"+(f.Auto?f.PlanSummary:"POČNI ostaje obavezan. Alternative su procene prema analiziranom delu snimaka.");
        }
        else plans.Text="Pripremi dve kartice. Ovde se prikazuju izvodljive kombinacije prelaza i razlog izbora.\nKvantizacija i skokovi koriste izmeren ritam; ne izmišljaju mrežu kada tempo nije dostupan.\nMerač prikazuje vrh signala u programu, ne jačinu fizičkih zvučnika.";
        if(MainForm.Now<noticeUntil)plans.Text=notice+"\n\n"+plans.Text;
        updating=false;
    }
}

