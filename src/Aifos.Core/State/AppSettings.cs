using Aifos.Core.Manifest;

namespace Aifos.Core.State;

/// <summary>Configuración del usuario. Se guarda en settings.json.</summary>
public sealed record AppSettings
{
    public const string DefaultManifestUrl = "https://raw.githubusercontent.com/devMathiuX/Aifos/main/manifest.json";
    public const int DefaultCheckIntervalHours = 6;
    public const int MinCheckIntervalHours = 1;
    public const int MaxCheckIntervalHours = 168;
    public const int MinConcurrency = 1;
    public const int MaxConcurrency = 2;

    /// <summary>Carpeta base de descargas. Vacía significa que el usuario todavía no eligió una.</summary>
    public string DownloadFolder { get; init; } = string.Empty;

    public string ManifestUrl { get; init; } = DefaultManifestUrl;

    public int CheckIntervalHours { get; init; } = DefaultCheckIntervalHours;

    public int Concurrency { get; init; } = MinConcurrency;

    public bool DeleteVolumesAfterExtract { get; init; } = true;

    public bool StartWithWindows { get; init; }

    /// <summary>Tema visual: rosa (por defecto) o clásico.</summary>
    public UiTheme Theme { get; init; } = UiTheme.Rosa;

    /// <summary>
    /// Devuelve una copia con los valores fuera de rango corregidos
    /// (por ejemplo si alguien editó el JSON a mano).
    /// </summary>
    public AppSettings Normalize()
    {
        return this with
        {
            DownloadFolder = (DownloadFolder ?? string.Empty).Trim(),
            ManifestUrl = ManifestRules.IsValidHttpsUrl(ManifestUrl) ? ManifestUrl : DefaultManifestUrl,
            CheckIntervalHours = Math.Clamp(CheckIntervalHours, MinCheckIntervalHours, MaxCheckIntervalHours),
            Concurrency = Math.Clamp(Concurrency, MinConcurrency, MaxConcurrency),
            Theme = Enum.IsDefined(Theme) ? Theme : UiTheme.Rosa,
        };
    }
}
