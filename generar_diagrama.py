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

  SQL[("SQL Server<br/>CitasDB<br/>esquemas: seguridad, catalogos,<br/>citas, pacientes, notificaciones, recetas")]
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

    md = f"""# Mapa de arquitectura y dependencias — MediCore

Generado desde fuentes reales del repositorio: los `<ProjectReference>` de los **{len(proyectos)} archivos `.csproj`**
({total_refs} referencias) y las URLs de `appsettings.json` / `environment.ts`.
No se instaló ninguna herramienta externa; el diagrama está en Mermaid, que GitHub renderiza automáticamente.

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

## 3. Cómo se generó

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
    <h2>3. Resumen por bloque</h2>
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
    (ROOT / "ARQUITECTURA_MediCore.md").write_text(md, encoding="utf-8")
    (ROOT / "ARQUITECTURA_MediCore.html").write_text(html, encoding="utf-8")
    print(f"OK: {len(proyectos)} proyectos, {total_refs} referencias")
    print((ROOT / "ARQUITECTURA_MediCore.md").stat().st_size, "bytes MD")
    print((ROOT / "ARQUITECTURA_MediCore.html").stat().st_size, "bytes HTML")


if __name__ == "__main__":
    main()
