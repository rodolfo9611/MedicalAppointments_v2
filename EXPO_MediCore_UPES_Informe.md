# INFORME COMPLETO — MediCore / MedicalAppointments_v2

**MediCore**: nombre de la plataforma. Su significado es **centralizar la información de la clínica** — agenda, pacientes, historial, recetas, avisos y reportes en un solo lugar.

Material de apoyo para expo. Generado exclusivamente a partir de la lectura del repositorio (código, SQL, logs, configuración y documentación). No se inventó ningún dato. Lo que no existe se marca como **No encontrado**. El informe se elaboró solo con lectura. **MediCore es el nombre usado en este material de presentación; el código y la configuración de la plataforma se dejaron sin cambios de nombre.**

---

## 1. ESTRUCTURA REAL

### Proyectos y carpetas

| Zona | Carpetas / proyectos reales |
|---|---|
| Frontend | `frontend/` — una sola app Angular standalone (`AppComponent`), con `app.html`, `app.ts`, 5 CSS de componente, 2 CSS globales, `models/`, `services/` y `environments/`. |
| Backend principal (Citas + Auth + Observabilidad) | `src/MedicalAppointments.Api`, `src/MedicalAppointments.Core`, `src/MedicalAppointments.Domain`, `src/MedicalAppointments.Persistence`, `src/MedicalAppointments.Infrastructure`. |
| Microservicio Pacientes | `MicroservicioPacientes.Api`, `MicroservicioPacientes.Application`, `MicroservicioPacientes.Domain`, `MicroservicioPacientes.Infrastructure` (raíz; con solución propia `MicroservicioPacientes.sln`). |
| Microservicio Recetas Médicas | `src/RecetasMedicas/` → `.Api`, `.Application`, `.Domain`, `.Persistence`. |
| Microservicio Notificaciones | `src/Notifications/` → `.Api`, `.Application`, `.Domain`, `.Persistence`, `.Worker`. |
| Microservicio Reportes | `src/Reportes/` → `.Api`, `.Application`, `.Domain`, `.Infrastructure`. Sin BD propia: consulta a los otros por HTTP. |
| Librerías compartidas | `nuggets/Nuget.Persistence` (repositorio genérico, paginación, filtros, esquemas) y `nuggets/Nuget.Security` (JWT, políticas, hasher, handler servicio-a-servicio). |
| Base de datos | `database/` con `EsquemaCoherente.sql`, `MigracionClinicaUnificada.sql`, `DatosDemoReportes.sql`; documentación en `DATABASE_DESIGN.md`. |
| Operación | `docker-compose.yml`, `docker/`, `frontend/Dockerfile`, `frontend/nginx.conf`, `scripts/start-local.ps1`, `scripts/stop-local.ps1`, `start_system.ps1`, `logs/`. |
| Herramientas | `tools/SchemaScript`. |

`MedicalAppointments.sln` contiene 25 proyectos .NET. También existe `MicroservicioPacientes.sln` separado.

### Tecnologías reales

- Angular 20: `@angular/* ^20.3.0` en `package.json`; fijadas en `package-lock.json`: `@angular/core 20.3.35`, CLI y build `20.3.43`, TypeScript `5.9.3`, RxJS `7.8.2`, zone.js `0.15.1`. README: Angular CLI `20.3.8`.
- .NET 9: `global.json` fija SDK `9.0.100` (`rollForward: latestFeature`); todos los `.csproj` declaran `net9.0`.
- Paquetes backend: MediatR `12.5.0`, EF Core / SqlServer `9.0.0`, Serilog.AspNetCore `9.0.0` (Console + File), Swashbuckle `10.2.3`, JwtBearer `9.0.0`.
- Base de datos: SQL Server 2022 (`mcr.microsoft.com/mssql/server:2022-latest` en Docker; local `DESKTOP-B9GUC6S\SQLEXPRESS02`). Una sola BD física: `CitasDB`, con esquemas `clinica` y `seguridad`. El DDL real crea 14 tablas (`DATABASE_DESIGN.md` dice 13; el DDL manda).
- Patrones: Clean Architecture por capas, CQRS con MediatR, repositorio genérico propio, policies de autorización, SPA sin router.

---

## 2. MÓDULOS Y FUNCIONALIDADES REALES

### Vistas de Angular y su ruta

**Rutas Angular: No encontrado.** `app.routes.ts:3` contiene `export const routes: Routes = [];`. No hay `routerLink`. La navegación es por estado interno: `activarVista()` / `irAVista()` cambian `vistaClinica` (`app.ts:874-890`, `:971-995`). La UI completa está condicionada a `*ngIf="sesionIniciada; else pantallaLogin"` (`app.html:1`).

