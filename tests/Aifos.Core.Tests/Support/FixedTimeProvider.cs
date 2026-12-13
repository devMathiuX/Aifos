namespace Aifos.Core.Tests.Support;

/// <summary>Reloj fijo para tests (evita sumar Microsoft.Extensions.TimeProvider.Testing).</summary>
public sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public static readonly DateTimeOffset Default = new(2026, 12, 13, 10, 0, 0, TimeSpan.Zero);

    public FixedTimeProvider()
        : this(Default)
    {
    }

    public DateTimeOffset Now { get; set; } = now;

    public override DateTimeOffset GetUtcNow() => Now;
}
