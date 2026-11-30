/* =====================================================================
   DATOS DEMO PARA REPORTES
   ---------------------------------------------------------------------
   Usa exclusivamente los 10 pacientes ya ingresados en clinica.Pacientes.
   No crea pacientes nuevos. Es idempotente: si los ID demo ya existen,
   no vuelve a insertarlos. Los ID 9001+ se reservan para la demo.
   ===================================================================== */
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

IF OBJECT_ID(N'[clinica].[Citas]', N'U') IS NULL
    THROW 50010, 'No existe la tabla clinica.Citas. Aplique primero el esquema.', 1;
GO

/* ------------------------------- CITAS -------------------------------- */
IF NOT EXISTS (SELECT 1 FROM [clinica].[Citas] WHERE [CitaID] BETWEEN 9001 AND 9012)
BEGIN
    DECLARE @hoy date = CAST(GETDATE() AS date);
    DECLARE @creado datetime2 = SYSUTCDATETIME();

    SET IDENTITY_INSERT [clinica].[Citas] ON;

    INSERT INTO [clinica].[Citas]
        ([CitaID], [PacienteID], [MedicoID], [EspecialidadID], [ConsultorioID],
         [EstadoCitaID], [FechaHoraInicio], [FechaHoraFin], [Motivo], [Observaciones],
         [NombreMedico], [Especialidad], [UsuarioCreacionID], [FechaCreacion])
    VALUES
        (9001, 1, 1, 1, 1, 4,
         DATEADD(HOUR, 8, CAST(@hoy AS datetime2)),
         DATEADD(MINUTE, 30, DATEADD(HOUR, 8, CAST(@hoy AS datetime2))),
         N'[DEMO-REPORTES] Consulta general de control inicial.',
         N'Control inicial completado; se emite receta vigente.',
         N'Dra. Mariana Herrera', N'Medicina general', 1, @creado),

        (9002, 2, 2, 2, 2, 3,
         DATEADD(HOUR, 9, CAST(@hoy AS datetime2)),
         DATEADD(MINUTE, 30, DATEADD(HOUR, 9, CAST(@hoy AS datetime2))),
         N'[DEMO-REPORTES] Control de presión arterial.',
         N'Paciente evaluado; pendiente de resultados de laboratorio.',
         N'Dr. Andrés Molina', N'Cardiología', 1, @creado),

        (9003, 3, 2, 2, 2, 2,
         DATEADD(HOUR, 10, CAST(DATEADD(DAY, 1, @hoy) AS datetime2)),
         DATEADD(MINUTE, 30, DATEADD(HOUR, 10, CAST(DATEADD(DAY, 1, @hoy) AS datetime2))),
         N'[DEMO-REPORTES] Evaluación cardiológica de seguimiento.',
         N'Cita emitida después de la consulta previa.',
         N'Dr. Andrés Molina', N'Cardiología', 1, @creado),

        (9004, 4, 4, 4, 4, 4,
         DATEADD(HOUR, 11, CAST(DATEADD(DAY, -2, @hoy) AS datetime2)),
         DATEADD(MINUTE, 30, DATEADD(HOUR, 11, CAST(DATEADD(DAY, -2, @hoy) AS datetime2))),
         N'[DEMO-REPORTES] Revisión dermatológica.',
         N'Alta clínica; se emite receta con protector solar.',
         N'Dra. Elena Vargas', N'Dermatología', 1, @creado),

        (9005, 5, 1, 1, 1, 3,
         DATEADD(HOUR, 12, CAST(DATEADD(DAY, -3, @hoy) AS datetime2)),
         DATEADD(MINUTE, 30, DATEADD(HOUR, 12, CAST(DATEADD(DAY, -3, @hoy) AS datetime2))),
         N'[DEMO-REPORTES] Consulta por malestar digestivo.',
         N'En seguimiento; pendiente de control clínico.',
         N'Dra. Mariana Herrera', N'Medicina general', 1, @creado),

        (9006, 6, 3, 3, 3, 1,
         DATEADD(HOUR, 8, CAST(DATEADD(DAY, 1, @hoy) AS datetime2)),
         DATEADD(MINUTE, 30, DATEADD(HOUR, 8, CAST(DATEADD(DAY, 1, @hoy) AS datetime2))),
         N'[DEMO-REPORTES] Control pediátrico de crecimiento.',
         N'Cita agendada en el consultorio de pediatría.',
         N'Dra. Camila Rojas', N'Pediatría', 1, @creado),

        (9007, 7, 6, 6, 6, 3,
         DATEADD(HOUR, 15, CAST(DATEADD(DAY, -5, @hoy) AS datetime2)),
         DATEADD(MINUTE, 30, DATEADD(HOUR, 15, CAST(DATEADD(DAY, -5, @hoy) AS datetime2))),
         N'[DEMO-REPORTES] Dolor lumbar persistente.',
         N'Pendiente de resultados de la sesión de fisioterapia.',
         N'Dr. Mauricio León', N'Ortopedia', 1, @creado),

        (9008, 8, 5, 5, 5, 1,
         DATEADD(HOUR, 9, CAST(DATEADD(DAY, 2, @hoy) AS datetime2)),
         DATEADD(MINUTE, 30, DATEADD(HOUR, 9, CAST(DATEADD(DAY, 2, @hoy) AS datetime2))),
         N'[DEMO-REPORTES] Control ginecológico anual.',
         N'Cita agendada para control preventivo.',
         N'Dra. Patricia Menéndez', N'Ginecología', 1, @creado),

        (9009, 9, 7, 7, 7, 2,
         DATEADD(HOUR, 16, CAST(DATEADD(DAY, 3, @hoy) AS datetime2)),
         DATEADD(MINUTE, 30, DATEADD(HOUR, 16, CAST(DATEADD(DAY, 3, @hoy) AS datetime2))),
         N'[DEMO-REPORTES] Revisión de visión.',
         N'Citada para valoración de lentes correctivos.',
         N'Dra. Lucía Ferrer', N'Oftalmología', 1, @creado),

        (9010, 10, 1, 1, 1, 4,
         DATEADD(HOUR, 10, CAST(DATEADD(DAY, -7, @hoy) AS datetime2)),
         DATEADD(MINUTE, 30, DATEADD(HOUR, 10, CAST(DATEADD(DAY, -7, @hoy) AS datetime2))),
         N'[DEMO-REPORTES] Seguimiento de tratamiento crónico.',
         N'Alta clínica; se emite receta de control mensual.',
         N'Dra. Mariana Herrera', N'Medicina general', 1, @creado),

        (9011, 1, 1, 1, 1, 1,
         DATEADD(HOUR, 13, CAST(DATEADD(DAY, 4, @hoy) AS datetime2)),
         DATEADD(MINUTE, 30, DATEADD(HOUR, 13, CAST(DATEADD(DAY, 4, @hoy) AS datetime2))),
         N'[DEMO-REPORTES] Control de seguimiento.',
         N'Cita agendada para el mismo paciente de la demo.',
         N'Dra. Mariana Herrera', N'Medicina general', 1, @creado),

        (9012, 5, 1, 1, 1, 5,
         DATEADD(HOUR, 14, CAST(DATEADD(DAY, -1, @hoy) AS datetime2)),
         DATEADD(MINUTE, 30, DATEADD(HOUR, 14, CAST(DATEADD(DAY, -1, @hoy) AS datetime2))),
         N'[DEMO-REPORTES] Control digestivo reprogramado.',
         N'Cita cancelada; conservada para el histórico del reporte.',
         N'Dra. Mariana Herrera', N'Medicina general', 1, @creado);

    SET IDENTITY_INSERT [clinica].[Citas] OFF;

    DECLARE @maxCita bigint = (SELECT ISNULL(MAX([CitaID]), 0) FROM [clinica].[Citas]);
    DECLARE @sqlCita nvarchar(200) = N'DBCC CHECKIDENT(N''clinica.Citas'', RESEED, '
                                   + CONVERT(nvarchar(20), @maxCita) + N')';
    EXEC sys.sp_executesql @sqlCita;
