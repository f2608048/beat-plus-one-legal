using System.Reflection;


namespace TwoTabDJ;

static class Program
{
    public static readonly string Data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TwoTabDJ");
    public static bool TestMode;
    public static bool DjTest;
    public static bool StudioTest;
    public static bool FileTest;
    public static bool MixTest;
    public static bool LocalTest;
    public static bool InteractiveTest;
    public static string TestPath = "";
    [STAThread]
    static void Main(string[] args)
    {
        FileTest=args.Contains("--self-test-files-local");
        StudioTest=args.Contains("--self-test-studio-local");
        MixTest=args.Contains("--self-test-mix-local");
        DjTest = args.Contains("--self-test-dj-local");
        InteractiveTest = args.Contains("--self-test-interactive-local");
        LocalTest = FileTest || StudioTest || MixTest || DjTest || InteractiveTest || args.Contains("--self-test-local");
        TestMode = LocalTest || args.Contains("--self-test");
        TestPath = TestMode ? Path.GetFullPath(args.Last()) : Path.Combine(Data,"Verification");
        Directory.CreateDirectory(TestPath);
        Directory.CreateDirectory(Data);
        using var instance = new Mutex(true, TestMode ? "TwoTabDJ.Test." + Environment.ProcessId : "Local\\TwoTabDJ", out bool first);
        if (!first) { MessageBox.Show("TwoTabDJ je već pokrenut.", "TwoTabDJ"); return; }
        ApplicationConfiguration.Initialize();
        Application.ThreadException += (_, e) => Fatal(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Fatal(e.ExceptionObject as Exception ?? new Exception("Unexpected error"));
        try { Application.Run(!TestMode||DjTest||StudioTest||FileTest ? new DjForm() : new MainForm()); }
        catch (Exception e) { Fatal(e); }
    }
    static void Fatal(Exception e)
    {
        File.WriteAllText(Path.Combine(TestPath, "startup-error.txt"), e.ToString());
        if (!TestMode) MessageBox.Show("Program nije mogao da se pokrene.\n" + e.Message, "TwoTabDJ", MessageBoxButtons.OK, MessageBoxIcon.Error);
        Environment.Exit(1);
    }
    public static string Resource(string name)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("TwoTabDJ." + name)!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}

