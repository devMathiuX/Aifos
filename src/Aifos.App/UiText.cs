using Aifos.Core.Download;
using Aifos.Core.Services;
using Aifos.Core.State;
using Aifos.Core.Storage;

namespace Aifos.App;

/// <summary>Textos en español que muestra la UI.</summary>
internal static class UiText
{
    /// <summary>Texto de la barra cuando un ítem quedó instalado.</summary>
    public static string Done => Theme.IsPink ? "¡Listo! ♡" : "Listo";

    public static string Status(ItemStatus status) => Theme.IsPink ? PinkStatus(status) : ClassicStatus(status);

    /// <summary>Tema rosa: los mismos estados con un tono más tierno.</summary>
    private static string PinkStatus(ItemStatus status) => status switch
    {
        ItemStatus.EnCola => "En la fila…",
        ItemStatus.Descargando => "Bajando…",
        ItemStatus.Pausado => "En pausa",
        ItemStatus.Verificando => "Revisando…",
        ItemStatus.Extrayendo => "Desempacando…",
        ItemStatus.Instalado => "¡Listo! ♡",
        ItemStatus.Error => "Ups, falló",
        _ => ClassicStatus(status),
    };

    private static string ClassicStatus(ItemStatus status) => status switch
    {
        ItemStatus.NoDescargado => "No descargado",
        ItemStatus.EnCola => "En cola",
        ItemStatus.Descargando => "Descargando",
        ItemStatus.Pausado => "Pausado",
        ItemStatus.Verificando => "Verificando",
        ItemStatus.Extrayendo => "Extrayendo",
        ItemStatus.Instalado => "Instalado",
        ItemStatus.ActualizacionDisponible => "Actualización disponible",
        ItemStatus.Error => "Error",
        ItemStatus.SinEspacio => "Sin espacio",
        _ => status.ToString(),
    };

    public static string Versions(ItemView view)
    {
        var installed = view.State.InstalledVersion is int v ? $"v{v}" : "—";
        return $"{installed} / v{view.Item.Version}";
    }

    public static string Progress(ItemProgress progress)
    {
        var parts = new List<string>();
        if (progress.PartCount > 1 && progress.CurrentPart > 0)
        {
            parts.Add($"parte {progress.CurrentPart}/{progress.PartCount}");
        }

        parts.Add(progress.TotalBytes is long total
            ? $"{Bytes.Format(progress.BytesDone)} de {Bytes.Format(total)}"
            : Bytes.Format(progress.BytesDone));

        if (progress.BytesPerSecond > 0)
        {
            parts.Add($"{Bytes.Format((long)progress.BytesPerSecond)}/s");
        }

        if (progress.Eta is TimeSpan eta)
        {
            parts.Add($"faltan {Eta(eta)}");
        }

        return string.Join(" · ", parts);
    }

    public static string Eta(TimeSpan eta)
    {
        if (eta.TotalHours >= 1)
        {
            return $"{(int)eta.TotalHours} h {eta.Minutes} min";
        }

        return eta.TotalMinutes >= 1 ? $"{(int)eta.TotalMinutes} min {eta.Seconds} s" : $"{eta.Seconds} s";
    }

    /// <summary>True si el ítem está en cola o en curso (se puede pausar o cancelar).</summary>
    public static bool IsBusy(ItemStatus status) =>
        status is ItemStatus.EnCola or ItemStatus.Descargando or ItemStatus.Verificando or ItemStatus.Extrayendo;
}
