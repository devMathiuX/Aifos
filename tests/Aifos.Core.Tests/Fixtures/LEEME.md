# Archivos de prueba

Generados con 7-Zip 23 (p7zip) a partir de una carpeta con `datos.bin` (60 000 bytes
pseudoaleatorios) y `sub/leeme.txt` ("Hola desde Aifos\n"):

```
7z a -v20k ../pack.7z . -mx=1          # pack.7z.001 .. .003
7z a -tzip -v20k ../pack.zip . -mx=1   # pack.zip.001 .. .003
7z a -tzip ../simple.zip . -mx=1
```

`datos.bin` es la copia original para comparar lo extraído.