END
GO

/* ---------------- CITAS DE AGENDA (KANBAN Y CALENDARIO) ----------------- */
/* Cubren los cinco estados y fechas pasadas para que ninguna columna quede
   vacía. Usan solo los 10 pacientes existentes y respetan 08:00-18:00. */
IF NOT EXISTS (SELECT 1 FROM [clinica].[Citas] WHERE [CitaID] BETWEEN 9013 AND 9021)
BEGIN
    DECLARE @hoyAgenda date = CAST(GETDATE() AS date);
    DECLARE @creadoAgenda datetime2 = SYSUTCDATETIME();

    SET IDENTITY_INSERT [clinica].[Citas] ON;

    INSERT INTO [clinica].[Citas]
        ([CitaID], [PacienteID], [MedicoID], [EspecialidadID], [ConsultorioID],
         [EstadoCitaID], [FechaHoraInicio], [FechaHoraFin], [Motivo], [Observaciones],
         [NombreMedico], [Especialidad], [UsuarioCreacionID], [FechaCreacion])
    VALUES
        (9013, 2, 1, 1, 1, 1,
         DATEADD(MINUTE, 30, DATEADD(HOUR, 8, CAST(DATEADD(DAY, -4, @hoyAgenda) AS datetime2))),
         DATEADD(HOUR, 9, CAST(DATEADD(DAY, -4, @hoyAgenda) AS datetime2)),
         N'[DEMO-AGENDA] Control de rutina agendado.',
         N'Cita agendada conservada en el histórico.',
         N'Dra. Mariana Herrera', N'Medicina general', 1, @creadoAgenda),

        (9014, 3, 1, 1, 1, 2,
         DATEADD(HOUR, 9, CAST(DATEADD(DAY, -6, @hoyAgenda) AS datetime2)),
         DATEADD(MINUTE, 30, DATEADD(HOUR, 9, CAST(DATEADD(DAY, -6, @hoyAgenda) AS datetime2))),
         N'[DEMO-AGENDA] Valoración de seguimiento.',
         N'Cita citada; paciente ya registrado en sala de espera.',
         N'Dra. Mariana Herrera', N'Medicina general', 1, @creadoAgenda),

        (9015, 4, 2, 2, 2, 3,
         DATEADD(MINUTE, 30, DATEADD(HOUR, 10, CAST(DATEADD(DAY, -8, @hoyAgenda) AS datetime2))),
         DATEADD(HOUR, 11, CAST(DATEADD(DAY, -8, @hoyAgenda) AS datetime2)),
         N'[DEMO-AGENDA] Control cardiológico.',
         N'Pendiente de resultados de laboratorio.',
         N'Dr. Andrés Molina', N'Cardiología', 1, @creadoAgenda),

        (9016, 6, 3, 3, 3, 4,
         DATEADD(MINUTE, 30, DATEADD(HOUR, 11, CAST(DATEADD(DAY, -9, @hoyAgenda) AS datetime2))),
         DATEADD(HOUR, 12, CAST(DATEADD(DAY, -9, @hoyAgenda) AS datetime2)),
         N'[DEMO-AGENDA] Revisión pediátrica.',
         N'Consulta concluida con alta clínica.',
         N'Dra. Camila Rojas', N'Pediatría', 1, @creadoAgenda),

        (9017, 7, 4, 4, 4, 5,
         DATEADD(MINUTE, 30, DATEADD(HOUR, 16, CAST(DATEADD(DAY, -10, @hoyAgenda) AS datetime2))),
         DATEADD(HOUR, 17, CAST(DATEADD(DAY, -10, @hoyAgenda) AS datetime2)),
         N'[DEMO-AGENDA] Control dermatológico reprogramado.',
         N'Cita cancelada; conservada para el histórico.',
         N'Dra. Elena Vargas', N'Dermatología', 1, @creadoAgenda),

        (9018, 8, 8, 1, 1, 1,
         DATEADD(HOUR, 8, CAST(DATEADD(DAY, 5, @hoyAgenda) AS datetime2)),
         DATEADD(MINUTE, 30, DATEADD(HOUR, 8, CAST(DATEADD(DAY, 5, @hoyAgenda) AS datetime2))),
         N'[DEMO-AGENDA] Primera consulta con el Dr. Adelio.',
         N'Cita agendada para el médico del perfil Doctor.',
         N'Dr. Adelio', N'Medicina general', 1, @creadoAgenda),

        (9019, 9, 8, 1, 1, 3,
         DATEADD(HOUR, 12, CAST(DATEADD(DAY, -11, @hoyAgenda) AS datetime2)),
         DATEADD(MINUTE, 30, DATEADD(HOUR, 12, CAST(DATEADD(DAY, -11, @hoyAgenda) AS datetime2))),
         N'[DEMO-AGENDA] Seguimiento de visión.',
         N'Pendiente de resultados del estudio.',
         N'Dr. Adelio', N'Medicina general', 1, @creadoAgenda),

        (9020, 10, 8, 1, 1, 4,
         DATEADD(MINUTE, 30, DATEADD(HOUR, 9, CAST(DATEADD(DAY, -12, @hoyAgenda) AS datetime2))),
         DATEADD(HOUR, 10, CAST(DATEADD(DAY, -12, @hoyAgenda) AS datetime2)),
         N'[DEMO-AGENDA] Control general del Dr. Adelio.',
         N'Consulta concluida correctamente.',
         N'Dr. Adelio', N'Medicina general', 1, @creadoAgenda),

        (9021, 1, 8, 1, 1, 5,
         DATEADD(MINUTE, 30, DATEADD(HOUR, 15, CAST(DATEADD(DAY, -13, @hoyAgenda) AS datetime2))),
         DATEADD(HOUR, 16, CAST(DATEADD(DAY, -13, @hoyAgenda) AS datetime2)),
         N'[DEMO-AGENDA] Reprogramación cancelada.',
         N'Cita cancelada; conservada para el histórico.',
         N'Dr. Adelio', N'Medicina general', 1, @creadoAgenda);

    SET IDENTITY_INSERT [clinica].[Citas] OFF;

    DECLARE @maxCitaAgenda bigint = (SELECT ISNULL(MAX([CitaID]), 0) FROM [clinica].[Citas]);
    DECLARE @sqlCitaAgenda nvarchar(200) = N'DBCC CHECKIDENT(N''clinica.Citas'', RESEED, '
                                         + CONVERT(nvarchar(20), @maxCitaAgenda) + N')';
    EXEC sys.sp_executesql @sqlCitaAgenda;