| Vista | Estado `vistaClinica` | Template |
|---|---|---|
| Dashboard | `dashboard` | `app.html:95` |
| Mis métricas | `mis-metricas` | `app.html:242` |
| Agenda (mes / semana / Kanban) | `agenda` | `app.html:372`; modos en `:413`, `:451`, `:487` |
| Pacientes | `pacientes` | `app.html:508` |
| Historial clínico | `historial` | `app.html:581` |
| Recetas médicas | `recetas` | `app.html:712` |
| Notificaciones | `notificaciones` | `app.html:819` |
| Reportes | `reportes` | `app.html:900` |

Extras: pantalla de login (`app.html:2579-2626`), 3 drawers (detalle de cita `:1056`, paciente `:1192`, nueva cita `:1257`) y consola API / modo desarrollador (`app.html:1411`) con 7 secciones: `citas`, `estados`, `pacientes`, `recetas`, `reportes`, `notificaciones`, `observabilidad`.

### Controladores y endpoints .NET

API principal `MedicalAppointments.Api` (puerto 5000; 22 endpoints):

- `AuthController` (`api/auth`): `POST /api/auth/login`.
- `CitasController` (`api/Citas`, policy `GestionCitas`): `GET /disponibilidad`, `POST /validar-horario`, `GET /`, `GET /{id}`, `GET /paged`, `GET /one`, `POST /`, `POST /range`, `PUT /{id}`, `DELETE /{id}`, `POST /{id}/flujo`, `GET /{citaId}/documentos`, `POST /{citaId}/documentos`, `GET /documentos/{documentoId}/descargar`, `DELETE /documentos/{documentoId}`.
- `EstadosCitaController`: `GET /api/EstadosCita`, `GET /api/EstadosCita/{id}`.
- `MetricasController`: `GET /api/admin/metricas` (solo Admin).
- `ObservabilidadController`: `GET /api/observabilidad/incidentes`, `GET /incidentes/{id}`, `GET /resumen` (solo Admin).

Pacientes (5015) — `PacientesController` (11 endpoints): `GET /api/Pacientes`, `GET /{id}`, `GET /paged`, `GET /one`, `POST /`, `POST /range`, `PUT /{id}`, `DELETE /{id}`, `GET /{id}/historial`, `POST /{id}/historial/eventos`, `GET /historial/cita/{citaId}/atenciones`.

Recetas (5200) — 9 endpoints:

- `RecetasMedicasController` (`api/RecetasMedicas`): `GET /`, `GET /{id}`, `GET /cita/{citaId}`, `GET /historial/paciente/{pacienteId}`, `GET /anuladas`, `GET /paged`, `DELETE /{id}`.
- `RecetasImpresionController`: `GET /api/RecetasMedicas/{id}/imprimible` (HTML).
- `CitasRecetasMedicasController`: `POST /api/Citas/{citaId}/RecetasMedicas`.
- **No encontrado**: `POST /api/RecetasMedicas` (la alta solo existe en la ruta de Citas).

Notificaciones (5100) — `NotificacionesController` (8 endpoints): `GET /api/Notificaciones`, `GET /paged`, `GET /{id}`, `GET /stats`, `POST /`, `PUT /{id}`, `DELETE /{id}`, `POST /{id}/reintentar`.

Reportes (5300) — 5 endpoints: `DashboardController` → `GET /api/dashboard`; `ReportesController` → `GET /api/reportes/pacientes`, `/citas`, `/recetas`, `/notificaciones`.

Worker de Notificaciones: sin endpoint HTTP; `BackgroundService` que consulta Citas y Pacientes y despacha recordatorios cada `PollingIntervalSeconds = 15` (fallback 20).

### Qué hace cada rol

| Rol | Puede ver / hacer | NO puede |
|---|---|---|
| Admin | Todas las vistas; Dashboard, Reportes y Modo desarrollador; `GET /api/admin/metricas` y todo `/api/observabilidad`; todas las acciones del flujo y todos los endpoints (superusuario en `GestionCitas`, `Medico` y `Recepcionista`). | No hay denegación explícita en el código. No se le aplica el filtro por `MedicoID`. |
| Recepción | Solo la vista Agenda (sin sidebar); crear citas, consultar disponibilidad y validar horario; en el flujo solo `Llegada` y `NoLlego`. Ve todas las citas. | Dashboard, Reportes, Mis métricas, Pacientes, Historial, Recetas, Notificaciones y consola API. No puede documentos clínicos, métricas ni observabilidad; otras acciones del flujo → `Forbid()`. Según `DOCKER.md`: sin diagnósticos ni recetas, solo imprimir. |
| Médico | Mis métricas, Agenda (“Mi Calendario”), Pacientes, Historial, Recetas, Notificaciones; documentos clínicos; flujo clínico si el paciente ya llegó; emite y anula recetas. | Dashboard, Reportes y Modo desarrollador. No puede `POST /api/Citas`, `/range`, `/disponibilidad`, `/validar-horario` ni `Llegada`/`NoLlego` si es médico puro. Ve solo sus citas (filtro por `MedicoID`), necesita claim `medicoId` y no puede métricas ni observabilidad. |

