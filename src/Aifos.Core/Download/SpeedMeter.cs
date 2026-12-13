namespace Aifos.Core.Download;

/// <summary>
/// Calcula la velocidad con una ventana deslizante (por defecto 5 s),
/// así un pico o un bache cortos no hacen saltar el ETA.
/// </summary>
public sealed class SpeedMeter
{
    private readonly TimeProvider _time;
    private readonly TimeSpan _window;
    private readonly Queue<(long Timestamp, long Bytes)> _samples = new();

    public SpeedMeter(TimeProvider time, TimeSpan? window = null)
    {
        ArgumentNullException.ThrowIfNull(time);
        _time = time;
        _window = window ?? TimeSpan.FromSeconds(5);
    }

    /// <summary>Registra el total acumulado de bytes en este instante.</summary>
    public void Record(long totalBytes)
    {
        var now = _time.GetTimestamp();
        _samples.Enqueue((now, totalBytes));
        while (_samples.Count > 2 && _time.GetElapsedTime(_samples.Peek().Timestamp, now) > _window)
        {
            _samples.Dequeue();
        }
    }

    /// <summary>Bytes por segundo entre la muestra más vieja y la más nueva de la ventana.</summary>
    public double BytesPerSecond
    {
        get
        {
            if (_samples.Count < 2)
            {
                return 0;
            }

            var first = _samples.Peek();
            var last = _samples.Last();
            var seconds = _time.GetElapsedTime(first.Timestamp, last.Timestamp).TotalSeconds;
            return seconds > 0 ? Math.Max(0, last.Bytes - first.Bytes) / seconds : 0;
        }
    }

    /// <summary>Olvida las muestras (por ejemplo, después de una pausa o reintento).</summary>
    public void Reset() => _samples.Clear();
}
