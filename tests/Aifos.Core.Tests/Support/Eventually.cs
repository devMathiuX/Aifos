namespace Aifos.Core.Tests.Support;

/// <summary>Espera (con tope) a que se cumpla una condición que depende de tareas en segundo plano.</summary>
public static class Eventually
{
    public static async Task TrueAsync(Func<bool> condition, string because, int timeoutMs = 5000)
    {
        var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
        while (!condition())
        {
            if (DateTime.UtcNow > deadline)
            {
                Assert.Fail($"No se cumplió a tiempo: {because}");
            }

            await Task.Delay(10);
        }
    }
}
