namespace Aifos.Core.Download;

public enum PartDownloadOutcome
{
    /// <summary>Se bajó (o terminó de bajarse) y se verificó.</summary>
    Completada,

    /// <summary>El archivo final ya existía y estaba bien; no se bajó nada.</summary>
    YaExistia,

    /// <summary>El SHA-256 no coincidió tampoco en el reintento.</summary>
    HashIncorrecto,

    /// <summary>No hay lugar en el disco para seguir escribiendo.</summary>
    SinEspacio,

    /// <summary>Error de red o del servidor después de agotar los reintentos, o error definitivo (404, etc.).</summary>
    Fallida,
}

/// <summary>Resultado de bajar una parte. La cancelación no es un resultado: lanza OperationCanceledException.</summary>
public sealed record PartDownloadResult(PartDownloadOutcome Outcome, string? Error = null)
{
    public bool Succeeded => Outcome is PartDownloadOutcome.Completada or PartDownloadOutcome.YaExistia;
}
