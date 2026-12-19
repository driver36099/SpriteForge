using System.Text;

namespace SpriteForge.Core;

public sealed class ForgeLog : IDisposable
{
    readonly object gate = new();
    StreamWriter? writer;
    int part;
    readonly string prefix = $"SpriteForge-{DateTime.Now:yyyyMMdd-HHmmss}-{Environment.ProcessId}";
    public event Action<LogLine>? Line;
    public void Info(string text) => Write("INFO", text);
    public void Warn(string text) => Write("WARNING", text);
    public void Error(string text) => Write("ERROR", text);
    public void Success(string text) => Write("SUCCESS", text);
    void Write(string level, string message)
    {
        var line = new LogLine(DateTime.Now, level, message);
        lock (gate)
        {
            try
            {
                if (writer == null || writer.BaseStream.Position >= 8 * 1024 * 1024)
                {
                    writer?.Dispose();
                    Directory.CreateDirectory(Paths.Logs);
                    writer = new StreamWriter(Path.Combine(Paths.Logs, $"{prefix}-{++part:D3}.log"), true, Encoding.UTF8) { AutoFlush = true };
                    foreach (var f in new DirectoryInfo(Paths.Logs).GetFiles("SpriteForge-*.log").OrderByDescending(f => f.LastWriteTimeUtc).Skip(12))
                        try { f.Delete(); } catch (IOException) { }
                }
                writer.WriteLine(line);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { writer = null; }
            Line?.Invoke(line);
        }
    }
    public void Dispose() { lock (gate) { writer?.Dispose(); writer = null; } }
}
