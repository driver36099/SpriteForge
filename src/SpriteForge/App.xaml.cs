using SpriteForge.Core;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;

namespace SpriteForge;

public partial class App : Application
{
    Mutex? single;
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        System.Windows.Media.RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("en-US");
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("en-US");
        if (e.Args.FirstOrDefault() == "--apply-update")
        {
            try { Shutdown(LauncherUpdateService.Apply(e.Args) ? 0 : 1); }
            catch (Exception ex) { new ForgeLog().Error(ex.ToString()); Shutdown(1); }
            return;
        }
        single = new Mutex(true, @"Local\SpriteForge.4BCEC89D", out bool created);
        if (!created)
        {
            foreach (var p in Process.GetProcessesByName(Process.GetCurrentProcess().ProcessName))
                using (p) if (p.Id != Environment.ProcessId && p.MainWindowHandle != IntPtr.Zero)
                { if (IsIconic(p.MainWindowHandle)) ShowWindow(p.MainWindowHandle, 9); SetForegroundWindow(p.MainWindowHandle); break; }
            single.Dispose(); single = null; Shutdown(); return;
        }
        DispatcherUnhandledException += (s, a) =>
        {
            a.Handled = true;
            if (MainWindow is MainWindow m) m.ReportFailure(a.Exception);
            else { MessageBox.Show("Could not start SpriteForge. Check your Windows profile and restart.", "SpriteForge"); Shutdown(1); }
        };
        var window = new MainWindow();
        MainWindow = window;
        if (e.Args is ["--update-ready", string name] && name.StartsWith(@"Local\SpriteForge-ready-"))
            window.ContentRendered += (_, _) => { if (EventWaitHandle.TryOpenExisting(name, out var evt)) using (evt) evt.Set(); };
        window.Show();
    }
    protected override void OnExit(ExitEventArgs e)
    {
        single?.ReleaseMutex(); single?.Dispose(); base.OnExit(e);
    }
    [System.Runtime.InteropServices.DllImport("user32")] static extern bool SetForegroundWindow(IntPtr hwnd);
    [System.Runtime.InteropServices.DllImport("user32")] static extern bool IsIconic(IntPtr hwnd);
    [System.Runtime.InteropServices.DllImport("user32")] static extern bool ShowWindow(IntPtr hwnd, int cmd);
}
