# Publicación, instalador y auto-update (fase 8)

## Lo que ya está

`dotnet publish` genera un único `Aifos.exe` autocontenido (no hace falta instalar .NET):

```powershell
dotnet publish src/Aifos.App -p:PublishProfile=win-x64
# -> src/Aifos.App/bin/publish/win-x64/Aifos.exe  (~50 MB)
```

Configuración en `src/Aifos.App/Properties/PublishProfiles/win-x64.pubxml`:
self-contained, single-file, librerías nativas adentro, compresión, sin trimming
(WinForms no lo soporta). La versión sale de `<Version>` en `Directory.Build.props`.

El CI (GitHub Actions, `windows-latest`) compila, corre los tests y publica `Aifos.exe`
como artefacto descargable (`Aifos-win-x64`) en cada push y PR.

Así ya se puede distribuir: copiar `Aifos.exe` a una carpeta (por ejemplo
`%LocalAppData%\Programs\Aifos\`) y ejecutarlo. "Iniciar con Windows" apunta a la ruta
del exe, así que conviene no moverlo después de activarlo.

## Instalador y auto-update: Velopack

Aifos usa [Velopack](https://github.com/velopack/velopack) (paquete `Velopack` 1.2.161 en
`Aifos.App` y la herramienta `vpk` en el CI).

### Cómo publicar una versión nueva de la app

1. En GitHub: **Actions** → **Publicar versión de la app** → **Run workflow**, escribí la
   versión (por ejemplo `1.0.1`, siempre mayor que la anterior) y confirmá.
   También se dispara con un tag: `git tag app-v1.0.1` y `git push origin app-v1.0.1`.
2. El workflow **Publicar versión de la app** corre los tests, publica, arma el instalador
   con `vpk pack` (con paquetes delta contra la versión anterior) y sube todo al release fijo
   **`app`** del repo.

Instalador para compartir:
`https://github.com/devMathiuX/Aifos/releases/download/app/AifosApp-win-Setup.exe`

### Cómo funciona en la PC del usuario

- Instala por usuario en `%LocalAppData%\AifosApp\` (sin administrador) y crea accesos
  directos en el escritorio y el menú Inicio. Los datos siguen en `%LocalAppData%\Aifos\`,
  así que desinstalar o actualizar no borra la configuración ni el estado.
- Al arrancar y en cada chequeo periódico, Aifos busca una versión nueva en
  `releases/download/app/` y la baja en segundo plano. Aparece una notificación y la opción
  **Reiniciar para actualizar Aifos** en el menú del ícono; si no la usás, se instala sola la
  próxima vez que abras Aifos.
- Antes de reiniciar para actualizar, las descargas se frenan y se retoman después.
- Al desinstalar se borra la clave de "Iniciar con Windows".
- Corriendo un `Aifos.exe` suelto (sin instalar) el auto-update no hace nada.

### Decisiones

- `packId` = `AifosApp`, distinto de `Aifos`, para no mezclar el programa con los datos.
- Release fijo `app` en vez de un release por versión: los releases de contenido
  (`pack-mapas-v3`, ...) conviven en el mismo repo y el updater siempre lee del mismo lugar.
- El instalador no está firmado: Windows SmartScreen puede mostrar "Windows protegió su PC"
  la primera vez (Más información → Ejecutar de todas formas). Firmarlo requiere un
  certificado de firma de código.
