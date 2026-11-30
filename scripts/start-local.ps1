$ErrorActionPreference = 'Stop'

# Levanta la demo completa sin dejar terminales abiertas.
# Los procesos quedan en segundo plano y sus salidas se escriben en logs\.
# Citas/Auth se inicia primero y se espera a que escuche antes de lanzar los demas,
# para que solo un servicio cree CitasDB cuando no existe.
$raiz = Split-Path -Parent $PSScriptRoot
$logs = Join-Path $raiz 'logs'
New-Item -ItemType Directory -Force -Path $logs | Out-Null

# Serilog comparte logs/clinica-YYYYMMDD.txt entre todas las APIs y el Worker.
$env:MEDICORE_LOG_DIR = $logs

function Esperar-Puerto {
    param(
        [int]$Puerto,
        [int]$Segundos = 90
    )

    for ($i = 0; $i -lt ($Segundos * 2); $i++) {
        if (Get-NetTCPConnection -LocalPort $Puerto -State Listen -ErrorAction SilentlyContinue) {
            return $true
        }
        Start-Sleep -Milliseconds 500
    }
    return $false
}

Write-Host 'Compilando solucion...'
& dotnet build (Join-Path $raiz 'MedicalAppointments.sln') --no-restore | Out-Host
if ($LASTEXITCODE -ne 0) { throw 'La compilacion fallo. Revisa la salida anterior.' }

function Get-CadenaCitasDb {
    $config = Get-Content (Join-Path $raiz 'src\MedicalAppointments.Api\appsettings.json') -Raw | ConvertFrom-Json
    return [string]$config.ConnectionStrings.CitasDB
}

function Invoke-SqlArchivo {
    param(
        [string]$Cadena,
        [string]$Archivo
    )

    $script = Get-Content $Archivo -Raw -Encoding UTF8
    $lotes = [regex]::Split($script, '(?im)^[ \t]*GO[ \t]*\r?$')
    $cn = New-Object System.Data.SqlClient.SqlConnection($Cadena)
    $cn.Open()
    try {
        foreach ($lote in $lotes) {
            if ([string]::IsNullOrWhiteSpace($lote)) { continue }
            $cmd = $cn.CreateCommand()
            $cmd.CommandText = $lote
            $cmd.CommandTimeout = 120
            $cmd.ExecuteNonQuery() | Out-Null
        }
    }
    finally {
        $cn.Close()
    }
}

# Prepara el esquema ANTES de levantar los servicios. Si la BD no existe se crea
# desde el DDL generado; si ya existe se aplica la migracion idempotente.
Write-Host 'Preparando CitasDB...'
$cadena = Get-CadenaCitasDb
$cadenaMaster = [regex]::Replace($cadena, 'Database=[^;]+', 'Database=master')
$cnMaster = New-Object System.Data.SqlClient.SqlConnection($cadenaMaster)
$cnMaster.Open()
$cmdMaster = $cnMaster.CreateCommand()
$cmdMaster.CommandText = "SELECT CASE WHEN DB_ID('CitasDB') IS NULL THEN 0 ELSE 1 END"
$existe = [int]$cmdMaster.ExecuteScalar()
$cnMaster.Close()

if ($existe -eq 0) {
    $cmdMaster.CommandText = 'CREATE DATABASE [CitasDB]'
    $cnMaster.Open()
    try { $cmdMaster.ExecuteNonQuery() | Out-Null }
    finally { $cnMaster.Close() }
    Invoke-SqlArchivo $cadena (Join-Path $raiz 'database\EsquemaCoherente.sql')
    Write-Host 'CitasDB creada desde database\EsquemaCoherente.sql.'
}
else {
    Invoke-SqlArchivo $cadena (Join-Path $raiz 'database\MigracionClinicaUnificada.sql')
    Write-Host 'Migracion unificada aplicada a CitasDB.'
}

$servicios = @(
    [pscustomobject]@{ Nombre = 'Citas-Auth';            Tipo = 'dotnet'; Proyecto = 'src/MedicalAppointments.Api';                              DLL = 'MedicalAppointments.Api.dll';                   Puerto = 5000 },
    [pscustomobject]@{ Nombre = 'Pacientes';             Tipo = 'dotnet'; Proyecto = 'MicroservicioPacientes.Api';                              DLL = 'MicroservicioPacientes.Api.dll';                 Puerto = 5015 },
    [pscustomobject]@{ Nombre = 'Notificaciones';        Tipo = 'dotnet'; Proyecto = 'src/Notifications/MedicalAppointments.Notifications.Api';   DLL = 'MedicalAppointments.Notifications.Api.dll';      Puerto = 5100 },
    [pscustomobject]@{ Nombre = 'Notificaciones-Worker'; Tipo = 'dotnet'; Proyecto = 'src/Notifications/MedicalAppointments.Notifications.Worker';DLL = 'MedicalAppointments.Notifications.Worker.dll';   Puerto = 0 },
    [pscustomobject]@{ Nombre = 'Recetas';               Tipo = 'dotnet'; Proyecto = 'src/RecetasMedicas/MedicalAppointments.RecetasMedicas.Api'; DLL = 'MedicalAppointments.RecetasMedicas.Api.dll';      Puerto = 5200 },
    [pscustomobject]@{ Nombre = 'Reportes';              Tipo = 'dotnet'; Proyecto = 'src/Reportes/MedicalAppointments.Reportes.Api';           DLL = 'MedicalAppointments.Reportes.Api.dll';          Puerto = 5300 },
    [pscustomobject]@{ Nombre = 'Frontend';              Tipo = 'npm';    Proyecto = 'frontend';                                              DLL = '';                                               Puerto = 4200 }
)

