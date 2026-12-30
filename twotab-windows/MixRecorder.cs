using System.Text;
using System.Text.Json;
namespace TwoTabDJ;

// Bounded stereo accumulator; browser clocks place both deck packets on one timeline.
// Writes continuously, repairs the WAV header every second, preserves partial files.
public sealed class MixWaveWriter : IDisposable
{
    public const int Rate=48000;
    const int Capacity=Rate*12;
    readonly float[] ring=new float[Capacity*2];
    readonly BinaryWriter writer;
    readonly double start;
    long cursor,lastHeader;
    public long LateFrames {get;private set;}
    public long ClippedSamples {get;private set;}
    public long WrittenFrames=>cursor;
    public MixWaveWriter(string path,double startMs){start=startMs;writer=new(new FileStream(path,FileMode.CreateNew,FileAccess.ReadWrite,FileShare.Read));writer.Write(new byte[44]);Header();}
    public void Add(double time,int rate,byte[] pcm)
    {
        if(rate<8000||rate>192000||pcm.Length%4!=0)throw new IOException("Nevažeći format audio paketa.");
        int input=pcm.Length/4;long offset=(long)Math.Round((time-start)*Rate/1000);int count=(int)Math.Round(input*(double)Rate/rate);
        for(int i=0;i<count;i++)
        {
            long frame=offset+i;if(frame<0)continue;if(frame<cursor){LateFrames++;continue;}
            if(frame>=cursor+Capacity)throw new IOException("Audio sat je van opsega; snimak je sačuvan do prekida.");
            double position=i*(double)rate/Rate;int a=Math.Min(input-1,(int)position),b=Math.Min(input-1,a+1);double part=position-a;
            for(int ch=0;ch<2;ch++){float x=BitConverter.ToInt16(pcm,a*4+ch*2)/32768f,y=BitConverter.ToInt16(pcm,b*4+ch*2)/32768f;ring[(frame%Capacity)*2+ch]+=(float)(x+(y-x)*part);}
        }
    }
    public void FlushTo(double time)
    {
        long end=Math.Max(cursor,(long)((time-start)*Rate/1000));
        if(end>cursor+Capacity)throw new IOException("Snimanje je zastalo duže od bafera. Dosadašnji WAV je sačuvan.");
        if(end*4>uint.MaxValue-44)throw new IOException("Dostignuta je WAV granica od 4 GB. Pokreni novi snimak.");
        while(cursor<end){for(int ch=0;ch<2;ch++){int index=(int)(cursor%Capacity)*2+ch;float x=ring[index];if(Math.Abs(x)>1)ClippedSamples++;writer.Write((short)Math.Round(Math.Clamp(x,-1,1)*32767));ring[index]=0;}cursor++;}
        if(cursor-lastHeader>=Rate){Header();lastHeader=cursor;}
    }
    void Header(){long pos=writer.BaseStream.Position;writer.BaseStream.Position=0;writer.Write(Encoding.ASCII.GetBytes("RIFF"));writer.Write((uint)(36+cursor*4));writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));writer.Write(16);writer.Write((short)1);writer.Write((short)2);writer.Write(Rate);writer.Write(Rate*4);writer.Write((short)4);writer.Write((short)16);writer.Write(Encoding.ASCII.GetBytes("data"));writer.Write((uint)(cursor*4));writer.BaseStream.Position=Math.Max(44,pos);writer.Flush();}
    public void Dispose(){try{Header();}finally{writer.Dispose();}}
}

public sealed class MixRecorder(DjForm owner)
{
    MixWaveWriter? wave;
    readonly System.Windows.Forms.Timer timer=new(){Interval=250};
    readonly SemaphoreSlim gate=new(1,1);
    readonly int[] epochs=[-1,-1];
    readonly int[] dropped=[0,0];
    public string FilePath {get;private set;}="";
    public string Message {get;private set;}="";
    public bool Active=>wave!=null;
    public double Seconds=>wave?.WrittenFrames/(double)MixWaveWriter.Rate??0;
    public long LateFrames=>wave?.LateFrames??0;
    public long ClippedSamples=>wave?.ClippedSamples??0;
    public async Task Start(string path)
    {
        if(Active)throw new InvalidOperationException("Snimanje već traje.");
        if(!owner.Engine.Decks.Any(d=>d.State.Analysis&&!d.State.Paused&&!d.State.Ad))throw new InvalidOperationException("Prvo pusti snimak sa dostupnim audio signalom.");
        FilePath=path;wave=new(path,DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());Message="Snimanje master miksa…";Array.Fill(epochs,-1);Array.Fill(dropped,0);
        timer.Tick-=Tick;timer.Tick+=Tick;timer.Start();try{await Poll();}catch{await Stop(false);throw;}
    }
    async void Tick(object? sender,EventArgs e){try{await Poll();}catch(Exception ex){Message=ex.Message;await Stop(false);}}
    async Task Drain(int i,bool restart)
    {
        var d=owner.Engine.Decks[i];if(d.Page==null||!d.Page.Allowed||d.Page.Navigating)return;
        if(restart&&epochs[i]!=d.Epoch){await owner.Engine.Command(i,"studio.record(true)");epochs[i]=d.Epoch;}
        string raw=await owner.Engine.Script(i,"window.__twoTabDJ?.studio.pull()");if(raw=="null")return;
        using var doc=JsonDocument.Parse(raw);var root=doc.RootElement;
        if(restart&&root.TryGetProperty("recording",out var enabled)&&!enabled.GetBoolean()){await owner.Engine.Command(i,"studio.record(true)");return;}
        if(root.TryGetProperty("dropped",out var lost))dropped[i]=lost.GetInt32();
        foreach(var p in root.GetProperty("packets").EnumerateArray())wave!.Add(p.GetProperty("time").GetDouble(),p.GetProperty("rate").GetInt32(),Convert.FromBase64String(p.GetProperty("data").GetString()!));
    }
    public async Task Poll()
    {
        if(!Active||!await gate.WaitAsync(0))return;
        try
        {
            for(int i=0;i<2;i++)await Drain(i,true);
            wave!.FlushTo(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()-2000);
            Message=dropped.Sum()>0||wave.LateFrames>0?"Snimak ima prekide: izgubljeni audio paketi. Proveri opterećenje računara.":wave.ClippedSamples>0?"Snimanje: zbir kanala je preglasan — smanji master.":"Snimanje master miksa…";
        }
        finally{gate.Release();}
    }
    public async Task Stop(bool success=true)
    {
        timer.Stop();await gate.WaitAsync();
        try
        {
            if(wave==null)return;
            for(int i=0;i<2;i++){try{await owner.Engine.Command(i,"studio.record(false)");await Drain(i,false);}catch(Exception e){success=false;Message=e.Message;}}
            try{wave.FlushTo(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());}catch(Exception e){success=false;Message=e.Message;}
            var summary=new{file=Path.GetFileName(FilePath),seconds=Seconds,lateFrames=wave.LateFrames,clippedSamples=wave.ClippedSamples,droppedPackets=dropped.Sum(),status=success?"finished":"interrupted",scope="Two deck master output only; no headphone cue or microphone"};
            wave.Dispose();wave=null;File.WriteAllText(FilePath+".json",JsonSerializer.Serialize(summary,new JsonSerializerOptions{WriteIndented=true}));
            if(success)Message="Sačuvano: "+FilePath;
        }
        finally{gate.Release();}
    }
}
