namespace Aifos.Core.Download;

/// <summary>Convención de nombres: la parte se baja a "archivo.part" y se renombra al verificarse.</summary>
public static class PartFiles
{
    public const string Extension = ".part";

    public static string PartPathFor(string finalPath)
    {
        ArgumentException.ThrowIfNullOrEmpty(finalPath);
        return finalPath + Extension;
    }

    /// <summary>Bytes ya bajados de una parte a medias (0 si no hay .part).</summary>
    public static long PartialLength(string finalPath)
    {
        var info = new FileInfo(PartPathFor(finalPath));
        return info.Exists ? info.Length : 0;
    }

    /// <summary>Borra el .part (se usa al cancelar; al pausar se conserva).</summary>
    public static void DeletePartial(string finalPath)
    {
        File.Delete(PartPathFor(finalPath));
    }
}
