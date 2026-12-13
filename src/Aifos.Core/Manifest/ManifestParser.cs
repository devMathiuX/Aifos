using System.Text.Json;
using Aifos.Core.Storage;

namespace Aifos.Core.Manifest;

/// <summary>Convierte el texto JSON en un <see cref="ManifestDocument"/> validado.</summary>
public static class ManifestParser
{
    public static ManifestParseResult Parse(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return ManifestParseResult.Invalid(["El manifest está vacío."]);
        }

        ManifestDocument? document;
        try
        {
            // Algunos editores de Windows guardan el JSON con BOM al principio.
            document = JsonSerializer.Deserialize<ManifestDocument>(json.TrimStart('\uFEFF'), AifosJson.Options);
        }
        catch (JsonException ex)
        {
            return ManifestParseResult.Invalid([$"JSON inválido: {ex.Message}"]);
        }

        if (document is null)
        {
            return ManifestParseResult.Invalid(["El manifest es 'null'."]);
        }

        var errors = ManifestValidator.Validate(document);
        return errors.Count == 0 ? ManifestParseResult.Valid(document) : ManifestParseResult.Invalid(errors);
    }
}
