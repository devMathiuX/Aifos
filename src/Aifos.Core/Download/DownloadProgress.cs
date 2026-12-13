namespace Aifos.Core.Download;

/// <summary>Foto del progreso de una parte. Se reporta como máximo unas 4 veces por segundo.</summary>
public sealed record DownloadProgress
{
    public required DownloadPhase Phase { get; init; }

    /// <summary>Bytes que ya están en disco (incluye lo que había de una sesión anterior).</summary>
    public required long BytesDownloaded { get; init; }

    /// <summary>Tamaño total, si se conoce (por el manifest o por el servidor).</summary>
    public long? TotalBytes { get; init; }

    /// <summary>Velocidad media de los últimos segundos, en bytes por segundo.</summary>
    public double BytesPerSecond { get; init; }

    /// <summary>Porcentaje 0-100, o null si no se conoce el total.</summary>
    public double? Percent => TotalBytes is > 0 ? Math.Min(100.0, BytesDownloaded * 100.0 / TotalBytes.Value) : null;

    /// <summary>Tiempo restante estimado, o null si no se puede calcular.</summary>
    public TimeSpan? Eta
    {
        get
        {
            if (TotalBytes is not > 0 || BytesPerSecond <= 0)
            {
                return null;
            }

            var remaining = Math.Max(0, TotalBytes.Value - BytesDownloaded);
            return TimeSpan.FromSeconds(remaining / BytesPerSecond);
        }
    }
}
