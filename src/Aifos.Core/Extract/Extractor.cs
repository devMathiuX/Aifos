using Aifos.Core.Download;
using Aifos.Core.Logging;
using SharpCompress.Archives;
using SharpCompress.Common;
using SharpCompress.Readers;

namespace Aifos.Core.Extract;

/// <summary>
/// Extrae .7z, .zip y sus volúmenes (.7z.001, .zip.001, ...) con SharpCompress.
/// 1. Revisa todas las entradas antes de escribir nada (Zip Slip, enlaces simbólicos).
/// 2. Extrae a una carpeta temporal oculta junto al destino (mismo disco).
/// 3. Si todo salió bien, reemplaza el destino; si no, borra la temporal y el destino queda como estaba.
/// Nunca ejecuta nada de lo extraído.
/// </summary>
public sealed class Extractor : IExtractor
{
    private const int BufferSize = 1024 * 1024;

    private readonly IAppLog _log;

    public Extractor(IAppLog log)
    {
        ArgumentNullException.ThrowIfNull(log);
        _log = log;
    }

    public Task<ExtractResult> ExtractAsync(IReadOnlyList<string> volumePaths, string destinationFolder, IProgress<ExtractProgress>? progress, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(volumePaths);
        ArgumentException.ThrowIfNullOrEmpty(destinationFolder);
        return Task.Run(() => Extract(volumePaths, Path.GetFullPath(destinationFolder), progress, cancellationToken), cancellationToken);
    }

    private ExtractResult Extract(IReadOnlyList<string> volumePaths, string destination, IProgress<ExtractProgress>? progress, CancellationToken cancellationToken)
    {
        if (volumePaths.Count == 0 || volumePaths.Any(p => !File.Exists(p)))
        {
            return new ExtractResult(ExtractOutcome.Fallido, "Falta algún volumen del archivo comprimido.");
        }

        var parent = Path.GetDirectoryName(destination)!;
        Directory.CreateDirectory(parent);
        var temp = Path.Combine(parent, $".aifos-tmp-{Path.GetFileName(destination)}-{Guid.NewGuid():N}");
        var name = Path.GetFileName(volumePaths[0]);

        try
        {
            Directory.CreateDirectory(temp);
            ExtractToFolder(volumePaths, temp, progress, cancellationToken);
            FolderSwapper.Replace(temp, destination);
            _log.LogInfo($"{name} extraído en {destination}.");
            return new ExtractResult(ExtractOutcome.Extraido);
        }
        catch (UnsafeArchiveException ex)
        {
            _log.LogError($"{name}: {ex.Message}");
            return new ExtractResult(ExtractOutcome.Inseguro, ex.Message);
        }
        catch (IOException ex) when (DiskFullException.IsDiskFull(ex))
        {
            _log.LogError($"{name}: no queda espacio para extraer.", ex);
            return new ExtractResult(ExtractOutcome.SinEspacio, "No queda espacio en el disco para extraer.");
        }
        catch (OperationCanceledException)
        {
            throw;
        }
#pragma warning disable CA1031 // SharpCompress puede lanzar muchos tipos ante un archivo corrupto; todos son "falló".
        catch (Exception ex)
#pragma warning restore CA1031
        {
            _log.LogError($"{name}: no se pudo extraer.", ex);
            return new ExtractResult(ExtractOutcome.Fallido, $"No se pudo extraer {name}: {ex.Message}");
        }
        finally
        {
            FolderSwapper.TryDelete(temp);
        }
    }

