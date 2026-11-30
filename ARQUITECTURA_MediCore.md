# Mapa de arquitectura y dependencias — MediCore

Generado desde fuentes reales del repositorio: los `<ProjectReference>` de los **25 archivos `.csproj`**
(53 referencias) y las URLs de `appsettings.json` / `environment.ts`.
No se instaló ninguna herramienta externa; el diagrama está en Mermaid, que GitHub renderiza automáticamente.

> Para la vista pedida en la expo —**arquitectura con actores y casos de uso por perfil**— mirá
> [`ARQUITECTURA_MediCore_CasosDeUso.md`](ARQUITECTURA_MediCore_CasosDeUso.md) y su PNG
> `ARQUITECTURA_MediCore_CasosDeUso.png`.

## 1. Dependencias de compilación

Cada flecha `A --> B` significa: **A referencia a B en su `.csproj`**. Los proyectos de entrada (APIs y Worker) quedan a la izquierda; las librerías compartidas, a la derecha.

```mermaid
flowchart LR
  subgraph LAYER_Citas["Citas / MedicalAppointments (núcleo)"]
    MedicalAppointments_Api["MedicalAppointments.Api"]
    MedicalAppointments_Core["MedicalAppointments.Core"]
    MedicalAppointments_Domain["MedicalAppointments.Domain"]
    MedicalAppointments_Infrastructure["MedicalAppointments.Infrastructure"]
    MedicalAppointments_Persistence["MedicalAppointments.Persistence"]
  end
  subgraph LAYER_Pacientes["Microservicio de Pacientes"]
    MicroservicioPacientes_Api["MicroservicioPacientes.Api"]
    MicroservicioPacientes_Application["MicroservicioPacientes.Application"]
    MicroservicioPacientes_Domain["MicroservicioPacientes.Domain"]
    MicroservicioPacientes_Infrastructure["MicroservicioPacientes.Infrastructure"]
  end
  subgraph LAYER_Notificaciones["Notificaciones (API + Worker)"]
    MedicalAppointments_Notifications_Api["MedicalAppointments.Notifications.Api"]
    MedicalAppointments_Notifications_Application["MedicalAppointments.Notifications.Application"]
    MedicalAppointments_Notifications_Domain["MedicalAppointments.Notifications.Domain"]
    MedicalAppointments_Notifications_Persistence["MedicalAppointments.Notifications.Persistence"]
    MedicalAppointments_Notifications_Worker["MedicalAppointments.Notifications.Worker"]
  end
  subgraph LAYER_Recetas["Recetas médicas"]
    MedicalAppointments_RecetasMedicas_Api["MedicalAppointments.RecetasMedicas.Api"]
    MedicalAppointments_RecetasMedicas_Application["MedicalAppointments.RecetasMedicas.Application"]
    MedicalAppointments_RecetasMedicas_Domain["MedicalAppointments.RecetasMedicas.Domain"]
    MedicalAppointments_RecetasMedicas_Persistence["MedicalAppointments.RecetasMedicas.Persistence"]
  end
  subgraph LAYER_Reportes["Reportes y dashboard"]
    MedicalAppointments_Reportes_Api["MedicalAppointments.Reportes.Api"]
    MedicalAppointments_Reportes_Application["MedicalAppointments.Reportes.Application"]
    MedicalAppointments_Reportes_Domain["MedicalAppointments.Reportes.Domain"]
    MedicalAppointments_Reportes_Infrastructure["MedicalAppointments.Reportes.Infrastructure"]
  end
  subgraph LAYER_Herramientas["Herramientas"]
    SchemaScript["SchemaScript"]
  end
  subgraph LAYER_Nuggets["Librerías compartidas (Nuggets)"]
    Nuget_Persistence["Nuget.Persistence"]
    Nuget_Security["Nuget.Security"]
  end

  MicroservicioPacientes_Api --> MicroservicioPacientes_Application
  MicroservicioPacientes_Api --> MicroservicioPacientes_Infrastructure
  MicroservicioPacientes_Api --> Nuget_Persistence
  MicroservicioPacientes_Api --> Nuget_Security
  MicroservicioPacientes_Application --> MicroservicioPacientes_Domain
  MicroservicioPacientes_Application --> Nuget_Persistence
  MicroservicioPacientes_Infrastructure --> MicroservicioPacientes_Application
  MicroservicioPacientes_Infrastructure --> MicroservicioPacientes_Domain
  MicroservicioPacientes_Infrastructure --> Nuget_Persistence
  MedicalAppointments_Api --> Nuget_Security
  MedicalAppointments_Api --> MedicalAppointments_Core
  MedicalAppointments_Api --> MedicalAppointments_Infrastructure
  MedicalAppointments_Api --> MedicalAppointments_Persistence
  MedicalAppointments_Core --> Nuget_Persistence
  MedicalAppointments_Core --> MedicalAppointments_Domain
  MedicalAppointments_Domain --> Nuget_Persistence
  MedicalAppointments_Infrastructure --> MedicalAppointments_Core
  MedicalAppointments_Persistence --> Nuget_Persistence
  MedicalAppointments_Persistence --> MedicalAppointments_Core
  MedicalAppointments_Notifications_Api --> Nuget_Security
  MedicalAppointments_Notifications_Api --> MedicalAppointments_Notifications_Application
  MedicalAppointments_Notifications_Api --> MedicalAppointments_Notifications_Domain
  MedicalAppointments_Notifications_Api --> MedicalAppointments_Notifications_Persistence
  MedicalAppointments_Notifications_Api --> MedicalAppointments_Notifications_Worker
  MedicalAppointments_Notifications_Application --> Nuget_Persistence
  MedicalAppointments_Notifications_Application --> MedicalAppointments_Notifications_Domain
  MedicalAppointments_Notifications_Domain --> Nuget_Persistence
  MedicalAppointments_Notifications_Persistence --> Nuget_Persistence
  MedicalAppointments_Notifications_Persistence --> MedicalAppointments_Notifications_Domain
  MedicalAppointments_Notifications_Worker --> Nuget_Security
  MedicalAppointments_Notifications_Worker --> MedicalAppointments_Notifications_Application
  MedicalAppointments_Notifications_Worker --> MedicalAppointments_Notifications_Domain
  MedicalAppointments_Notifications_Worker --> MedicalAppointments_Notifications_Persistence
  MedicalAppointments_RecetasMedicas_Api --> Nuget_Security
  MedicalAppointments_RecetasMedicas_Api --> MedicalAppointments_RecetasMedicas_Application
  MedicalAppointments_RecetasMedicas_Api --> MedicalAppointments_RecetasMedicas_Persistence
  MedicalAppointments_RecetasMedicas_Application --> Nuget_Persistence
  MedicalAppointments_RecetasMedicas_Application --> MedicalAppointments_RecetasMedicas_Domain
  MedicalAppointments_RecetasMedicas_Domain --> Nuget_Persistence
  MedicalAppointments_RecetasMedicas_Persistence --> Nuget_Persistence
  MedicalAppointments_RecetasMedicas_Persistence --> MedicalAppointments_RecetasMedicas_Domain
  MedicalAppointments_Reportes_Api --> Nuget_Security
  MedicalAppointments_Reportes_Api --> MedicalAppointments_Reportes_Application
  MedicalAppointments_Reportes_Api --> MedicalAppointments_Reportes_Infrastructure
  MedicalAppointments_Reportes_Application --> MedicalAppointments_Reportes_Domain
  MedicalAppointments_Reportes_Domain --> Nuget_Persistence
  MedicalAppointments_Reportes_Infrastructure --> Nuget_Security
  MedicalAppointments_Reportes_Infrastructure --> MedicalAppointments_Reportes_Domain
  SchemaScript --> MicroservicioPacientes_Infrastructure
  SchemaScript --> Nuget_Persistence
  SchemaScript --> MedicalAppointments_Persistence
  SchemaScript --> MedicalAppointments_Notifications_Persistence
  SchemaScript --> MedicalAppointments_RecetasMedicas_Persistence
```

