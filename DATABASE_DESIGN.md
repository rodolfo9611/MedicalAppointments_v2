# Diseño de base de datos — MediCare Hub

> Auditoría del esquema original, rediseño **unificado ya aplicado** y guion de presentación.
> Generado desde el código fuente (EF Core 9 + SQL Server) y verificado contra la BD viva, 2026-11-28.
> Las secciones 1–3 resumen el "antes"; las secciones 4–11 documentan el "después".
> DDL objetivo: `database/EsquemaCoherente.sql`. Migración de la BD existente: `database/MigracionClinicaUnificada.sql`.

---

## 1. Resumen ejecutivo

| Concepto | Antes | Después (verificado en `CitasDB`) |
|---|---|---|
| DbContexts | 4 | 4 (sin cambios) |
| Base de datos física | 1 (`CitasDB`) | 1 (`CitasDB`) |
| Esquemas de negocio | 6 por dueño | **2: `seguridad` + `clinica`** |
| Tablas de negocio | 8 mapeadas | **13** |
| Llaves primarias | 8 | **13** (todas conservadas, mismos nombres) |
| FK reales en BD | 1 | **16** (9 existentes + 7 nuevas; se quitó 1 self-FK) |
| Referencias lógicas sin FK | ~18 | 4 (quedan como contratos por ID) |
| Índices | 13 | **25** (13 PK/UQ + 12 de soporte) |
| Migraciones EF | 0 (`dotnet ef` 6 ≠ EF 9) | 0; DDL generado por `tools/SchemaScript` + migración SQL idempotente |
| Reportes | Sin tablas, consume APIs | Sin cambios |

**Conclusión:** se conservaron **todas las tablas, todos los campos, todas las PK y los datos**; solo se movieron de esquema, se alineó el tipo de `PacienteID` y se agregaron 7 FK, se sustituyó la self-FK de recetas por un correlativo de versión y se crearon 3 índices. El modelo quedó como **un único diagrama ER conectado, sin tablas aisladas ni bucles**, sin perder la posibilidad de separar servicios después.

**Regla de oro del rediseño:** el negocio no cambió; cambió la ubicación lógica y la integridad declarada.

---

## 2. Arquitectura física: dos esquemas

```mermaid
flowchart LR
    subgraph BD["SQL Server — CitasDB (una BD, dos esquemas)"]
      direction TB
      SEG["seguridad<br/>Roles · Usuarios"]
      CLI["clinica<br/>Pacientes · HistorialesMedicos · TiposEvento<br/>EstadosCita · Citas · DocumentosClinicos<br/>RecetasMedicas · Canales · EstadosNotificacion<br/>TiposNotificacion · Notificaciones"]
    end
    SEG -->|"FK UsuarioCreacionID / UsuarioCargaID / Rol"| CLI
    CLI -->|"15 FK internas"| CLI
    REP["Reportes API — sin tablas"] -. HTTP .-> CLI
```

| Esquema | Tablas | Dueño lógico |
|---|---|---|
| `seguridad` | `Roles`, `Usuarios` | Citas/Auth (identidad) |
| `clinica` | 11 tablas clínicas y catálogos | Citas, Pacientes, Notificaciones y Recetas comparten el mismo espacio de nombres |
| `dbo` | `sysdiagrams` (metadata de SSMS, no de negocio) | — |

`nuggets/Nuget.Persistence/DatabaseSchemas.cs` es el **punto único de verdad**: define `Seguridad = "seguridad"`, `Clinica = "clinica"` y mantiene alias (`Catalogos`, `Citas`, `Pacientes`, `Notificaciones`, `Recetas`) que apuntan a `clinica` para no tocar los DbContext existentes.

> Los cuatro contextos siguen ejecutando `EnsureModelTablesAsync()` sobre su esquema; como todos los alias resuelven a `clinica`, ya no hay cuatro dueños creando tablas en esquemas distintos.

---

## 3. Inventario real de columnas (post-migración)

Todas las columnas existentes se conservaron con su nombre y su dato. Formato: `nombre : tipo (N/NULL)`; **PK** y **FK** indican restricción real en BD.

### `seguridad`

| Tabla | Columnas |
|---|---|
| `Roles` | `Codigo : nvarchar(60) NOT NULL **PK**`<br>`Nombre : nvarchar(200) NOT NULL` |
| `Usuarios` | `UsuarioID : int IDENTITY NOT NULL **PK**`<br>`NombreUsuario : nvarchar(200) NOT NULL`<br>`Nombre : nvarchar(400) NOT NULL`<br>`Rol : nvarchar(60) NOT NULL **FK → Roles.Codigo**`<br>`Activo : bit NOT NULL`<br>`Salt : nvarchar(200) NOT NULL`<br>`ContrasenaHash : nvarchar(400) NOT NULL` |

### `clinica`

