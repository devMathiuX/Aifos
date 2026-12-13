using Aifos.Core.Manifest;

namespace Aifos.Core.Tests.Support;

/// <summary>Datos de ejemplo reutilizables.</summary>
public static class Samples
{
    public const string Sha = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

    /// <summary>El ejemplo del enunciado, con hashes de 64 caracteres.</summary>
    public const string ValidManifestJson = """
        {
          "schemaVersion": 1,
          "items": [
            {
              "id": "pack-mapas",
              "name": "Pack de mapas",
              "description": "Opcional",
              "version": 3,
              "extract": true,
              "destFolder": "Mapas",
              "extractedSize": 3400000000,
              "parts": [
                { "url": "https://github.com/devMathiuX/Aifos/releases/download/pack-mapas-v3/pack-mapas.7z.001", "size": 1992294400, "sha256": "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef" },
                { "url": "https://github.com/devMathiuX/Aifos/releases/download/pack-mapas-v3/pack-mapas.7z.002", "size": 812345678, "sha256": "ABCDEF0123456789abcdef0123456789abcdef0123456789abcdef0123456789" }
              ]
            }
          ]
        }
        """;

    public static ManifestItem Item(string id = "pack-mapas", string destFolder = "Mapas") => new()
    {
        Id = id,
        Name = "Pack de mapas",
        Version = 3,
        Extract = true,
        DestFolder = destFolder,
        ExtractedSize = 3_400_000_000,
        Parts =
        [
            new ManifestPart { Url = $"https://example.com/{id}.7z.001", Size = 1_992_294_400, Sha256 = Sha },
            new ManifestPart { Url = $"https://example.com/{id}.7z.002", Size = 812_345_678, Sha256 = Sha },
        ],
    };

    public static ManifestDocument Document(params ManifestItem[] items) => new()
    {
        SchemaVersion = 1,
        Items = items,
    };
}
