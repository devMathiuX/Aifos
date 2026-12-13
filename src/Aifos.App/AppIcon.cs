namespace Aifos.App;

/// <summary>Ícono de la app (la gema rosa), embebido como recurso con tamaños de 16 a 256 px.</summary>
internal static class AppIcon
{
    private const string ResourceName = "Aifos.App.aifos.ico";

    private static readonly Lazy<Icon> Window = new(() => Load(null));
    private static readonly Lazy<Icon> Small = new(() => Load(SystemInformation.SmallIconSize));

    /// <summary>Ícono para ventanas (Windows elige el tamaño que necesita).</summary>
    public static Icon Get() => Window.Value;

    /// <summary>Ícono chico para la bandeja del sistema.</summary>
    public static Icon GetSmall() => Small.Value;

    private static Icon Load(Size? size)
    {
        using var stream = typeof(AppIcon).Assembly.GetManifestResourceStream(ResourceName);
        if (stream is null)
        {
            return SystemIcons.Application;
        }

        return size is Size s ? new Icon(stream, s) : new Icon(stream);
    }
}