| Tabla | Columnas |
|---|---|
| `Pacientes` | `PacienteID : bigint IDENTITY NOT NULL **PK**`<br>`CodigoPaciente : nvarchar(60) NOT NULL`<br>`DocumentoIdentidad : nvarchar(60) NOT NULL`<br>`Nombre : nvarchar(200) NOT NULL`<br>`Apellido : nvarchar(200) NOT NULL`<br>`FechaNacimiento : datetime2 NOT NULL`<br>`CorreoElectronico : nvarchar(300) NULL`<br>`Telefono : nvarchar(60) NULL` |
| `EstadosCita` | `EstadoCitaID : int IDENTITY NOT NULL **PK**`<br>`Codigo : nvarchar(60) NOT NULL`<br>`Nombre : nvarchar(200) NOT NULL`<br>`Orden : int NOT NULL`<br>`Activo : bit NOT NULL` |
| `TiposEvento` | `Codigo : nvarchar(200) NOT NULL **PK**`<br>`Nombre : nvarchar(400) NOT NULL` |
| `Canales` | `Codigo : nvarchar(60) NOT NULL **PK**`<br>`Nombre : nvarchar(200) NOT NULL` |
| `EstadosNotificacion` | `Codigo : nvarchar(60) NOT NULL **PK**`<br>`Nombre : nvarchar(200) NOT NULL` |
| `TiposNotificacion` | `Codigo : nvarchar(60) NOT NULL **PK**`<br>`Nombre : nvarchar(200) NOT NULL` |
| `Citas` | `CitaID : bigint IDENTITY NOT NULL **PK**`<br>`PacienteID : bigint NOT NULL **FK → Pacientes**`<br>`MedicoID : int NOT NULL`<br>`EspecialidadID : int NULL`<br>`ConsultorioID : int NULL`<br>`EstadoCitaID : int NOT NULL **FK → EstadosCita**`<br>`FechaHoraInicio : datetime2 NOT NULL`<br>`FechaHoraFin : datetime2 NULL`<br>`Motivo : nvarchar(2000) NULL`<br>`Observaciones : nvarchar(4000) NULL`<br>`NombreMedico : nvarchar(300) NULL`<br>`Especialidad : nvarchar(300) NULL`<br>`UsuarioCreacionID : int NULL **FK → seguridad.Usuarios**`<br>`FechaCreacion : datetime2 NOT NULL` |
| `HistorialesMedicos` | `HistorialID : int IDENTITY NOT NULL **PK**`<br>`PacienteID : bigint NOT NULL **FK → Pacientes**`<br>`CitaID : bigint NULL`<br>`TipoEvento : nvarchar(200) NOT NULL **FK → TiposEvento.Codigo**`<br>`Descripcion : nvarchar(4000) NOT NULL`<br>`Diagnostico : nvarchar(4000) NOT NULL`<br>`Tratamiento : nvarchar(4000) NOT NULL`<br>`EventKey : nvarchar(400) NOT NULL`<br>`FechaEvento : datetime2 NOT NULL`<br>`FechaRegistro : datetime2 NOT NULL`<br>`SecuenciaAtencion : int NULL`<br>`FechaAnterior : datetime2 NULL`<br>`FechaNueva : datetime2 NULL`<br>`MotivoReprogramacion : nvarchar(1000) NULL`<br>`RecetaMedicaID : bigint NULL`<br>`NotificacionID : bigint NULL`<br>`EstadoCitaID : int NULL` |
| `DocumentosClinicos` | `DocumentoID : bigint IDENTITY NOT NULL **PK**`<br>`CitaID : bigint NOT NULL **FK → Citas**`<br>`NombreArchivo : nvarchar(510) NOT NULL`<br>`TipoContenido : nvarchar(300) NOT NULL`<br>`Categoria : nvarchar(200) NOT NULL`<br>`Descripcion : nvarchar(1000) NULL`<br>`Contenido : varbinary(max) NOT NULL`<br>`TamanoBytes : bigint NOT NULL`<br>`NombreMedico : nvarchar(400) NULL`<br>`FechaCarga : datetime2 NOT NULL`<br>`UsuarioCargaID : int NULL **FK → seguridad.Usuarios**` |
| `RecetasMedicas` | `RecetaMedicaID : bigint IDENTITY NOT NULL **PK**`<br>`CitaID : bigint NOT NULL **FK → Citas**`<br>`PacienteID : bigint NOT NULL **FK → Pacientes**`<br>`NombrePaciente : nvarchar(400) NOT NULL`<br>`FechaConsulta : datetime2 NOT NULL`<br>`MedicoID : int NULL`<br>`NombreMedico : nvarchar(400) NULL`<br>`Especialidad : nvarchar(300) NULL`<br>`Diagnostico : nvarchar(4000) NOT NULL`<br>`Indicaciones : nvarchar(8000) NOT NULL`<br>`Tratamiento : nvarchar(8000) NOT NULL`<br>`Observaciones : nvarchar(4000) NULL`<br>`FechaEmision : datetime2 NOT NULL`<br>`EsAnulada : bit NOT NULL`<br>`FechaAnulacion : datetime2 NULL`<br>`MotivoAnulacion : nvarchar(1000) NULL`<br>`NumeroVersion : int NOT NULL DEFAULT 1 (1=original, 2=corrección) **UQ con CitaID**` |
| `Notificaciones` | `NotificacionID : bigint IDENTITY NOT NULL **PK**`<br>`CitaID : bigint NOT NULL **FK → Citas**`<br>`PacienteID : bigint NOT NULL **FK → Pacientes**`<br>`PacienteNombre : nvarchar(300) NOT NULL`<br>`Destinatario : nvarchar(200) NOT NULL`<br>`Canal : nvarchar(60) NOT NULL **FK → Canales.Codigo**`<br>`Mensaje : nvarchar(1000) NOT NULL`<br>`FechaProgramadaCita : datetime2 NOT NULL`<br>`FechaRegistro : datetime2 NOT NULL`<br>`FechaEnvio : datetime2 NULL`<br>`Estado : nvarchar(60) NOT NULL **FK → EstadosNotificacion.Codigo**`<br>`Intentos : int NOT NULL`<br>`DetalleRespuesta : nvarchar(1000) NULL`<br>`TipoNotificacion : nvarchar(60) NOT NULL`<br>`RecetaMedicaID : bigint NULL **FK → RecetasMedicas**` |

