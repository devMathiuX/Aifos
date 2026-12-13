namespace Aifos.App;

/// <summary>
/// Instancia única por usuario con un Mutex con nombre. Si ya hay una abierta,
/// la segunda le avisa con un EventWaitHandle para que traiga su ventana al frente, y se cierra.
/// </summary>
internal sealed class SingleInstance : IDisposable
{
    private const string MutexName = @"Local\Aifos-InstanciaUnica";
    private const string ShowEventName = @"Local\Aifos-MostrarVentana";

    private readonly Mutex _mutex;
    private readonly EventWaitHandle _showEvent;
    private RegisteredWaitHandle? _registration;

    private SingleInstance(Mutex mutex, EventWaitHandle showEvent)
    {
        _mutex = mutex;
        _showEvent = showEvent;
    }

    /// <summary>
    /// Devuelve la instancia si esta es la primera. Si ya había otra, le pide que se muestre y devuelve null.
    /// </summary>
    public static SingleInstance? TryAcquire()
    {
        var mutex = new Mutex(initiallyOwned: true, MutexName, out var createdNew);
        var showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
        if (createdNew)
        {
            return new SingleInstance(mutex, showEvent);
        }

        showEvent.Set();
        showEvent.Dispose();
        mutex.Dispose();
        return null;
    }

    /// <summary>Ejecuta <paramref name="onShowRequested"/> cada vez que otra instancia pide mostrarse (desde otro hilo).</summary>
    public void ListenForShowRequests(Action onShowRequested)
    {
        _registration = ThreadPool.RegisterWaitForSingleObject(_showEvent, (_, _) => onShowRequested(), null, Timeout.Infinite, executeOnlyOnce: false);
    }

    public void Dispose()
    {
        _registration?.Unregister(null);
        _showEvent.Dispose();
        _mutex.ReleaseMutex();
        _mutex.Dispose();
    }
}
