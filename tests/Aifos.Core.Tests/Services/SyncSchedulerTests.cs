using Aifos.Core.Download;
using Aifos.Core.Services;
using Aifos.Core.Tests.Support;

namespace Aifos.Core.Tests.Services;

public class SyncSchedulerTests
{
    [Fact]
    public async Task Chequea_CadaIntervaloLeyendoLaConfiguracionEnCadaVuelta()
    {
        var delays = new List<TimeSpan>();
        var checks = 0;
        var hours = 6;
        var delayer = new LambdaDelayer((delay, ct) =>
        {
            delays.Add(delay);
            hours = 12;
            return delays.Count > 3 ? Task.Delay(Timeout.Infinite, ct) : Task.CompletedTask;
        });

        var scheduler = new SyncScheduler(_ => { checks++; return Task.CompletedTask; }, () => TimeSpan.FromHours(hours), delayer, new RecordingLog());
        scheduler.Start();
        await Eventually.TrueAsync(() => delays.Count == 4, "cuatro esperas");
        await scheduler.DisposeAsync();

        Assert.Equal(3, checks);
        Assert.Equal(TimeSpan.FromHours(6), delays[0]);
        Assert.Equal(TimeSpan.FromHours(12), delays[1]);
    }

    [Fact]
    public async Task UnChequeoQueFalla_NoFrenaLosSiguientes()
    {
        var checks = 0;
        var log = new RecordingLog();
        var delayer = new LambdaDelayer((_, ct) => checks >= 3 ? Task.Delay(Timeout.Infinite, ct) : Task.CompletedTask);

        var scheduler = new SyncScheduler(_ => { checks++; throw new HttpRequestException("sin red"); }, () => TimeSpan.FromHours(1), delayer, log);
        scheduler.Start();
        await Eventually.TrueAsync(() => checks == 3, "tres chequeos");
        await scheduler.DisposeAsync();

        Assert.Equal(3, log.Errors.Count);
    }

    private sealed class LambdaDelayer(Func<TimeSpan, CancellationToken, Task> delay) : IDelayer
    {
        public Task DelayAsync(TimeSpan delayTime, CancellationToken cancellationToken) => delay(delayTime, cancellationToken);
    }
}
