using Aifos.Core.Manifest;

namespace Aifos.Core.Download;

/// <summary>Un ítem en curso dentro de <see cref="DownloadQueue"/>, con su cancelación y el motivo.</summary>
internal sealed class RunningItem(ManifestItem item) : IDisposable
{
    private readonly CancellationTokenSource _cts = new();

    public ManifestItem Item { get; } = item;

    public Task Task { get; set; } = Task.CompletedTask;

    public StopReason Reason { get; private set; }

    public CancellationToken Token => _cts.Token;

    public void Stop(StopReason reason)
    {
        if (Reason == StopReason.None)
        {
            Reason = reason;
        }

        _cts.Cancel();
    }

    public void Dispose() => _cts.Dispose();
}
