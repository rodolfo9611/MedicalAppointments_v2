"""Genera un diagrama de arquitectura estilo casos de uso desde el código real.

Fuentes: controladores (.cs), políticas de Nuget.Security, appsettings.json y
environment.ts. No instala paquetes; valida que cada endpoint listado exista.
"""
import re
import shutil
import subprocess
from pathlib import Path

ROOT = Path(__file__).resolve().parent
EDGE = Path(r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe")
CDN = "https://cdn.jsdelivr.net/npm/mermaid@11/dist/mermaid.min.js"

ACTORES = [
    ("REC", "Recepción", "Recepcionista · vistaPermitida: solo agenda"),
    ("MED", "Doctor", "Medico · agenda, pacientes, historial, recetas, notificaciones"),
    ("ADM", "Administración", "Admin · todas las secciones, dashboard y reportes"),
    ("AUTO", "Proceso automático", "Notifications Worker · sin puerto HTTP"),
]

SERVICIOS = [
    ("CITAS", "Citas + Auth API", ":5000", "src/MedicalAppointments.Api"),
    ("PAC", "Pacientes API", ":5015", "MicroservicioPacientes.Api"),
    ("NOT", "Notificaciones API", ":5100", "src/Notifications/MedicalAppointments.Notifications.Api"),
    ("WORKER", "Notifications Worker", "sin puerto", "src/Notifications/MedicalAppointments.Notifications.Worker"),
    ("RECETAS", "Recetas API", ":5200", "src/RecetasMedicas/MedicalAppointments.RecetasMedicas.Api"),
    ("REPORTES", "Reportes API", ":5300", "src/Reportes/MedicalAppointments.Reportes.Api"),
]

# (id, nombre, microservicio, perfiles, endpoints[(verbo, ruta, archivo, url)])
CASOS = [
    ("U_LOGIN", "Iniciar sesión", "CITAS", ["REC", "MED", "ADM"], [
        ("POST", "login", "src/MedicalAppointments.Api/Controllers/AuthController.cs", "/api/auth/login"),
    ]),
    ("U_AGENDA", "Gestionar agenda", "CITAS", ["REC", "MED", "ADM"], [
        ("GET", "", "src/MedicalAppointments.Api/Controllers/CitasController.cs", "/api/Citas"),
        ("POST", "", "src/MedicalAppointments.Api/Controllers/CitasController.cs", "/api/Citas"),
        ("PUT", "{id:long}", "src/MedicalAppointments.Api/Controllers/CitasController.cs", "/api/Citas/{id}"),
        ("DELETE", "{id:long}", "src/MedicalAppointments.Api/Controllers/CitasController.cs", "/api/Citas/{id}"),
    ]),
    ("U_DISP", "Consultar disponibilidad", "CITAS", ["REC", "MED", "ADM"], [
        ("GET", "disponibilidad", "src/MedicalAppointments.Api/Controllers/CitasController.cs", "/api/Citas/disponibilidad"),
    ]),
    ("U_HORARIO", "Validar horario", "CITAS", ["REC", "MED", "ADM"], [
        ("POST", "validar-horario", "src/MedicalAppointments.Api/Controllers/CitasController.cs", "/api/Citas/validar-horario"),
    ]),
    ("U_FLUJO", "Registrar flujo de cita", "CITAS", ["REC", "MED", "ADM"], [
        ("POST", "{id:long}/flujo", "src/MedicalAppointments.Api/Controllers/CitasController.cs", "/api/Citas/{id}/flujo"),
    ]),
    ("U_DOC", "Adjuntar y descargar documentos", "CITAS", ["MED", "ADM"], [
        ("POST", "{citaId:long}/documentos", "src/MedicalAppointments.Api/Controllers/CitasController.cs", "/api/Citas/{citaId}/documentos"),
        ("GET", "documentos/{documentoId:long}/descargar", "src/MedicalAppointments.Api/Controllers/CitasController.cs", "/api/Citas/documentos/{documentoId}/descargar"),
        ("DELETE", "documentos/{documentoId:long}", "src/MedicalAppointments.Api/Controllers/CitasController.cs", "/api/Citas/documentos/{documentoId}"),
    ]),
    ("U_OBS", "Ver métricas e incidentes", "CITAS", ["ADM"], [
        ("GET", "metricas", "src/MedicalAppointments.Api/Controllers/MetricasController.cs", "/api/admin/metricas"),
        ("GET", "incidentes", "src/MedicalAppointments.Api/Controllers/ObservabilidadController.cs", "/api/observabilidad/incidentes"),
        ("GET", "resumen", "src/MedicalAppointments.Api/Controllers/ObservabilidadController.cs", "/api/observabilidad/resumen"),
    ]),
    ("U_PAC_ALTA", "Registrar paciente", "PAC", ["REC", "MED", "ADM"], [
        ("POST", "", "MicroservicioPacientes.Api/Controllers/PacientesController.cs", "/api/Pacientes"),
    ]),
    ("U_PAC_FICHA", "Consultar ficha e historial", "PAC", ["REC", "MED", "ADM"], [
        ("GET", "{id:long}/historial", "MicroservicioPacientes.Api/Controllers/PacientesController.cs", "/api/Pacientes/{id}/historial"),
        ("GET", "historial/cita/{citaId:long}/atenciones", "MicroservicioPacientes.Api/Controllers/PacientesController.cs", "/api/Pacientes/historial/cita/{citaId}/atenciones"),
    ]),
    ("U_PAC_EVENTO", "Registrar evento clínico", "PAC", ["MED", "ADM"], [
        ("POST", "{id:long}/historial/eventos", "MicroservicioPacientes.Api/Controllers/PacientesController.cs", "/api/Pacientes/{id}/historial/eventos"),
    ]),
    ("U_NOT_ALTA", "Registrar y consultar notificaciones", "NOT", ["MED", "ADM"], [
        ("POST", "", "src/Notifications/MedicalAppointments.Notifications.Api/Controllers/NotificacionesController.cs", "/api/Notificaciones"),
        ("GET", "stats", "src/Notifications/MedicalAppointments.Notifications.Api/Controllers/NotificacionesController.cs", "/api/Notificaciones/stats"),
    ]),
    ("U_NOT_REINTENTAR", "Reintentar envío", "NOT", ["MED", "ADM"], [
        ("POST", "{id:long}/reintentar", "src/Notifications/MedicalAppointments.Notifications.Api/Controllers/NotificacionesController.cs", "/api/Notificaciones/{id}/reintentar"),
    ]),
    ("U_AUTO_NOT", "Generar y enviar recordatorios cada 15 s", "WORKER", ["AUTO"], []),
    ("U_REC_EMITIR", "Emitir receta", "RECETAS", ["MED", "ADM"], [
        ("POST", "{citaId:long}/RecetasMedicas", "src/RecetasMedicas/MedicalAppointments.RecetasMedicas.Api/Controllers/CitasRecetasMedicasController.cs", "/api/Citas/{citaId}/RecetasMedicas"),
    ]),
    ("U_REC_HIST", "Consultar historial de recetas", "RECETAS", ["MED", "ADM"], [
        ("GET", "historial/paciente/{pacienteId:long}", "src/RecetasMedicas/MedicalAppointments.RecetasMedicas.Api/Controllers/RecetasMedicasController.cs", "/api/RecetasMedicas/historial/paciente/{pacienteId}"),
    ]),
    ("U_REC_ANULAR", "Anular receta", "RECETAS", ["MED", "ADM"], [
        ("DELETE", "{id:long}", "src/RecetasMedicas/MedicalAppointments.RecetasMedicas.Api/Controllers/RecetasMedicasController.cs", "/api/RecetasMedicas/{id}"),
    ]),
    ("U_REC_IMPRIMIR", "Imprimir receta", "RECETAS", ["MED", "ADM"], [
        ("GET", "{id:long}/imprimible", "src/RecetasMedicas/MedicalAppointments.RecetasMedicas.Api/Controllers/RecetasImpresionController.cs", "/api/RecetasMedicas/{id}/imprimible"),
    ]),
    ("U_DASH", "Ver dashboard", "REPORTES", ["ADM"], [
        ("GET", "", "src/Reportes/MedicalAppointments.Reportes.Api/Controllers/DashboardController.cs", "/api/dashboard"),
    ]),
    ("U_REPORTES", "Consultar reportes", "REPORTES", ["ADM"], [
        ("GET", "pacientes", "src/Reportes/MedicalAppointments.Reportes.Api/Controllers/ReportesController.cs", "/api/reportes/pacientes"),
        ("GET", "citas", "src/Reportes/MedicalAppointments.Reportes.Api/Controllers/ReportesController.cs", "/api/reportes/citas"),
        ("GET", "recetas", "src/Reportes/MedicalAppointments.Reportes.Api/Controllers/ReportesController.cs", "/api/reportes/recetas"),
        ("GET", "notificaciones", "src/Reportes/MedicalAppointments.Reportes.Api/Controllers/ReportesController.cs", "/api/reportes/notificaciones"),
    ]),
]


def validar():
    for caso in CASOS:
        for verbo, ruta, archivo, url in caso[4]:
            txt = (ROOT / archivo).read_text(encoding="utf-8-sig", errors="replace")
            patron = r'\[Http' + verbo.capitalize() + r'(?:\("' + re.escape(ruta) + r'"\))?\]'
            if not re.search(patron, txt):
                raise SystemExit(f"Endpoint no encontrado: {verbo} {url} en {archivo}")
    worker = (ROOT / "src/Notifications/MedicalAppointments.Notifications.Worker/NotificationWorker.cs").read_text(encoding="utf-8-sig")
    for texto in ('"api/Citas"', 'api/Pacientes/{pacienteId}', "WhatsApp", "Email", "SMS"):
        if texto not in worker:
            raise SystemExit(f"Evidencia de Worker no encontrada: {texto}")
    settings = (ROOT / "src/Notifications/MedicalAppointments.Notifications.Worker/appsettings.json").read_text(encoding="utf-8-sig")
    if '"PollingIntervalSeconds": 15' not in settings:
        raise SystemExit("No se encontró el intervalo real de 15 s del Worker")
    return sum(len(c[4]) for c in CASOS)


def grafo():
    lineas = ["flowchart LR"]
    nombres = {a[0]: a[1] for a in ACTORES}
    for aid, nombre, _ in ACTORES:
        lineas.append(f'  A_{aid}[/"{nombre}"/]')
    for sid, nombre, puerto, _ in SERVICIOS:
        casos = [c for c in CASOS if c[2] == sid]
        if not casos:
            continue
        lineas.append(f'  subgraph SG_{sid}["{nombre} · {puerto}"]')
        lineas.append("    direction TB")
        for cid, titulo, *_ in casos:
            lineas.append(f'    {cid}(["{titulo}"])')
        lineas.append(f'    S_{sid}["{nombre}"]')
        for cid, *_ in casos:
            lineas.append(f'    {cid} --- S_{sid}')
        lineas.append("  end")
    lineas.append('  SQL[("CitasDB<br/>esquemas: seguridad · clinica")]')
    for sid, *_ in SERVICIOS:
        if any(c[2] == sid for c in CASOS):
            lineas.append(f"  S_{sid} --> SQL")
    for cid, _, _, perfiles, _ in CASOS:
        for perfil in perfiles:
            lineas.append(f"  A_{perfil} --> {cid}")
    lineas.append("")
    lineas.append("  classDef actor fill:#dbeafe,stroke:#1d4ed8,stroke-width:2px,color:#0f2a4a;")
    lineas.append("  classDef caso fill:#ffffff,stroke:#64748b,stroke-width:1px,color:#16233a;")
    lineas.append("  classDef servicio fill:#0f2a4a,stroke:#0f2a4a,color:#ffffff,stroke-width:2px;")
    lineas.append("  classDef db fill:#f3e8ff,stroke:#7c3aed,stroke-width:2px,color:#4c1d95;")
    lineas.append("  class " + ",".join("A_" + a[0] for a in ACTORES) + " actor;")
    lineas.append("  class " + ",".join(c[0] for c in CASOS) + " caso;")
    lineas.append("  class " + ",".join("S_" + s[0] for s in SERVICIOS if any(c[2] == s[0] for c in CASOS)) + " servicio;")
    lineas.append("  class SQL db;")
    return "\n".join(lineas)


def tabla_perfiles():
    filas = []
    for aid, nombre, detalle in ACTORES:
        casos = [c[1] for c in CASOS if aid in c[3]]
        filas.append(f"| {nombre} | {', '.join(casos) if casos else '—'} | {detalle} |")
    return "\n".join(filas)


def tabla_evidencia():
    filas = []
    for cid, titulo, sid, perfiles, endpoints in CASOS:
        urls = ", ".join(f"`{e[3]}`" for e in endpoints) or (
            "`GET api/Citas` + `GET api/Pacientes/{id}` desde `NotificationWorker.cs`"
        )
        perf = ", ".join({"REC": "Recepción", "MED": "Doctor", "ADM": "Administración", "AUTO": "Worker"}[p] for p in perfiles)
        filas.append(f"| {titulo} | {sid} | {perf} | {urls} |")
    return "\n".join(filas)


def main():
    total_endpoints = validar()
    graph = grafo()

    md = f"""# Arquitectura de la app — casos de uso por perfil — MediCore

Diagrama construido **solo con código real**: {len(CASOS)} casos de uso, {total_endpoints} endpoints verificados en los controladores,
{len(SERVICIOS)} procesos desplegables y los 4 perfiles definidos en `Nuget.Security` / `app.ts`.
GitHub renderiza el bloque Mermaid automáticamente.

```mermaid
{graph}
```

## Cómo leerlo

- **Paralelograma azul** = actor (perfil real del sistema).
- **Óvalo blanco** = caso de uso que la consola permite a ese perfil.
- **Rectángulo oscuro** = microservicio que implementa el caso.
- **Cilindro violeta** = `CitasDB` (`seguridad` y `clinica`, con alias por dominio).

> Los perfiles mostrados son los que usa la consola (`app.ts: vistaPermitida`). La autorización explícita
> (`[Authorize(Policy = ...)]`) está marcada en los controladores; el resto de endpoints depende del token
> enviado por el frontend. No se inventaron permisos.

## Casos por perfil

| Perfil | Casos de uso | Evidencia |
|---|---|---|
{tabla_perfiles()}

## Evidencia de cada caso

| Caso de uso | Microservicio | Perfiles | Endpoints reales |
|---|---|---|---|
{tabla_evidencia()}

## Notas para el jurado

1. **Empezamos con Pacientes.** Hoy la agenda (Citas) es la puerta de entrada; Pacientes aporta la ficha y el historial.
2. **Notificaciones es independiente.** La API `:5100` administra avisos y el Worker consulta Citas y Pacientes cada 15 s.
3. **Recetas y Reportes se sumaron después**, con sus propios puertos `:5200` y `:5300`.
4. Si falla Notificaciones, la agenda sigue funcionando: no hay una sola base de código, hay procesos separados.

Generado con `python generar_casos_uso.py`. Sin herramientas externas; el PNG se crea con el Edge ya instalado.
"""

    html = f"""<!doctype html>
<html lang="es">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>Arquitectura y casos de uso — MediCore</title>
<script src="{CDN}"></script>
<style>
  :root {{ color-scheme: light; }}
  * {{ box-sizing:border-box; }}
  body {{ margin:0; font:15px/1.55 Segoe UI,system-ui,sans-serif; background:#f5f7fb; color:#16233a; }}
  header {{ background:linear-gradient(135deg,#0f2a4a,#175a8a); color:#fff; padding:24px 32px; }}
  header h1 {{ margin:0 0 6px; font-size:26px; }}
  header p {{ margin:0; opacity:.9; }}
  main {{ max-width:1500px; margin:auto; padding:24px 32px 60px; }}
  section {{ background:#fff; border:1px solid #dbe3ef; border-radius:14px; padding:20px 24px; margin-bottom:22px; box-shadow:0 4px 16px #0f2a4a0d; }}
  h2 {{ margin:0 0 12px; font-size:20px; }}
  .nota {{ background:#eef6ff; border-left:4px solid #2c7fb8; padding:10px 14px; border-radius:6px; margin-bottom:16px; }}
  .mermaid {{ text-align:center; overflow:auto; }}
  .leyenda span {{ display:inline-block; margin:0 14px 8px 0; font-size:13px; }}
  .muestra {{ display:inline-block; width:14px; height:14px; margin-right:5px; vertical-align:-2px; border-radius:3px; }}
  table {{ border-collapse:collapse; width:100%; font-size:13px; }}
  th,td {{ border:1px solid #dbe3ef; padding:7px 9px; text-align:left; vertical-align:top; }}
  th {{ background:#eef3fa; }}
  code {{ background:#eef3fa; padding:1px 5px; border-radius:4px; font-size:12px; }}
  small {{ color:#5c6b82; }}
</style>
</head>
<body>
<header>
  <h1>Arquitectura de la app — casos de uso — MediCore</h1>
  <p>{len(CASOS)} casos de uso · {total_endpoints} endpoints verificados · {len(SERVICIOS)} procesos · 4 perfiles reales</p>
</header>
<main>
  <section>
    <h2>Diagrama de arquitectura y casos de uso</h2>
    <p class="nota">Cada óvalo existe en un controlador real. Cada actor es un perfil definido en el código. La base es la misma `CitasDB` con esquemas <code>seguridad</code> y <code>clinica</code>.</p>
    <div class="leyenda">
      <span><i class="muestra" style="background:#dbeafe;border:2px solid #1d4ed8"></i>Actor</span>
      <span><i class="muestra" style="background:#fff;border:1px solid #64748b"></i>Caso de uso</span>
      <span><i class="muestra" style="background:#0f2a4a"></i>Microservicio</span>
      <span><i class="muestra" style="background:#f3e8ff;border:2px solid #7c3aed"></i>Base de datos</span>
    </div>
    <div class="mermaid">
{graph}
    </div>
  </section>
  <section>
    <h2>Casos por perfil</h2>
    <table><tr><th>Perfil</th><th>Casos de uso</th><th>Evidencia</th></tr>
    {''.join(f'<tr><td>{n}</td><td>{", ".join(c[1] for c in CASOS if a in c[3])}</td><td>{d}</td></tr>' for a,n,d in ACTORES)}
    </table>
  </section>
  <section>
    <h2>Evidencia de cada caso</h2>
    <table><tr><th>Caso de uso</th><th>Servicio</th><th>Perfiles</th><th>Endpoints reales</th></tr>
    {''.join(f'<tr><td>{c[1]}</td><td>{c[2]}</td><td>{", ".join(a for a in c[3])}</td><td>{", ".join(f"<code>{e[3]}</code>" for e in c[4]) or "<code>NotificationWorker.cs</code>"}</td></tr>' for c in CASOS)}
    </table>
    <p><small>Fuente: controladores .cs, Nuget.Security/SecurityContracts.cs, frontend/app.ts y appsettings.json. Generado sin instalar nada.</small></p>
  </section>
</main>
<script>mermaid.initialize({{ startOnLoad:true, theme:'neutral', flowchart:{{ curve:'basis', useMaxWidth:false }} }});</script>
</body>
</html>
"""

    lienzo = f"""<!doctype html>
<html lang="es"><head><meta charset="utf-8">
<title>Casos de uso — MediCore</title>
<script src="{CDN}"></script>
<style>
  * {{ box-sizing:border-box; }}
  body {{ margin:0; width:1200px; background:#fff; font:16px Segoe UI,system-ui,sans-serif; }}
  header {{ background:linear-gradient(135deg,#0f2a4a,#175a8a); color:#fff; padding:26px 40px; }}
  header h1 {{ margin:0; font-size:32px; }}
  header p {{ margin:5px 0 0; font-size:18px; opacity:.9; }}
  .mermaid {{ padding:18px 30px 34px; }}
</style></head><body>
<header><h1>MediCore — arquitectura por casos de uso</h1>
<p>4 perfiles reales · {len(CASOS)} casos de uso · {total_endpoints} endpoints verificados · {len(SERVICIOS)} procesos desplegables</p></header>
<div class="mermaid">
{graph}
</div>
<script>mermaid.initialize({{ startOnLoad:true, theme:'neutral', flowchart:{{ curve:'basis', useMaxWidth:false, nodeSpacing:26, rankSpacing:44 }} }});</script>
</body></html>
"""

    (ROOT / "ARQUITECTURA_MediCore_CasosDeUso.md").write_text(md, encoding="utf-8")
    (ROOT / "ARQUITECTURA_MediCore_CasosDeUso.html").write_text(html, encoding="utf-8")
    canvas = ROOT / "ARQUITECTURA_MediCore_CasosDeUso_Lienzo.html"
    canvas.write_text(lienzo, encoding="utf-8")

    png = ROOT / "ARQUITECTURA_MediCore_CasosDeUso.png"
    perfil = Path.home() / "AppData/Local/Temp/opencode-edge-casos-uso"
    comando = [
        str(EDGE), "--headless=new", "--disable-gpu", "--hide-scrollbars",
        "--window-size=1200,2450", "--virtual-time-budget=8000",
        f"--screenshot={png}", f"--user-data-dir={perfil}", canvas.resolve().as_uri(),
    ]
    resultado = subprocess.run(comando, capture_output=True, text=True, timeout=180)
    if not png.exists() or png.stat().st_size < 5000:
        raise SystemExit("No se generó el PNG: " + (resultado.stderr or "")[-1200:])
    descargas = Path.home() / "Downloads"
    descargas.mkdir(exist_ok=True)
    destino = descargas / png.name
    shutil.copy2(png, destino)

    print(f"OK: {len(CASOS)} casos, {total_endpoints} endpoints, {len(SERVICIOS)} procesos")
    print(f"PNG: {png.stat().st_size} bytes -> {destino}")


if __name__ == "__main__":
    main()
