using Aifos.Core.Manifest;
using Aifos.Core.State;

namespace Aifos.Core.Download;

/// <summary>Resultado final de procesar un ítem.</summary>
public sealed record ItemOutcome(ItemStatus Status, string? Error = null);

/// <summary>Hace todo el trabajo de un ítem: espacio, descarga de partes, verificación y extracción.</summary>
public interface IItemProcessor
{
    /// <summary>
    /// Procesa el ítem y devuelve el estado final (Instalado, Error o SinEspacio).
    /// Avisa cada cambio de estado intermedio por <paramref name="onStatus"/>.
    /// Lanza OperationCanceledException si se cancela.
    /// </summary>
    Task<ItemOutcome> ProcessAsync(ManifestItem item, Action<ItemStatus> onStatus, IProgress<ItemProgress>? progress, CancellationToken cancellationToken);

    /// <summary>Borra lo bajado a medias del ítem (al cancelar).</summary>
    void DeletePartialFiles(ManifestItem item);
}
