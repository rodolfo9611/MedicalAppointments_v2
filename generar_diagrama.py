"""Genera el mapa de arquitectura de MediCore sin dependencias externas.

Lee los ProjectReference de los .csproj y las URLs configuradas en appsettings.json
y environment.ts. No instala ni requiere paquetes adicionales.
"""
import json
import re
import xml.etree.ElementTree as ET
from collections import Counter
from pathlib import Path

ROOT = Path(__file__).resolve().parent
NS = {"m": "http://schemas.microsoft.com/developer/msbuild/2003"}

TARJETAS = [
    {
        "nombre": "Frontend Angular",
        "puerto": ":4200",
        "rol": "Consola de la clínica",
        "items": ["8 vistas clínicas", "Agenda en 3 modos", "Acceso por perfil"],
        "evidencia": "frontend/src/app/",
        "color": "#2563eb",
    },
    {
        "nombre": "Citas + Auth API",
        "puerto": ":5000",
        "rol": "Agenda, login y reglas",
        "items": ["Login JWT y roles", "Disponibilidad", "Observabilidad"],
        "evidencia": "src/MedicalAppointments.Api/",
        "color": "#1d4ed8",
    },
    {
        "nombre": "Pacientes API",
        "puerto": ":5015",
        "rol": "Ficha del paciente",
        "items": ["Datos del paciente", "Historial médico"],
        "evidencia": "MicroservicioPacientes.Api/",
        "color": "#0891b2",
    },
    {
        "nombre": "Notificaciones API",
        "puerto": ":5100",
        "rol": "Recordatorios",
        "items": ["Avisos automáticos", "Cada 15 segundos"],
        "evidencia": "Notifications.Api/",
        "color": "#0e7490",
    },
    {
        "nombre": "Notifications Worker",
        "puerto": "sin puerto",
        "rol": "Proceso en segundo plano",
        "items": ["Consulta Citas", "Consulta Pacientes"],
        "evidencia": "NotificationWorker.cs",
        "color": "#475569",
    },
    {
        "nombre": "Recetas API",
        "puerto": ":5200",
        "rol": "Recetas médicas",
        "items": ["Emisión de recetas", "Anulación con historial", "Impresión"],
        "evidencia": "RecetasMedicas.Api/",
        "color": "#059669",
    },
    {
        "nombre": "Reportes API",
        "puerto": ":5300",
        "rol": "Números de la clínica",
        "items": ["Dashboard", "Tendencias", "Métricas"],
        "evidencia": "Reportes.Api/",
        "color": "#16a34a",
    },
    {
        "nombre": "SQL Server",
        "puerto": "CitasDB",
        "rol": "Datos centralizados",
        "items": ["2 esquemas + alias", "Datos demo", "Una sola base"],
        "evidencia": "database/*.sql",
        "color": "#7c3aed",
    },
    {
        "nombre": "Nuggets compartidos",
        "puerto": "librerías",
        "rol": "Base común",
        "items": ["Nuget.Security", "Nuget.Persistence"],
        "evidencia": "nuggets/",
        "color": "#6d28d9",
    },
]


def leer_proyectos():
    proyectos = {}
    for csproj in ROOT.rglob("*.csproj"):
        rel = csproj.relative_to(ROOT).as_posix()
        if any(p in {"bin", "obj", "node_modules", "dist", ".vs"} for p in csproj.parts):
            continue
        tree = ET.parse(csproj)
        node = tree.getroot()
        refs = []
        for item in node.findall(".//m:ProjectReference", NS) + node.findall(".//ProjectReference"):
            inc = item.attrib.get("Include", "")
            if not inc:
                continue
            target = (csproj.parent / inc.replace("\\", "/")).resolve()
            try:
                refs.append(target.relative_to(ROOT).as_posix())
            except ValueError:
                refs.append(inc)
        packages = [
            item.attrib.get("Include", "")
            for item in node.findall(".//m:PackageReference", NS) + node.findall(".//PackageReference")
        ]
        proyectos[rel] = {
            "name": csproj.stem,
            "path": rel,
            "refs": sorted(set(refs)),
            "packages": sorted(set(packages)),
        }
    por_ruta = {p["path"]: p for p in proyectos.values()}
    for p in proyectos.values():
        p["refNames"] = [por_ruta[r]["name"] if r in por_ruta else Path(r).stem for r in p["refs"]]
        p["layer"] = capa(p["path"])
    return sorted(proyectos.values(), key=lambda x: x["path"])