Fuente: getters `esAdmin`, `esMedico`, `esRecepcionista`, `esDoctorPuro`, `vistaPermitida()` (`app.ts:686-810`), menús (`app.html:26-55`), policies (`SecurityExtensions.cs:66-108`) y gates del flujo (`CitasController.cs:304-320`).

---

## 3. CITAS Y RECETAS

### Estados de cita (nombres exactos)

| ID | Nombre exacto del enum | Nombre del catálogo SQL | Descripción literal |
|---|---|---|---|
| 1 | `Agendada` | `Agendada` | “Cita agendada, pendiente de la primera consulta.” |
| 2 | `Citada` | `Citada` | “Post-consulta: requiere intervención quirúrgica.” |
| 3 | `PendienteResultados` | `Pendiente de Resultados` | “Paciente ya evaluado; misma cita con fecha reprogramable.” |
| 4 | `Concluida` | `Concluida` | “Alta clínica; habilita la emisión explícita de receta.” |
| 5 | `Cancelada` | `Cancelada` | “Cita cancelada.” |

“En sala de espera” y “En consulta” no son estados: se representan con los flags `PacienteLlegado` y `EnConsulta` (`Cita.cs:21-22`). El frontend usa los mismos 5 estados (`models/cita.model.ts:1-43`).

### Campos de una cita (`Cita.cs:5-30`)

`CitaID`, `PacienteID`, `MedicoID`, `EspecialidadID?`, `ConsultorioID?`, `EstadoCitaID`, `FechaHoraInicio`, `FechaHoraFin?`, `Motivo?`, `Observaciones?`, `NombreMedico?`, `Especialidad?`, `PacienteLlegado`, `FechaLlegada?`, `EnConsulta`, `FechaInicioConsulta?`, `PacienteAusente`, `UsuarioCreacionID?`, `FechaCreacion`.

### Campos de una receta (`RecetaMedica.cs:9-26`)

`RecetaMedicaID`, `CitaID`, `PacienteID`, `NombrePaciente`, `FechaConsulta`, `MedicoID`, `NombreMedico`, `Especialidad`, `Diagnostico`, `Indicaciones`, `Tratamiento`, `Observaciones`, `FechaEmision`, `EsAnulada`, `FechaAnulacion?`, `MotivoAnulacion?`, `NumeroVersion`. **No encontrado**: enum de estados de receta; se usa el bool `EsAnulada`.

### Cómo se crea, cambia de estado y termina una cita

- Crear: `POST /api/Citas`. Reglas de `HorarioCita.cs`: bloques de 30 min, jornada 08:00–18:00, inicio en el futuro, minutos `00`/`30`. `CreateCitaCommandHandler.cs` valida IDs, horario y longitudes, y **fuerza `EstadoCitaID = 2` (`Citada`)**. Registra evento `CitaCreada`. Conflicto de solape → 409: “El médico ya tiene una cita en ese horario. Seleccione otro espacio disponible.”
- Cambiar estado: `PUT /api/Citas/{id}` con transiciones en `UpdateCitaCommandHandler.cs:12-36`: `Agendada → Citada/PendienteResultados/Concluida/Cancelada`; `Citada → PendienteResultados/Concluida/Cancelada`; `PendienteResultados → PendienteResultados/Citada/Concluida/Cancelada`; `Concluida` y `Cancelada` sin salida. Exige `RegistroAtencion` para salir de `Agendada` (salvo cancelación), secuencia ≥1 y motivo para reprogramar. Registra `CambioEstado` y `Reprogramacion`.
- Terminar: acción `Concluida` de `POST /api/Citas/{id}/flujo`. Requiere `EnConsulta=true`, pertenecer al médico del token, pone estado `Concluida` y `EnConsulta=false` (“cierra la ventana de emisión de receta”). Si no hay atención, la crea. Otra vía: `PUT` a `Concluida`. Cancelación lógica: `DELETE /api/Citas/{id}` pone `EstadoCitaID = 5`.
- Flujo completo (7 acciones exactas): `Llegada`, `NoLlego`, `EnConsulta`, `Concluida`, `PendienteResultados`, `Ausentado`, `Reagendar`. Recepción solo `Llegada`/`NoLlego`. `EventKey = FLUJO:{cita}:{accion}:{timestamp}`.
- Receta: `POST /api/Citas/{citaId}/RecetasMedicas` solo si la cita está `EnConsulta` (422 si no), sin receta activa previa (409) y perteneciendo al médico (404). Anulación lógica con `DELETE /api/RecetasMedicas/{id}?motivo=...`. Imprenta HTML en `GET /{id}/imprimible`. Registra `RecetaEmitida`/`RecetaAnulada` y notificación.