$pidFile = Join-Path $logs 'pid.local.json'
$previos = @()
if (Test-Path $pidFile) {
    $datos = Get-Content $pidFile -Raw | ConvertFrom-Json
    if ($datos.PSObject.Properties.Name -contains 'Servicios') {
        $previos = @($datos.Servicios)
    }
    else {
        $previos = @($datos)
    }
}

$arranques = @()

foreach ($s in $servicios) {
    $dir = Join-Path $raiz ($s.Proyecto -replace '/', '\')

    if ($s.Puerto -gt 0) {
        $escuchando = Get-NetTCPConnection -LocalPort $s.Puerto -State Listen -ErrorAction SilentlyContinue |
                      Select-Object -First 1
        if ($escuchando) {
            $arranques += [pscustomobject]@{ Nombre = $s.Nombre; Id = $escuchando.OwningProcess; Puerto = $s.Puerto }
            Write-Host "$($s.Nombre): ya esta escuchando en $($s.Puerto) (PID $($escuchando.OwningProcess)). Se reutiliza."
            continue
        }
    }
    else {
        $previo = $previos | Where-Object { $_.Nombre -eq $s.Nombre } | Select-Object -First 1
        if ($previo -and (Get-Process -Id $previo.Id -ErrorAction SilentlyContinue)) {
            $arranques += $previo
            Write-Host "$($s.Nombre): ya esta corriendo (PID $($previo.Id)). Se reutiliza."
            continue
        }
    }

    if ($s.Tipo -eq 'npm') {
        if (-not (Test-Path (Join-Path $dir 'node_modules'))) {
            throw 'Falta frontend\node_modules. Ejecuta "npm install" dentro de frontend antes de continuar.'
        }
        $env:ASPNETCORE_ENVIRONMENT = 'Development'
        $argumentos = '/c npm start'
        $archivo = 'cmd.exe'
    }
    else {
        $dll = Join-Path $dir ('bin\Debug\net9.0\' + $s.DLL)
        if (-not (Test-Path $dll)) { throw "No se encontro: $dll" }

        $env:ASPNETCORE_ENVIRONMENT = 'Development'
        if ($s.Puerto -gt 0) {
            $env:ASPNETCORE_URLS = "http://localhost:$($s.Puerto)"
        }
        else {
            Remove-Item Env:ASPNETCORE_URLS -ErrorAction SilentlyContinue
        }

        $argumentos = '"' + $dll + '"'
        $archivo = 'dotnet'
    }

    $out = Join-Path $logs ($s.Nombre + '.out.log')
    $err = Join-Path $logs ($s.Nombre + '.err.log')

    $proceso = Start-Process -FilePath $archivo `
                             -ArgumentList $argumentos `
                             -WorkingDirectory $dir `
                             -WindowStyle Hidden `
                             -RedirectStandardOutput $out `
                             -RedirectStandardError $err `
                             -PassThru

    $arranques += [pscustomobject]@{ Nombre = $s.Nombre; Id = $proceso.Id; Puerto = $s.Puerto }
    Write-Host "$($s.Nombre): iniciado (PID $($proceso.Id)). Log: $err"

    if ($s.Puerto -gt 0) {
        if (-not (Esperar-Puerto $s.Puerto 90)) {
            Write-Warning "$($s.Nombre) no quedo escuchando en $($s.Puerto). Revisa logs\$($s.Nombre).err.log"
            @{ Servicios = @($arranques) } | ConvertTo-Json -Depth 4 | Set-Content $pidFile
            if ($s.Nombre -eq 'Citas-Auth') {
                Write-Host 'Se detiene el arranque: Citas/Auth es obligatorio para el login.'
                exit 0
            }
        }
    }
}

@{ Servicios = @($arranques) } | ConvertTo-Json -Depth 4 | Set-Content $pidFile

# El seed demo se aplica DESPUES de levantar Pacientes: en una BD nueva ese
# servicio siembra los 10 pacientes y las citas demo tienen FK a Pacientes.
# El script es idempotente, así que en BDs existentes no duplica registros.
Invoke-SqlArchivo $cadena (Join-Path $raiz 'database\DatosDemoReportes.sql')
Write-Host 'Datos demo de reportes aplicados.'

foreach ($puerto in 5000, 4200) {
    if (-not (Esperar-Puerto $puerto 5)) {
        Write-Warning "El puerto $puerto no esta escuchando. Revisa logs\."
    }
}

Write-Host ''
Write-Host 'Listo para la presentacion:'
Write-Host '  Frontend: http://localhost:4200'
Write-Host '  Login:    http://localhost:5000/api/auth/login'
Write-Host '  Usuarios: medico / 123, recepcionista / 123'
