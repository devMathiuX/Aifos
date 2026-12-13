using Aifos.Core.Manifest;
using Aifos.Core.State;

namespace Aifos.Core.Services;

/// <summary>Lo que la UI muestra de un ítem: su definición, su estado local y de dónde viene.</summary>
public sealed record ItemView(ManifestItem Item, ItemState State, bool IsUserLink)
{
    /// <summary>
    /// Estado para mostrar. "Actualización disponible" se calcula comparando versiones
    /// (no se guarda), así nunca queda desactualizado respecto del manifest.
    /// </summary>
    public ItemStatus DisplayStatus => State.Status switch
    {
        ItemStatus.Instalado when State.InstalledVersion < Item.Version => ItemStatus.ActualizacionDisponible,
        ItemStatus.ActualizacionDisponible when State.InstalledVersion >= Item.Version => ItemStatus.Instalado,
        _ => State.Status,
    };

    public bool HasUpdate => State.InstalledVersion is int installed && installed < Item.Version;
}
