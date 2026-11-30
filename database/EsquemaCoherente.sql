-- Esquema coherente de CitasDB generado desde los modelos EF Core 9.
-- No ejecutar sobre una BD con el esquema antiguo: recrear CitasDB primero.

-- ==================== seguridad + catalogos + citas ====================
IF SCHEMA_ID(N'clinica') IS NULL EXEC(N'CREATE SCHEMA [clinica];');
GO


IF SCHEMA_ID(N'seguridad') IS NULL EXEC(N'CREATE SCHEMA [seguridad];');
GO


CREATE TABLE [clinica].[EstadosCita] (
    [EstadoCitaID] int NOT NULL IDENTITY,
    [Codigo] nvarchar(30) NOT NULL,
    [Nombre] nvarchar(100) NOT NULL,
    [Orden] int NOT NULL DEFAULT 0,
    [Activo] bit NOT NULL DEFAULT CAST(1 AS bit),
    CONSTRAINT [PK_EstadosCita] PRIMARY KEY ([EstadoCitaID])
);
GO


CREATE TABLE [seguridad].[Roles] (
    [Codigo] nvarchar(30) NOT NULL,
    [Nombre] nvarchar(100) NOT NULL,
    CONSTRAINT [PK_Roles] PRIMARY KEY ([Codigo])
);
GO


CREATE TABLE [seguridad].[Usuarios] (
    [UsuarioID] int NOT NULL IDENTITY,
    [NombreUsuario] nvarchar(100) NOT NULL,
    [Nombre] nvarchar(200) NOT NULL,
    [Rol] nvarchar(30) NOT NULL,
    [MedicoID] int NULL,
    [Activo] bit NOT NULL DEFAULT CAST(1 AS bit),
    [Salt] nvarchar(100) NOT NULL,
    [ContrasenaHash] nvarchar(200) NOT NULL,
    CONSTRAINT [PK_Usuarios] PRIMARY KEY ([UsuarioID]),
    CONSTRAINT [FK_Usuarios_Roles_Rol] FOREIGN KEY ([Rol]) REFERENCES [seguridad].[Roles] ([Codigo]) ON DELETE NO ACTION
);
GO


CREATE TABLE [clinica].[Citas] (
    [CitaID] bigint NOT NULL IDENTITY,
    [PacienteID] bigint NOT NULL,
    [MedicoID] int NOT NULL,
    [EspecialidadID] int NULL,
    [ConsultorioID] int NULL,
    [EstadoCitaID] int NOT NULL,
    [FechaHoraInicio] datetime2 NOT NULL,
    [FechaHoraFin] datetime2 NULL,
    [Motivo] nvarchar(1000) NULL,
    [Observaciones] nvarchar(2000) NULL,
    [NombreMedico] nvarchar(150) NULL,
    [Especialidad] nvarchar(150) NULL,
    [PacienteLlegado] bit NOT NULL DEFAULT CAST(0 AS bit),
    [FechaLlegada] datetime2 NULL,
    [EnConsulta] bit NOT NULL DEFAULT CAST(0 AS bit),
    [FechaInicioConsulta] datetime2 NULL,
    [PacienteAusente] bit NOT NULL DEFAULT CAST(0 AS bit),
    [UsuarioCreacionID] int NULL,
    [FechaCreacion] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_Citas] PRIMARY KEY ([CitaID]),
    CONSTRAINT [FK_Citas_EstadosCita_EstadoCitaID] FOREIGN KEY ([EstadoCitaID]) REFERENCES [clinica].[EstadosCita] ([EstadoCitaID]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Citas_Usuarios_UsuarioCreacionID] FOREIGN KEY ([UsuarioCreacionID]) REFERENCES [seguridad].[Usuarios] ([UsuarioID]) ON DELETE NO ACTION
);
GO


