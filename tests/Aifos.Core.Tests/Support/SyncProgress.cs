using Aifos.Core.Download;

namespace Aifos.Core.Tests.Support;

/// <summary>IProgress que llama al callback en el mismo hilo (Progress&lt;T&gt; usaría el SynchronizationContext).</summary>
public sealed class SyncProgress(Action<DownloadProgress> callback) : IProgress<DownloadProgress>
{
    public void Report(DownloadProgress value) => callback(value);
}

/// <summary>Versión genérica de <see cref="SyncProgress"/>.</summary>
public sealed class CallbackProgress<T>(Action<T> callback) : IProgress<T>
{
    public void Report(T value) => callback(value);
}
