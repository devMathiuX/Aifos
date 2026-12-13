using Aifos.Core.Logging;
using Aifos.Core.Tests.Support;

namespace Aifos.Core.Tests.Logging;

public sealed class FileAppLogTests : IDisposable
{
    private readonly TempFolder _temp = new();

    public void Dispose() => _temp.Dispose();

    [Fact]
    public void Escribe_NivelMensajeYExcepcion()
    {
        var log = new FileAppLog(_temp.Paths.LogsFolder, new FixedTimeProvider());

        log.LogInfo("arrancó");
        log.LogError("falló", new InvalidOperationException("detalle"));

        var text = File.ReadAllText(log.CurrentFile);
        Assert.Contains("INFO arrancó", text, StringComparison.Ordinal);
        Assert.Contains("ERROR falló", text, StringComparison.Ordinal);
        Assert.Contains("detalle", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Rota_AlSuperarElTamanioYConservaElMaximoDeArchivos()
    {
        var log = new FileAppLog(_temp.Paths.LogsFolder, new FixedTimeProvider(), maxBytes: 200, maxFiles: 3);

        for (var i = 0; i < 50; i++)
        {
            log.LogInfo($"mensaje número {i} con algo de texto para llenar");
        }

        var files = Directory.GetFiles(_temp.Paths.LogsFolder).Select(Path.GetFileName).Order(StringComparer.Ordinal).ToArray();
        Assert.Equal("aifos.1.log|aifos.2.log|aifos.log", string.Join("|", files));
        Assert.Contains("número 49", File.ReadAllText(log.CurrentFile), StringComparison.Ordinal);
    }

    [Fact]
    public async Task VariosHilos_NoPierdeLineas()
    {
        var log = new FileAppLog(_temp.Paths.LogsFolder, new FixedTimeProvider());

        await Task.WhenAll(Enumerable.Range(0, 8).Select(t => Task.Run(() =>
        {
            for (var i = 0; i < 50; i++)
            {
                log.LogInfo($"hilo {t} línea {i}");
            }
        })));

        Assert.Equal(400, File.ReadAllLines(log.CurrentFile).Length);
    }
}