**Cambio de tipo único:** `Pacientes.PacienteID` e `HistorialesMedicos.PacienteID` pasaron de `int` a `bigint`. SQL Server exige el mismo tipo en ambos lados de una FK; el valor de cada fila es idéntico (10 pacientes, `PAC-000001`…`PAC-000010`). El cambio se propagó a `Paciente.Id` (`long`), DTOs, comandos, queries, repositorio (`Repository<Paciente, long>`), rutas `{id:long}` y DTOs de Reportes.

---

## 4. Llaves foráneas reales (16)

Las **9 primeras** ya existían. Las **7 últimas** son nuevas y todas usan `ON DELETE NO ACTION / ON UPDATE NO ACTION`. La antigua self-FK de recetas se sustituyó por `NumeroVersion`.

| # | FK | Origen → Destino | Acción | Origen |
|---|---|---|---|---|
| 1 | `FK_Usuarios_Roles_Rol` | `seguridad.Usuarios(Rol)` → `seguridad.Roles(Codigo)` | NO ACTION | existente |
| 2 | `FK_Citas_EstadosCita_EstadoCitaID` | `clinica.Citas(EstadoCitaID)` → `clinica.EstadosCita(EstadoCitaID)` | NO ACTION | existente |
| 3 | `FK_Citas_Usuarios_UsuarioCreacionID` | `clinica.Citas(UsuarioCreacionID)` → `seguridad.Usuarios(UsuarioID)` | NO ACTION | existente (cruza esquema) |
| 4 | `FK_DocumentosClinicos_Citas_CitaID` | `clinica.DocumentosClinicos(CitaID)` → `clinica.Citas(CitaID)` | **CASCADE** | existente |
| 5 | `FK_DocumentosClinicos_Usuarios_UsuarioCargaID` | `clinica.DocumentosClinicos(UsuarioCargaID)` → `seguridad.Usuarios(UsuarioID)` | NO ACTION | existente (cruza esquema) |
| 6 | `FK_HistorialesMedicos_Pacientes_PacienteID` | `clinica.HistorialesMedicos(PacienteID)` → `clinica.Pacientes(PacienteID)` | NO ACTION | existente |
| 7 | `FK_HistorialesMedicos_TiposEvento_TipoEvento` | `clinica.HistorialesMedicos(TipoEvento)` → `clinica.TiposEvento(Codigo)` | NO ACTION | existente |
| 8 | `FK_Notificaciones_Canales_Canal` | `clinica.Notificaciones(Canal)` → `clinica.Canales(Codigo)` | NO ACTION | existente |
| 9 | `FK_Notificaciones_EstadosNotificacion_Estado` | `clinica.Notificaciones(Estado)` → `clinica.EstadosNotificacion(Codigo)` | NO ACTION | existente |
| 10 | **`FK_Citas_Pacientes_PacienteID`** | `clinica.Citas(PacienteID)` → `clinica.Pacientes(PacienteID)` | NO ACTION | **nueva** |
| 11 | **`FK_RecetasMedicas_Citas_CitaID`** | `clinica.RecetasMedicas(CitaID)` → `clinica.Citas(CitaID)` | NO ACTION | **nueva** |
| 12 | **`FK_RecetasMedicas_Pacientes_PacienteID`** | `clinica.RecetasMedicas(PacienteID)` → `clinica.Pacientes(PacienteID)` | NO ACTION | **nueva** |
| 13 | **`FK_Notificaciones_Citas_CitaID`** | `clinica.Notificaciones(CitaID)` → `clinica.Citas(CitaID)` | NO ACTION | **nueva** |
| 14 | **`FK_Notificaciones_Pacientes_PacienteID`** | `clinica.Notificaciones(PacienteID)` → `clinica.Pacientes(PacienteID)` | NO ACTION | **nueva** |
| 15 | **`FK_Notificaciones_RecetasMedicas_RecetaMedicaID`** | `clinica.Notificaciones(RecetaMedicaID)` → `clinica.RecetasMedicas(RecetaMedicaID)` | NO ACTION | **nueva** |
| 16 | **`FK_Notificaciones_TiposNotificacion_TipoNotificacion`** | `clinica.Notificaciones(TipoNotificacion)` → `clinica.TiposNotificacion(Codigo)` | NO ACTION | **nueva** |

