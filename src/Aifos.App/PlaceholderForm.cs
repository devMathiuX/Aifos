using Aifos.Core.Logging;
using Aifos.Core.State;
using Aifos.Core.Storage;

namespace Aifos.App;

/// <summary>
/// Ventana provisoria de la fase 1: muestra dónde guarda Aifos sus datos
/// y cuántos ítems hay en el manifest en caché. Se reemplaza en la fase 5.
/// </summary>
internal sealed class PlaceholderForm : Form
{
    public PlaceholderForm()
    {
        Text = "Aifos (fase 1)";
        Width = 560;
        Height = 220;
        StartPosition = FormStartPosition.CenterScreen;

        var paths = AppPaths.CreateDefault();
        paths.EnsureRootExists();
        var settings = new SettingsStore(paths, NullAppLog.Instance, TimeProvider.System).Load();

        Controls.Add(new Label
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(16),
            Text = "Aifos está en construcción (fase 1 de 8).\r\n\r\n"
                + $"Carpeta de datos: {paths.Root}\r\n"
                + $"URL del manifest: {settings.ManifestUrl}\r\n"
                + $"Chequeo cada {settings.CheckIntervalHours} h, concurrencia {settings.Concurrency}.",
        });
    }
}