CREATE TABLE [seguridad].[UsuarioRoles] (
    [UsuarioID] int NOT NULL,
    [RolCodigo] nvarchar(30) NOT NULL,
    CONSTRAINT [PK_UsuarioRoles] PRIMARY KEY ([UsuarioID], [RolCodigo]),
    CONSTRAINT [FK_UsuarioRoles_Roles_RolCodigo] FOREIGN KEY ([RolCodigo]) REFERENCES [seguridad].[Roles] ([Codigo]) ON DELETE NO ACTION,
    CONSTRAINT [FK_UsuarioRoles_Usuarios_UsuarioID] FOREIGN KEY ([UsuarioID]) REFERENCES [seguridad].[Usuarios] ([UsuarioID]) ON DELETE CASCADE
);
GO


CREATE TABLE [clinica].[DocumentosClinicos] (
    [DocumentoID] bigint NOT NULL IDENTITY,
    [CitaID] bigint NOT NULL,
    [NombreArchivo] nvarchar(255) NOT NULL,
    [TipoContenido] nvarchar(150) NOT NULL,
    [Categoria] nvarchar(100) NOT NULL,
    [Descripcion] nvarchar(500) NULL,
    [Contenido] varbinary(max) NOT NULL,
    [TamanoBytes] bigint NOT NULL,
    [NombreMedico] nvarchar(200) NULL,
    [FechaCarga] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
    [UsuarioCargaID] int NULL,
    CONSTRAINT [PK_DocumentosClinicos] PRIMARY KEY ([DocumentoID]),
    CONSTRAINT [FK_DocumentosClinicos_Citas_CitaID] FOREIGN KEY ([CitaID]) REFERENCES [clinica].[Citas] ([CitaID]) ON DELETE CASCADE,
    CONSTRAINT [FK_DocumentosClinicos_Usuarios_UsuarioCargaID] FOREIGN KEY ([UsuarioCargaID]) REFERENCES [seguridad].[Usuarios] ([UsuarioID]) ON DELETE NO ACTION
);
GO


IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'EstadoCitaID', N'Activo', N'Codigo', N'Nombre', N'Orden') AND [object_id] = OBJECT_ID(N'[clinica].[EstadosCita]'))
    SET IDENTITY_INSERT [clinica].[EstadosCita] ON;
INSERT INTO [clinica].[EstadosCita] ([EstadoCitaID], [Activo], [Codigo], [Nombre], [Orden])
VALUES (1, CAST(1 AS bit), N'AGENDADA', N'Agendada', 1),
(2, CAST(1 AS bit), N'CITADA', N'Citada', 2),
(3, CAST(1 AS bit), N'PENDIENTE_RESULTADOS', N'Pendiente de Resultados', 3),
(4, CAST(1 AS bit), N'CONCLUIDA', N'Concluida', 4),
(5, CAST(1 AS bit), N'CANCELADA', N'Cancelada', 5);
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'EstadoCitaID', N'Activo', N'Codigo', N'Nombre', N'Orden') AND [object_id] = OBJECT_ID(N'[clinica].[EstadosCita]'))
    SET IDENTITY_INSERT [clinica].[EstadosCita] OFF;
GO


IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Codigo', N'Nombre') AND [object_id] = OBJECT_ID(N'[seguridad].[Roles]'))
    SET IDENTITY_INSERT [seguridad].[Roles] ON;
INSERT INTO [seguridad].[Roles] ([Codigo], [Nombre])
VALUES (N'Admin', N'Administración'),
(N'Medico', N'Doctor'),
(N'Recepcionista', N'Recepcionista'),
(N'Servicio', N'Llamada entre servicios');
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Codigo', N'Nombre') AND [object_id] = OBJECT_ID(N'[seguridad].[Roles]'))
    SET IDENTITY_INSERT [seguridad].[Roles] OFF;
GO


CREATE INDEX [IX_Citas_EstadoCitaID] ON [clinica].[Citas] ([EstadoCitaID]);
GO