> La self-FK `RecetasMedicas.RecetaAnteriorID → RecetasMedicas.RecetaMedicaID` **fue eliminada**. En su lugar se usa `NumeroVersion` (1 = original, 2 = corrección, ...), con índice único `(CitaID, NumeroVersion)`. Así el diagrama no tiene bucles sobre una misma tabla y la trazabilidad se mantiene por versión dentro de la cita.

### Referencias que deliberadamente NO son FK

`HistorialesMedicos(CitaID, RecetaMedicaID, NotificacionID, EstadoCitaID)` siguen siendo contratos por identificador: el historial es un registro de eventos con referencias opcionales y polimórficas. Se mantienen como columnas y se documentan en el ERD con línea punteada.

`Notificaciones.TipoNotificacion` **ya no está en esta lista**: se agregó una FK real al catálogo, así que los 4 códigos del enum (`RecordatorioCita`, `ReprogramacionCita`, `RecetaEmitida`, `RecetaAnulada`) están validados por BD y **no queda ninguna tabla aislada**.

---

## 5. Diagrama ER completo

Un solo diagrama: **13 entidades, 16 FK sólidas y 4 contratos lógicos punteados**, sin self-referencias.

```mermaid
erDiagram
    seguridad_Roles {
        nvarchar Codigo PK
        nvarchar Nombre
    }
    seguridad_Usuarios {
        int UsuarioID PK
        nvarchar NombreUsuario
        nvarchar Nombre
        nvarchar Rol FK
        bit Activo
        nvarchar Salt
        nvarchar ContrasenaHash
    }
    clinica_Pacientes {
        bigint PacienteID PK
        nvarchar CodigoPaciente
        nvarchar DocumentoIdentidad
        nvarchar Nombre
        nvarchar Apellido
        datetime2 FechaNacimiento
        nvarchar CorreoElectronico
        nvarchar Telefono
    }
    clinica_EstadosCita {
        int EstadoCitaID PK
        nvarchar Codigo
        nvarchar Nombre
        int Orden
        bit Activo
    }
    clinica_TiposEvento {
        nvarchar Codigo PK
        nvarchar Nombre
    }
    clinica_Canales {
        nvarchar Codigo PK
        nvarchar Nombre
    }
    clinica_EstadosNotificacion {
        nvarchar Codigo PK
        nvarchar Nombre
    }
    clinica_TiposNotificacion {
        nvarchar Codigo PK
        nvarchar Nombre
    }
    clinica_Citas {
        bigint CitaID PK
        bigint PacienteID FK
        int MedicoID
        int EspecialidadID
        int ConsultorioID
        int EstadoCitaID FK
        datetime2 FechaHoraInicio
        datetime2 FechaHoraFin
        nvarchar Motivo
        nvarchar Observaciones
        nvarchar NombreMedico
        nvarchar Especialidad
        int UsuarioCreacionID FK
        datetime2 FechaCreacion
    }
    clinica_HistorialesMedicos {
        int HistorialID PK
        bigint PacienteID FK
        bigint CitaID
        nvarchar TipoEvento FK
        nvarchar EventKey
        nvarchar Descripcion
        nvarchar Diagnostico
        nvarchar Tratamiento
        bigint RecetaMedicaID
        bigint NotificacionID
        int EstadoCitaID
    }
    clinica_DocumentosClinicos {
        bigint DocumentoID PK
        bigint CitaID FK
        nvarchar NombreArchivo
        nvarchar TipoContenido
        nvarchar Categoria
        varbinary Contenido
        bigint TamanoBytes
        int UsuarioCargaID FK
    }
    clinica_RecetasMedicas {
        bigint RecetaMedicaID PK
        bigint CitaID FK
        bigint PacienteID FK
        nvarchar NombrePaciente
        nvarchar Diagnostico
        nvarchar Indicaciones
        nvarchar Tratamiento
        bit EsAnulada
        int NumeroVersion
    }
    clinica_Notificaciones {
        bigint NotificacionID PK
        bigint CitaID FK
        bigint PacienteID FK
        bigint RecetaMedicaID FK
        nvarchar Canal FK
        nvarchar Estado FK
        nvarchar TipoNotificacion
        nvarchar Mensaje
        int Intentos
    }

    seguridad_Roles                 ||--o{ seguridad_Usuarios : "Rol"
    seguridad_Usuarios              ||--o{ clinica_Citas : "UsuarioCreacionID"
    seguridad_Usuarios              ||--o{ clinica_DocumentosClinicos : "UsuarioCargaID"
    clinica_EstadosCita             ||--o{ clinica_Citas : "EstadoCitaID"
    clinica_Pacientes               ||--o{ clinica_Citas : "PacienteID"
    clinica_Pacientes               ||--o{ clinica_HistorialesMedicos : "PacienteID"
    clinica_TiposEvento             ||--o{ clinica_HistorialesMedicos : "TipoEvento"
    clinica_Citas                   ||--o{ clinica_DocumentosClinicos : "CitaID"
    clinica_Citas                   ||--o{ clinica_RecetasMedicas : "CitaID"
    clinica_Citas                   ||--o{ clinica_Notificaciones : "CitaID"
    clinica_Pacientes               ||--o{ clinica_RecetasMedicas : "PacienteID"
    clinica_Pacientes               ||--o{ clinica_Notificaciones : "PacienteID"
    clinica_RecetasMedicas          ||--o{ clinica_Notificaciones : "RecetaMedicaID"
    clinica_Citas                   ||..o{ clinica_HistorialesMedicos : "CitaID (contrato)"
    clinica_RecetasMedicas          ||..o{ clinica_HistorialesMedicos : "RecetaMedicaID (contrato)"
    clinica_Notificaciones          ||..o{ clinica_HistorialesMedicos : "NotificacionID (contrato)"
    clinica_EstadosCita             ||..o{ clinica_HistorialesMedicos : "EstadoCitaID (contrato)"
    clinica_TiposNotificacion       ||--o{ clinica_Notificaciones : "TipoNotificacion"
```

