using System.Diagnostics;

static class Bench
{
    // Only operate on the child instance started here. No global process enumeration or forced exit.
    public static async Task Run(string path)
    {
        path = Path.GetFullPath(path);
        if (!string.Equals(Path.GetFileName(path), "SpriteForge.exe", StringComparison.OrdinalIgnoreCase) ||
            FileVersionInfo.GetVersionInfo(path).ProductName != "SpriteForge") throw new InvalidDataException("Expected SpriteForge.exe");
        var sw = Stopwatch.StartNew();
        var start = new ProcessStartInfo(path) { WorkingDirectory = Path.GetDirectoryName(path)!, UseShellExecute = false };
        // The launcher cannot rely on the SDK used to run this test.
        start.Environment.Remove("DOTNET_ROOT");
        start.Environment.Remove("DOTNET_ROOT_X64");
        start.Environment["PATH"] = Environment.SystemDirectory;
        using var p = Process.Start(start)!;
        for (int i = 0; i < 800; i++)
        {
            await Task.Delay(100); p.Refresh();
            if (p.HasExited) throw new IOException("Launcher did not open. Close other instances before this test.");
            if (p.MainWindowHandle != IntPtr.Zero && p.MainWindowTitle == "SpriteForge") break;
        }
        Console.WriteLine($"{path} bytes={new FileInfo(path).Length} window={sw.ElapsedMilliseconds}ms");
        if (p.MainWindowHandle == IntPtr.Zero) throw new TimeoutException();
        await Task.Delay(6000); p.Refresh();
        var cpu = p.TotalProcessorTime;
        sw.Restart();
        await Task.Delay(12000);
        p.Refresh();
        Console.WriteLine($"working set={p.WorkingSet64} private bytes={p.PrivateMemorySize64} CPU={(p.TotalProcessorTime - cpu).TotalMilliseconds}ms / {sw.ElapsedMilliseconds}ms cores={Environment.ProcessorCount} responding={p.Responding}");
        using var second = Process.Start(start)!;
        if (!second.WaitForExit(15000) || second.ExitCode != 0 || p.HasExited)
            throw new Exception("Single-instance protection failed.");
        Console.WriteLine("PASS  Second launch exited, original window still open.");
        if (!p.CloseMainWindow() || !p.WaitForExit(6000) || p.ExitCode != 0) throw new Exception("Abnormal exit");
        Console.WriteLine("PASS  Published launcher opened and exited normally.");
    }
}