---

## 4. LOGIN Y SEGURIDAD

- Login: `POST /api/auth/login` con `{ Usuario, Contrasena }`. Busca usuario activo en SQL, verifica PBKDF2-SHA256 (100.000 iteraciones, 32 bytes), lee `UsuarioRoles` (fallback a `usuario.Rol`), admite solo `Admin`, `Medico`, `Recepcionista` y elige el primero como rol principal. Responde `token, usuario, nombre, rol, roles, medicoId, expira`.
- JWT: sí. Key `MediCareHub_Demo_Clave_2026_Segura_1234567890`, issuer `MediCareHub`, audience `MediCareHub.Client`, `ExpiryMinutes = 480` (8 horas). Estos son los valores literales del código, compartidos por los seis servicios, `docker-compose.yml` y los defaults de `Nuget.Security`. **MediCore es el nombre comercial usado en esta presentación; no se cambió en la configuración.**
  - Se genera en `AuthController.Login` → `JwtTokenService.CrearTokenUsuario` (`JwtTokenService.cs:42-85`), claims `sub`, `unique_name`, `nombre`, `roles`, `ClaimTypes.Role`, `medicoId`. Token de servicio: `sub=servicio-interno`, rol `Servicio`, 60 min.
  - Se valida en `AddApiSecurity` / `AddJwtBearer` (`SecurityExtensions.cs:34-52`) en todas las APIs mediante `UseApiSecurity()` → `UseAuthentication()` + `UseAuthorization()`. Valida issuer, audience, firma y lifetime; `ClockSkew = 1 min`; token también por query `access_token`.
  - Frontend: token en `localStorage` con clave `medicare.hub.token`; `auth.service.ts` decodifica el JWT para reconstruir sesión/roles; `auth.interceptor.ts` añade `Authorization: Bearer …` salvo en `/auth/login`.
- Comunicación entre servicios: `ServiceAuthHandler` reemplaza el header por un JWT nuevo de rol `Servicio` (no reenvía el token del usuario para no evadir RBAC), `ServiceAuthHandler.cs:6-24`.
- Roles/policies: `Admin`, `Medico`, `Recepcionista`, `Servicio`, `ImpresionRecetas`, `GestionCitas`, `Clinico`, `Cualquiera` (`SecurityExtensions.cs:66-108`). No hay `[Authorize(Roles=...)]` literal.
- HTTPS: perfiles `https` en `launchSettings.json` (`https://localhost:5001`, `5101`, `7089`) y `UseHttpsRedirection()` en `Program.cs:162` al final del pipeline. En Docker todo es HTTP (8080 internos), sin certificados: **No encontrado** `.pfx/.pem/.crt`, ni puertos 443; nginx escucha solo 80; cadenas con `TrustServerCertificate=True`. `DOCKER.md` indica que Docker está en pausa.
- Guards: **No encontrado**. No hay `CanActivate`/`CanMatch` y no hay rutas donde aplicarlos.
- Interceptor: sí, `auth.interceptor.ts`, registrado en `app.config.ts:13`.
- Sin permiso a una vista: `return` silencioso en `activarVista()` (`app.ts:886`), `irAVista()` (`app.ts:972`) y `toggleDevMode()` (`app.ts:958`). **No encontrado** mensaje visible. Backend: flujo no permitido → `Forbid()`; filtro por médico → `NotFound`.

---

## 5. DISEÑO

- Globales: `frontend/src/styles.css` y `styles.scss` (`angular.json:52-55`).
- Componente (`app.ts:303`): `app.css`, `clinical.css`, `agenda.css`, `modules.css`, `design-system.css` (este último al final, puede sobrescribir glass anterior).

Glassmorphism SÍ: sidebar `blur(18px) saturate(160%)` (`design-system.css:49-58`), `.glass-sidebar` (`styles.scss:89-99`), topbar `rgba(255,255,255,0.55)` + `blur(22px)` (`clinical.css:1414-1420`), tarjeta de login `blur(18px) saturate(160%)` (`design-system.css:863-874`), KPIs de agenda/reportes y hero/KPIs de Mis métricas (`design-system.css:349-358`, `:381-401`), banner de éxito `blur(16px)`, effectiveness `blur(12px)`, backdrop de drawers `blur(2px)`, blobs `blur(60-80px)`.

