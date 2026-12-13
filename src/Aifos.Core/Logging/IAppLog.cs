namespace Aifos.Core.Logging;

/// <summary>
/// Log mínimo que usa Core. La implementación con archivos rotativos llega en la fase 6.
/// </summary>
public interface IAppLog
{
    void LogInfo(string message);

    void LogWarning(string message, Exception? exception = null);

    void LogError(string message, Exception? exception = null);
}
