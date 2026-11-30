# Arquitectura de la app — casos de uso por perfil — MediCore

Diagrama construido **solo con código real**: 19 casos de uso, 30 endpoints verificados en los controladores,
6 procesos desplegables y los 4 perfiles definidos en `Nuget.Security` / `app.ts`.
GitHub renderiza el bloque Mermaid automáticamente.

```mermaid
flowchart LR
  A_REC[/"Recepción"/]
  A_MED[/"Doctor"/]
  A_ADM[/"Administración"/]
  A_AUTO[/"Proceso automático"/]
  subgraph SG_CITAS["Citas + Auth API · :5000"]
    direction TB
    U_LOGIN(["Iniciar sesión"])
    U_AGENDA(["Gestionar agenda"])
    U_DISP(["Consultar disponibilidad"])
    U_HORARIO(["Validar horario"])
    U_FLUJO(["Registrar flujo de cita"])
    U_DOC(["Adjuntar y descargar documentos"])
    U_OBS(["Ver métricas e incidentes"])
    S_CITAS["Citas + Auth API"]
    U_LOGIN --- S_CITAS
    U_AGENDA --- S_CITAS
    U_DISP --- S_CITAS
    U_HORARIO --- S_CITAS
    U_FLUJO --- S_CITAS
    U_DOC --- S_CITAS
    U_OBS --- S_CITAS
  end
  subgraph SG_PAC["Pacientes API · :5015"]
    direction TB
    U_PAC_ALTA(["Registrar paciente"])
    U_PAC_FICHA(["Consultar ficha e historial"])
    U_PAC_EVENTO(["Registrar evento clínico"])
    S_PAC["Pacientes API"]
    U_PAC_ALTA --- S_PAC
    U_PAC_FICHA --- S_PAC
    U_PAC_EVENTO --- S_PAC
  end
  subgraph SG_NOT["Notificaciones API · :5100"]
    direction TB
    U_NOT_ALTA(["Registrar y consultar notificaciones"])
    U_NOT_REINTENTAR(["Reintentar envío"])
    S_NOT["Notificaciones API"]
    U_NOT_ALTA --- S_NOT
    U_NOT_REINTENTAR --- S_NOT
  end
  subgraph SG_WORKER["Notifications Worker · sin puerto"]
    direction TB
    U_AUTO_NOT(["Generar y enviar recordatorios cada 15 s"])
    S_WORKER["Notifications Worker"]
    U_AUTO_NOT --- S_WORKER
  end
  subgraph SG_RECETAS["Recetas API · :5200"]
    direction TB
    U_REC_EMITIR(["Emitir receta"])
    U_REC_HIST(["Consultar historial de recetas"])
    U_REC_ANULAR(["Anular receta"])
    U_REC_IMPRIMIR(["Imprimir receta"])
    S_RECETAS["Recetas API"]
    U_REC_EMITIR --- S_RECETAS
    U_REC_HIST --- S_RECETAS
    U_REC_ANULAR --- S_RECETAS
    U_REC_IMPRIMIR --- S_RECETAS
  end
  subgraph SG_REPORTES["Reportes API · :5300"]
    direction TB
    U_DASH(["Ver dashboard"])
    U_REPORTES(["Consultar reportes"])
    S_REPORTES["Reportes API"]
    U_DASH --- S_REPORTES
    U_REPORTES --- S_REPORTES
  end
  SQL[("CitasDB<br/>esquemas: seguridad · clinica")]
  S_CITAS --> SQL
  S_PAC --> SQL
  S_NOT --> SQL
  S_WORKER --> SQL
  S_RECETAS --> SQL
  S_REPORTES --> SQL
  A_REC --> U_LOGIN
  A_MED --> U_LOGIN
  A_ADM --> U_LOGIN
  A_REC --> U_AGENDA
  A_MED --> U_AGENDA
  A_ADM --> U_AGENDA
  A_REC --> U_DISP
  A_MED --> U_DISP
  A_ADM --> U_DISP
  A_REC --> U_HORARIO
  A_MED --> U_HORARIO
  A_ADM --> U_HORARIO
  A_REC --> U_FLUJO
  A_MED --> U_FLUJO
  A_ADM --> U_FLUJO
  A_MED --> U_DOC
  A_ADM --> U_DOC
  A_ADM --> U_OBS
  A_REC --> U_PAC_ALTA
  A_MED --> U_PAC_ALTA
  A_ADM --> U_PAC_ALTA
  A_REC --> U_PAC_FICHA
  A_MED --> U_PAC_FICHA
  A_ADM --> U_PAC_FICHA
  A_MED --> U_PAC_EVENTO
  A_ADM --> U_PAC_EVENTO
  A_MED --> U_NOT_ALTA
  A_ADM --> U_NOT_ALTA
  A_MED --> U_NOT_REINTENTAR
  A_ADM --> U_NOT_REINTENTAR
  A_AUTO --> U_AUTO_NOT
  A_MED --> U_REC_EMITIR
  A_ADM --> U_REC_EMITIR
  A_MED --> U_REC_HIST
  A_ADM --> U_REC_HIST
  A_MED --> U_REC_ANULAR
  A_ADM --> U_REC_ANULAR
  A_MED --> U_REC_IMPRIMIR
  A_ADM --> U_REC_IMPRIMIR
  A_ADM --> U_DASH
  A_ADM --> U_REPORTES

  classDef actor fill:#dbeafe,stroke:#1d4ed8,stroke-width:2px,color:#0f2a4a;
  classDef caso fill:#ffffff,stroke:#64748b,stroke-width:1px,color:#16233a;
  classDef servicio fill:#0f2a4a,stroke:#0f2a4a,color:#ffffff,stroke-width:2px;
  classDef db fill:#f3e8ff,stroke:#7c3aed,stroke-width:2px,color:#4c1d95;
  class A_REC,A_MED,A_ADM,A_AUTO actor;
  class U_LOGIN,U_AGENDA,U_DISP,U_HORARIO,U_FLUJO,U_DOC,U_OBS,U_PAC_ALTA,U_PAC_FICHA,U_PAC_EVENTO,U_NOT_ALTA,U_NOT_REINTENTAR,U_AUTO_NOT,U_REC_EMITIR,U_REC_HIST,U_REC_ANULAR,U_REC_IMPRIMIR,U_DASH,U_REPORTES caso;
  class S_CITAS,S_PAC,S_NOT,S_WORKER,S_RECETAS,S_REPORTES servicio;
  class SQL db;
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
| Recepción | Iniciar sesión, Gestionar agenda, Consultar disponibilidad, Validar horario, Registrar flujo de cita, Registrar paciente, Consultar ficha e historial | Recepcionista · vistaPermitida: solo agenda |
| Doctor | Iniciar sesión, Gestionar agenda, Consultar disponibilidad, Validar horario, Registrar flujo de cita, Adjuntar y descargar documentos, Registrar paciente, Consultar ficha e historial, Registrar evento clínico, Registrar y consultar notificaciones, Reintentar envío, Emitir receta, Consultar historial de recetas, Anular receta, Imprimir receta | Medico · agenda, pacientes, historial, recetas, notificaciones |
| Administración | Iniciar sesión, Gestionar agenda, Consultar disponibilidad, Validar horario, Registrar flujo de cita, Adjuntar y descargar documentos, Ver métricas e incidentes, Registrar paciente, Consultar ficha e historial, Registrar evento clínico, Registrar y consultar notificaciones, Reintentar envío, Emitir receta, Consultar historial de recetas, Anular receta, Imprimir receta, Ver dashboard, Consultar reportes | Admin · todas las secciones, dashboard y reportes |
| Proceso automático | Generar y enviar recordatorios cada 15 s | Notifications Worker · sin puerto HTTP |

## Evidencia de cada caso

| Caso de uso | Microservicio | Perfiles | Endpoints reales |
|---|---|---|---|
| Iniciar sesión | CITAS | Recepción, Doctor, Administración | `/api/auth/login` |
| Gestionar agenda | CITAS | Recepción, Doctor, Administración | `/api/Citas`, `/api/Citas`, `/api/Citas/{id}`, `/api/Citas/{id}` |
| Consultar disponibilidad | CITAS | Recepción, Doctor, Administración | `/api/Citas/disponibilidad` |
| Validar horario | CITAS | Recepción, Doctor, Administración | `/api/Citas/validar-horario` |
| Registrar flujo de cita | CITAS | Recepción, Doctor, Administración | `/api/Citas/{id}/flujo` |
| Adjuntar y descargar documentos | CITAS | Doctor, Administración | `/api/Citas/{citaId}/documentos`, `/api/Citas/documentos/{documentoId}/descargar`, `/api/Citas/documentos/{documentoId}` |
| Ver métricas e incidentes | CITAS | Administración | `/api/admin/metricas`, `/api/observabilidad/incidentes`, `/api/observabilidad/resumen` |
| Registrar paciente | PAC | Recepción, Doctor, Administración | `/api/Pacientes` |
| Consultar ficha e historial | PAC | Recepción, Doctor, Administración | `/api/Pacientes/{id}/historial`, `/api/Pacientes/historial/cita/{citaId}/atenciones` |
| Registrar evento clínico | PAC | Doctor, Administración | `/api/Pacientes/{id}/historial/eventos` |
| Registrar y consultar notificaciones | NOT | Doctor, Administración | `/api/Notificaciones`, `/api/Notificaciones/stats` |
| Reintentar envío | NOT | Doctor, Administración | `/api/Notificaciones/{id}/reintentar` |
| Generar y enviar recordatorios cada 15 s | WORKER | Worker | `GET api/Citas` + `GET api/Pacientes/{id}` desde `NotificationWorker.cs` |
| Emitir receta | RECETAS | Doctor, Administración | `/api/Citas/{citaId}/RecetasMedicas` |
| Consultar historial de recetas | RECETAS | Doctor, Administración | `/api/RecetasMedicas/historial/paciente/{pacienteId}` |
| Anular receta | RECETAS | Doctor, Administración | `/api/RecetasMedicas/{id}` |
| Imprimir receta | RECETAS | Doctor, Administración | `/api/RecetasMedicas/{id}/imprimible` |
| Ver dashboard | REPORTES | Administración | `/api/dashboard` |
| Consultar reportes | REPORTES | Administración | `/api/reportes/pacientes`, `/api/reportes/citas`, `/api/reportes/recetas`, `/api/reportes/notificaciones` |

## Notas para el jurado

1. **Empezamos con Pacientes.** Hoy la agenda (Citas) es la puerta de entrada; Pacientes aporta la ficha y el historial.
2. **Notificaciones es independiente.** La API `:5100` administra avisos y el Worker consulta Citas y Pacientes cada 15 s.
3. **Recetas y Reportes se sumaron después**, con sus propios puertos `:5200` y `:5300`.
4. Si falla Notificaciones, la agenda sigue funcionando: no hay una sola base de código, hay procesos separados.

Generado con `python generar_casos_uso.py`. Sin herramientas externas; el PNG se crea con el Edge ya instalado.
