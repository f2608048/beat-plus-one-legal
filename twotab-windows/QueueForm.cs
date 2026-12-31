namespace TwoTabDJ;
public sealed class QueueForm : Form
{
    readonly MainForm engine;
    readonly TextBox input=new(){Multiline=true,Dock=DockStyle.Fill,ScrollBars=ScrollBars.Vertical,PlaceholderText="Jedan YouTube link u svakom redu"};
    readonly ListView list=new(){Dock=DockStyle.Fill,View=View.Details,FullRowSelect=true};
    readonly Label status=new(){Dock=DockStyle.Fill,Padding=new Padding(5)};
    readonly System.Windows.Forms.Timer refresh=new(){Interval=700};
    string notice="";
    public QueueForm(MainForm engine)
    {
        this.engine=engine;Text="TwoTabDJ — Lista i autopilot";Size=new(950,650);MinimumSize=new(800,580);BackColor=Color.FromArgb(22,23,29);ForeColor=Color.White;Font=new("Segoe UI",10);
        var root=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=5,Padding=new(12)};
        foreach(int height in new[]{100,42,42,0,110})root.RowStyles.Add(height==0?new(SizeType.Percent,100):new(SizeType.Absolute,height));
        root.Controls.Add(input,0,0);var buttons=new FlowLayoutPanel{Dock=DockStyle.Fill};
        Button Add(string text,Func<Task> action){var b=new Button{Text=text,Width=180,Height=34};b.Click+=async(_,_)=>{try{await action();}catch(Exception e){notice=e.Message;}Draw();};buttons.Controls.Add(b);return b;}
        Add("Dodaj linkove",()=>{var result=engine.Queue.Add(input.Text);engine.SaveQueue();notice=$"Dodato: {result.Added} · duplikati: {result.Duplicates} · neispravni linkovi: {result.Rejected}";if(result.Rejected==0)input.Clear();return Task.CompletedTask;});
        Add("Pripremi prve dve",async()=>await engine.PrepareQueue());
        Add("POČNI / NASTAVI",async()=>{engine.Queue.Enabled=true;if(!await engine.StartAutomation())notice=engine.LastFailure;else notice="Autopilot uključen.";engine.SaveQueue();});
        Add("Ručni režim",async()=>{await engine.StopAutomation();notice="Ručni režim. Lista i istorija su sačuvane.";});root.Controls.Add(buttons,0,1);
        var options=new FlowLayoutPanel{Dock=DockStyle.Fill};
        var rise=new CheckBox{Text="Postepeno podizanje tempa",Checked=engine.Queue.Rise,AutoSize=true};rise.CheckedChanged+=(_,_)=>{engine.Queue.Rise=rise.Checked;engine.SaveQueue();};
        var arrange=new CheckBox{Text="Poređaj prema dostupnim merenjima",Checked=engine.Queue.ArrangeMeasured,AutoSize=true};arrange.CheckedChanged+=(_,_)=>{engine.Queue.ArrangeMeasured=arrange.Checked;engine.SaveQueue();};options.Controls.AddRange([rise,arrange]);root.Controls.Add(options,0,2);
        foreach(var pair in new[]{("#",35),("Status",120),("Pušteno",75),("Snimak",340),("Tempo",90),("Analiza",180)})list.Columns.Add(pair.Item1,pair.Item2);
        root.Controls.Add(list,0,3);root.Controls.Add(status,0,4);Controls.Add(root);
        refresh.Tick+=(_,_)=>Draw();Shown+=(_,_)=>{Draw();refresh.Start();};FormClosed+=(_,_)=>refresh.Dispose();
    }
    void Draw()
    {
        list.BeginUpdate();list.Items.Clear();int n=0;
        foreach(var t in engine.Queue.Tracks)list.Items.Add(new ListViewItem([(++n).ToString(),t.Status,t.Played?"DA":"NE",t.Title,t.Confidence>=.4?$"≈ {t.Bpm:0.0}":"—",t.Whole?"Cela traka":t.Confidence>=.4?"Reprodukovani deo":"Nije analizirana"]));
        list.EndUpdate();status.Text=notice+"\n"+(engine.Auto?engine.PlanSummary:"Pripremi dve kartice, pusti jednu i zatim POČNI / NASTAVI. Ručni režim čuva istoriju.")+"\nNepoznate trake ostaju redom sa liste; link sam ne otkriva tempo ni strukturu.";
    }
}
