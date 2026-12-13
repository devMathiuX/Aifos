namespace Aifos.Core.Extract;

public interface IExtractor
{
    /// <summary>
    /// Extrae los volúmenes (en orden: .001, .002, ...) a <paramref name="destinationFolder"/>.
    /// Primero extrae a una carpeta temporal en el mismo disco y solo al terminar bien
    /// reemplaza el destino. Lanza OperationCanceledException si se cancela (el destino queda intacto).
    /// </summary>
    Task<ExtractResult> ExtractAsync(IReadOnlyList<string> volumePaths, string destinationFolder, IProgress<ExtractProgress>? progress, CancellationToken cancellationToken);
}