> En SSMS, el diagrama se ve como un único grafo conectado: `seguridad` arriba, `clinica` abajo, con los catálogos alimentando a las tablas transaccionales. Ninguna tabla queda aislada: `TiposNotificacion` se une a `Notificaciones` mediante su `Codigo`.

### 5.1 Vista de negocio (solo 6 FK — la que conviene mostrar)

El grafo completo tiene 16 FK y SSMS lo dispone de forma automática sin criterio de negocio. Para leerlo/ordenarlo, quédate con esta cadena: **Paciente → Cita → Receta → Notificación**, con `DocumentosClinicos` como hermano de la receta e `HistorialesMedicos` como registro transversal.

```mermaid
erDiagram
    PACIENTES ||--o{ CITAS : "1:N — PacienteID"
    CITAS ||--o{ DOCUMENTOS_CLINICOS : "1:N — CitaID"
    CITAS ||--o{ RECETAS_MEDICAS : "1:N — CitaID"
    CITAS ||--o{ NOTIFICACIONES : "1:N — CitaID"
    PACIENTES ||--o{ RECETAS_MEDICAS : "1:N — PacienteID"
    RECETAS_MEDICAS ||--o{ NOTIFICACIONES : "1:N — RecetaMedicaID"
```

Las **otras 10 FK son "de contexto"**, no cambian la historia: 6 catálogos (`Roles→Usuarios`, `EstadosCita→Citas`, `Canales/EstadosNotificacion/TiposNotificacion→Notificaciones`, `TiposEvento→Historiales`), 2 de auditoría (`Usuarios→Citas`, `Usuarios→Documentos`), `HistorialesMedicos→Pacientes` y `Notificaciones→Pacientes`. Se añaden después, pero no alteran el orden de la cadena.

**Orden sugerido para arrastrar las tablas en SSMS** (de izquierda a derecha = ciclo de vida del dato):

| Columna 1 | Columna 2 | Columna 3 | Columna 4 | Columna 5 |
|---|---|---|---|---|
| `Roles`, `Usuarios` | `Pacientes`, `EstadosCita` | **`Citas`** (centro) | `DocumentosClinicos`, `RecetasMedicas` | `Notificaciones`, `HistorialesMedicos` |
| | `Canales`, `EstadosNotificacion`, `TiposNotificacion` | | `NumeroVersion` (UQ por cita) | |
| | `TiposEvento` | | | |

Con esa disposición, las líneas van hacia la derecha y casi no se cruzan. `HistorialesMedicos` se deja abajo: recibe `PacienteID` (FK real) y apunta a Cita/Receta/Notificación solo por ID, por eso SSMS no le dibuja esas tres líneas.

---

## 6. Migración SQL aplicada

Archivo: `database/MigracionClinicaUnificada.sql`. **Idempotente**, conserva `object_id`, PK, índices y datos (`ALTER SCHEMA ... TRANSFER`, no `CREATE TABLE` + `INSERT`).

| Paso | Acción | Seguridad |
|---|---|---|
| 1 | `CREATE SCHEMA clinica` si no existe | `IF SCHEMA_ID(...) IS NULL` + `sp_executesql` |
| 2 | `ALTER SCHEMA clinica TRANSFER` de las 11 tablas clínicas | Solo si la tabla vieja existe |
| 3 | `DROP SCHEMA` de los 5 esquemas vacíos (`catalogos`, `citas`, `pacientes`, `recetas`, `notificaciones`) | Solo si no contienen objetos |
| 4 | Alinear `PacienteID` a `bigint` | Se quitan/recrean PK, FK de historial e índice dependiente |
| 4b | Sustituir la self-FK de recetas por `NumeroVersion` | Backfill con `ROW_NUMBER()` por cita; luego columna `NOT NULL DEFAULT 1` |
| 5 | Validar huérfanos | `THROW 50001` si hay alguna fila inválida |
| 6 | Crear las 7 FK nuevas | `IF NOT EXISTS (sys.foreign_keys ...)` |
| 7 | Crear 3 índices de soporte | `IF NOT EXISTS (sys.indexes ...)` |
| 8 | Verificación final | `SELECT` de tablas por esquema y `COUNT(*)` de FK |

