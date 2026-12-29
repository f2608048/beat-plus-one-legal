using System.Reflection;
using Microsoft.Web.WebView2.Core;

namespace TwoTabDJ;

static class Program
{
    public static readonly string Data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TwoTabDJ");
    public static bool TestMode;
    public static bool LocalTest;
    public static string TestPath = "";
    [STAThread]
    static void Main(string[] args)
    {
        LocalTest = args.Contains("--self-test-local");
        TestMode = LocalTest || args.Contains("--self-test");
        TestPath = TestMode ? Path.GetFullPath(args.Last()) : Data;
        Directory.CreateDirectory(TestPath);
        Directory.CreateDirectory(Data);
        ApplicationConfiguration.Initialize();
        Application.ThreadException += (_, e) => Fatal(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Fatal(e.ExceptionObject as Exception ?? new Exception("Unexpected error"));
        try { Application.Run(new MainForm()); }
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
