# Publica Orfeón en Azure Static Web Apps desde esta PC.
# Uso:           ./herramientas/publicar.ps1
# Solo compilar: ./herramientas/publicar.ps1 -SoloPreparar
param([switch]$SoloPreparar)

$ErrorActionPreference = 'Stop'
$raiz = Split-Path $PSScriptRoot -Parent
$salida = Join-Path $raiz 'publicacion'

function Invoke-Paso([string]$nombre, [scriptblock]$accion) {
    Write-Host "`n> $nombre" -ForegroundColor Cyan
    & $accion
    # Un programa externo no lanza excepción al fallar: hay que mirar su código de salida.
    if ($LASTEXITCODE -ne 0) { throw "Falló: $nombre. No se publicó nada." }
}

Push-Location $raiz
try {
    if (Test-Path $salida) { Remove-Item $salida -Recurse -Force }

    Invoke-Paso 'Pruebas' { dotnet test tests/Orfeon.Tests --nologo -v q }
    Invoke-Paso 'Compilar la app' { dotnet publish src/Orfeon.App -c Release -o "$salida/app" --nologo -v q }
    Invoke-Paso 'Compilar la API' { dotnet publish src/Orfeon.Api -c Release -o "$salida/api" --nologo -v q }

    # Configuración que solo sirve en esta PC
    Remove-Item "$salida/app/wwwroot/appsettings.Development.json*"

    # Última revisión: ni claves ni partituras deben salir de aquí
    $prohibidos = Get-ChildItem $salida -Recurse -File -Include 'local.settings*', '*.pdf'
    if ($prohibidos) { throw "No se publica: hay archivos privados en la salida: $($prohibidos.Name -join ', ')" }

    if ($SoloPreparar) { Write-Host "`nTodo listo en $salida" -ForegroundColor Green; return }

    # El token se escribe oculto y no se guarda en ningún archivo.
    $token = Read-Host "`nPega el token de implementación de Azure" -AsSecureString
    $env:SWA_CLI_DEPLOYMENT_TOKEN = [Net.NetworkCredential]::new('', $token).Password

    Invoke-Paso 'Publicar en Azure' {
        npx --yes '@azure/static-web-apps-cli@2.1.0' deploy "$salida/app/wwwroot" `
            --api-location "$salida/api" --api-language dotnetisolated --api-version 10.0 --env production
    }
}
finally {
    Remove-Item Env:SWA_CLI_DEPLOYMENT_TOKEN -ErrorAction SilentlyContinue
    Pop-Location
}