    private static void ExtractToFolder(IReadOnlyList<string> volumePaths, string root, IProgress<ExtractProgress>? progress, CancellationToken cancellationToken)
    {
        var files = volumePaths.Select(p => new FileInfo(p)).ToList();
        using var archive = ArchiveFactory.OpenArchive(files, new ReaderOptions());
        if (archive.IsEncrypted)
        {
            throw new InvalidDataException("El archivo tiene contraseña; Aifos no soporta archivos cifrados.");
        }

        var entries = archive.Entries.ToList();
        EnsureAllEntriesAreSafe(entries, root);
        var total = entries.Where(e => !e.IsDirectory).Sum(e => e.Size);
        var writer = new EntryWriter(root, total, progress, cancellationToken);

        if (archive.IsSolid || archive.Type == ArchiveType.SevenZip)
        {
            // En 7z (y archivos sólidos) hay que leer en orden: abrir entrada por entrada descomprimiría todo una y otra vez.
            using var reader = archive.ExtractAllEntries();
            while (reader.MoveToNextEntry())
            {
                cancellationToken.ThrowIfCancellationRequested();
                using var stream = reader.Entry.IsDirectory ? null : reader.OpenEntryStream();
                writer.Write(reader.Entry, stream);
            }
        }
        else
        {
            foreach (var entry in entries)
            {
                cancellationToken.ThrowIfCancellationRequested();
                using var stream = entry.IsDirectory ? null : entry.OpenEntryStream();
                writer.Write(entry, stream);
            }
        }
    }

    private static void EnsureAllEntriesAreSafe(IEnumerable<IArchiveEntry> entries, string root)
    {
        foreach (var entry in entries)
        {
            if (!string.IsNullOrEmpty(entry.LinkTarget))
            {
                throw new UnsafeArchiveException($"El archivo contiene un enlace simbólico ('{entry.Key}'); se rechaza por seguridad.");
            }

            if (SafeExtractPath.Resolve(root, entry.Key) is null)
            {
                throw new UnsafeArchiveException($"El archivo contiene una ruta peligrosa ('{entry.Key}') que escribiría fuera de la carpeta destino. No se extrajo nada.");
            }
        }
    }

    /// <summary>Escribe cada entrada en disco y va reportando el progreso.</summary>
    private sealed class EntryWriter(string root, long total, IProgress<ExtractProgress>? progress, CancellationToken cancellationToken)
    {
        private readonly byte[] _buffer = new byte[BufferSize];
        private long _written;

        public void Write(IEntry entry, Stream? source)
        {
            var target = SafeExtractPath.Resolve(root, entry.Key)
                ?? throw new UnsafeArchiveException($"Ruta peligrosa en el archivo: '{entry.Key}'.");

            if (entry.IsDirectory || source is null)
            {
                Directory.CreateDirectory(target);
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            var crc = new Crc32();
            long entryBytes = 0;
            using (var output = new FileStream(target, FileMode.Create, FileAccess.Write, FileShare.None, 0))
            {
                int read;
                while ((read = source.Read(_buffer, 0, _buffer.Length)) > 0)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    output.Write(_buffer, 0, read);
                    crc.Append(_buffer.AsSpan(0, read));
                    entryBytes += read;
                    _written += read;
                    progress?.Report(new ExtractProgress(_written, total, entry.Key));
                }
            }

            VerifyIntegrity(entry, entryBytes, crc.Value);

            if (entry.LastModifiedTime is DateTime modified)
            {
                File.SetLastWriteTime(target, modified);
            }
        }

        /// <summary>
        /// Compara tamaño y CRC-32 con lo que declara el archivo comprimido.
        /// Un CRC 0 en una entrada con datos se toma como "no informado" y no se compara.
        /// </summary>
        private static void VerifyIntegrity(IEntry entry, long actualSize, uint actualCrc)
        {
            if (entry.Size > 0 && actualSize != entry.Size)
            {
                throw new InvalidDataException($"'{entry.Key}' tiene {actualSize} bytes y se esperaban {entry.Size}: el archivo está dañado.");
            }

            var expectedCrc = unchecked((uint)entry.Crc);
            if (actualSize > 0 && expectedCrc != 0 && expectedCrc != actualCrc)
            {
                throw new InvalidDataException($"El CRC de '{entry.Key}' no coincide: el archivo está dañado.");
            }
        }
    }
}
