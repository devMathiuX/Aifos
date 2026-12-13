<#
.SYNOPSIS
    Prepara archivos para publicarlos con Aifos: los comprime y parte con 7-Zip,
    calcula tamaños y SHA-256, actualiza manifest.json e imprime los comandos de "gh".

.DESCRIPTION
    1. Comprime la carpeta (o el archivo) con 7-Zip en volúmenes de 1900 MiB (.7z.001, .7z.002, ...).
       El contenido de la carpeta queda en la raíz del .7z (se extrae directo en destFolder).
    2. Calcula el tamaño y el SHA-256 de cada volumen y el extractedSize (lo que ocupa sin comprimir).
    3. Agrega o actualiza el ítem en manifest.json (la versión tiene que ser mayor que la publicada).
    4. Imprime los comandos "gh release create" y "gh release upload".

    Orden recomendado: primero subir los volúmenes al release y después hacer commit/push
    de manifest.json, así la app nunca ve un manifest que apunta a archivos que todavía no existen.

    Funciona en Windows PowerShell 5.1 y en PowerShell 7.

.EXAMPLE
    .\tools\publish-files.ps1 -Path D:\Mapas -Id pack-mapas -Name "Pack de mapas" -Version 3

.EXAMPLE
    .\tools\publish-files.ps1 -Path D:\manual.pdf -Id manual -Name "Manual" -Version 1 -NoExtract
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)] [string] $Path,
    [Parameter(Mandatory = $true)] [string] $Id,
    [Parameter(Mandatory = $true)] [string] $Name,
    [Parameter(Mandatory = $true)] [int] $Version,
    [string] $Description,
    # Carpeta relativa donde la app deja el contenido. Por defecto, el Name.
    [string] $DestFolder,
    # Publica el archivo tal cual (sin comprimir ni extraer). Solo archivos de menos de 2 GiB.
    [switch] $NoExtract,
    [string] $ManifestPath = (Join-Path (Split-Path -Parent $PSScriptRoot) 'manifest.json'),
    [string] $OutputDir,
    [string] $Repo = 'devMathiuX/Aifos',
    [string] $SevenZip,
    [string] $VolumeSize = '1900m',
    [ValidateRange(0, 9)] [int] $CompressionLevel = 5
)

Set-StrictMode -Version 3.0
$ErrorActionPreference = 'Stop'

$MaxPartSize = 2147483648 # 2 GiB: cada parte tiene que pesar menos que esto.

function Fail([string] $Message) {
    Write-Host "ERROR: $Message" -ForegroundColor Red
    exit 1
}

function Find-SevenZip([string] $Explicit) {
    if ($Explicit) {
        if (Test-Path -LiteralPath $Explicit) { return $Explicit }
        Fail "No existe 7-Zip en '$Explicit'."
    }
    foreach ($candidate in @('7z', '7za', '7zz')) {
        $command = Get-Command $candidate -ErrorAction SilentlyContinue
        if ($command) { return $command.Source }
    }
    foreach ($folder in @($env:ProgramFiles, ${env:ProgramFiles(x86)})) {
        if ($folder) {
            $exe = Join-Path $folder '7-Zip\7z.exe'
            if (Test-Path -LiteralPath $exe) { return $exe }
        }
    }
    Fail 'No encontré 7-Zip. Instalalo desde https://www.7-zip.org o pasá -SevenZip "C:\ruta\7z.exe".'
}

