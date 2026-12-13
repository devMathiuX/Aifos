using Aifos.Core.State;

namespace Aifos.Core.Services;

/// <summary>
/// Decide qué ítems con "Auto" activado hay que encolar: los que tienen en el manifest
/// una versión mayor que la instalada (o que nunca se instalaron).
/// No toca los que están en curso, en cola o pausados por el usuario.
/// Los que quedaron en Error o SinEspacio se reintentan en el siguiente chequeo.
/// </summary>
public static class UpdatePlanner
{
    public static IReadOnlyList<ItemView> ItemsToAutoDownload(IEnumerable<ItemView> views, Func<string, bool> isActive)
    {
        ArgumentNullException.ThrowIfNull(views);
        ArgumentNullException.ThrowIfNull(isActive);
        return [.. views.Where(v => ShouldAutoDownload(v) && !isActive(v.Item.Id))];
    }

    public static bool ShouldAutoDownload(ItemView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        if (!view.State.AutoUpdate || view.State.Status == ItemStatus.Pausado)
        {
            return false;
        }

        return view.Item.Version > (view.State.InstalledVersion ?? 0);
    }
}