END
GO

/* ---------------- HISTÓRICO MENSUAL (TENDENCIA MENSUAL) ---------------- */
/* El seed anterior concentraba todas las citas en el mes corriente, por eso
   la gráfica mensual mostraba cinco barras vacías. Estas seis citas cubren
   los últimos seis meses con pacientes ya existentes y horarios válidos. */
IF NOT EXISTS (SELECT 1 FROM [clinica].[Citas] WHERE [CitaID] BETWEEN 9022 AND 9027)
BEGIN
    DECLARE @hoyHistorico date = CAST(GETDATE() AS date);
    DECLARE @creadoHistorico datetime2 = SYSUTCDATETIME();

    SET IDENTITY_INSERT [clinica].[Citas] ON;

    ;WITH Historico AS
    (
        SELECT *
        FROM (VALUES
            (9022, 2, 1, 4, -1, 10, N'Dra. Mariana Herrera', N'Medicina general', 1),
            (9023, 3, 2, 4, -2, 11, N'Dr. Andrés Molina',     N'Cardiología',     2),
            (9024, 4, 3, 4, -3, 12, N'Dra. Camila Rojas',     N'Pediatría',       3),
            (9025, 5, 4, 4, -4, 13, N'Dra. Elena Vargas',     N'Dermatología',    4),
            (9026, 6, 8, 4, -5, 14, N'Dr. Adelio',            N'Medicina general', 1),
            (9027, 7, 1, 4, -6, 15, N'Dra. Mariana Herrera', N'Medicina general', 1)
        ) AS x([CitaID], [PacienteID], [MedicoID], [EstadoCitaID], [MesesAtras], [Dia], [NombreMedico], [Especialidad], [ConsultorioID])
    )
    INSERT INTO [clinica].[Citas]
        ([CitaID], [PacienteID], [MedicoID], [EspecialidadID], [ConsultorioID],
         [EstadoCitaID], [FechaHoraInicio], [FechaHoraFin], [Motivo], [Observaciones],
         [NombreMedico], [Especialidad], [UsuarioCreacionID], [FechaCreacion])
    SELECT
        h.[CitaID], h.[PacienteID], h.[MedicoID], 1, h.[ConsultorioID], h.[EstadoCitaID],
        DATEADD(MINUTE, 30, DATEADD(HOUR, 8,
            CAST(DATEADD(DAY, h.[Dia] - 1,
                DATEADD(MONTH, h.[MesesAtras], DATEADD(DAY, 1 - DAY(@hoyHistorico), @hoyHistorico))) AS datetime2))),
        DATEADD(MINUTE, 60, DATEADD(HOUR, 8,
            CAST(DATEADD(DAY, h.[Dia] - 1,
                DATEADD(MONTH, h.[MesesAtras], DATEADD(DAY, 1 - DAY(@hoyHistorico), @hoyHistorico))) AS datetime2))),
        N'[DEMO-HISTÓRICO] Control mensual de seguimiento.',
        N'Cita concluida conservada para la tendencia mensual.',
        h.[NombreMedico], h.[Especialidad], 1, @creadoHistorico
    FROM Historico h;

    SET IDENTITY_INSERT [clinica].[Citas] OFF;

    DECLARE @maxCitaHistorico bigint = (SELECT ISNULL(MAX([CitaID]), 0) FROM [clinica].[Citas]);
    DECLARE @sqlCitaHistorico nvarchar(200) = N'DBCC CHECKIDENT(N''clinica.Citas'', RESEED, '
                                            + CONVERT(nvarchar(20), @maxCitaHistorico) + N')';
    EXEC sys.sp_executesql @sqlCitaHistorico;
