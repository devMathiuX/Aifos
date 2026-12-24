namespace Aifos.App;

/// <summary>Piezas del menú de la bandeja que comparten la app y las capturas.</summary>
internal static class TrayMenu
{
    public const string OpenGlyph = "♡";
    public const string CheckGlyph = "⟳";
    public const string PauseGlyph = "‖";
    public const string ResumeGlyph = "▶";
    public const string UpdateGlyph = "✦";
    public const string ExitGlyph = "✕";

    /// <summary>Encabezado con la gema y el nombre de la app (no hace nada al tocarlo).</summary>
    public static ToolStripItem[] Header() =>
    [
        new ToolStripLabel("Aifos ✿", AppIcon.GetSmall().ToBitmap())
        {
            Font = Theme.BodyStrong,
            Padding = new Padding(0, 4, 0, 4),
        },
        new ToolStripSeparator(),
    ];
}
