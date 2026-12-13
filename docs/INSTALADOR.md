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

## Propuesta: Velopack (recomendado)

[Velopack](https://github.com/velopack/velopack) es un framework de instalación y
auto-update para .NET. Su CLI `vpk` toma la salida de `dotnet publish` y genera el
instalador y los paquetes de actualización; tiene comandos para bajar y subir releases
de GitHub (`vpk download github`, `vpk pack`, `vpk upload github`).

Por qué encaja con Aifos:

- Instala por usuario, sin permisos de administrador (igual que el resto de la app).
- Auto-update desde GitHub Releases, con paquetes delta.
- Se integra en el CI que ya existe.

Qué implica (necesita tu permiso, es una dependencia nueva):

1. Agregar el paquete NuGet `Velopack` a `Aifos.App` y llamar `VelopackApp.Build().Run()`
   al principio de `Main`.
2. Un chequeo de actualización de la app (por ejemplo junto al chequeo del manifest)
   con `UpdateManager` + `GithubSource`.
3. Un job de CI que, al crear un tag `app-v1.2.3`, corra `vpk pack` y `vpk upload github`.

Cuidados a resolver antes de implementarlo:

- **Carpeta**: Velopack instala en `%LocalAppData%\<packId>`. Aifos ya guarda sus datos en
  `%LocalAppData%\Aifos\`, así que el `packId` tiene que ser otro (por ejemplo `AifosApp`)
  para no mezclar el programa con los datos.
- **Releases mezclados**: los paquetes de contenido (`pack-mapas-v3`, ...) y las versiones de
  la app compartirían el mismo repo de Releases. Hay que verificar que el updater ignore los
  releases de contenido; si no, conviene publicar la app en otro repo (por ejemplo `Aifos-app`).
- **Inicio con Windows**: hay que apuntar la clave `Run` al ejecutable estable que deja
  Velopack (no a la carpeta de una versión puntual).

## Alternativa: Inno Setup

[Inno Setup](https://jrsoftware.org/isinfo.php) genera un `setup.exe` clásico con un script
`.iss`. Es gratuito, maduro y no agrega dependencias al código, pero **no trae auto-update**:
habría que programarlo (bajar el instalador nuevo desde GitHub Releases y ejecutarlo),
lo que choca con la regla de no ejecutar archivos descargados.

## Recomendación

Velopack, con un `packId` distinto de `Aifos` y releases de la app separados de los de
contenido. Lo implemento en cuanto confirmes que se puede sumar la dependencia.
