namespace Aifos.Core.Logging;

/// <summary>Log que descarta todo. Útil en tests y como valor por defecto.</summary>
public sealed class NullAppLog : IAppLog
{
    public static readonly NullAppLog Instance = new();

    private NullAppLog()
    {
    }

    public void LogInfo(string message)
    {
    }

    public void LogWarning(string message, Exception? exception = null)
    {
    }

    public void LogError(string message, Exception? exception = null)
    {
    }
}
