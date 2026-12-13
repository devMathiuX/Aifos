using Aifos.Core.Logging;

namespace Aifos.Core.Tests.Support;

/// <summary>Log que guarda los mensajes para poder verificarlos en los tests.</summary>
public sealed class RecordingLog : IAppLog
{
    public List<string> Infos { get; } = [];

    public List<string> Warnings { get; } = [];

    public List<string> Errors { get; } = [];

    public void LogInfo(string message) => Infos.Add(message);

    public void LogWarning(string message, Exception? exception = null) => Warnings.Add(message);

    public void LogError(string message, Exception? exception = null) => Errors.Add(message);
}