Glassmorphism NO (se fuerza fondo blanco y `backdrop-filter: none` en `design-system.css:325-412`): `.panel`, `.module-page`, `.patient-card`, `.receta-card`, `.notif-card`, `.kanban-column`, `.kanban-card`, `.calendar-day`, `.week-cell`, `.cita-drawer`, `.clinical-card`, `.modal-blanco`, `.report-table`, `.receta-form`, `.tabla-clinica`, `.nav-item.active`, `.back-button`, `.perfil-chip`, `.btn-clinical.ghost`, `.auth-input`. `agenda.css` definía glass en celdas, pero la capa final lo anula. Resumen: glass en navegación, login y KPIs; sólido en tablas, paneles clínicos, Kanban, calendario, drawers y formularios.

Colores reales: primario `#2563EB`/`#2563eb`; azul oscuro `#1e40af`, `#0d47a1`, `#1565c0`; cian `#0ea5e9`, `#0891b2`; verde `#16a34a`/`#10b981`; ámbar `#f59e0b`/`#d97706`; gris `#94a3b8`, `#64748b`, `#475569`; tinta `#0f172a`/`#0f2744`; líneas `#e2e8f0`; superficie `#ffffff`; fondo `#f8fafc`, `#f4f8fc`. Estados: Agendada `#2563eb`, Citada `#0ea5e9`, PendienteResultados `#f59e0b`, Concluida `#16a34a`, Cancelada `#94a3b8`. Glass: `rgba(255,255,255,0.65)`, `rgba(255,255,255,0.62/0.78)`.

---

## 6. OBSERVABILIDAD / LOGS / MÉTRICAS

- Serilog escribe `clinica-.txt` con rotación diaria en `MEDICORE_LOG_DIR` (fijado a `logs/` por `scripts/start-local.ps1:11-12`) o `AppContext.BaseDirectory/logs`; `shared: true`, 14 días retenidos, `MinimumLevel.Information`, `Microsoft` → `Warning`. Archivo real: `logs/clinica-20261129.txt` (595.926 bytes, 2.806 líneas).
- Los 14 archivos `.out.log`/`.err.log` están a 0 bytes; `pid.local.json` registra 7 servicios.
- Registros reales: arranque, escaneos del Worker (`🔔`, `✅`, `⏱️`, `⏭️`), respuestas HTTP (`GET /api/Citas responded 200 in 407.9392 ms`), login (`Usuario medico Rol Medico inició sesión …`), métricas (`Metricas consultadas CitasHoy 2 EnEspera 2 ErroresHoy 1 …`) e incidentes.
- Conteo del archivo: 2.757 `[INF]`, 30 `[WRN]`, 2 `[ERR]`, 0 fatales. Los 2 errores: `GET /swagger/v1/swagger.json responded 500` y `SwaggerGeneratorException … [FromForm] attribute used with IFormFile` en `CitasController.SubirDocumento` (`logs/clinica-20261129.txt:175-177`, `:192-194`). De los 30 warnings, 28 son `Skip/Take sin OrderBy` y 2 son `Failed to determine the https port for redirect`.
- `TraceHelper` usa header `X-Trace-Id` o `HttpContext.TraceIdentifier`. **No encontrado** OpenTelemetry.
- `GET /api/admin/metricas` (solo Admin) devuelve `citasHoy`, `enEspera`, `ausentados`, `enEsperaResultados`, `terminadas`, `citasPorDoctor`, `erroresHoy`, `tiempoPromedioRespuestaMs` y `origen` (`clinicos: "SQL Server · CitasDB · Count() real"`, `errores: "SIMULADO - HISTORIAL DEMO"`). Conteos clínicos reales; errores y latencia simulados. **No encontrado** configuración de métricas en appsettings ni documentación `.md` del endpoint (sí en la consola API del frontend, `app.html:2486-2497`).

Incidentes: 18 simulados, en memoria, `SIMULADO - HISTORIAL DEMO`, fechas 2026-11-16 a 2026-11-29, todos `RESUELTO`. 9 `ERROR`, 5 `ADVERTENCIA`, 4 `LENTO`; por módulo: Citas 7, Calendario 4, Recetas 3, Login 2, Doctores 2. Promedio de resolución 14,9 min. **No encontrado** campo `Severidad` ni incidentes reales en docs. Top 3 por `Tipo=ERROR` y mayor `DuracionMs`:

1. #2 “Recepción no pudo crear cita para el DoctorId 3” — 4.200 ms, 18 min.
2. #17 “Solape detectado al reprogramar una cita” — 4.100 ms, 20 min.
3. #1 “Recepción no pudo crear cita: agotado el pool de conexiones” — 3.600 ms, 8 min.