function Test-SafeRelativePath([string] $Relative) {
    if ([string]::IsNullOrWhiteSpace($Relative)) { return $false }
    if ($Relative.StartsWith('\') -or $Relative.StartsWith('/') -or $Relative.Contains(':')) { return $false }
    if ($Relative.IndexOfAny([char[]]'<>"|?*') -ge 0) { return $false }
    foreach ($segment in ($Relative -split '[\\/]')) {
        if ($segment -eq '' -or $segment -eq '.' -or $segment -eq '..') { return $false }
        if ($segment.EndsWith(' ') -or $segment.EndsWith('.')) { return $false }
    }
    return $true
}

function Get-Sha256([string] $File) {
    return (Get-FileHash -LiteralPath $File -Algorithm SHA256).Hash.ToLowerInvariant()
}

function Get-ReleaseUrl([string] $Tag, [string] $FileName) {
    return "https://github.com/$Repo/releases/download/$Tag/$([Uri]::EscapeDataString($FileName))"
}

# --- Validaciones ---------------------------------------------------------------
if ($Id -cnotmatch '^[a-z0-9][a-z0-9_-]{0,63}$') {
    Fail "El Id '$Id' tiene que ser minúsculas, números, '-' o '_' (máximo 64), como 'pack-mapas'."
}
if ($Id.StartsWith('user-')) { Fail "El prefijo 'user-' está reservado para los links propios de la app." }
if ($Version -lt 1) { Fail 'La versión tiene que ser un entero mayor o igual a 1.' }
if (-not (Test-Path -LiteralPath $Path)) { Fail "No existe '$Path'." }
if (-not $DestFolder) { $DestFolder = $Name.Trim() }
if (-not (Test-SafeRelativePath $DestFolder)) {
    Fail "DestFolder '$DestFolder' tiene que ser una ruta relativa sin '..', sin unidad y sin caracteres raros."
}

$source = Get-Item -LiteralPath $Path
$tag = "$Id-v$Version"
if (-not $OutputDir) { $OutputDir = Join-Path (Get-Location) "publish-out\$tag" }
New-Item -ItemType Directory -Force -Path $OutputDir | Out-Null

# --- Manifest existente -------------------------------------------------------------
$manifest = $null
if (Test-Path -LiteralPath $ManifestPath) {
    $manifest = Get-Content -LiteralPath $ManifestPath -Raw -Encoding UTF8 | ConvertFrom-Json
}
if ($null -eq $manifest) {
    $manifest = [pscustomobject]@{ schemaVersion = 1; items = @() }
}
$otherItems = @($manifest.items | Where-Object { $_.id -ne $Id })
$previous = @($manifest.items | Where-Object { $_.id -eq $Id }) | Select-Object -First 1
if ($previous -and $Version -le [int]$previous.version) {
    Fail "El manifest ya tiene '$Id' en la versión $($previous.version). Usá una versión mayor."
}
foreach ($other in $otherItems) {
    if ($other.destFolder -and ($other.destFolder -replace '/', '\').TrimEnd('\') -ieq ($DestFolder -replace '/', '\').TrimEnd('\')) {
        Fail "La carpeta '$DestFolder' ya la usa el ítem '$($other.id)'."
    }
}

# --- Partes -----------------------------------------------------------------------
if ($NoExtract) {
    if ($source.PSIsContainer) { Fail '-NoExtract solo sirve para un archivo, no para una carpeta.' }
    if ($source.Length -ge $MaxPartSize) { Fail 'El archivo pesa 2 GiB o más: publicalo sin -NoExtract para partirlo en volúmenes.' }
    $volumes = @($source)
    $extractedSize = $null
}
else {
    $sevenZipExe = Find-SevenZip $SevenZip
    $archive = Join-Path $OutputDir "$Id.7z"
    Get-ChildItem -LiteralPath $OutputDir -Filter "$Id.7z.*" -ErrorAction SilentlyContinue | Remove-Item -Force

    if ($source.PSIsContainer) {
        $extractedSize = (Get-ChildItem -LiteralPath $source.FullName -Recurse -File -Force | Measure-Object -Property Length -Sum).Sum
        $input7z = Join-Path $source.FullName '*'
    }
    else {
        $extractedSize = $source.Length
        $input7z = $source.FullName
    }
    if (-not $extractedSize) { $extractedSize = 0 }

    Write-Host "Comprimiendo con 7-Zip en volúmenes de $VolumeSize..." -ForegroundColor Cyan
    & $sevenZipExe a -t7z "-v$VolumeSize" "-mx=$CompressionLevel" -y $archive $input7z | Out-Host
    if ($LASTEXITCODE -ne 0) { Fail "7-Zip terminó con código $LASTEXITCODE." }

    $volumes = @(Get-ChildItem -LiteralPath $OutputDir -Filter "$Id.7z.*" | Sort-Object Name)
    if ($volumes.Count -eq 0) { Fail '7-Zip no generó volúmenes.' }
}

Write-Host 'Calculando SHA-256...' -ForegroundColor Cyan
$parts = @()
foreach ($volume in $volumes) {
    if ($volume.Length -ge $MaxPartSize) { Fail "$($volume.Name) pesa 2 GiB o más. Usá un -VolumeSize menor." }
    $parts += [pscustomobject][ordered]@{
        url    = Get-ReleaseUrl $tag $volume.Name
        size   = [long]$volume.Length
        sha256 = Get-Sha256 $volume.FullName
    }
    Write-Host ("  {0}  {1:N0} bytes" -f $volume.Name, $volume.Length)
}

# --- Actualizar manifest.json ----------------------------------------------------------
$item = [ordered]@{ id = $Id; name = $Name }
if ($Description) { $item.description = $Description }
$item.version = $Version
$item.extract = -not $NoExtract
$item.destFolder = $DestFolder
if (-not $NoExtract) { $item.extractedSize = [long]$extractedSize }
$item.parts = $parts

$newManifest = [ordered]@{
    schemaVersion = 1
    items         = @($otherItems + @([pscustomobject]$item))
}
$json = ConvertTo-Json -InputObject $newManifest -Depth 10
[IO.File]::WriteAllText($ManifestPath, $json + [Environment]::NewLine, (New-Object Text.UTF8Encoding $false))
Write-Host "manifest.json actualizado: $ManifestPath" -ForegroundColor Green

# --- Comandos para subir --------------------------------------------------------------
$files = ($volumes | ForEach-Object { '"' + $_.FullName + '"' }) -join ' '
Write-Host ''
Write-Host 'Siguiente paso: subí los archivos y después publicá el manifest.' -ForegroundColor Yellow
Write-Host ''
Write-Host "gh release create $tag --repo $Repo --title `"$Name v$Version`" --notes `"$Name versión $Version`""
Write-Host "gh release upload $tag $files --repo $Repo"
Write-Host ''
Write-Host 'Cuando termine la subida:'
Write-Host "git add `"$ManifestPath`""
Write-Host "git commit -m `"Publicar $Id v$Version`""
Write-Host 'git push'
