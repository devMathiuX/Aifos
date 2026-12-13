namespace Aifos.Core.Extract;

public enum ExtractOutcome
{
    Extraido,

    /// <summary>El archivo tiene entradas que escribirían fuera de la carpeta destino (Zip Slip). No se escribió nada.</summary>
    Inseguro,

    /// <summary>Se llenó el disco durante la extracción.</summary>
    SinEspacio,

    /// <summary>Archivo corrupto, con contraseña, formato no soportado, etc.</summary>
    Fallido,
}

/// <summary>Resultado de extraer. La cancelación lanza OperationCanceledException.</summary>
public sealed record ExtractResult(ExtractOutcome Outcome, string? Error = null)
{
    public bool Succeeded => Outcome == ExtractOutcome.Extraido;
}
