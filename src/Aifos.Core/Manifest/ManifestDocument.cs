namespace Aifos.Core.Manifest;

/// <summary>Raíz del manifest.json remoto.</summary>
public sealed record ManifestDocument
{
    public const int CurrentSchemaVersion = 1;

    public required int SchemaVersion { get; init; }

    public required IReadOnlyList<ManifestItem> Items { get; init; }
}
