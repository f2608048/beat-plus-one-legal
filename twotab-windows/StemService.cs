using System.Diagnostics;
using System.IO.Compression;
using System.Reflection;
namespace TwoTabDJ;
public sealed class StemService
{
    static readonly SemaphoreSlim serial=new(1,1);
    Process? running;
    public bool Busy {get;private set;}
    public string Message {get;private set;}="";
    public string? ResultFolder {get;private set;}
    static string Extract()
    {
        string directory=Path.Combine(Program.TestMode?Program.TestPath:Program.Data,"Engines","spleeter-0.9.0");
        string marker=Path.Combine(directory,"complete");if(File.Exists(marker))return directory;
        Directory.CreateDirectory(directory);using var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("TwoTabDJ.stems.zip")??throw new IOException("Nedostaje paket za razdvajanje vokala.");
        using var archive=new ZipArchive(stream);archive.ExtractToDirectory(directory,true);File.WriteAllText(marker,"0.9.0");return directory;
    }
    public async Task Run(string input,string destination,CancellationToken cancellation=default)
    {
        if(Busy)throw new InvalidOperationException("Razdvajanje ovog kanala je već pokrenuto.");Busy=true;ResultFolder=null;Message="Priprema modela…";
        bool entered=false;
        try
        {
            await serial.WaitAsync(cancellation);entered=true;string engine=await Task.Run(Extract,cancellation);
            var info=new ProcessStartInfo(Path.Combine(engine,"TwoTabStems.exe")){UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true,RedirectStandardOutput=true};
            foreach(string a in new[]{input,destination,Path.Combine(engine,"models")})info.ArgumentList.Add(a);
            running=Process.Start(info)??throw new IOException("Model nije pokrenut.");try{running.PriorityClass=ProcessPriorityClass.BelowNormal;}catch{}
            Message="Razdvajanje vokala i instrumentala…";var stdout=running.StandardOutput.ReadToEndAsync();var stderr=running.StandardError.ReadToEndAsync();
            using var registration=cancellation.Register(()=>{try{if(!running.HasExited)running.Kill(true);}catch{}});
            await running.WaitForExitAsync(cancellation);string output=await stdout,errors=await stderr;
            if(running.ExitCode!=0)throw new IOException("Razdvajanje nije uspelo: "+errors[^Math.Min(errors.Length,500)..]);
            if(!File.Exists(Path.Combine(destination,"vocals.wav"))||!File.Exists(Path.Combine(destination,"instrumental.wav")))throw new IOException("Model nije vratio oba audio fajla.");
            ResultFolder=destination;Message="Vokal i instrumental su spremni.";
        }
        catch(Exception e){Message=e is OperationCanceledException?"Razdvajanje je otkazano.":e.Message;throw;}
        finally{running?.Dispose();running=null;Busy=false;if(entered)serial.Release();}
    }
    public void Cancel(){try{if(running!=null&&!running.HasExited)running.Kill(true);}catch{}}
}
