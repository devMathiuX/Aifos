namespace Aifos.Core.Tests.Support;

/// <summary>Reloj que avanza solo cuando el test lo pide (también el reloj de alta resolución).</summary>
public sealed class ManualTimeProvider : TimeProvider
{
    private DateTimeOffset _now = FixedTimeProvider.Default;
    private long _ticks;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override DateTimeOffset GetUtcNow() => _now;

    public override long GetTimestamp() => _ticks;

    public void Advance(TimeSpan by)
    {
        _now += by;
        _ticks += by.Ticks;
    }
}