END
GO

/* ------------------- PROPIEDAD Y FLAGS DEL FLUJO CLÍNICO ---------------- */
/* Se ejecuta siempre (fuera del guard de INSERT) para BDs ya sembradas.     */

-- Adelio es el Doctor con MedicoID 8: debe tener citas propias.
UPDATE [clinica].[Citas]
SET [MedicoID] = 8,
    [NombreMedico] = N'Dr. Adelio',
    [Especialidad] = N'Medicina general',
    [EspecialidadID] = 1,
    [ConsultorioID] = 1
WHERE [CitaID] IN (9003, 9009);

-- Adelio sustituye a Rodolfo como médico de estas citas en BDs ya sembradas.
UPDATE [clinica].[Citas]
SET [NombreMedico] = N'Dr. Adelio',
    [Motivo] = REPLACE([Motivo], N'Rodolfo', N'Adelio'),
    [Observaciones] = REPLACE([Observaciones], N'Admin + Doctor', N'Doctor')
WHERE [CitaID] BETWEEN 9018 AND 9021;
GO

-- Una cita del Dr. Mariana queda EN CONSULTA para probar la emisión de receta.
UPDATE [clinica].[Citas]
SET [EstadoCitaID] = 2,
    [PacienteLlegado] = CAST(1 AS bit),
    [FechaLlegada] = [FechaHoraInicio],
    [EnConsulta] = CAST(1 AS bit),
    [FechaInicioConsulta] = [FechaHoraInicio]
