namespace Aifos.App;

internal static class Program
{
    /// <summary>
    /// Punto de entrada. En la fase 1 solo abre una ventana de prueba;
    /// la bandeja, la lista de ítems y la configuración llegan en la fase 5.
    /// </summary>
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new PlaceholderForm());
    }
}
