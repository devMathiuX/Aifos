namespace Aifos.Core.Download;

/// <summary>Espera entre reintentos. Es una interfaz para que los tests no esperen de verdad.</summary>
public interface IDelayer
{
    Task DelayAsync(TimeSpan delay, CancellationToken cancellationToken);
}

/// <summary>Espera real con <see cref="Task.Delay(TimeSpan, CancellationToken)"/>.</summary>
public sealed class TaskDelayer : IDelayer
{
    public static readonly TaskDelayer Instance = new();

    public Task DelayAsync(TimeSpan delay, CancellationToken cancellationToken) => Task.Delay(delay, cancellationToken);
}
