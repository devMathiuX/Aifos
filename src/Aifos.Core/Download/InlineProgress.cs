namespace Aifos.Core.Download;

/// <summary>
/// IProgress que llama al callback enseguida en el mismo hilo.
/// (Progress&lt;T&gt; lo manda al SynchronizationContext y desordenaría los cambios de estado.)
/// </summary>
internal sealed class InlineProgress<T>(Action<T> callback) : IProgress<T>
{
    public void Report(T value) => callback(value);
}