### Resumen por bloque

| Bloque | Proyectos | Proyectos incluidos |
|---|---:|---|
| Citas / MedicalAppointments (núcleo) | 5 | MedicalAppointments.Api, MedicalAppointments.Core, MedicalAppointments.Domain, MedicalAppointments.Infrastructure, MedicalAppointments.Persistence |
| Microservicio de Pacientes | 4 | MicroservicioPacientes.Api, MicroservicioPacientes.Application, MicroservicioPacientes.Domain, MicroservicioPacientes.Infrastructure |
| Notificaciones (API + Worker) | 5 | MedicalAppointments.Notifications.Api, MedicalAppointments.Notifications.Application, MedicalAppointments.Notifications.Domain, MedicalAppointments.Notifications.Persistence, MedicalAppointments.Notifications.Worker |
| Recetas médicas | 4 | MedicalAppointments.RecetasMedicas.Api, MedicalAppointments.RecetasMedicas.Application, MedicalAppointments.RecetasMedicas.Domain, MedicalAppointments.RecetasMedicas.Persistence |
| Reportes y dashboard | 4 | MedicalAppointments.Reportes.Api, MedicalAppointments.Reportes.Application, MedicalAppointments.Reportes.Domain, MedicalAppointments.Reportes.Infrastructure |
| Herramientas | 1 | SchemaScript |
| Librerías compartidas (Nuggets) | 2 | Nuget.Persistence, Nuget.Security |

