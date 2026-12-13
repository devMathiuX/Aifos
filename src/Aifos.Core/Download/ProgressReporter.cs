namespace Aifos.Core.Download;

/// <summary>
/// Junta bytes descargados, velocidad y fase, y avisa al <see cref="IProgress{T}"/>
/// sin saturarlo: como máximo una vez cada <see cref="MinInterval"/>, salvo que se fuerce.
/// </summary>
internal sealed class ProgressReporter
{
    public static readonly TimeSpan MinInterval = TimeSpan.FromMilliseconds(250);

    private readonly IProgress<DownloadProgress>? _target;
    private readonly TimeProvider _time;
    private readonly SpeedMeter _speed;
    private long _lastReport;
    private bool _hasReported;

    public ProgressReporter(IProgress<DownloadProgress>? target, TimeProvider time)
    {
        _target = target;
        _time = time;
        _speed = new SpeedMeter(time);
    }

    public long? TotalBytes { get; set; }

    public void Report(DownloadPhase phase, long bytesDownloaded, bool force = false)
    {
        _speed.Record(bytesDownloaded);
        if (_target is null)
        {
            return;
        }

        var now = _time.GetTimestamp();
        if (!force && _hasReported && _time.GetElapsedTime(_lastReport, now) < MinInterval)
        {
            return;
        }

        _lastReport = now;
        _hasReported = true;
        _target.Report(new DownloadProgress
        {
            Phase = phase,
            BytesDownloaded = bytesDownloaded,
            TotalBytes = TotalBytes,
            BytesPerSecond = phase == DownloadPhase.Descargando ? _speed.BytesPerSecond : 0,
        });
    }

    public void ResetSpeed() => _speed.Reset();
}
