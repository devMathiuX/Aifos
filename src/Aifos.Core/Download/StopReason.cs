namespace Aifos.Core.Download;

/// <summary>Por qué se frenó un ítem en curso.</summary>
internal enum StopReason
{
    None,

    /// <summary>Pausa: se conservan los .part para retomar.</summary>
    Pause,

    /// <summary>Cancelación: se borra lo bajado a medias.</summary>
    Cancel,

    /// <summary>La app se cierra: el estado queda como estaba para retomar al abrir.</summary>
    Shutdown,
}
