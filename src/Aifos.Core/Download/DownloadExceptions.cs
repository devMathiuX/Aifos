namespace Aifos.Core.Download;

/// <summary>Error que vale la pena reintentar (corte de red, 5xx, servidor colgado).</summary>
public sealed class TransientDownloadException : Exception
{
    public TransientDownloadException()
    {
    }

    public TransientDownloadException(string message)
        : base(message)
    {
    }

    public TransientDownloadException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

/// <summary>Error que no se arregla reintentando (404, URL inválida, error de disco).</summary>
public sealed class PermanentDownloadException : Exception
{
    public PermanentDownloadException()
    {
    }

    public PermanentDownloadException(string message)
        : base(message)
    {
    }

    public PermanentDownloadException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

/// <summary>El disco se llenó mientras se escribía la parte.</summary>
public sealed class DiskFullException : Exception
{
    public DiskFullException()
    {
    }

    public DiskFullException(string message)
        : base(message)
    {
    }

    public DiskFullException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>
    /// Reconoce "disco lleno" en Windows (ERROR_DISK_FULL 0x70, ERROR_HANDLE_DISK_FULL 0x27)
    /// y en Linux/macOS (ENOSPC = 28).
    /// </summary>
    public static bool IsDiskFull(IOException exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        var hr = exception.HResult;
        var win32Code = hr & 0xFFFF;
        var isWin32 = (hr & 0xFFFF0000) == 0x80070000;
        return (isWin32 && win32Code is 0x70 or 0x27) || hr == 28;
    }
}
