namespace Aifos.Core.Manifest;

/// <summary>
/// Resultado de buscar el manifest. <see cref="Document"/> puede venir del servidor o de la caché;
/// si vino de la caché, <see cref="Errors"/> explica por qué falló el remoto.
/// </summary>
public sealed record ManifestLoadResult
{
    public ManifestDocument? Document { get; init; }

    public bool FromCache { get; init; }

    public IReadOnlyList<string> Errors { get; init; } = [];

    public bool RemoteSucceeded => !FromCache && Document is not null;
}
