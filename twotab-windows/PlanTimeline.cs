namespace TwoTabDJ;

// Full duration scale; unmeasured audio is visibly empty rather than invented waveform data.
public sealed class PlanTimeline : Control
{
    public MediaState State=new();
    public double? Marker;
    public string MarkerName="";
    public Color Accent=Color.FromArgb(67,207,221);
    public PlanTimeline(){DoubleBuffered=true;Height=82;Dock=DockStyle.Fill;}
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);var g=e.Graphics;g.Clear(Color.FromArgb(13,17,25));
        int left=8,right=Math.Max(9,Width-8),top=26,bottom=Math.Max(top+8,Height-23);
        if(State.Duration<=0){TextRenderer.DrawText(g,"Učitaj snimak",Font,ClientRectangle,ForeColor);return;}
        float X(double t)=>left+(float)Math.Clamp(t/State.Duration,0,1)*(right-left);
        using var known=new SolidBrush(Color.FromArgb(28,73,78));using var ink=new Pen(Accent);
        using var axis=new Pen(Color.FromArgb(70,80,95));
        bool full=TrackProfiles.Complete(State);
        double start=full?0:State.AnalysisStart,end=full?State.Duration:State.AnalysisEnd;
        if(end>start)g.FillRectangle(known,X(start),top,Math.Max(1,X(end)-X(start)),bottom-top);
        g.DrawLine(axis,left,bottom,right,bottom);
        if(full&&State.FullWave.Length>1)
            for(int i=0;i<State.FullWave.Length;i++)
            {
                float x=left+(right-left)*(float)i/(State.FullWave.Length-1);
                float h=(float)Math.Clamp(Math.Sqrt(Math.Max(0,State.FullWave[i]))*(bottom-top)*1.5,1,(bottom-top)*.9);
                g.DrawLine(ink,x,bottom,x,bottom-h);
            }
        using var play=new Pen(Color.White,2);g.DrawLine(play,X(State.Time),top,X(State.Time),bottom);
        if(Marker is double at)
        {
            using var marker=new Pen(Color.FromArgb(255,190,80),2);float x=X(at);g.DrawLine(marker,x,top-4,x,bottom);
            string label=MarkerName+" "+TransitionWindowPlanner.Position(at);int w=TextRenderer.MeasureText(label,Font).Width;
            TextRenderer.DrawText(g,label,Font,new Point((int)Math.Clamp(x-w/2,left,Math.Max(left,right-w)),1),Color.FromArgb(255,205,120));
        }
        string scope=TrackProfiles.Scope(State);TextRenderer.DrawText(g,scope,Font,new Rectangle(left,bottom+2,right-left,20),Color.Silver,TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine);
    }
}