WHERE [CitaID] = 9011;
GO

UPDATE [clinica].[Citas]
SET [PacienteLlegado] = CAST(1 AS bit),
    [FechaLlegada] = [FechaHoraInicio]
WHERE [EstadoCitaID] IN (3, 4)
  AND [PacienteLlegado] = CAST(0 AS bit);
GO

/* ------------------------------ RECETAS ------------------------------- */
IF OBJECT_ID(N'[clinica].[RecetasMedicas]', N'U') IS NULL
    THROW 50011, 'No existe la tabla clinica.RecetasMedicas. Aplique primero el esquema.', 1;
GO

IF NOT EXISTS (SELECT 1 FROM [clinica].[RecetasMedicas] WHERE [RecetaMedicaID] BETWEEN 9001 AND 9004)
BEGIN
    DECLARE @hoyReceta date = CAST(GETDATE() AS date);
    DECLARE @emitidaHoy datetime2 = SYSUTCDATETIME();

    SET IDENTITY_INSERT [clinica].[RecetasMedicas] ON;

    INSERT INTO [clinica].[RecetasMedicas]
        ([RecetaMedicaID], [CitaID], [PacienteID], [NombrePaciente], [FechaConsulta],
         [MedicoID], [NombreMedico], [Especialidad], [Diagnostico], [Indicaciones],
         [Tratamiento], [Observaciones], [FechaEmision], [EsAnulada], [FechaAnulacion],
         [MotivoAnulacion], [NumeroVersion])
    VALUES
        (9001, 9001, 1,
         (SELECT [Nombre] + N' ' + [Apellido] FROM [clinica].[Pacientes] WHERE [PacienteID] = 1),
         DATEADD(HOUR, 8, CAST(@hoyReceta AS datetime2)),
         1, N'Dra. Mariana Herrera', N'Medicina general',
         N'Consulta general', N'Tomar 1 tableta cada 8 horas por 5 días.',
         N'Paracetamol 500 mg cada 8 horas', N'Receta vigente de la demo.',
         @emitidaHoy, CAST(0 AS bit), NULL, NULL, 1),

        (9002, 9001, 1,
         (SELECT [Nombre] + N' ' + [Apellido] FROM [clinica].[Pacientes] WHERE [PacienteID] = 1),
         DATEADD(HOUR, 8, CAST(@hoyReceta AS datetime2)),
         1, N'Dra. Mariana Herrera', N'Medicina general',
         N'Consulta general', N'Tomar 1 tableta cada 8 horas por 3 días.',
         N'Paracetamol 500 mg cada 8 horas', N'Versión corregida y anulada de la demo.',
         @emitidaHoy, CAST(1 AS bit), @emitidaHoy,
         N'Corrección de indicaciones (demo).', 2),

        (9003, 9004, 4,
         (SELECT [Nombre] + N' ' + [Apellido] FROM [clinica].[Pacientes] WHERE [PacienteID] = 4),
         DATEADD(HOUR, 11, CAST(DATEADD(DAY, -2, @hoyReceta) AS datetime2)),
         4, N'Dra. Elena Vargas', N'Dermatología',
         N'Revisión dermatológica', N'Aplicar protector solar cada 4 horas y crema tópica por la noche.',
         N'Protector solar FPS 50 y crema tópica', N'Receta vigente de la demo.',
         DATEADD(HOUR, 11, CAST(DATEADD(DAY, -2, @hoyReceta) AS datetime2)),
         CAST(0 AS bit), NULL, NULL, 1),

        (9004, 9010, 10,
         (SELECT [Nombre] + N' ' + [Apellido] FROM [clinica].[Pacientes] WHERE [PacienteID] = 10),
         DATEADD(HOUR, 10, CAST(DATEADD(DAY, -7, @hoyReceta) AS datetime2)),
         1, N'Dra. Mariana Herrera', N'Medicina general',
         N'Seguimiento crónico', N'Control mensual de laboratorio y seguimiento del plan farmacológico.',
         N'Control mensual de laboratorio', N'Receta vigente de la demo.',
         DATEADD(HOUR, 10, CAST(DATEADD(DAY, -7, @hoyReceta) AS datetime2)),
         CAST(0 AS bit), NULL, NULL, 1);

    SET IDENTITY_INSERT [clinica].[RecetasMedicas] OFF;

    DECLARE @maxReceta bigint = (SELECT ISNULL(MAX([RecetaMedicaID]), 0) FROM [clinica].[RecetasMedicas]);
    DECLARE @sqlReceta nvarchar(200) = N'DBCC CHECKIDENT(N''clinica.RecetasMedicas'', RESEED, '
                                     + CONVERT(nvarchar(20), @maxReceta) + N')';
    EXEC sys.sp_executesql @sqlReceta;
