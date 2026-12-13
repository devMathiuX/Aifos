using Aifos.Core.Logging;
using Velopack;

namespace Aifos.App;

/// <summary>
/// Auto-update de la app con Velopack. Las versiones se publican en el release fijo "app"
/// del repo (separado de los releases de contenido) y se leen de <see cref="FeedUrl"/>.
/// Solo funciona si la app se instaló con el instalador; corriendo un Aifos.exe suelto no hace nada.
/// La actualización se baja en segundo plano y se aplica al reiniciar Aifos.
/// </summary>
internal sealed class AppUpdater
{
    public const string FeedUrl = "https://github.com/devMathiuX/Aifos/releases/download/app";

    private readonly UpdateManager _manager;
    private readonly IAppLog _log;
    private int _checking;

    public AppUpdater(IAppLog log)
    {
        _log = log;
        _manager = new UpdateManager(FeedUrl);
    }

    /// <summary>Versión nueva ya descargada, lista para aplicar al reiniciar.</summary>
    public VelopackAsset? PendingUpdate { get; private set; }

    public bool IsInstalled => _manager.IsInstalled;

    /// <summary>
    /// Busca una versión nueva de Aifos y, si hay, la baja. Devuelve true si quedó una lista para aplicar.
    /// Los errores se loguean y no se propagan: no tener internet no es un problema.
    /// </summary>
    public async Task<bool> CheckAndDownloadAsync(CancellationToken cancellationToken)
    {
        if (!_manager.IsInstalled || Interlocked.Exchange(ref _checking, 1) == 1)
        {
            return false;
        }

        try
        {
            if (PendingUpdate is not null)
            {
                return true;
            }

            var update = await _manager.CheckForUpdatesAsync().ConfigureAwait(false);
            if (update is null)
            {
                return false;
            }

            await _manager.DownloadUpdatesAsync(update, null, cancellationToken).ConfigureAwait(false);
            PendingUpdate = update.TargetFullRelease;
            _log.LogInfo($"Nueva versión de Aifos descargada: {PendingUpdate.Version}.");
            return true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return false;
        }
#pragma warning disable CA1031 // Un fallo al buscar actualizaciones de la app nunca debe afectar las descargas.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            _log.LogWarning("No se pudo buscar una versión nueva de Aifos.", ex);
            return false;
        }
        finally
        {
            Volatile.Write(ref _checking, 0);
        }
    }

    /// <summary>Cierra Aifos, instala la versión descargada y la vuelve a abrir.</summary>
    public void ApplyAndRestart()
    {
        if (PendingUpdate is not null)
        {
            _manager.ApplyUpdatesAndRestart(PendingUpdate);
        }
    }
}
