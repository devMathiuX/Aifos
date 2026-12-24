using System.Runtime.InteropServices;

namespace Aifos.App;

/// <summary>
/// Pinta la barra de título de la ventana con los colores del tema (Windows 11).
/// En versiones anteriores de Windows la llamada no hace nada.
/// </summary>
internal static class WindowChrome
{
    private const int DwmwaBorderColor = 34;
    private const int DwmwaCaptionColor = 35;
    private const int DwmwaTextColor = 36;
    private const uint DwmwaColorDefault = 0xFFFFFFFF;

    /// <summary>Aplica los colores ahora o, si la ventana todavía no tiene handle, cuando lo tenga.</summary>
    public static void Apply(Form form)
    {
        if (form.IsHandleCreated)
        {
            ApplyNow(form);
            return;
        }

        void OnCreated(object? sender, EventArgs e)
        {
            form.HandleCreated -= OnCreated;
            ApplyNow(form);
        }

        form.HandleCreated += OnCreated;
    }

    private static void ApplyNow(Form form)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000))
        {
            return;
        }

        var pink = Theme.IsPink;
        Set(form.Handle, DwmwaCaptionColor, pink ? ToColorRef(Theme.Window) : DwmwaColorDefault);
        Set(form.Handle, DwmwaTextColor, pink ? ToColorRef(Theme.Text) : DwmwaColorDefault);
        Set(form.Handle, DwmwaBorderColor, pink ? ToColorRef(Theme.Border) : DwmwaColorDefault);
    }

    private static uint ToColorRef(Color color) => (uint)(color.R | (color.G << 8) | (color.B << 16));

    private static void Set(IntPtr hwnd, int attribute, uint value)
    {
        // Si falla (por ejemplo sin composición de escritorio) se queda con los colores de Windows.
        _ = NativeMethods.DwmSetWindowAttribute(hwnd, attribute, ref value, sizeof(uint));
    }

    private static class NativeMethods
    {
        [DllImport("dwmapi.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref uint value, int size);
    }
}