CREATE INDEX [IX_Citas_Medico_Fecha_Activas] ON [clinica].[Citas] ([MedicoID], [FechaHoraInicio], [FechaHoraFin]) WHERE [EstadoCitaID] <> 5;
GO


CREATE INDEX [IX_Citas_PacienteID] ON [clinica].[Citas] ([PacienteID]);
GO


CREATE INDEX [IX_Citas_UsuarioCreacionID] ON [clinica].[Citas] ([UsuarioCreacionID]);
GO


CREATE INDEX [IX_DocumentosClinicos_CitaID] ON [clinica].[DocumentosClinicos] ([CitaID]);
GO


CREATE INDEX [IX_DocumentosClinicos_UsuarioCargaID] ON [clinica].[DocumentosClinicos] ([UsuarioCargaID]);
GO


CREATE UNIQUE INDEX [IX_EstadosCita_Codigo] ON [clinica].[EstadosCita] ([Codigo]);
GO


CREATE INDEX [IX_UsuarioRoles_RolCodigo] ON [seguridad].[UsuarioRoles] ([RolCodigo]);
GO


CREATE UNIQUE INDEX [IX_Usuarios_NombreUsuario] ON [seguridad].[Usuarios] ([NombreUsuario]);
GO


CREATE INDEX [IX_Usuarios_Rol] ON [seguridad].[Usuarios] ([Rol]);
GO




-- ==================== pacientes ====================
IF SCHEMA_ID(N'clinica') IS NULL EXEC(N'CREATE SCHEMA [clinica];');
GO


CREATE TABLE [clinica].[Pacientes] (
    [PacienteID] bigint NOT NULL IDENTITY,
    [Nombre] nvarchar(100) NOT NULL,
    [Apellido] nvarchar(100) NOT NULL,
    [DocumentoIdentidad] nvarchar(30) NOT NULL,
    [FechaNacimiento] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
    [CodigoPaciente] nvarchar(30) NOT NULL,
    [CorreoElectronico] nvarchar(150) NULL,
    [Telefono] nvarchar(30) NULL,
    CONSTRAINT [PK_Pacientes] PRIMARY KEY ([PacienteID])
);
GO


CREATE TABLE [clinica].[TiposEvento] (
    [Codigo] nvarchar(100) NOT NULL,
    [Nombre] nvarchar(200) NOT NULL,
    CONSTRAINT [PK_TiposEvento] PRIMARY KEY ([Codigo])
);
GO


CREATE TABLE [clinica].[HistorialesMedicos] (
    [HistorialID] int NOT NULL IDENTITY,
    [PacienteID] bigint NOT NULL,
    [FechaRegistro] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
    [Diagnostico] nvarchar(2000) NOT NULL,
    [Tratamiento] nvarchar(2000) NOT NULL,
    [TipoEvento] nvarchar(100) NOT NULL,
    [Descripcion] nvarchar(2000) NOT NULL,
    [EventKey] nvarchar(200) NOT NULL,
    [FechaEvento] datetime2 NOT NULL,
    [CitaID] bigint NULL,
    [RecetaMedicaID] bigint NULL,
    [NotificacionID] bigint NULL,
    [EstadoCitaID] int NULL,
    [SecuenciaAtencion] int NULL,
    [FechaAnterior] datetime2 NULL,
    [FechaNueva] datetime2 NULL,
    [MotivoReprogramacion] nvarchar(500) NULL,
    CONSTRAINT [PK_HistorialesMedicos] PRIMARY KEY ([HistorialID]),
    CONSTRAINT [FK_HistorialesMedicos_Pacientes_PacienteID] FOREIGN KEY ([PacienteID]) REFERENCES [clinica].[Pacientes] ([PacienteID]) ON DELETE NO ACTION,
    CONSTRAINT [FK_HistorialesMedicos_TiposEvento_TipoEvento] FOREIGN KEY ([TipoEvento]) REFERENCES [clinica].[TiposEvento] ([Codigo]) ON DELETE NO ACTION
);
GO


IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Codigo', N'Nombre') AND [object_id] = OBJECT_ID(N'[clinica].[TiposEvento]'))
    SET IDENTITY_INSERT [clinica].[TiposEvento] ON;
INSERT INTO [clinica].[TiposEvento] ([Codigo], [Nombre])
VALUES (N'AtencionRegistrada', N'Atención registrada'),
(N'CambioEstado', N'Cambio de estado'),
(N'CitaCreada', N'Cita creada'),
(N'ConsultaGeneral', N'Consulta general'),
(N'Control', N'Control'),
(N'NotificacionEnviada', N'Notificación enviada'),
(N'RecetaAnulada', N'Receta anulada'),
(N'RecetaEmitida', N'Receta emitida'),
(N'Reprogramacion', N'Reprogramación');
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Codigo', N'Nombre') AND [object_id] = OBJECT_ID(N'[clinica].[TiposEvento]'))
    SET IDENTITY_INSERT [clinica].[TiposEvento] OFF;
GO


CREATE INDEX [IX_HistorialesMedicos_CitaID_TipoEvento] ON [clinica].[HistorialesMedicos] ([CitaID], [TipoEvento]);
GO


CREATE UNIQUE INDEX [IX_HistorialesMedicos_EventKey] ON [clinica].[HistorialesMedicos] ([EventKey]);
GO


CREATE INDEX [IX_HistorialesMedicos_PacienteID] ON [clinica].[HistorialesMedicos] ([PacienteID]);
GO


CREATE INDEX [IX_HistorialesMedicos_TipoEvento] ON [clinica].[HistorialesMedicos] ([TipoEvento]);
GO


CREATE UNIQUE INDEX [IX_Pacientes_CodigoPaciente] ON [clinica].[Pacientes] ([CodigoPaciente]);
GO


CREATE UNIQUE INDEX [IX_Pacientes_DocumentoIdentidad] ON [clinica].[Pacientes] ([DocumentoIdentidad]);
GO




-- ==================== notificaciones ====================
IF SCHEMA_ID(N'clinica') IS NULL EXEC(N'CREATE SCHEMA [clinica];');
GO


CREATE TABLE [clinica].[Canales] (
    [Codigo] nvarchar(30) NOT NULL,
    [Nombre] nvarchar(100) NOT NULL,
    CONSTRAINT [PK_Canales] PRIMARY KEY ([Codigo])
);
GO


CREATE TABLE [clinica].[EstadosNotificacion] (
    [Codigo] nvarchar(30) NOT NULL,
    [Nombre] nvarchar(100) NOT NULL,
    CONSTRAINT [PK_EstadosNotificacion] PRIMARY KEY ([Codigo])
);
GO


CREATE TABLE [clinica].[TiposNotificacion] (
    [Codigo] nvarchar(30) NOT NULL,
    [Nombre] nvarchar(100) NOT NULL,
    CONSTRAINT [PK_TiposNotificacion] PRIMARY KEY ([Codigo])
);
GO


CREATE TABLE [clinica].[Notificaciones] (
    [NotificacionID] bigint NOT NULL IDENTITY,
    [CitaID] bigint NOT NULL,
    [PacienteID] bigint NOT NULL,
    [PacienteNombre] nvarchar(150) NOT NULL,
    [Destinatario] nvarchar(100) NOT NULL,
    [Canal] nvarchar(30) NOT NULL DEFAULT N'WhatsApp',
    [Mensaje] nvarchar(500) NOT NULL,
    [FechaProgramadaCita] datetime2 NOT NULL,
    [FechaRegistro] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
    [FechaEnvio] datetime2 NULL,
    [Estado] nvarchar(30) NOT NULL DEFAULT N'Pendiente',
    [Intentos] int NOT NULL DEFAULT 0,
    [DetalleRespuesta] nvarchar(500) NULL,
    [TipoNotificacion] nvarchar(30) NOT NULL,
    [RecetaMedicaID] bigint NULL,
    CONSTRAINT [PK_Notificaciones] PRIMARY KEY ([NotificacionID]),
    CONSTRAINT [FK_Notificaciones_Canales_Canal] FOREIGN KEY ([Canal]) REFERENCES [clinica].[Canales] ([Codigo]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Notificaciones_EstadosNotificacion_Estado] FOREIGN KEY ([Estado]) REFERENCES [clinica].[EstadosNotificacion] ([Codigo]) ON DELETE NO ACTION
);
GO


IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Codigo', N'Nombre') AND [object_id] = OBJECT_ID(N'[clinica].[Canales]'))
    SET IDENTITY_INSERT [clinica].[Canales] ON;
INSERT INTO [clinica].[Canales] ([Codigo], [Nombre])
VALUES (N'Email', N'Correo electrónico'),
(N'SMS', N'SMS'),
(N'WhatsApp', N'WhatsApp');
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Codigo', N'Nombre') AND [object_id] = OBJECT_ID(N'[clinica].[Canales]'))
    SET IDENTITY_INSERT [clinica].[Canales] OFF;
GO


IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Codigo', N'Nombre') AND [object_id] = OBJECT_ID(N'[clinica].[EstadosNotificacion]'))
    SET IDENTITY_INSERT [clinica].[EstadosNotificacion] ON;
INSERT INTO [clinica].[EstadosNotificacion] ([Codigo], [Nombre])
VALUES (N'Enviado', N'Enviado'),
(N'Fallido', N'Fallido'),
(N'Pendiente', N'Pendiente');
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Codigo', N'Nombre') AND [object_id] = OBJECT_ID(N'[clinica].[EstadosNotificacion]'))
    SET IDENTITY_INSERT [clinica].[EstadosNotificacion] OFF;
GO


IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Codigo', N'Nombre') AND [object_id] = OBJECT_ID(N'[clinica].[TiposNotificacion]'))
    SET IDENTITY_INSERT [clinica].[TiposNotificacion] ON;
INSERT INTO [clinica].[TiposNotificacion] ([Codigo], [Nombre])
VALUES (N'RecetaAnulada', N'Receta anulada'),
(N'RecetaEmitida', N'Receta emitida'),
(N'RecordatorioCita', N'Recordatorio de cita'),
(N'ReprogramacionCita', N'Reprogramación de cita');
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Codigo', N'Nombre') AND [object_id] = OBJECT_ID(N'[clinica].[TiposNotificacion]'))
    SET IDENTITY_INSERT [clinica].[TiposNotificacion] OFF;
GO


CREATE INDEX [IX_Notificaciones_Canal] ON [clinica].[Notificaciones] ([Canal]);
GO


CREATE UNIQUE INDEX [IX_Notificaciones_CitaID_Tipo] ON [clinica].[Notificaciones] ([CitaID], [TipoNotificacion]);
GO


CREATE INDEX [IX_Notificaciones_Estado] ON [clinica].[Notificaciones] ([Estado]);
GO


CREATE INDEX [IX_Notificaciones_TipoNotificacion] ON [clinica].[Notificaciones] ([TipoNotificacion]);
GO




-- ==================== recetas ====================
IF SCHEMA_ID(N'clinica') IS NULL EXEC(N'CREATE SCHEMA [clinica];');
GO


