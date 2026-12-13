namespace Aifos.Core.State;

/// <summary>Estados posibles de un ítem. Se guardan como texto en el JSON de estado.</summary>
public enum ItemStatus
{
    NoDescargado,
    EnCola,
    Descargando,
    Pausado,
    Verificando,
    Extrayendo,
    Instalado,
    ActualizacionDisponible,
    Error,
    SinEspacio,
}
