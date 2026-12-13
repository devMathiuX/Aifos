using Aifos.Core.Logging;
using Aifos.Core.Storage;
using Velopack;

namespace Aifos.App;

internal static class Program
{
    /// <summary>
    /// Punto de entrada. Atiende los hooks del instalador, garantiza una sola instancia, arma el log y los servicios
    /// y deja la app en la bandeja. Con --minimized (inicio con Windows) no abre la ventana.
    /// </summary>
    [STAThread]
    private static void Main(string[] args)
    {
        // Tiene que ir primero: el instalador de Velopack llama al exe con argumentos especiales
        // (instalar, actualizar, desinstalar) y en esos casos termina acá.
        VelopackApp.Build()
            .OnBeforeUninstallFastCallback(_ => StartupRegistration.Apply(false))
            .Run();

        using var instance = SingleInstance.TryAcquire();
        if (instance is null)
        {
            return;
        }

        var paths = AppPaths.CreateDefault();
        var log = new FileAppLog(paths.LogsFolder, TimeProvider.System);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => log.LogError("Error no controlado en la interfaz.", e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => log.LogError("Error no controlado.", e.ExceptionObject as Exception);

        ApplicationConfiguration.Initialize();
        var services = AppServices.Create(paths, log);
        var showWindow = !args.Contains(StartupRegistration.MinimizedArgument, StringComparer.OrdinalIgnoreCase);
        using var context = new TrayApplicationContext(services, showWindow);
        instance.ListenForShowRequests(context.RequestShowFromOtherInstance);
        Application.Run(context);
    }
}
