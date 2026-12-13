namespace Aifos.Core.State;

/// <summary>Estado local persistente de un ítem (del manifest o link propio).</summary>
public sealed record ItemState
{
    public required string Id { get; init; }

    public ItemStatus Status { get; init; } = ItemStatus.NoDescargado;

    /// <summary>Versión que quedó instalada con éxito, o null si nunca se instaló.</summary>
    public int? InstalledVersion { get; init; }

    /// <summary>Versión que se está bajando o se quiere bajar (para retomar después de cerrar la app).</summary>
    public int? TargetVersion { get; init; }

    /// <summary>Toggle "Auto": si aparece una versión nueva, se baja sola.</summary>
    public bool AutoUpdate { get; init; }

    /// <summary>Último error legible por el usuario, si el estado es Error o SinEspacio.</summary>
    public string? LastError { get; init; }

    public DateTimeOffset UpdatedAt { get; init; }
}