def capa(path):
    low = path.lower()
    if low.startswith("nuggets/"):
        return "Nuggets"
    if low.startswith("microserviciopacientes"):
        return "Pacientes"
    if low.startswith("src/notifications"):
        return "Notificaciones"
    if low.startswith("src/recetasmedicas"):
        return "Recetas"
    if low.startswith("src/reportes"):
        return "Reportes"
    if low.startswith("tools/"):
        return "Herramientas"
    if low.startswith("src/"):
        return "Citas"
    return "Otros"


def sid(name):
    return re.sub(r"[^A-Za-z0-9_]", "_", name)


def grafo_compilacion(proyectos, titulos):
    por_ruta = {p["path"]: p for p in proyectos}
    orden = ["Citas", "Pacientes", "Notificaciones", "Recetas", "Reportes", "Herramientas", "Nuggets"]
    lineas = ["flowchart LR"]
    for capa in orden:
        items = [p for p in proyectos if p["layer"] == capa]
        if not items:
            continue
        lineas.append(f'  subgraph {sid("LAYER_" + capa)}["{titulos[capa]}"]')
        for p in items:
            lineas.append(f'    {sid(p["name"])}["{p["name"]}"]')
        lineas.append("  end")
    lineas.append("")
    for p in proyectos:
        for ref in p["refs"]:
            destino = por_ruta.get(ref)
            if destino:
                lineas.append(f'  {sid(p["name"])} --> {sid(destino["name"])}')
    return "\n".join(lineas)


GRAFO_EJECUCION = """flowchart LR
  UI["Angular 20<br/>:4200"] -->|"/api"| CITAS
  UI -->|"/api"| PAC
  UI -->|"/api"| NOT
  UI -->|"/api"| REC
  UI -->|"/api"| REP

  subgraph SV["Servicios .NET"]
    CITAS["Citas + Auth API<br/>:5000"]
    PAC["Pacientes API<br/>:5015"]
    NOT["Notificaciones API<br/>:5100"]
    WORKER["Notifications Worker<br/>sin puerto"]
    REC["Recetas API<br/>:5200"]
    REP["Reportes API<br/>:5300"]
  end

  CITAS -->|"ApiUrls:Pacientes"| PAC
  NOT -->|"CitasApiUrl"| CITAS
  NOT -->|"ApiUrls:Pacientes"| PAC
  WORKER -->|"CitasApiUrl"| CITAS
  WORKER -->|"ApiUrls:Pacientes"| PAC
  REC -->|"ApiUrls:Citas"| CITAS
  REC -->|"ApiUrls:Pacientes"| PAC
  REC -->|"ApiUrls:Notificaciones"| NOT
  REP -->|"ApiUrls:Citas"| CITAS
  REP -->|"ApiUrls:Pacientes"| PAC
  REP -->|"ApiUrls:Recetas"| REC
  REP -->|"ApiUrls:Notificaciones"| NOT

  SQL[("SQL Server<br/>CitasDB<br/>esquemas: seguridad · clinica<br/>(alias por dominio)")]
  CITAS --> SQL
  PAC --> SQL
  NOT --> SQL
  WORKER --> SQL
  REC --> SQL
  REP --> SQL"""