## 2. Arquitectura en ejecución

Las flechas de este diagrama **no son referencias de código**: son llamadas HTTP configuradas en `ApiUrls`, `CitasApiUrl` y `frontend/src/environments/environment.ts`. El Worker no expone puerto, pero consulta Citas y Pacientes cada 15 segundos.

```mermaid
flowchart LR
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
  REP --> SQL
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
| Frontend Angular | HECHO | :4200 | 8 vistas clínicas, Agenda en 3 modos, Acceso por perfil | `frontend/src/app/` |
| Citas + Auth API | HECHO | :5000 | Login JWT y roles, Disponibilidad, Observabilidad | `src/MedicalAppointments.Api/` |
| Pacientes API | HECHO | :5015 | Datos del paciente, Historial médico | `MicroservicioPacientes.Api/` |
| Notificaciones API | HECHO | :5100 | Avisos automáticos, Cada 15 segundos | `Notifications.Api/` |
| Notifications Worker | HECHO | sin puerto | Consulta Citas, Consulta Pacientes | `NotificationWorker.cs` |
| Recetas API | HECHO | :5200 | Emisión de recetas, Anulación con historial, Impresión | `RecetasMedicas.Api/` |
| Reportes API | HECHO | :5300 | Dashboard, Tendencias, Métricas | `Reportes.Api/` |
| SQL Server | HECHO | CitasDB | 2 esquemas + alias, Datos demo, Una sola base | `database/*.sql` |
| Nuggets compartidos | HECHO | librerías | Nuget.Security, Nuget.Persistence | `nuggets/` |

La versión visual de estas tarjetas está en `ARQUITECTURA_MediCore_Tarjetas.html` y su imagen en `ARQUITECTURA_MediCore_Tarjetas.png`.

## 4. Cómo se generó

1. Se recorrieron los 25 `.csproj` (excluyendo `bin`, `obj`, `node_modules`, `dist` y `.vs`).
2. Se extrajeron los `ProjectReference` y `PackageReference` con `xml.etree.ElementTree`.
3. Se normalizaron las rutas relativas y se agruparon los proyectos por carpeta.
4. Las llamadas HTTP se tomaron de los bloques `ApiUrls` de cada `appsettings.json` y del frontend.

Para regenerarlo: `python generar_diagrama.py` desde la raíz del repositorio (no necesita paquetes externos).
