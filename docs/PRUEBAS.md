# Pruebas manuales en Windows

Antes: bajá `Aifos.exe` (ver README) y tené a mano 7-Zip y GitHub CLI si vas a publicar.
Los logs quedan en `%LocalAppData%\Aifos\logs\aifos.log` (Win+R → `%LocalAppData%\Aifos`).

## 1. Arranque, bandeja e instancia única

1. Abrí `Aifos.exe`. Te pide la carpeta de descargas: elegí una (por ejemplo `D:\Aifos`).
2. Cerrá la ventana con la X: el ícono sigue en la bandeja.
3. Doble clic en `Aifos.exe` de nuevo: no se abre otra, vuelve la ventana existente.
4. Clic derecho en el ícono: Abrir, Buscar actualizaciones, Pausar todo, Salir.

## 2. Publicar un ítem de 3 GB en 2 volúmenes

1. Armá una carpeta con ~3 GB de archivos.
2. `.\tools\publish-files.ps1 -Path D:\Prueba -Id prueba -Name "Prueba" -Version 1`
3. Corré los `gh release ...` que imprime y, al terminar la subida, commit + push de `manifest.json`.
4. En Aifos: **Buscar actualizaciones** → aparece "Prueba" con `— / v1`.

## 3. Corte a mitad y reanudación

1. **Descargar ahora** en "Prueba".
2. A mitad de la parte 1, cortá internet (o **Salir** desde la bandeja).
3. Volvé a conectar (o abrí Aifos de nuevo): sigue desde donde quedó, no desde cero
   (en el log: `Range` / la barra arranca donde estaba).
4. Termina en **Instalado**; en la carpeta `D:\Aifos\Prueba` está todo y en
   `D:\Aifos\.aifos\volumenes\` ya no quedan volúmenes (si "Borrar volúmenes" está activado).

## 4. Volumen corrupto

1. En Configuración desactivá "Borrar los volúmenes después de extraer" y bajá un ítem.
2. Con un editor hexadecimal cambiá un byte de `D:\Aifos\.aifos\volumenes\prueba\prueba.7z.001`.
3. **Descargar ahora** otra vez en ese ítem: Aifos verifica cada volumen, el corrupto no
   coincide con el SHA-256, se borra y se vuelve a bajar (en el log: "ya existía pero no
   coincide"); recién después extrae. Nunca se extrae nada corrupto.

## 5. Poco espacio

1. Elegí como carpeta de descargas un pendrive o disco con menos lugar que el ítem.
2. **Descargar ahora**: no empieza, queda en **Sin espacio** y aparece una notificación.

## 6. Zip Slip

1. Agregá como link propio un .zip con rutas `..\..\` (se pueden armar con Python:
   `zipfile.ZipFile('malo.zip','w').writestr('../../fuera.txt','x')`) subido a algún https.
2. Al descargarlo queda en **Error** ("ruta peligrosa") y no aparece ningún archivo fuera
   de la carpeta destino.

## 7. Auto-update

1. Activá **Auto** en un ítem instalado.
2. Publicá una versión mayor de ese ítem.
3. En el siguiente chequeo (o **Buscar actualizaciones**) se baja sola.
4. Con **Auto** desactivado, solo muestra **Actualización disponible**.

## 8. Links propios

1. **Agregar link** → URL https directa, nombre, extraer sí/no, SHA-256 opcional.
2. **Descargar ahora**. Salí y volvé a abrir: el link sigue ahí.
3. Seleccionalo → **Eliminar link** (lo descargado queda en disco).

## 9. Inicio con Windows

1. Configuración → "Iniciar Aifos con Windows" → Guardar.
2. Reiniciá sesión: Aifos arranca solo, minimizado en la bandeja.
3. Para verificar la clave: `reg query HKCU\Software\Microsoft\Windows\CurrentVersion\Run /v Aifos`.