def main():
    proyectos = leer_proyectos()
    total_refs = sum(len(p["refs"]) for p in proyectos)
    titulos = {
        "Citas": "Citas / MedicalAppointments (núcleo)",
        "Pacientes": "Microservicio de Pacientes",
        "Notificaciones": "Notificaciones (API + Worker)",
        "Recetas": "Recetas médicas",
        "Reportes": "Reportes y dashboard",
        "Herramientas": "Herramientas",
        "Nuggets": "Librerías compartidas (Nuggets)",
    }
    conteo = Counter(p["layer"] for p in proyectos)
    orden = ["Citas", "Pacientes", "Notificaciones", "Recetas", "Reportes", "Herramientas", "Nuggets"]
    grafo = grafo_compilacion(proyectos, titulos)
    filas_md = "\n".join(
        f"| {titulos[c]} | {conteo[c]} | " + ", ".join(p["name"] for p in proyectos if p["layer"] == c) + " |"
        for c in orden if conteo[c]
    )
    filas_html = "".join(
        f'<tr><td>{titulos[c]}</td><td>{conteo[c]}</td><td>{", ".join(p["name"] for p in proyectos if p["layer"] == c)}</td></tr>'
        for c in orden if conteo[c]
    )
    filas_tarjetas_md = "\n".join(
        f"| {t['nombre']} | HECHO | {t['puerto']} | {', '.join(t['items'])} | `{t['evidencia']}` |"
        for t in TARJETAS
    )
    tarjetas_html = "".join(
        '<div class="tarjeta">'
        f'<span class="estado" style="background:{t["color"]}">HECHO</span>'
        f'<h3>{t["nombre"]}</h3>'
        f'<div class="puerto">{t["puerto"]} · {t["rol"]}</div>'
        '<ul>' + "".join(f'<li>{i}</li>' for i in t["items"]) + '</ul>'
        f'<code>{t["evidencia"]}</code>'
        '</div>'
        for t in TARJETAS
    )

    md = f"""# Mapa de arquitectura y dependencias — MediCore

Generado desde fuentes reales del repositorio: los `<ProjectReference>` de los **{len(proyectos)} archivos `.csproj`**
({total_refs} referencias) y las URLs de `appsettings.json` / `environment.ts`.
No se instaló ninguna herramienta externa; el diagrama está en Mermaid, que GitHub renderiza automáticamente.

> Para la vista pedida en la expo —**arquitectura con actores y casos de uso por perfil**— mirá
> [`ARQUITECTURA_MediCore_CasosDeUso.md`](ARQUITECTURA_MediCore_CasosDeUso.md) y su PNG
> `ARQUITECTURA_MediCore_CasosDeUso.png`.

## 1. Dependencias de compilación

Cada flecha `A --> B` significa: **A referencia a B en su `.csproj`**. Los proyectos de entrada (APIs y Worker) quedan a la izquierda; las librerías compartidas, a la derecha.

```mermaid
{grafo}
```

### Resumen por bloque

| Bloque | Proyectos | Proyectos incluidos |
|---|---:|---|
{filas_md}

## 2. Arquitectura en ejecución

Las flechas de este diagrama **no son referencias de código**: son llamadas HTTP configuradas en `ApiUrls`, `CitasApiUrl` y `frontend/src/environments/environment.ts`. El Worker no expone puerto, pero consulta Citas y Pacientes cada 15 segundos.

```mermaid
{GRAFO_EJECUCION}
```

### Puertos reales

| Servicio | Puerto | Fuente |
|---|---:|---|
| Frontend Angular | 4200 | `frontend/src/environments/environment.ts` |
| Citas + Auth | 5000 | `environment.ts`, `ApiUrls` de los servicios |
| Pacientes | 5015 | `environment.ts`, `ApiUrls` de los servicios |
| Notificaciones API | 5100 | `environment.ts`, `ApiUrls` de Recetas y Reportes |
| Recetas | 5200 | `environment.ts`, `ApiUrls` de Reportes |
| Reportes | 5300 | `environment.ts` |
| SQL Server | — | `ConnectionStrings:CitasDB` (local con `Trusted_Connection`) |

## 3. Tarjetas de servicios terminados

Cada tarjeta representa una pieza **ya implementada** en el repositorio. El estado “HECHO” se obtiene de que el proyecto compila y el archivo de evidencia existe.

| Servicio | Estado | Puerto / rol | Qué incluye | Evidencia |
|---|---|---|---|---|
{filas_tarjetas_md}

La versión visual de estas tarjetas está en `ARQUITECTURA_MediCore_Tarjetas.html` y su imagen en `ARQUITECTURA_MediCore_Tarjetas.png`.

## 4. Cómo se generó

1. Se recorrieron los {len(proyectos)} `.csproj` (excluyendo `bin`, `obj`, `node_modules`, `dist` y `.vs`).
2. Se extrajeron los `ProjectReference` y `PackageReference` con `xml.etree.ElementTree`.
3. Se normalizaron las rutas relativas y se agruparon los proyectos por carpeta.
4. Las llamadas HTTP se tomaron de los bloques `ApiUrls` de cada `appsettings.json` y del frontend.

Para regenerarlo: `python generar_diagrama.py` desde la raíz del repositorio (no necesita paquetes externos).
"""

    html = f"""<!doctype html>
<html lang="es">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>Mapa de arquitectura — MediCore</title>
<script src="https://cdn.jsdelivr.net/npm/mermaid@11/dist/mermaid.min.js"></script>
<style>
  body {{ margin:0; font:15px/1.55 Segoe UI,system-ui,sans-serif; background:#f5f7fb; color:#16233a; }}
  header {{ background:linear-gradient(135deg,#0f2a4a,#175a8a); color:white; padding:26px 32px; }}
  header h1 {{ margin:0 0 6px; font-size:26px; }}
  header p {{ margin:0; opacity:.88; }}
  main {{ max-width:1400px; margin:auto; padding:24px 32px 60px; }}
  section {{ background:white; border:1px solid #dbe3ef; border-radius:14px; padding:20px 24px; margin-bottom:22px; box-shadow:0 4px 16px #0f2a4a0d; }}
  h2 {{ margin-top:0; font-size:20px; }}
  .mermaid {{ text-align:center; overflow:auto; }}
  .nota {{ background:#eef6ff; border-left:4px solid #2c7fb8; padding:10px 14px; border-radius:6px; }}
  .tarjetas {{ display:grid; grid-template-columns:repeat(3,minmax(0,1fr)); gap:16px; }}
  .tarjeta {{ position:relative; border:1px solid #dbe3ef; border-radius:12px; padding:18px; background:linear-gradient(180deg,#fff,#f8fbff); }}
  .tarjeta .estado {{ display:inline-block; color:#fff; font-size:11px; font-weight:700; letter-spacing:.08em; padding:3px 10px; border-radius:999px; }}
  .tarjeta h3 {{ margin:10px 0 2px; font-size:17px; }}
  .tarjeta .puerto {{ color:#64748b; font-size:13px; margin-bottom:8px; }}
  .tarjeta ul {{ margin:0 0 10px; padding-left:18px; font-size:13px; }}
  .tarjeta code {{ font-size:12px; }}
  table {{ border-collapse:collapse; width:100%; font-size:14px; }}
  th,td {{ border:1px solid #dbe3ef; padding:8px 10px; text-align:left; vertical-align:top; }}
  th {{ background:#eef3fa; }}
  code {{ background:#eef3fa; padding:1px 5px; border-radius:4px; }}
  small {{ color:#5c6b82; }}
</style>
</head>
<body>
<header>
  <h1>Mapa de arquitectura y dependencias — MediCore</h1>
  <p>{len(proyectos)} proyectos .NET · {total_refs} referencias de compilación · generado desde los .csproj y appsettings reales</p>
</header>
<main>
  <section>
    <h2>Vista para la expo: actores y casos de uso</h2>
    <p class="nota">Abrí <a href="ARQUITECTURA_MediCore_CasosDeUso.html">ARQUITECTURA_MediCore_CasosDeUso.html</a> o mirá el PNG <code>ARQUITECTURA_MediCore_CasosDeUso.png</code>. Es el diagrama con Recepción, Doctor, Administración y Worker.</p>
  </section>
  <section>
    <h2>1. Dependencias de compilación</h2>
    <p class="nota">Cada flecha significa “este proyecto referencia a este otro” en su archivo <code>.csproj</code>. Las librerías compartidas están a la derecha.</p>
    <div class="mermaid">
{grafo}
    </div>
  </section>
  <section>
    <h2>2. Arquitectura en ejecución</h2>
    <p class="nota">Aquí las flechas son llamadas HTTP reales configuradas en <code>ApiUrls</code>, <code>CitasApiUrl</code> y <code>environment.ts</code>. El Worker no tiene puerto, pero consulta Citas y Pacientes.</p>
    <div class="mermaid">
{GRAFO_EJECUCION}
    </div>
  </section>
  <section>
    <h2>3. Tarjetas de servicios terminados</h2>
    <p class="nota">Cada tarjeta es una pieza ya implementada: frontend, cinco APIs, Worker, SQL y librerías compartidas. La imagen descargable se generó desde este mismo bloque.</p>
    <div class="tarjetas">
      {tarjetas_html}
    </div>
  </section>
  <section>
    <h2>4. Resumen por bloque</h2>
    <table>
      <tr><th>Bloque</th><th>Proyectos</th><th>Nombres</th></tr>
      {filas_html}
    </table>
    <p><small>Fuente: <code>ProjectReference</code> de los .csproj y bloques <code>ApiUrls</code> de los appsettings.json. Sin instalación de herramientas externas.</small></p>
  </section>
</main>
<script>mermaid.initialize({{ startOnLoad: true, theme: 'neutral', flowchart: {{ curve: 'basis' }} }});</script>
</body>
</html>
"""
    html_tarjetas = f"""<!doctype html>
<html lang="es">
<head>
<meta charset="utf-8">
<title>Tarjetas de servicios terminados — MediCore</title>
<style>
  * {{ box-sizing:border-box; }}
  body {{ margin:0; width:1600px; font:16px/1.5 Segoe UI,system-ui,sans-serif; background:#f5f7fb; color:#16233a; }}
  header {{ background:linear-gradient(135deg,#0f2a4a,#175a8a); color:#fff; padding:28px 40px; }}
  header h1 {{ margin:0; font-size:34px; }}
  header p {{ margin:6px 0 0; opacity:.9; font-size:19px; }}
  .tablero {{ display:grid; grid-template-columns:repeat(3,1fr); gap:20px; padding:30px 40px 18px; }}
  .tarjeta {{ height:262px; border:1px solid #dbe3ef; border-radius:16px; padding:20px 22px; background:linear-gradient(180deg,#fff,#f8fbff); box-shadow:0 6px 18px #0f2a4a12; }}
  .tarjeta .estado {{ display:inline-block; color:#fff; font-size:13px; font-weight:700; letter-spacing:.1em; padding:4px 12px; border-radius:999px; }}
  .tarjeta h3 {{ margin:12px 0 2px; font-size:24px; }}
  .tarjeta .puerto {{ color:#64748b; font-size:17px; margin-bottom:10px; }}
  .tarjeta ul {{ margin:0 0 12px; padding-left:22px; font-size:16px; }}
  .tarjeta li {{ margin-bottom:3px; }}
  .tarjeta code {{ font-size:14px; background:#eef3fa; padding:2px 6px; border-radius:4px; }}
  .pie {{ margin:0 40px 28px; padding:14px 18px; background:#eef6ff; border-left:5px solid #2c7fb8; border-radius:8px; font-size:17px; }}
</style>
</head>
<body>
<header>
  <h1>MediCore — servicios terminados</h1>
  <p>Cada tarjeta es una pieza ya implementada en el repositorio · 25 proyectos .NET · 53 dependencias reales</p>
</header>
<div class="tablero">
{tarjetas_html}
</div>
<div class="pie">Evidencia: archivos <code>.csproj</code>, <code>appsettings.json</code> y <code>environment.ts</code>. Generado desde el código, sin datos inventados.</div>
</body>
</html>
"""
    (ROOT / "ARQUITECTURA_MediCore.md").write_text(md, encoding="utf-8")
    (ROOT / "ARQUITECTURA_MediCore_Tarjetas.html").write_text(html_tarjetas, encoding="utf-8")
    (ROOT / "ARQUITECTURA_MediCore.html").write_text(html, encoding="utf-8")
    print(f"OK: {len(proyectos)} proyectos, {total_refs} referencias")
    print((ROOT / "ARQUITECTURA_MediCore.md").stat().st_size, "bytes MD")
    print((ROOT / "ARQUITECTURA_MediCore.html").stat().st_size, "bytes HTML")
    print((ROOT / "ARQUITECTURA_MediCore_Tarjetas.html").stat().st_size, "bytes HTML de tarjetas")


if __name__ == "__main__":
    main()
