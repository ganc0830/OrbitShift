using System.IO;
using System.Windows;
namespace OrbitShift;
public partial class App : Application
{
    private System.Threading.Mutex? instance;
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if(e.Args.Length == 2 && e.Args[0] == "--self-test") {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            try { File.WriteAllText(e.Args[1], SelfTests.Run()); Shutdown(0); }
            catch(Exception ex) { File.WriteAllText(e.Args[1], ex.ToString()); Shutdown(1); }
            return;
        }
        instance = new System.Threading.Mutex(true, "Local\\GC.OrbitShift.v1", out bool created);
        if(!created) { Ui.Confirm(null,"星图归位已经打开","请切换到现有窗口。",false); Shutdown(); return; }
        var w = new MainWindow(); MainWindow = w; w.Show();
    }
    protected override void OnExit(ExitEventArgs e) { instance?.Dispose(); base.OnExit(e); }
}


