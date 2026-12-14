# Cómo subir archivos para que Aifos los ofrezca

Esta guía explica, paso a paso, cómo publicar un archivo o una carpeta para que
aparezca en la lista de Aifos y la gente lo pueda descargar. Sirve para archivos
chicos y para archivos grandes (de varios GB).

## La idea en 3 líneas

1. Los archivos se suben a **GitHub Releases** del repo `devMathiuX/Aifos`.
2. El archivo **`manifest.json`** (en la raíz del repo) dice qué ítems existen,
   de dónde se bajan, cuánto pesan y su **SHA-256** (una "huella" que la app usa
   para comprobar que el archivo llegó sano).
3. Aifos lee el `manifest.json` de la rama `main` cada tantas horas (o al tocar
   "Buscar actualizaciones") y muestra lo que encuentra.

**Orden de oro:** primero subís los archivos al release y **después** publicás el
`manifest.json`. Al revés, la app vería ítems que apuntan a archivos que todavía
no existen.

## Límites que hay que respetar

| Límite | Valor |
| --- | --- |
| Tamaño de **cada** archivo subido a un release (GitHub) | menos de **2 GiB** |
| Tamaño total de un release (GitHub) | sin límite |
| Cantidad de archivos por release (GitHub) | hasta 1000 |
| Tamaño de cada parte en el manifest (Aifos) | menos de 2 GiB (2.147.483.648 bytes) |
| Más de una parte | solo si el ítem se extrae (`"extract": true`), en volúmenes `.7z.001`, `.7z.002`, … |