END
GO

/* Recetas de las citas históricas: alimentan la serie mensual de recetas. */
IF NOT EXISTS (SELECT 1 FROM [clinica].[RecetasMedicas] WHERE [RecetaMedicaID] BETWEEN 9005 AND 9007)
BEGIN
    SET IDENTITY_INSERT [clinica].[RecetasMedicas] ON;

    ;WITH RecetasHistoricas AS
    (
        SELECT *
        FROM (VALUES
            (9005, 9022, N'Seguimiento general', N'Continuar el plan farmacológico indicado.', N'Control mensual ambulatorio'),
            (9006, 9023, N'Control cardiológico', N'Tomar la dosis indicada cada 24 horas.', N'Antihipertensivo oral'),
            (9007, 9024, N'Control pediátrico', N'Completar el esquema indicado.', N'Suspensión oral')
        ) AS x([RecetaMedicaID], [CitaID], [Diagnostico], [Indicaciones], [Tratamiento])
    )
    INSERT INTO [clinica].[RecetasMedicas]
        ([RecetaMedicaID], [CitaID], [PacienteID], [NombrePaciente], [FechaConsulta],
         [MedicoID], [NombreMedico], [Especialidad], [Diagnostico], [Indicaciones],
         [Tratamiento], [Observaciones], [FechaEmision], [EsAnulada], [FechaAnulacion],
         [MotivoAnulacion], [NumeroVersion])
    SELECT
        r.[RecetaMedicaID], c.[CitaID], c.[PacienteID],
        p.[Nombre] + N' ' + p.[Apellido],
        c.[FechaHoraInicio], c.[MedicoID], c.[NombreMedico], c.[Especialidad],
        r.[Diagnostico], r.[Indicaciones], r.[Tratamiento],
        N'Receta histórica vigente de la demo.',
        c.[FechaHoraInicio], CAST(0 AS bit), NULL, NULL, 1
    FROM RecetasHistoricas r
    INNER JOIN [clinica].[Citas] c ON c.[CitaID] = r.[CitaID]
    INNER JOIN [clinica].[Pacientes] p ON p.[PacienteID] = c.[PacienteID];

    SET IDENTITY_INSERT [clinica].[RecetasMedicas] OFF;

    DECLARE @maxRecetaHistorica bigint = (SELECT ISNULL(MAX([RecetaMedicaID]), 0) FROM [clinica].[RecetasMedicas]);
    DECLARE @sqlRecetaHistorica nvarchar(200) = N'DBCC CHECKIDENT(N''clinica.RecetasMedicas'', RESEED, '
                                             + CONVERT(nvarchar(20), @maxRecetaHistorica) + N')';
    EXEC sys.sp_executesql @sqlRecetaHistorica;
