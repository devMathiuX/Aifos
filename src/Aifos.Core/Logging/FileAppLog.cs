using System.Globalization;
using System.Text;

namespace Aifos.Core.Logging;

/// <summary>
/// Log en archivos de texto con rotación simple: cuando aifos.log supera <see cref="MaxBytes"/>,
/// se renombra a aifos.1.log (y los anteriores a .2, .3...), conservando <see cref="MaxFiles"/> archivos.
/// Es seguro usarlo desde varios hilos. Si no puede escribir, no rompe la app.
/// </summary>
public sealed class FileAppLog : IAppLog
{
    public const string FileName = "aifos.log";

    private readonly string _folder;
    private readonly TimeProvider _time;
    private readonly Lock _lock = new();

    public FileAppLog(string folder, TimeProvider time, long maxBytes = 5 * 1024 * 1024, int maxFiles = 5)
    {
        ArgumentException.ThrowIfNullOrEmpty(folder);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxFiles, 1);
        _folder = folder;
        _time = time;
        MaxBytes = maxBytes;
        MaxFiles = maxFiles;
    }

    public long MaxBytes { get; }

    public int MaxFiles { get; }

    public string CurrentFile => Path.Combine(_folder, FileName);

    public void LogInfo(string message) => Write("INFO", message, null);

    public void LogWarning(string message, Exception? exception = null) => Write("WARN", message, exception);

    public void LogError(string message, Exception? exception = null) => Write("ERROR", message, exception);

    private void Write(string level, string message, Exception? exception)
    {
        var line = new StringBuilder()
            .Append(_time.GetLocalNow().ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture))
            .Append(' ').Append(level).Append(' ').Append(message);
        if (exception is not null)
        {
            line.AppendLine().Append("    ").Append(exception.ToString().Replace(Environment.NewLine, Environment.NewLine + "    ", StringComparison.Ordinal));
        }

        line.AppendLine();

        lock (_lock)
        {
            try
            {
                Directory.CreateDirectory(_folder);
                RotateIfNeeded();
                File.AppendAllText(CurrentFile, line.ToString(), Encoding.UTF8);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Un log que no se puede escribir no debe tirar abajo la app.
            }
        }
    }

    private void RotateIfNeeded()
    {
        var current = new FileInfo(CurrentFile);
        if (!current.Exists || current.Length < MaxBytes)
        {
            return;
        }

        File.Delete(Numbered(MaxFiles - 1));
        for (var i = MaxFiles - 2; i >= 1; i--)
        {
            if (File.Exists(Numbered(i)))
            {
                File.Move(Numbered(i), Numbered(i + 1), overwrite: true);
            }
        }

        if (MaxFiles > 1)
        {
            File.Move(CurrentFile, Numbered(1), overwrite: true);
        }
        else
        {
            File.Delete(CurrentFile);
        }
    }

    private string Numbered(int index) => Path.Combine(_folder, $"aifos.{index}.log");
}
