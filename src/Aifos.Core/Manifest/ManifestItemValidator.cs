using Aifos.Core.Storage;

namespace Aifos.Core.Manifest;

/// <summary>Valida un ítem suelto. Los mensajes están en español porque se muestran en logs y UI.</summary>
public static class ManifestItemValidator
{
    public static IReadOnlyList<string> Validate(ManifestItem item, ItemOrigin origin)
    {
        ArgumentNullException.ThrowIfNull(item);
        var errors = new List<string>();
        var label = string.IsNullOrWhiteSpace(item.Id) ? "(sin id)" : item.Id;

        ValidateId(item.Id, origin, label, errors);

        if (string.IsNullOrWhiteSpace(item.Name))
        {
            errors.Add($"Ítem '{label}': 'name' no puede estar vacío.");
        }

        if (item.Version < 1)
        {
            errors.Add($"Ítem '{label}': 'version' tiene que ser un entero mayor o igual a 1.");
        }

        var destProblem = RelativePathRules.GetProblem(item.DestFolder);
        if (destProblem is not null)
        {
            errors.Add($"Ítem '{label}': 'destFolder' {destProblem}.");
        }

        ValidateExtractedSize(item, origin, label, errors);
        ValidateParts(item, origin, label, errors);
        return errors;
    }

    private static void ValidateId(string id, ItemOrigin origin, string label, List<string> errors)
    {
        if (!ManifestRules.IsValidId(id))
        {
            errors.Add($"Ítem '{label}': 'id' tiene que tener entre 1 y {ManifestRules.MaxIdLength} caracteres: minúsculas, números, '-' o '_', empezando por letra o número.");
            return;
        }

        var hasUserPrefix = id.StartsWith(ManifestRules.UserLinkIdPrefix, StringComparison.Ordinal);
        if (origin == ItemOrigin.Manifest && hasUserPrefix)
        {
            errors.Add($"Ítem '{label}': el prefijo '{ManifestRules.UserLinkIdPrefix}' está reservado para los links propios.");
        }
        else if (origin == ItemOrigin.UserLink && !hasUserPrefix)
        {
            errors.Add($"Ítem '{label}': los links propios tienen que empezar con '{ManifestRules.UserLinkIdPrefix}'.");
        }
    }

    private static void ValidateExtractedSize(ManifestItem item, ItemOrigin origin, string label, List<string> errors)
    {
        if (item.ExtractedSize is < 0)
        {
            errors.Add($"Ítem '{label}': 'extractedSize' no puede ser negativo.");
        }
        else if (item.Extract && origin == ItemOrigin.Manifest && item.ExtractedSize is null or 0)
        {
            errors.Add($"Ítem '{label}': 'extractedSize' es obligatorio (mayor a 0) cuando 'extract' es true.");
        }
    }

    private static void ValidateParts(ManifestItem item, ItemOrigin origin, string label, List<string> errors)
    {
        if (item.Parts.Count == 0)
        {
            errors.Add($"Ítem '{label}': 'parts' tiene que tener al menos una parte.");
            return;
        }

        if (origin == ItemOrigin.UserLink && item.Parts.Count != 1)
        {
            errors.Add($"Ítem '{label}': un link propio tiene exactamente una parte.");
        }

        if (item.Parts.Count > 1 && !item.Extract)
        {
            errors.Add($"Ítem '{label}': un ítem con varios volúmenes tiene que tener 'extract': true.");
        }

        var seenUrls = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < item.Parts.Count; i++)
        {
            var part = item.Parts[i];
            var partLabel = $"Ítem '{label}', parte {i + 1}";
            ValidatePart(part, origin, partLabel, errors);
            if (!seenUrls.Add(part.Url))
            {
                errors.Add($"{partLabel}: la URL está repetida.");
            }
        }
    }

    private static void ValidatePart(ManifestPart part, ItemOrigin origin, string partLabel, List<string> errors)
    {
        if (!ManifestRules.IsValidHttpsUrl(part.Url))
        {
            errors.Add($"{partLabel}: 'url' tiene que ser una URL absoluta https:// (sin usuario ni contraseña).");
        }

        if (part.Size is not null && (part.Size <= 0 || part.Size >= ManifestRules.MaxPartSizeExclusive))
        {
            errors.Add($"{partLabel}: 'size' tiene que ser mayor a 0 y menor a 2 GiB ({ManifestRules.MaxPartSizeExclusive} bytes).");
        }
        else if (part.Size is null && origin == ItemOrigin.Manifest)
        {
            errors.Add($"{partLabel}: 'size' es obligatorio.");
        }

        if (part.Sha256 is not null && !ManifestRules.IsValidSha256(part.Sha256))
        {
            errors.Add($"{partLabel}: 'sha256' tiene que tener 64 caracteres hexadecimales.");
        }
        else if (part.Sha256 is null && origin == ItemOrigin.Manifest)
        {
            errors.Add($"{partLabel}: 'sha256' es obligatorio.");
        }
    }
}
