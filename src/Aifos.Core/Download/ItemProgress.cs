using Aifos.Core.State;

namespace Aifos.Core.Download;

/// <summary>Progreso de un ítem completo (todas sus partes, o la extracción).</summary>
public sealed record ItemProgress
{
    public required string ItemId { get; init; }

    public required ItemStatus Status { get; init; }

    public long BytesDone { get; init; }

    public long? TotalBytes { get; init; }

    public double BytesPerSecond { get; init; }

    /// <summary>Parte actual (1 = la primera) y cantidad de partes.</summary>
    public int CurrentPart { get; init; }

    public int PartCount { get; init; }

    public double? Percent => TotalBytes is > 0 ? Math.Min(100.0, BytesDone * 100.0 / TotalBytes.Value) : null;

    public TimeSpan? Eta => TotalBytes is > 0 && BytesPerSecond > 0
        ? TimeSpan.FromSeconds(Math.Max(0, TotalBytes.Value - BytesDone) / BytesPerSecond)
        : null;
}
