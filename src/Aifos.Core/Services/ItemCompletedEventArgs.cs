using Aifos.Core.State;

namespace Aifos.Core.Services;

/// <summary>Un ítem terminó (bien, con error o sin espacio). Se usa para las notificaciones.</summary>
public sealed class ItemCompletedEventArgs(string itemId, string itemName, ItemStatus status, string? error) : EventArgs
{
    public string ItemId { get; } = itemId;

    public string ItemName { get; } = itemName;

    public ItemStatus Status { get; } = status;

    public string? Error { get; } = error;
}
