$ErrorActionPreference = 'Stop'

# Detiene todos los procesos levantados por start-local.ps1.
$raiz = Split-Path -Parent $PSScriptRoot
$pidFile = Join-Path $raiz 'logs\pid.local.json'

if (-not (Test-Path $pidFile)) {
    Write-Host 'No hay servicios registrados por start-local.ps1.'
    exit
}

$datos = Get-Content $pidFile -Raw | ConvertFrom-Json
$procesos = @($datos.Servicios)

foreach ($p in $procesos) {
    if (Get-Process -Id $p.Id -ErrorAction SilentlyContinue) {
        # /T tambien cierra los hijos (por ejemplo, el node hijo de npm start).
        & taskkill.exe /PID ([int]$p.Id) /T /F | Out-Null
        Write-Host "$($p.Nombre): detenido (PID $($p.Id))."
    }
    else {
        Write-Host "$($p.Nombre): ya no estaba corriendo."
    }
}

Remove-Item $pidFile
Write-Host 'Servicios detenidos.'
