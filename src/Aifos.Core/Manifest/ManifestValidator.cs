using Aifos.Core.Storage;

namespace Aifos.Core.Manifest;

/// <summary>
/// Valida el manifest completo. Si hay un solo error, el manifest entero se considera inválido
/// (y se sigue usando el último válido en caché).
/// </summary>
public static class ManifestValidator
{
    public static IReadOnlyList<string> Validate(ManifestDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var errors = new List<string>();

        if (document.SchemaVersion != ManifestDocument.CurrentSchemaVersion)
        {
            errors.Add($"'schemaVersion' es {document.SchemaVersion}; esta versión de Aifos solo entiende {ManifestDocument.CurrentSchemaVersion}.");
            return errors;
        }

        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var destFolders = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var item in document.Items)
        {
            errors.AddRange(ManifestItemValidator.Validate(item, ItemOrigin.Manifest));

            if (!string.IsNullOrEmpty(item.Id) && !ids.Add(item.Id))
            {
                errors.Add($"Ítem '{item.Id}': el 'id' está repetido.");
            }

            if (RelativePathRules.IsSafe(item.DestFolder))
            {
                var key = RelativePathRules.NormalizeForComparison(item.DestFolder);
                if (!destFolders.TryAdd(key, item.Id))
                {
                    errors.Add($"Ítem '{item.Id}': 'destFolder' es la misma carpeta que usa '{destFolders[key]}'.");
                }
            }
        }

        return errors;
    }
}
