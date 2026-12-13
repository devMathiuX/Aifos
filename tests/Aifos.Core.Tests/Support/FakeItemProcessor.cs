using System.Collections.Concurrent;
using Aifos.Core.Download;
using Aifos.Core.Manifest;
using Aifos.Core.State;

namespace Aifos.Core.Tests.Support;

/// <summary>Procesador controlado por el test: cada ítem espera hasta que el test lo termina.</summary>
public sealed class FakeItemProcessor : IItemProcessor
{
    private readonly ConcurrentDictionary<string, TaskCompletionSource<ItemOutcome>> _pending = new();

    public ConcurrentQueue<string> Started { get; } = new();

    public ConcurrentQueue<string> PartialDeleted { get; } = new();

    public async Task<ItemOutcome> ProcessAsync(ManifestItem item, Action<ItemStatus> onStatus, IProgress<ItemProgress>? progress, CancellationToken cancellationToken)
    {
        var tcs = _pending.GetOrAdd(item.Id, _ => new TaskCompletionSource<ItemOutcome>(TaskCreationOptions.RunContinuationsAsynchronously));
        Started.Enqueue(item.Id);
        onStatus(ItemStatus.Descargando);
        var outcome = await tcs.Task.WaitAsync(cancellationToken);
        _pending.TryRemove(item.Id, out _);
        return outcome;
    }

    public void DeletePartialFiles(ManifestItem item) => PartialDeleted.Enqueue(item.Id);

    public void Complete(string id, ItemOutcome outcome) =>
        _pending.GetOrAdd(id, _ => new TaskCompletionSource<ItemOutcome>(TaskCreationOptions.RunContinuationsAsynchronously)).TrySetResult(outcome);
}