Por tiempo de resolución dentro de ERROR: #17 (20), #2 (18), #15 “Impresion de receta en blanco desde el modulo de recetas” (17).

---

## 7. DATOS PARA PRESENTACIÓN

| Dato | Cantidad real | Origen |
|---|---:|---|
| Pacientes | 10 (`PAC-000001` … `PAC-000010`) | `MicroservicioPacientes.Api/Program.cs:82-94`; Carlos Pérez, Lucía Martínez, Diego Ramírez… |
| Usuarios | 6 | `appsettings.json:18-74`: `admin`, `medico`, `recepcionista`, `rodolfo`, `adelio`, `lorena` (contraseña demo `123`). |
| Doctores como usuarios con rol `Medico` | 2 | `medico` (`MedicoID=1`, “Dra. Mariana Herrera”) y `adelio` (`MedicoID=8`, “Dr. Adelio”). |
| Doctores en catálogo del frontend | 12 entradas (IDs 1-12) | `app.ts:381-393`. **No encontrado**: tabla de médicos en SQL. |
| Citas de ejemplo | 27 INSERT | `DatosDemoReportes.sql`: 12 DEMO-REPORTES, 9 DEMO-AGENDA, 6 DEMO-HISTÓRICO. |
| Recetas | 7 INSERT | IDs 9001-9007; “Paracetamol 500 mg cada 8 horas”. |
| Notificaciones | 8 INSERT complementarias | IDs 9001-9008; además el Worker genera un `RecordatorioCita` por cita. |
| Catálogos SQL | 28 filas | 5 estados, 4 roles, 9 tipos de evento, 3 canales, 3 estados de notificación, 4 tipos de notificación. |

Cifras del `BusinessCase_MediCare_UPES.md`: no-show 24 % → 8,5 %, flujo neto $18.400 USD/año, payback 9,8 meses, ROI a 3 años 268 %, 600 citas/mes, 144 perdidas/mes, 120 horas mensuales de llamadas manuales.

### Qué problema resuelve cada módulo (1 frase simple)

- Citas: evita que dos pacientes tengan el mismo horario con el mismo médico y ordena la agenda.
- Pacientes: guarda los datos del paciente y todo lo que le ha pasado en consultas anteriores.
- Recetas: entrega y permite imprimir lo que el médico indicó al paciente, y registra si se anula.
- Notificaciones: avisa y recuerda las citas y las recetas por WhatsApp, correo o SMS.
- Reportes: muestra en un solo lugar cuántas citas, pacientes, recetas y avisos hay.
- Login y roles: decide quién entra y qué puede hacer cada persona.
- Documentos clínicos: guarda exámenes e informes para que el médico los consulte después.
- Observabilidad: permite ver fallos, tiempos de respuesta y métricas de la clínica en un panel.

---

## TABLA FINAL

| Módulo | Qué hace | Para quién sirve |
|---|---|---|
| Auth / Seguridad | Valida usuario y contraseña, emite JWT con roles y controla el acceso por políticas. | Administración, recepción, médicos y servicios internos. |
| Citas (API + Core + Dominio) | Crea, reprograma, cancela y ejecuta el flujo de citas con control de horario e historial. | Recepción (agenda general), médicos (sus citas) y administración. |
| Estados de cita | Mantiene el catálogo de los 5 estados oficiales y sus transiciones. | Todos los perfiles que gestionan agenda. |
| Documentos clínicos | Sube, lista, descarga y borra archivos de la cita (PDF, imágenes, Word, txt; máx. 10 MB). | Médicos y administración. |
| Pacientes | Registra pacientes y su historial médico con eventos idempotentes. | Médicos, recepción (alta de pacientes) y administración. |
| Recetas Médicas | Emite una receta por cita en consulta, la anula lógicamente y permite imprimirla en HTML. | Médicos y administración; pacientes destinatarios finales. |
| Notificaciones + Worker | Crea y despacha recordatorios y avisos; reintenta envíos y muestra estadísticas. | Pacientes, recepción y administración. |
| Reportes + Dashboard | Compone por HTTP totales, tendencias y listados paginados de los otros módulos. | Administración y gerencia. |
| Observabilidad / Métricas | Muestra 18 incidentes simulados con traza y conteos clínicos reales. | Administración. |
| Frontend Angular | Presenta dashboard, agenda, pacientes, historial, recetas, notificaciones, reportes y consola API. | Admin, recepción y médicos, según permisos. |
| Nuget.Persistence / Nuget.Security | Repositorio genérico con paginación/filtros y JWT + RBAC compartidos entre servicios. | Equipo de desarrollo y todos los microservicios. |
| Base de datos CitasDB | Guarda en esquemas clinica y seguridad las 14 tablas del sistema. | Todos los módulos. |

---

