namespace Aifos.Core.Extract;

/// <summary>Progreso de una extracción.</summary>
public sealed record ExtractProgress(long BytesExtracted, long TotalBytes, string? CurrentEntry)
{
    public double? Percent => TotalBytes > 0 ? Math.Min(100.0, BytesExtracted * 100.0 / TotalBytes) : null;
}
