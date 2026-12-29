# Sube a Azure las partituras nuevas o cambiadas y envía el catálogo a la rama dev.
# La app se publica después, al pasar dev a master con un pull request.
# Uso, después de AgregarPartitura:  ./herramientas/publicar-partituras.ps1
# La primera vez hay que iniciar sesión con: az login
param([string]$Grupo = 'rg-orfeon')

$ErrorActionPreference = 'Stop'
$catalogo = 'src/Orfeon.App/wwwroot/catalogo.json'

function Invoke-Paso([string]$nombre, [scriptblock]$accion) {
    Write-Host "`n> $nombre" -ForegroundColor Cyan
    & $accion
    if ($LASTEXITCODE -ne 0) { throw "Falló: $nombre. Me detuve ahí." }
}

Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    if ((git branch --show-current) -ne 'dev') { throw 'Cámbiate a la rama dev.' }

    Invoke-Paso 'Pruebas' { dotnet test tests/Orfeon.Tests --nologo -v q }

    # La clave se pide a Azure en el momento y solo vive en memoria.
    $cuentas = @(az storage account list -g $Grupo --query '[].name' -o tsv)
    if ($LASTEXITCODE -ne 0) { throw 'Azure no respondió. Inicia sesión con: az login' }
    if ($cuentas.Count -ne 1) { throw "Esperaba una sola cuenta de almacenamiento en $Grupo y hay $($cuentas.Count)." }
    $env:PARTITURAS_STORAGE = az storage account show-connection-string -g $Grupo -n $cuentas[0] --query connectionString -o tsv
    if (-not $env:PARTITURAS_STORAGE) { throw 'No se pudo leer la conexión del almacenamiento.' }

    # Primero los PDF y después el catálogo: así la app nunca ofrece un canto que no se puede descargar.
    Invoke-Paso 'Subir partituras' { dotnet run herramientas/SubirPartituras.cs }

    git diff --quiet HEAD -- $catalogo
    if ($LASTEXITCODE -ne 0) {
        Invoke-Paso 'Guardar el catálogo' { git commit -m 'Actualizar partituras' -- $catalogo }
    }
    Invoke-Paso 'Enviar a dev' { git push origin dev }
    Write-Host "`nListo. Para publicarlo, abre un pull request de dev a master." -ForegroundColor Green
}
finally {
    Remove-Item Env:PARTITURAS_STORAGE -ErrorAction SilentlyContinue
    Pop-Location
}