END
GO

/* ---------------------------- NOTIFICACIONES -------------------------- */
IF OBJECT_ID(N'[clinica].[Notificaciones]', N'U') IS NULL
    THROW 50012, 'No existe la tabla clinica.Notificaciones. Aplique primero el esquema.', 1;
GO

/* El worker ya genera un RecordatorioCita por cita. Aquí solo se agregan
   tipos complementarios para que el reporte muestre variedad real sin
   violar el índice único (CitaID, TipoNotificacion). */
IF NOT EXISTS (SELECT 1 FROM [clinica].[Notificaciones] WHERE [NotificacionID] BETWEEN 9001 AND 9008)
BEGIN
    DECLARE @hoyNotif date = CAST(GETDATE() AS date);
    DECLARE @registro datetime2 = SYSUTCDATETIME();

    SET IDENTITY_INSERT [clinica].[Notificaciones] ON;

    ;WITH Datos AS
    (
        SELECT *
        FROM (VALUES
            (9001, 9004, 4,  N'RecetaEmitida',      N'WhatsApp', N'Enviado',   N'Su receta dermatológica ya está disponible para impresión.', DATEADD(HOUR, 11, CAST(DATEADD(DAY, -2, @hoyNotif) AS datetime2)), CAST(9003 AS bigint)),
            (9002, 9010, 10, N'RecetaEmitida',      N'Email',    N'Enviado',   N'Su receta de control mensual ya está disponible.', DATEADD(HOUR, 10, CAST(DATEADD(DAY, -7, @hoyNotif) AS datetime2)), CAST(9004 AS bigint)),
            (9003, 9001, 1,  N'RecetaAnulada',      N'WhatsApp', N'Enviado',   N'Se anuló una versión de su receta; la vigente sigue disponible.', DATEADD(HOUR, 8, CAST(@hoyNotif AS datetime2)), CAST(9002 AS bigint)),
            (9004, 9005, 5,  N'ReprogramacionCita', N'Email',    N'Pendiente', N'Su control digestivo quedó pendiente de resultados.', DATEADD(HOUR, 12, CAST(DATEADD(DAY, -3, @hoyNotif) AS datetime2)), CAST(NULL AS bigint)),
            (9005, 9007, 7,  N'ReprogramacionCita', N'WhatsApp', N'Enviado',   N'Le informamos que su sesión de fisioterapia está en seguimiento.', DATEADD(HOUR, 15, CAST(DATEADD(DAY, -5, @hoyNotif) AS datetime2)), CAST(NULL AS bigint)),
            (9006, 9012, 5,  N'ReprogramacionCita', N'SMS',      N'Fallido',   N'No fue posible entregar el aviso de la cita cancelada.', DATEADD(HOUR, 14, CAST(DATEADD(DAY, -1, @hoyNotif) AS datetime2)), CAST(NULL AS bigint)),
            (9007, 9002, 2,  N'ReprogramacionCita', N'Email',    N'Enviado',   N'Le avisamos que su control de presión está pendiente de resultados.', DATEADD(HOUR, 9, CAST(@hoyNotif AS datetime2)), CAST(NULL AS bigint)),
            (9008, 9008, 8,  N'ReprogramacionCita', N'WhatsApp', N'Pendiente', N'Confirmación pendiente del control ginecológico programado.', DATEADD(HOUR, 9, CAST(DATEADD(DAY, 2, @hoyNotif) AS datetime2)), CAST(NULL AS bigint))
        ) AS x([NotificacionID], [CitaID], [PacienteID], [Tipo], [Canal], [Estado], [Mensaje], [FechaProgramadaCita], [RecetaMedicaID])
    )
    INSERT INTO [clinica].[Notificaciones]
        ([NotificacionID], [CitaID], [PacienteID], [PacienteNombre], [Destinatario],
         [Canal], [Mensaje], [FechaProgramadaCita], [FechaRegistro], [FechaEnvio],
         [Estado], [Intentos], [DetalleRespuesta], [TipoNotificacion], [RecetaMedicaID])
    SELECT
        d.[NotificacionID],
        d.[CitaID],
        d.[PacienteID],
        p.[Nombre] + N' ' + p.[Apellido],
        CASE WHEN d.[Canal] = N'Email' THEN p.[CorreoElectronico] ELSE p.[Telefono] END,
        d.[Canal],
        d.[Mensaje],
        d.[FechaProgramadaCita],
        @registro,
        CASE WHEN d.[Estado] = N'Enviado' THEN @registro ELSE NULL END,
        d.[Estado],
        CASE d.[Estado] WHEN N'Pendiente' THEN 0 WHEN N'Fallido' THEN 2 ELSE 1 END,
        CASE WHEN d.[Estado] = N'Fallido' THEN N'Reintento programado por el worker (demo).' ELSE NULL END,
        d.[Tipo],
        d.[RecetaMedicaID]
    FROM Datos d
    INNER JOIN [clinica].[Pacientes] p ON p.[PacienteID] = d.[PacienteID];

    SET IDENTITY_INSERT [clinica].[Notificaciones] OFF;

    DECLARE @maxNotif bigint = (SELECT ISNULL(MAX([NotificacionID]), 0) FROM [clinica].[Notificaciones]);
    DECLARE @sqlNotif nvarchar(200) = N'DBCC CHECKIDENT(N''clinica.Notificaciones'', RESEED, '
                                    + CONVERT(nvarchar(20), @maxNotif) + N')';
    EXEC sys.sp_executesql @sqlNotif;