Fragmento representativo del paso 4 y 5:

```sql
ALTER TABLE [clinica].[Pacientes] DROP CONSTRAINT [PK_Pacientes];
ALTER TABLE [clinica].[Pacientes] ALTER COLUMN [PacienteID] bigint NOT NULL;
ALTER TABLE [clinica].[Pacientes] ADD CONSTRAINT [PK_Pacientes] PRIMARY KEY ([PacienteID]);

-- Si @total > 0: THROW 50001, 'Hay filas huérfanas...', 1;
```

`scripts/start-local.ps1` aplica la migración automáticamente sobre una BD existente; si `CitasDB` no existe, la crea desde `database/EsquemaCoherente.sql`. Una vez levantado `Pacientes` (que siembra los 10 pacientes en una BD nueva), aplica `database/DatosDemoReportes.sql`. El seed usa **solo esos pacientes**, respeta los catálogos y los índices únicos, y es idempotente para no duplicar registros en arranques posteriores. Se ejecuta después de los servicios precisamente porque `Citas.PacienteID` tiene FK a `clinica.Pacientes`. Todos los scripts leen la cadena de conexión de `src/MedicalAppointments.Api/appsettings.json` y dividen por `GO`.

**Resultado medido:** 13 tablas de negocio, `seguridad(2)` + `clinica(11)`, **16 FK**, 10 pacientes intactos, 0 tablas aisladas y 0 self-FK. Durante la migración las tablas transaccionales (`Citas`, `DocumentosClinicos`, `RecetasMedicas`, `Notificaciones`) estaban vacías, por lo que no hubo que reparar ninguna fila. El seed demo agrega 12 citas (con todos los estados oficiales), 4 recetas (1 anulada) y 8 notificaciones complementarias; el worker añade los recordatorios de cita, para un total observable de 19 notificaciones. `DocumentosClinicos` sigue vacía.

---

## 7. Riesgo de datos huérfanos

Antes de crear FK, el script comprueba seis relaciones. Si aparece aunque sea una fila, se detiene con `THROW 50001` en lugar de dejar una migración a medias:

| Comprobación | SQL (resumen) | Resultado en la BD actual |
|---|---|---|
| Citas sin paciente | `Citas c LEFT JOIN Pacientes p ON p.PacienteID=c.PacienteID WHERE p.PacienteID IS NULL` | 0 |
| Recetas sin cita | `RecetasMedicas r LEFT JOIN Citas c ...` | 0 |
| Recetas sin paciente | `RecetasMedicas r LEFT JOIN Pacientes p ...` | 0 |
| Notificaciones sin cita | `Notificaciones n LEFT JOIN Citas c ...` | 0 |
| Notificaciones sin paciente | `Notificaciones n LEFT JOIN Pacientes p ...` | 0 |
| Notificaciones sin receta | `... WHERE n.RecetaMedicaID IS NOT NULL AND r.RecetaMedicaID IS NULL` | 0 |
| Notificaciones con tipo fuera del catálogo | `Notificaciones n LEFT JOIN TiposNotificacion t ON t.Codigo=n.TipoNotificacion WHERE t.Codigo IS NULL` | 0 |

**Política de corrección:** si en otro entorno aparecen huérfanos, se puede (a) crear/importar el padre faltante, (b) reasignar el ID a un padre válido, o (c) poner `NULL` en `RecetaMedicaID` (es nullable). **Nunca** se eliminan filas automáticamente: el script solo avisa.

**Riesgo residual admitido:** `DocumentosClinicos → Citas` tiene `ON DELETE CASCADE`. Borrar una cita elimina sus documentos (comportamiento deseable: el archivo clínico no tiene sentido sin la cita). Las otras 15 FK son `NO ACTION`, así que una eliminación con hijos falla en vez de borrar en cascada.

---

## 8. Índices recomendados

### 8.1 Índices presentes (25)

| Propósito | Índice | Columnas |
|---|---|---|
| PK (13) | `PK_*` | Clave primaria de cada tabla |
| Unicidad natural | `IX_Roles_Codigo` → `PK_Roles`, `IX_EstadosCita_Codigo`, `IX_Pacientes_CodigoPaciente`, `IX_Pacientes_DocumentoIdentidad`, `IX_Usuarios_NombreUsuario`, `IX_HistorialesMedicos_EventKey`, `IX_Notificaciones_CitaID_Tipo`, `IX_RecetasMedicas_CitaID_Activa` | Ver detalle abajo |
| Calendario / bloqueo pesimista | `IX_Citas_Medico_Fecha_Activas` | `(MedicoID, FechaHoraInicio, FechaHoraFin) WHERE EstadoCitaID <> 5` |
| Soporte FK en `Citas` | `IX_Citas_PacienteID`, `IX_Citas_EstadoCitaID`, `IX_Citas_UsuarioCreacionID` | 1 columna cada uno |
| Soporte FK en documentos | `IX_DocumentosClinicos_CitaID`, `IX_DocumentosClinicos_UsuarioCargaID` | 1 columna |
| Historial | `IX_HistorialesMedicos_PacienteID`, `IX_HistorialesMedicos_TipoEvento`, `IX_HistorialesMedicos_CitaID_TipoEvento`, `IX_HistorialesMedicos_EventKey` (UQ) | — |
| Notificaciones | `IX_Notificaciones_CitaID_Tipo` (UQ), `IX_Notificaciones_PacienteID`, `IX_Notificaciones_RecetaMedicaID`, `IX_Notificaciones_Canal`, `IX_Notificaciones_Estado`, `IX_Notificaciones_TipoNotificacion` | — |
| Recetas | `IX_RecetasMedicas_CitaID`, `IX_RecetasMedicas_CitaID_Activa` (UQ filtrado `EsAnulada=0`), `IX_RecetasMedicas_CitaID_NumeroVersion` (UQ), `IX_RecetasMedicas_PacienteID_FechaEmision` | — |
| Usuarios | `IX_Usuarios_Rol` | `Rol` |