## GUION DE EXPO (26 diapositivas; pasos 1-18 = recorrido principal)

1. **Portada** — MediCore / MedicalAppointments_v2. “Centraliza la información de la clínica”. .NET 9, Angular 20, SQL Server 2022, 5 microservicios + Worker.
2. **El problema** — 24 % de inasistencia, 600 citas/mes, 144 perdidas, $28.800/año de costo de no actuar, 120 h de llamadas manuales.
3. **La apuesta** — 8,5 % de meta, $18.400/año de flujo neto, 9,8 meses de recuperación, 268 % ROI a 3 años.
4. **Arquitectura real** — 25 proyectos .NET, una SPA, 6 APIs + Worker, una BD con 2 esquemas y 14 tablas.
5. **Stack** — Angular 20.3.35, .NET SDK 9.0.100, EF Core 9, MediatR 12.5, Serilog, SQL Server 2022.
6. **Panel único** — 8 vistas clínicas, agenda en 3 modos, 3 drawers, consola API. Navegación por estado, no por URL.
7. **Tres roles, tres realidades** — Admin todo; Recepción agenda + llegada; Médico sus citas, recetas y documentos.
8. **El viaje de una cita** — Crear (Citada) → Llegada → En consulta → Concluida → Receta. Cinco estados oficiales.
9. **Sin dobles reservas** — Bloques de 30 min, 08:00–18:00, transacción con UPDLOCK/HOLDLOCK, conflicto 409.
10. **Historial y receta** — Eventos idempotentes, emisión solo en consulta, anulación lógica, impresión HTML.
11. **Avisos automáticos** — Worker cada 15 s, WhatsApp/Email/SMS, reintentos y estadísticas.
12. **Reportes sin BD propia** — Dashboard y 4 listados compuestos por HTTP desde los otros servicios.
13. **Seguridad** — JWT + PBKDF2 + policies RBAC + token de servicio; transparencia: HTTPS solo en perfiles locales, sin guards de Angular.
14. **Diseño** — Glass en sidebar, login y KPIs; sólido en tablas y formularios. Azul #2563EB, verde #16A34A, ámbar #F59E0B.
15. **Observabilidad honesta** — Logs reales (2 errores de Swagger), métricas con origen marcado, 18 incidentes demo.
16. **Datos demo listos para la demo** — 10 pacientes, 6 usuarios, 27 citas, 7 recetas, 8 notificaciones.
17. **Bondades** — Flujo clínico completo, control de solape, RBAC por rol, trazabilidad, panel único, seed listo.
18. **Cierre** — Tabla módulo / qué hace / para quién sirve (ver sección anterior).

19. **MediCore en una frase + traducción para el jurado** — “ordena toda la clínica… para que la clínica funcione por dentro”; tabla de términos técnicos → lenguaje de negocio.
20. **Crece sin rehacer el sistema** — de 2 a 12 doctores, otra sucursal, horario en un solo lugar, datos demo listos.
21. **Preguntas difíciles, respuestas simples** — caída, seguridad y error médico.
22-26. Mapa de módulos (2), cierre y apéndices de endpoints, modelos y “No encontrado”.

Notas para el ponente: en las diapositivas 13 y 15 conviene decir explícitamente qué es demo (clave JWT fija de demostración, incidentes simulados, métricas de error simuladas) para no sobresaludar. La presentación HTML incluye estas notas pulsando **N**.

---

## GUION PARA EL JURADO — SIN TECNICISMOS

### 1. MediCore en una frase

> Es el sistema que ordena toda la clínica: agenda, pacientes, recetas, avisos y reportes en un solo lugar. No es para pacientes, es para que la clínica funcione por dentro.

### 2. Lo que hicimos, traducido

| Lo técnico que dice el reporte | Cómo lo decís vos |
|---|---|
| Angular 20 + .NET 9 + SQL Server, 25 proyectos | Está construido con tecnología actual, no con algo viejo que en 1 año ya no sirve. |
| 5 microservicios: Citas, Pacientes, Recetas, Notificaciones, Reportes | Está separado por partes. Si falla Notificaciones, no se cae la agenda. Así se arregla fácil y se puede crecer. |
| Login con JWT, PBKDF2, roles y políticas | Cada quien entra con su perfil y solo ve lo que le toca. Recepción no ve recetas, Médico solo ve sus citas. La contraseña está cifrada, no guardada en texto. |
| 5 estados reales: Agendada, Citada, Pendiente de Resultados, Concluida, Cancelada + Llegada / En Consulta | No es una lista suelta. Es un flujo con reglas: no podés dar una receta si el paciente no está en consulta, no podés agendar 2 pacientes a la misma hora. |
| Glassmorphism híbrido | Lo bonito va en la navegación y login, pero donde se lee una receta o un dato del paciente es blanco 100%, porque un error de lectura puede ser un error médico. |
| Observabilidad: 18 incidentes, todos resueltos, 14,9 min promedio | Tenemos caja negra. Sabemos qué falló, cuándo y en cuánto se arregló. |

