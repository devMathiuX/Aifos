namespace Aifos.Core.Download;

/// <summary>Parámetros del descargador. Los valores por defecto son los de la especificación.</summary>
public sealed record PartDownloaderOptions
{
    /// <summary>Esperas antes de cada reintento por error de red: 3 reintentos (5 s, 30 s, 2 min).</summary>
    public IReadOnlyList<TimeSpan> RetryDelays { get; init; } =
        [TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(30), TimeSpan.FromMinutes(2)];

    /// <summary>Tamaño del buffer de lectura/escritura (1 MiB).</summary>
    public int BufferSize { get; init; } = 1024 * 1024;

    /// <summary>Si el servidor no manda ni un byte durante este tiempo, se corta y se reintenta.</summary>
    public TimeSpan StallTimeout { get; init; } = TimeSpan.FromSeconds(60);

    /// <summary>Veces que se baja de nuevo una parte si el SHA-256 no coincide (la especificación pide 1).</summary>
    public int HashMismatchRetries { get; init; } = 1;

    /// <summary>Solo para tests con un servidor local http://. En la app siempre es true.</summary>
    internal bool RequireHttps { get; init; } = true;
}