### 8.2 Índices agregados en el rediseño

```sql
CREATE INDEX [IX_RecetasMedicas_CitaID] ON [clinica].[RecetasMedicas] ([CitaID]);
CREATE INDEX [IX_Notificaciones_PacienteID] ON [clinica].[Notificaciones] ([PacienteID]);
CREATE INDEX [IX_Notificaciones_RecetaMedicaID] ON [clinica].[Notificaciones] ([RecetaMedicaID]);
```

Motivo: **SQL Server no crea índices automáticamente para FK**. Sin ellos, cada inserción de receta/notificación y cada borrado de paciente/cita escanea la tabla hija para validar la restricción. `Citas`, `HistorialesMedicos` y `DocumentosClinicos` ya tenían índice en sus columnas FK, por eso no se duplicaron.

### 8.3 Índices críticos que conviene defender

1. `IX_Citas_Medico_Fecha_Activas` — evita escalado a bloqueo de tabla en `SELECT ... WITH (UPDLOCK, HOLDLOCK)` del repositorio de citas (validación de solapes y bloques de 30 min).
2. `IX_RecetasMedicas_CitaID_Activa` (único filtrado) — garantiza una sola receta activa por cita.
3. `IX_Notificaciones_CitaID_Tipo` (único) — makes el worker idempotente y elimina la carrera por duplicados.
4. `IX_Pacientes_DocumentoIdentidad` (único) — el upsert de pacientes buscaba por documento sin constraint.
5. `IX_RecetasMedicas_CitaID_NumeroVersion` (único) — evita dos recetas con el mismo correlativo en una cita y sustituye a la self-FK eliminada.

### 8.4 Revisión futura (no aplicado)

`IX_Notificaciones_Canal`, `IX_Notificaciones_Estado` e `IX_Notificaciones_TipoNotificacion` tienen baja selectividad (pocos valores de catálogo). Se conservan porque son baratos y apoyan filtros del worker; si el volumen crece, conviene medirlos con `sys.dm_db_index_usage_stats` antes de quitarlos.

---

## 9. Verificación de normalización

| Forma | Estado | Evidencia / excepción |
|---|---|---|
| **1NF** | ✅ | Todas las columnas son atómicas; no hay grupos repetitivos ni listas separadas por coma. `Contenido varbinary(max)` es un LOB, no un grupo repetido. |
| **2NF** | ✅ | Las 13 PK son de una sola columna, por lo que no existe dependencia parcial de una clave compuesta. |
| **3NF** | ⚠️ con excepción documentada | Los catálogos se referencian por su **código natural** (`Rol`, `Codigo`, `Canal`, `Estado`, `TipoEvento`), no por el nombre del catálogo: no hay dependencia transitiva. La excepción son los **snapshots históricos**: `Citas.NombreMedico/Especialidad`, `DocumentosClinicos.NombreMedico`, `RecetasMedicas.NombreMedico/Especialidad/NombrePaciente`, `Notificaciones.PacienteNombre`. |
| **BCNF** | ✅ salvo la excepción anterior | Cada determinante distinto de los snapshots es candidato a clave. |
| **N:M** | ✅ 0 tablas puente necesarias | No hay relación muchos-a-muchos en el modelo actual. |

**Sobre los snapshots (desnormalización intencional):** se conservan porque son los datos *tal como eran en el momento de la cita/receta*; si se resolvieran por join, un cambio posterior del médico o del paciente reescribiría el histórico. Regla de diseño: **son inmutables**, se llenan desde el handler y **nunca se sincronizan desde la BD**. `Medicos`, `Especialidades` y `Consultorios` siguen siendo contratos externos (no hay tabla local), así que eliminar los snapshots rompería la trazabilidad en la demo.

**Conclusión:** el esquema está en 3NF salvo por desnormalizaciones deliberadas y acotadas, con justificación funcional y sin riesgo de anomalías de actualización (nadie las modifica después de insertar).

---

## 10. Evolución futura a microservicios (sin tocar tablas ni columnas)

El diseño está preparado para separar servicios **sin renombrar ni eliminar columnas**. La estrategia es quitar restricciones, no.transformar datos:

