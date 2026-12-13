namespace Aifos.Core.Download;

/// <summary>Qué está haciendo el descargador en este momento.</summary>
public enum DownloadPhase
{
    Descargando,
    Reintentando,
    Verificando,
}
