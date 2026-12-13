using Aifos.Core.Logging;
using Aifos.Core.Storage;

namespace Aifos.App;

internal static class Program
{
    /// <summary>Punto de entrada: arma los servicios y deja la app en la bandeja.</summary>
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        var services = AppServices.Create(AppPaths.CreateDefault(), NullAppLog.Instance);
        Application.Run(new TrayApplicationContext(services, showWindow: true));
    }
}