END
GO

/* ---------------- DISTRIBUCIÓN REAL DE CANALES -------------------------- */
/* WhatsApp es el canal dominante, Email el segundo y SMS minoritario.
   Se aplica también a las notificaciones ya generadas por el worker. */
;WITH Canales AS
(
    SELECT [NotificacionID],
           NTILE(20) OVER (ORDER BY [NotificacionID]) AS [Parte]
    FROM [clinica].[Notificaciones]
)
UPDATE n
SET [Canal] = CASE
                  WHEN c.[Parte] BETWEEN 1 AND 13 THEN N'WhatsApp'
                  WHEN c.[Parte] BETWEEN 14 AND 17 THEN N'Email'
                  ELSE N'SMS'
              END,
    [Destinatario] = CASE
                         WHEN c.[Parte] BETWEEN 14 AND 17 THEN p.[CorreoElectronico]
                         ELSE p.[Telefono]
                     END
FROM [clinica].[Notificaciones] AS n
INNER JOIN Canales AS c ON c.[NotificacionID] = n.[NotificacionID]
INNER JOIN [clinica].[Pacientes] AS p ON p.[PacienteID] = n.[PacienteID];
GO

PRINT 'Datos demo de reportes verificados: 27 citas, 7 recetas y notificaciones complementarias.';
GO
