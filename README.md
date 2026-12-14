# Aifos

App de Windows que vive en la bandeja del sistema y baja archivos grandes desde
GitHub Releases según un `manifest.json` remoto: los verifica (SHA-256), los extrae
(.7z / .zip, también en volúmenes) y los mantiene actualizados.

## Descargar y usar

- Instalador (se actualiza solo):
  https://github.com/devMathiuX/Aifos/releases/download/app/AifosApp-win-Setup.exe
- Última compilación: en GitHub, pestaña **Actions** → la última ejecución de **CI** en `main`
  → artefacto **Aifos-win-x64** (adentro está `Aifos.exe`, no necesita instalar .NET).
- Compilarlo vos: `dotnet publish src/Aifos.App -p:PublishProfile=win-x64`
  → `src/Aifos.App/bin/publish/win-x64/Aifos.exe`.

La primera vez pide la carpeta de descargas. Cerrar la ventana la manda a la bandeja;
para salir de verdad: clic derecho en el ícono → **Salir**.

## Publicar contenido

Ver [tools/README.md](tools/README.md) (`tools/publish-files.ps1`).

## Desarrollo

Requisitos: [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
dotnet build
dotnet test
dotnet run --project src/Aifos.App
```

```
src/Aifos.Core/          Lógica sin UI
  Manifest/              Modelos, validación, ManifestService (con caché)
  State/                 Settings, estado de ítems, links propios
  Download/              PartDownloader (resume + SHA-256), ItemProcessor, DownloadQueue
  Extract/               Extractor (multivolumen, carpeta temporal, Zip Slip, CRC)
  Storage/               Espacio en disco, rutas, JSON atómico
  Services/              AifosController (fachada para la UI), SyncScheduler
  Logging/               Log rotativo propio
src/Aifos.App/           WinForms: bandeja, ventanas, notificaciones, inicio con Windows
tests/Aifos.Core.Tests/  xUnit (corre en cualquier sistema)
tests/Aifos.App.Tests/   Pruebas de humo de la UI (solo Windows)
tools/                   publish-files.ps1
docs/                    Instalador, subir archivos y pruebas manuales
```

Datos locales en `%LocalAppData%\Aifos\`: `settings.json`, `items-state.json`,
`user-links.json`, `manifest-cache.json` y `logs\`.

Dependencias: SharpCompress (extracción), Velopack (instalador y auto-update) y xUnit (tests).

Pruebas manuales de los criterios de aceptación: [docs/PRUEBAS.md](docs/PRUEBAS.md).
Instalador y auto-update: [docs/INSTALADOR.md](docs/INSTALADOR.md).
Cómo subir archivos (chicos y grandes) para que la app los ofrezca: [docs/SUBIR-ARCHIVOS.md](docs/SUBIR-ARCHIVOS.md).
