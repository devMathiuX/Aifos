using Aifos.Core.Download;

namespace Aifos.Core.Tests.Support;

/// <summary>No espera: solo anota cuánto se habría esperado.</summary>
public sealed class RecordingDelayer : IDelayer
{
    public List<TimeSpan> Delays { get; } = [];

    public Task DelayAsync(TimeSpan delay, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Delays.Add(delay);
        return Task.CompletedTask;
    }
}
