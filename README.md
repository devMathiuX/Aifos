# Aifos

App de Windows (bandeja del sistema) que baja archivos grandes desde GitHub Releases
según un `manifest.json` remoto, los verifica (SHA-256) y los extrae.

## Estado

Fase 1 de 8: solución, modelos del manifest y del estado, validación y tests.

## Requisitos

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

## Comandos

```powershell
dotnet build
dotnet test
dotnet run --project src/Aifos.App
```

## Estructura

```
src/Aifos.Core/        Lógica sin UI (manifest, estado, descargas, extracción)
src/Aifos.App/         WinForms (bandeja, ventanas)
tests/Aifos.Core.Tests xUnit
tools/                 Scripts de publicación (fase 7)
```

Los datos locales viven en `%LocalAppData%\Aifos\`:
`settings.json`, `items-state.json`, `user-links.json` y `manifest-cache.json`.
