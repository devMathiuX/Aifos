# publish-files.ps1

Guía completa paso a paso (también sin script, desde el navegador): [docs/SUBIR-ARCHIVOS.md](../docs/SUBIR-ARCHIVOS.md).

Prepara archivos para Aifos: comprime y parte con 7-Zip en volúmenes de 1900 MiB,
calcula tamaño y SHA-256 de cada volumen, actualiza `manifest.json` e imprime
los comandos de `gh` para subirlos a GitHub Releases.

Requisitos: [7-Zip](https://www.7-zip.org) y, para subir, [GitHub CLI](https://cli.github.com) (`gh auth login`).

```powershell
# Carpeta -> .7z.001, .7z.002, ... (el contenido queda en la raíz de destFolder)
.\tools\publish-files.ps1 -Path D:\Mapas -Id pack-mapas -Name "Pack de mapas" -Version 3

# Archivo suelto de menos de 2 GiB, sin comprimir ni extraer
.\tools\publish-files.ps1 -Path D:\manual.pdf -Id manual -Name "Manual" -Version 1 -NoExtract
```

Parámetros opcionales: `-Description`, `-DestFolder` (por defecto el nombre),
`-ManifestPath`, `-OutputDir` (por defecto `.\publish-out\<id>-v<versión>`),
`-Repo`, `-SevenZip`, `-VolumeSize` (por defecto `1900m`), `-CompressionLevel` (0-9).

Después de correrlo:

1. Ejecutá los `gh release create` / `gh release upload` que imprime.
2. Recién cuando terminó la subida, hacé commit y push de `manifest.json`.
   Así la app nunca ve un manifest que apunta a archivos que todavía no existen.

Si Windows bloquea el script: `powershell -ExecutionPolicy Bypass -File .\tools\publish-files.ps1 ...`
