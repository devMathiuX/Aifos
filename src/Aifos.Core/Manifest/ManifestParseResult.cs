namespace Aifos.Core.Manifest;

/// <summary>Resultado de leer un manifest: el documento si es válido, o la lista de errores.</summary>
public sealed class ManifestParseResult
{
    private ManifestParseResult(ManifestDocument? document, IReadOnlyList<string> errors)
    {
        Document = document;
        Errors = errors;
    }

    public ManifestDocument? Document { get; }

    public IReadOnlyList<string> Errors { get; }

    public bool IsValid => Document is not null;

    public static ManifestParseResult Valid(ManifestDocument document) => new(document, []);

    public static ManifestParseResult Invalid(IReadOnlyList<string> errors) => new(null, errors);
}