Fuente: [About releases (GitHub Docs)](https://docs.github.com/en/repositories/releasing-projects-on-github/about-releases).

Por eso un archivo grande (por ejemplo 3 GB) se comprime y se **parte en
volúmenes de 1900 MiB** con 7-Zip. Aifos baja todos los volúmenes, verifica cada
uno y después los extrae juntos.

---

## Camino A (recomendado): con el script automático

El script `tools/publish-files.ps1` hace casi todo: comprime y parte con 7-Zip,
calcula tamaños y SHA-256, actualiza `manifest.json` y te dice qué comandos
correr para subir. Sirve igual para archivos chicos y grandes.

### A1. Preparar la PC (una sola vez)

Abrí **PowerShell** (tecla Windows, escribí "PowerShell", Enter) y pegá estas
tres líneas, una por vez:

```powershell
winget install --id 7zip.7zip -e
winget install --id Git.Git -e
winget install --id GitHub.cli -e
```

Cerrá PowerShell y abrilo de nuevo (para que reconozca los programas nuevos).
Después iniciá sesión en GitHub:

```powershell
gh auth login
gh auth setup-git
```

En `gh auth login` elegí: **GitHub.com** → **HTTPS** → **Login with a web
browser**. Te muestra un código, se abre el navegador, lo pegás y aceptás.
`gh auth setup-git` hace que `git push` use esa misma sesión.

Bajá una copia del repo a tu PC (por ejemplo en `C:\Aifos`):

```powershell
cd C:\
gh repo clone devMathiuX/Aifos
```

### A2. Publicar un ítem

Cada vez que quieras publicar algo:

```powershell
cd C:\Aifos
git pull
```

(`git pull` trae la última versión del repo, por si cambió el manifest.)

Después corré el script. Ejemplos:

**Una carpeta (cualquier tamaño, se parte sola si hace falta):**

```powershell
powershell -ExecutionPolicy Bypass -File .\tools\publish-files.ps1 -Path "D:\Mapas" -Id pack-mapas -Name "Pack de mapas" -Version 1 -Description "Todos los mapas del servidor"
```

**Un archivo grande suelto (por ejemplo un .iso de 3 GB):**

```powershell
powershell -ExecutionPolicy Bypass -File .\tools\publish-files.ps1 -Path "D:\juego.iso" -Id juego-iso -Name "Juego" -Version 1
```

**Un archivo chico (menos de 2 GiB) que no hace falta comprimir:**

```powershell
powershell -ExecutionPolicy Bypass -File .\tools\publish-files.ps1 -Path "D:\manual.pdf" -Id manual -Name "Manual" -Version 1 -NoExtract
```

Qué significa cada dato:

| Parámetro | Qué poner |
| --- | --- |
| `-Path` | La carpeta o el archivo que querés publicar. |
| `-Id` | Un nombre interno **único y que no cambia nunca**: minúsculas, números, `-` o `_`, hasta 64 caracteres. Ej: `pack-mapas`. No puede empezar con `user-`. |
| `-Name` | El nombre que ve la gente en la app. |
| `-Version` | Un número entero. La primera vez `1`. Cada actualización, uno más. |
| `-Description` | (Opcional) Texto que se ve en la app. |
| `-DestFolder` | (Opcional) La subcarpeta donde queda instalado, dentro de la carpeta de descargas del usuario. Por defecto, el `-Name`. |
| `-NoExtract` | (Opcional) Publica el archivo tal cual, sin comprimir. Solo para un archivo de menos de 2 GiB. |

El script tarda según el tamaño (comprimir varios GB puede llevar varios
minutos). Al final deja los volúmenes en `C:\Aifos\publish-out\<id>-v<versión>\`
y te muestra algo así:

```text
gh release create pack-mapas-v1 --repo devMathiuX/Aifos --title "Pack de mapas v1" --notes "Pack de mapas versión 1"
gh release upload pack-mapas-v1 "C:\Aifos\publish-out\pack-mapas-v1\pack-mapas.7z.001" "C:\...\pack-mapas.7z.002" --repo devMathiuX/Aifos
```

### A3. Subir los archivos

Copiá y pegá **las dos líneas `gh release ...`** que te imprimió el script, una
por vez. La segunda sube los volúmenes; con archivos grandes puede tardar
bastante según tu conexión. Si se corta, volvé a correr la misma línea
agregando `--clobber` al final (reemplaza lo que haya quedado a medias).

Podés comprobar que quedó bien en
<https://github.com/devMathiuX/Aifos/releases>: tiene que aparecer el release
`pack-mapas-v1` con todos sus volúmenes.

### A4. Publicar el manifest

Recién cuando terminó la subida:

```powershell
git add manifest.json
git commit -m "Publicar pack-mapas v1"
git push
```

Listo. Las apps lo ven en la próxima búsqueda automática, o al instante si tocás
**Buscar actualizaciones** en el menú de la bandeja. GitHub puede tardar
**hasta unos 5 minutos** en mostrar el manifest nuevo, así que si no aparece,
esperá un poco y volvé a buscar.

Podés borrar la carpeta `publish-out` cuando quieras: ya está todo en GitHub
(Git la ignora, no se sube).

---

## Camino B: todo a mano, desde el navegador

Sirve si no querés instalar Git ni GitHub CLI. Es más trabajo y más fácil
equivocarse, pero no necesita nada raro.

### B1. Preparar el archivo

- **Archivo chico (menos de 2 GiB) que no hay que extraer:** usalo tal cual.
- **Carpeta o archivo grande:** con 7-Zip.
  1. Entrá **dentro** de la carpeta, seleccioná todo su contenido (Ctrl+A),
     clic derecho → **7-Zip → Añadir al archivo…** (así el contenido queda en la
     raíz y se instala directo en la carpeta destino).
  2. Formato: **7z**. Nombre: por ejemplo `pack-mapas.7z`.
  3. En **Dividir en fragmentos (bytes)** escribí `1900M`.
  4. Aceptar. Te quedan `pack-mapas.7z.001`, `pack-mapas.7z.002`, …
  5. Anotá el **tamaño sin comprimir**: clic derecho en la carpeta original →
     Propiedades → **Tamaño** (no "Tamaño en disco"), el número en **bytes**.
     Ese es el `extractedSize`.

### B2. Sacar tamaño y SHA-256 de cada archivo

En PowerShell, parado en la carpeta de los volúmenes:

```powershell
Get-ChildItem pack-mapas.7z.* | ForEach-Object { "{0}  {1}  {2}" -f $_.Name, $_.Length, (Get-FileHash $_.FullName -Algorithm SHA256).Hash.ToLower() }
```

Te muestra, por cada archivo, el nombre, el tamaño en bytes y el SHA-256.

### B3. Subir al release

1. Entrá a <https://github.com/devMathiuX/Aifos/releases/new>.
2. En **Choose a tag** escribí un tag nuevo, por ejemplo `pack-mapas-v1`, y
   elegí **Create new tag**.
3. Título: `Pack de mapas v1`.
4. Arrastrá todos los volúmenes a la zona de archivos y esperá a que terminen
   de subir (cada uno tiene que pesar menos de 2 GiB).
5. Tocá **Publish release**.

La URL de cada archivo queda así:
`https://github.com/devMathiuX/Aifos/releases/download/<tag>/<nombre-del-archivo>`.
También la podés copiar con clic derecho sobre el archivo en la página del
release → "Copiar dirección del enlace".

### B4. Editar el manifest

1. Entrá a <https://github.com/devMathiuX/Aifos/blob/main/manifest.json> y
   tocá el lápiz (**Edit this file**).
2. Agregá el ítem dentro de `"items": [ ... ]`. Ejemplo con dos volúmenes:

```json
{
  "schemaVersion": 1,
  "items": [
    {
      "id": "pack-mapas",
      "name": "Pack de mapas",
      "description": "Todos los mapas del servidor",
      "version": 1,
      "extract": true,
      "destFolder": "Pack de mapas",
      "extractedSize": 3221225472,
      "parts": [
        {
          "url": "https://github.com/devMathiuX/Aifos/releases/download/pack-mapas-v1/pack-mapas.7z.001",
          "size": 1992294400,
          "sha256": "pegá-acá-los-64-caracteres-del-primer-volumen"
        },
        {
          "url": "https://github.com/devMathiuX/Aifos/releases/download/pack-mapas-v1/pack-mapas.7z.002",
          "size": 845123456,
          "sha256": "pegá-acá-los-64-caracteres-del-segundo-volumen"
        }
      ]
    }
  ]
}
```

   Para un archivo suelto sin extraer: `"extract": false`, sin `extractedSize`
   y una sola parte.

   Si ya hay otros ítems, separá cada `{ ... }` con una coma. Ojo: **no dejes
   una coma después del último**.
3. Tocá **Commit changes…** → **Commit changes**.

---

## Actualizar un ítem que ya existe

1. Mismo `-Id`, **versión más alta** (si era `1`, ahora `2`).
2. Corré el script de nuevo (camino A) o repetí B1–B4 con un tag nuevo, por
   ejemplo `pack-mapas-v2`.
3. Las apps que lo tenían instalado lo muestran como **"Actualización
   disponible"**. Si el usuario le activó **Auto**, se actualiza solo.

No borres el release viejo hasta que publiques el manifest nuevo.

## Sacar un ítem

Borrá su bloque `{ ... }` de `manifest.json` y publicá el cambio. Las apps dejan
de mostrarlo. Después, si querés, borrá el release en GitHub para liberar
espacio. Lo que la gente ya instaló queda en su PC.

## Si algo sale mal

- **La app no muestra nada nuevo y avisa que el manifest es inválido:** hay un
  error en `manifest.json` (una coma de más, un SHA-256 mal copiado, un `id`
  repetido, etc.). Aifos es estricto: si **un** ítem está mal, ignora el
  manifest entero y sigue usando el último bueno que tenía. El detalle exacto
  del error está en el log: `%LocalAppData%\Aifos\logs\`. Arreglá el archivo y
  publicá de nuevo.
- **La descarga falla con "SHA-256 no coincide":** el archivo subido no es el
  mismo que el del manifest. Recalculá el SHA-256 (B2) o volvé a subir el
  volumen.
- **El script dice que la versión tiene que ser mayor:** ese `id` ya está
  publicado con esa versión. Subí el número.
- **Windows no deja correr el script:** usá siempre la forma
  `powershell -ExecutionPolicy Bypass -File ...` de los ejemplos.
- **`git push` es rechazado:** alguien cambió el repo mientras tanto. Corré
  `git pull` y después `git push` otra vez.

## Reglas rápidas

- Solo URLs `https://`.
- El `id` no se cambia nunca; la `version` solo sube.
- Cada `destFolder` tiene que ser distinto entre ítems.
- Aifos nunca ejecuta lo que baja: solo descarga, verifica y extrae.