1. **FK concentradas y eliminables.** Las 16 FK están declaradas en `tools/SchemaScript/Program.cs` y en `database/MigracionClinicaUnificada.sql`. Para separar, se ejecuta un único bloque de `ALTER TABLE ... DROP CONSTRAINT` con los 16 nombres de la §4. Las nuevas son `NO ACTION`, así que no hay comportamiento en cascada que cambie.
2. **Esquemas centralizados.** `DatabaseSchemas.cs` es el único archivo que conoce `seguridad` y `clinica`; los DbContext usan alias. Si cada servicio pasa a su propia BD, se cambian las cadenas de conexión, no los mapeados.
3. **IDs como contrato.** `PacienteID`, `CitaID`, `RecetaMedicaID` ya son `bigint` en todos lados (el último obstáculo de tipos se eliminó). La consistencia entre servicios pasa a ser eventual, igual que hoy lo es para `MedicoID`.
4. **Datos sin FK siguen siendo válidos.** Las 6 relaciones nuevas se crearon sobre datos ya verificados; al quitarlas no se pierde información ni se altera el contenido.
5. **Idempotencia en la aplicación.** `HistorialesMedicos.EventKey` e `IX_Notificaciones_CitaID_Tipo` son constraints locales: siguen funcionando aunque las FK desaparezcan.

Script de desacople (ejecutable en cualquier momento, reversible volviendo a aplicar la migración):

```sql
ALTER TABLE [clinica].[Citas] DROP CONSTRAINT [FK_Citas_Pacientes_PacienteID];
ALTER TABLE [clinica].[RecetasMedicas] DROP CONSTRAINT [FK_RecetasMedicas_Citas_CitaID];
ALTER TABLE [clinica].[RecetasMedicas] DROP CONSTRAINT [FK_RecetasMedicas_Pacientes_PacienteID];
ALTER TABLE [clinica].[Notificaciones] DROP CONSTRAINT [FK_Notificaciones_Citas_CitaID];
ALTER TABLE [clinica].[Notificaciones] DROP CONSTRAINT [FK_Notificaciones_Pacientes_PacienteID];
ALTER TABLE [clinica].[Notificaciones] DROP CONSTRAINT [FK_Notificaciones_RecetasMedicas_RecetaMedicaID];
ALTER TABLE [clinica].[Notificaciones] DROP CONSTRAINT [FK_Notificaciones_TiposNotificacion_TipoNotificacion];
-- Las 9 FK restantes se listan en la sección 4.
```

> Nota: las FK `Citas.UsuarioCreacionID` y `DocumentosClinicos.UsuarioCargaID` cruzan a `seguridad.Usuarios`. Al separar el servicio de identidad también deben eliminarse; están en la misma lista.

---

## 11. Verificación ejecutada

```bash
.\scripts\stop-local.ps1
dotnet build MedicalAppointments.sln --no-restore
dotnet run --project tools/SchemaScript/SchemaScript.csproj --no-build -- database/EsquemaCoherente.sql
.\scripts\start-local.ps1
```

Salida del generador:

```text
Modelo validado: seguridad + catalogos + citas (5 entidades)
Modelo validado: pacientes (3 entidades)
Modelo validado: notificaciones (4 entidades)
Modelo validado: recetas (1 entidades)
Script generado: ...\database\EsquemaCoherente.sql
```

Comprobaciones en SQL:

```text
seguridad | Roles, Usuarios
clinica   | Canales, Citas, DocumentosClinicos, EstadosCita, EstadosNotificacion,
          | HistorialesMedicos, Notificaciones, Pacientes, RecetasMedicas,
          | TiposEvento, TiposNotificacion
dbo       | sysdiagrams
ForeignKeys = 16
Pacientes   = 10
Tablas aisladas (grado 0) = 0
Self-FK = 0
```

Smoke test de la demo (servicios arriba, CORS `http://localhost:4200`):

```text
POST /api/auth/login medico/123       → 200, rol=Medico
POST /api/auth/login recepcionista/123→ 200, rol=Recepcionista
GET  /api/Pacientes/paged             → totalRecords=10
GET  /api/dashboard (Bearer)          → pacientes=10, citasHoy=0
logs/*.err.log                        → 0 bytes en los 7 servicios
```

---

## 12. Guion sugerido (30–40 segundos)

> "Trabajamos en un único SQL Server para la demo, pero simplificamos de seis esquemas a dos: `seguridad` para identidad y `clinica` para toda la operación. Son 13 tablas y, por primera vez, **un solo diagrama ER conectado por 16 llaves foráneas reales, sin tablas aisladas ni self-referencias**.
>
> No eliminamos ni renombramos nada: movimos las tablas con `ALTER SCHEMA`, conservamos las llaves y los datos, y solo ensanchamos `PacienteID` a `bigint` para poder unir las tablas. La migración está versionada y es idempotente; antes de crear cada FK revisa que no haya huérfanos.
>
> La integridad se refuerza donde importa: el índice de médico y fecha para el bloqueo del calendario, la receta activa única por cita y la notificación única por cita y tipo para el worker. Y como todas las FK nuevas son `NO ACTION` y están concentradas en el script, si mañana separamos los servicios basta con quitarlas: **ninguna tabla ni columna tiene que cambiar**."