### 3. Los números reales del Business Case

Fuente: `BusinessCase_MediCare_UPES.md` (archivo que ya está en el repositorio). Usar tal cual:

- **600 citas al mes, 144 se pierden** hoy sin sistema por no-shows.
- **No-show baja de 24 % a 8,5 %** con recordatorios automáticos cada 15 segundos del Worker.
- **120 horas al mes** que hoy se gastan en llamadas manuales para confirmar.
- **Flujo neto: $18.400 USD / año**.
- **Payback: 9,8 meses** — se paga solo en menos de 10 meses.
- **ROI a 3 años: 268 %**.

Frase para cerrar:

> “Con 600 citas al mes, hoy se pierden 144. Con MediCore bajamos eso a 8,5 %, la inversión se recupera en 9,8 meses y en 3 años devuelve 268 %.”

Aclaración para el ponente: son las **metas del caso de negocio**, no un resultado ya medido después de implantar.

### 4. Escalable y fácil de mantener, en lenguaje de negocio

- Si mañana pasás de 2 a 12 doctores, solo agregás doctores, no rehacés el sistema.
- Si abrís otra sucursal, se conecta igual porque las partes hablan por URLs configurables.
- Si hay que cambiar un horario, se cambia en un solo lugar: 08:00 a 18:00, bloques de 30 min, ya está en el código.
- Tenés 10 pacientes demo, 27 citas demo y 7 recetas demo para demostrarlo en vivo sin usar datos reales.

### 5. Qué decir si te preguntan lo difícil

- **¿Y si se cae?** “Tenemos logs diarios, 2.757 registros en un solo día, y sabemos exactamente dónde falló. Los 2 errores reales que tuvimos fueron de Swagger, no de citas.”
- **¿Y la seguridad?** “Token que dura 8 horas y expira, contraseña con 100.000 iteraciones de cifrado, y el backend vuelve a validar todo aunque alguien intente entrar desde el frontend.”
- **¿Y si un médico se equivoca?** “La receta no se borra, se anula lógicamente y queda el historial. Todo queda registrado.”

---

## GUION DE 2 MINUTOS — PARA PRACTICAR FRENTE AL JURADO

**0:00-0:15 · Apertura (sin diapositiva, mirando al jurado)**

> “Buenos días. MediCore es el sistema que ordena toda la clínica: agenda, pacientes, recetas, avisos y reportes en un solo lugar. No es una app para pacientes; es para que la clínica funcione por dentro.”

**[Pausa. Mostrar portada.]**

**0:15-0:40 · El problema (diapositiva 2)**

> “Hoy, de 600 citas al mes, se pierden 144 porque la gente no aparece. Y la recepción gasta 120 horas al mes solo llamando para confirmar. Eso son 28.800 dólares al año que se van.”

**[Pausa. Mostrar diapositiva 3.]**

**0:40-1:05 · La apuesta (diapositiva 3)**

> “Con recordatorios automáticos cada 15 segundos, el ausentismo baja de 24 a 8,5 %. El flujo neto son 18.400 dólares al año: la inversión se recupera en 9,8 meses y en tres años devuelve el 268 %.”

**[Pausa. Mostrar agenda en modo Kanban.]**

**1:05-1:35 · La demostración (diapositiva 8 + agenda en vivo)**

> “Una cita nace, el paciente llega, entra a consulta, se emite la receta y queda cerrada. Dos reglas simples: nadie agenda dos veces el mismo horario, y no se da receta si el paciente no está en consulta. Cada persona ve solo lo que le toca: recepción la agenda, el médico sus citas, administración los números.”

**[Pausa. Mostrar diapositiva 21 - traducción para el jurado.]**

**1:35-1:50 · Confianza y escala (diapositivas 22 y 23)**

> “Si falla una parte, no cae todo: están separadas. Si mañana hay 12 doctores u otra sucursal, se conectan igual. Y si algo falla, queda registrado: 2.757 registros en un día y sabemos dónde.”

**1:50-2:00 · Cierre (diapositiva con el mapa y la frase final)**

> “Con 600 citas al mes, hoy se pierden 144. Con MediCore bajamos eso a 8,5 %, la inversión se recupera en 9,8 meses y en 3 años devuelve 268 %. Gracias.”

**Si preguntan:** usar la sección 5 (“Qué decir si te preguntan lo difícil”) y la diapositiva de preguntas. Si preguntan por los números, aclarar que son metas del business case, no resultados medidos.