CREATE TABLE [clinica].[RecetasMedicas] (
    [RecetaMedicaID] bigint NOT NULL IDENTITY,
    [CitaID] bigint NOT NULL,
    [PacienteID] bigint NOT NULL,
    [NombrePaciente] nvarchar(200) NOT NULL,
    [FechaConsulta] datetime2 NOT NULL,
    [MedicoID] int NULL,
    [NombreMedico] nvarchar(200) NULL,
    [Especialidad] nvarchar(150) NULL,
    [Diagnostico] nvarchar(2000) NOT NULL,
    [Indicaciones] nvarchar(4000) NOT NULL,
    [Tratamiento] nvarchar(4000) NOT NULL,
    [Observaciones] nvarchar(2000) NULL,
    [FechaEmision] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
    [EsAnulada] bit NOT NULL DEFAULT CAST(0 AS bit),
    [FechaAnulacion] datetime2 NULL,
    [MotivoAnulacion] nvarchar(500) NULL,
    [NumeroVersion] int NOT NULL DEFAULT 1,
    CONSTRAINT [PK_RecetasMedicas] PRIMARY KEY ([RecetaMedicaID])
);
GO


CREATE UNIQUE INDEX [IX_RecetasMedicas_CitaID_Activa] ON [clinica].[RecetasMedicas] ([CitaID]) WHERE [EsAnulada] = 0;
GO


CREATE UNIQUE INDEX [IX_RecetasMedicas_CitaID_NumeroVersion] ON [clinica].[RecetasMedicas] ([CitaID], [NumeroVersion]);
GO


CREATE INDEX [IX_RecetasMedicas_PacienteID_FechaEmision] ON [clinica].[RecetasMedicas] ([PacienteID], [FechaEmision]);
GO




-- ==================== integridad referencial unificada ====================
ALTER TABLE [clinica].[Citas] ADD CONSTRAINT [FK_Citas_Pacientes_PacienteID] FOREIGN KEY ([PacienteID]) REFERENCES [clinica].[Pacientes] ([PacienteID]) ON DELETE NO ACTION ON UPDATE NO ACTION;
ALTER TABLE [clinica].[RecetasMedicas] ADD CONSTRAINT [FK_RecetasMedicas_Citas_CitaID] FOREIGN KEY ([CitaID]) REFERENCES [clinica].[Citas] ([CitaID]) ON DELETE NO ACTION ON UPDATE NO ACTION;
ALTER TABLE [clinica].[RecetasMedicas] ADD CONSTRAINT [FK_RecetasMedicas_Pacientes_PacienteID] FOREIGN KEY ([PacienteID]) REFERENCES [clinica].[Pacientes] ([PacienteID]) ON DELETE NO ACTION ON UPDATE NO ACTION;
ALTER TABLE [clinica].[Notificaciones] ADD CONSTRAINT [FK_Notificaciones_Citas_CitaID] FOREIGN KEY ([CitaID]) REFERENCES [clinica].[Citas] ([CitaID]) ON DELETE NO ACTION ON UPDATE NO ACTION;
ALTER TABLE [clinica].[Notificaciones] ADD CONSTRAINT [FK_Notificaciones_Pacientes_PacienteID] FOREIGN KEY ([PacienteID]) REFERENCES [clinica].[Pacientes] ([PacienteID]) ON DELETE NO ACTION ON UPDATE NO ACTION;
ALTER TABLE [clinica].[Notificaciones] ADD CONSTRAINT [FK_Notificaciones_RecetasMedicas_RecetaMedicaID] FOREIGN KEY ([RecetaMedicaID]) REFERENCES [clinica].[RecetasMedicas] ([RecetaMedicaID]) ON DELETE NO ACTION ON UPDATE NO ACTION;
ALTER TABLE [clinica].[Notificaciones] ADD CONSTRAINT [FK_Notificaciones_TiposNotificacion_TipoNotificacion] FOREIGN KEY ([TipoNotificacion]) REFERENCES [clinica].[TiposNotificacion] ([Codigo]) ON DELETE NO ACTION ON UPDATE NO ACTION;
CREATE INDEX [IX_RecetasMedicas_CitaID] ON [clinica].[RecetasMedicas] ([CitaID]);
CREATE INDEX [IX_Notificaciones_PacienteID] ON [clinica].[Notificaciones] ([PacienteID]);
CREATE INDEX [IX_Notificaciones_RecetaMedicaID] ON [clinica].[Notificaciones] ([RecetaMedicaID]);

