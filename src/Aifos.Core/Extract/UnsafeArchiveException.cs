namespace Aifos.Core.Extract;

/// <summary>El archivo comprimido tiene una entrada que intenta escribir fuera de la carpeta destino.</summary>
public sealed class UnsafeArchiveException : Exception
{
    public UnsafeArchiveException()
    {
    }

    public UnsafeArchiveException(string message)
        : base(message)
    {
    }

    public UnsafeArchiveException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
