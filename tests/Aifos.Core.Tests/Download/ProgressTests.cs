using Aifos.Core.Download;
using Aifos.Core.Tests.Support;

namespace Aifos.Core.Tests.Download;

public class ProgressTests
{
    [Fact]
    public void DownloadProgress_CalculaPorcentajeYEta()
    {
        var progress = new DownloadProgress
        {
            Phase = DownloadPhase.Descargando,
            BytesDownloaded = 250,
            TotalBytes = 1000,
            BytesPerSecond = 50,
        };

        Assert.Equal(25.0, progress.Percent);
        Assert.Equal(TimeSpan.FromSeconds(15), progress.Eta);
    }

    [Fact]
    public void DownloadProgress_SinTotalNiVelocidad_SinPorcentajeNiEta()
    {
        var progress = new DownloadProgress { Phase = DownloadPhase.Descargando, BytesDownloaded = 10 };

        Assert.Null(progress.Percent);
        Assert.Null(progress.Eta);
    }

    [Fact]
    public void SpeedMeter_CalculaBytesPorSegundoEnLaVentana()
    {
        var time = new ManualTimeProvider();
        var meter = new SpeedMeter(time, TimeSpan.FromSeconds(5));

        meter.Record(0);
        time.Advance(TimeSpan.FromSeconds(1));
        meter.Record(1_000);
        time.Advance(TimeSpan.FromSeconds(1));
        meter.Record(3_000);

        Assert.Equal(1_500, meter.BytesPerSecond, precision: 3);
    }

    [Fact]
    public void SpeedMeter_DescartaMuestrasViejas()
    {
        var time = new ManualTimeProvider();
        var meter = new SpeedMeter(time, TimeSpan.FromSeconds(2));

        meter.Record(0);
        time.Advance(TimeSpan.FromSeconds(10));
        meter.Record(100_000);
        time.Advance(TimeSpan.FromSeconds(1));
        meter.Record(100_500);
        time.Advance(TimeSpan.FromSeconds(1));
        meter.Record(101_000);

        Assert.Equal(500, meter.BytesPerSecond, precision: 3);
    }

    [Fact]
    public void SpeedMeter_SinMuestrasSuficientes_Cero()
    {
        var meter = new SpeedMeter(new ManualTimeProvider());
        meter.Record(1000);

        Assert.Equal(0, meter.BytesPerSecond);
    }
}
