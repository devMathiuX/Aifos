using Aifos.Core.Download;
using Aifos.Core.Logging;

namespace Aifos.Core.Services;

/// <summary>
/// Busca actualizaciones cada N horas (leídas de la configuración en cada vuelta,
/// así un cambio de intervalo se aplica sin reiniciar la app).
/// El chequeo al arrancar lo hace la UI; este ciclo empieza esperando el primer intervalo.
/// </summary>
public sealed class SyncScheduler : IAsyncDisposable
{
    private readonly Func<CancellationToken, Task> _check;
    private readonly Func<TimeSpan> _interval;
    private readonly IDelayer _delayer;
    private readonly IAppLog _log;
    private readonly CancellationTokenSource _stop = new();
    private Task _loop = Task.CompletedTask;

    public SyncScheduler(Func<CancellationToken, Task> check, Func<TimeSpan> interval, IDelayer delayer, IAppLog log)
    {
        ArgumentNullException.ThrowIfNull(check);
        ArgumentNullException.ThrowIfNull(interval);
        ArgumentNullException.ThrowIfNull(delayer);
        ArgumentNullException.ThrowIfNull(log);
        _check = check;
        _interval = interval;
        _delayer = delayer;
        _log = log;
    }

    public void Start()
    {
        _loop = Task.Run(() => RunAsync(_stop.Token));
    }

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync().ConfigureAwait(false);
        try
        {
            await _loop.ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Esperado al cerrar.
        }

        _stop.Dispose();
    }

    private async Task RunAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            await _delayer.DelayAsync(_interval(), token).ConfigureAwait(false);
            try
            {
                await _check(token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                throw;
            }
#pragma warning disable CA1031 // Un chequeo fallido no puede frenar los siguientes.
            catch (Exception ex)
#pragma warning restore CA1031
            {
                _log.LogError("Falló la búsqueda periódica de actualizaciones.", ex);
            }
        }
    }
}
