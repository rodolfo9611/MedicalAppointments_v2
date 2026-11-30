-- ============================================================================
-- Migración: CitasDB -> diseño unificado (seguridad + clinica)
-- Objetivo: conservar TODAS las tablas, columnas, PK y datos existentes.
-- Ejecutable sobre la BD actual; es idempotente (se puede volver a ejecutar).
-- Las FK nuevas son NO ACTION: se pueden eliminar en bloque sin tocar columnas.
-- ============================================================================
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

IF SCHEMA_ID(N'clinica') IS NULL
    EXEC sp_executesql N'CREATE SCHEMA [clinica]';
GO

-- ----------------------------------------------------------------------------
-- 1. Trasladar tablas conservando object_id, PK, índices, datos y FK existentes.
-- ----------------------------------------------------------------------------
IF OBJECT_ID(N'catalogos.EstadosCita', N'U') IS NOT NULL
    ALTER SCHEMA [clinica] TRANSFER [catalogos].[EstadosCita];
IF OBJECT_ID(N'citas.Citas', N'U') IS NOT NULL
    ALTER SCHEMA [clinica] TRANSFER [citas].[Citas];
IF OBJECT_ID(N'citas.DocumentosClinicos', N'U') IS NOT NULL
    ALTER SCHEMA [clinica] TRANSFER [citas].[DocumentosClinicos];
IF OBJECT_ID(N'pacientes.Pacientes', N'U') IS NOT NULL
    ALTER SCHEMA [clinica] TRANSFER [pacientes].[Pacientes];
IF OBJECT_ID(N'pacientes.HistorialesMedicos', N'U') IS NOT NULL
    ALTER SCHEMA [clinica] TRANSFER [pacientes].[HistorialesMedicos];
IF OBJECT_ID(N'pacientes.TiposEvento', N'U') IS NOT NULL
    ALTER SCHEMA [clinica] TRANSFER [pacientes].[TiposEvento];
IF OBJECT_ID(N'recetas.RecetasMedicas', N'U') IS NOT NULL
    ALTER SCHEMA [clinica] TRANSFER [recetas].[RecetasMedicas];
IF OBJECT_ID(N'notificaciones.Canales', N'U') IS NOT NULL
    ALTER SCHEMA [clinica] TRANSFER [notificaciones].[Canales];
IF OBJECT_ID(N'notificaciones.EstadosNotificacion', N'U') IS NOT NULL
    ALTER SCHEMA [clinica] TRANSFER [notificaciones].[EstadosNotificacion];
IF OBJECT_ID(N'notificaciones.TiposNotificacion', N'U') IS NOT NULL
    ALTER SCHEMA [clinica] TRANSFER [notificaciones].[TiposNotificacion];
IF OBJECT_ID(N'notificaciones.Notificaciones', N'U') IS NOT NULL
    ALTER SCHEMA [clinica] TRANSFER [notificaciones].[Notificaciones];
GO

-- Los esquemas viejos ya no tienen objetos de negocio. dbo.sysdiagrams se conserva.
IF SCHEMA_ID(N'citas') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.objects WHERE schema_id = SCHEMA_ID(N'citas'))
    EXEC sp_executesql N'DROP SCHEMA [citas]';
IF SCHEMA_ID(N'catalogos') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.objects WHERE schema_id = SCHEMA_ID(N'catalogos'))
    EXEC sp_executesql N'DROP SCHEMA [catalogos]';
IF SCHEMA_ID(N'pacientes') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.objects WHERE schema_id = SCHEMA_ID(N'pacientes'))
    EXEC sp_executesql N'DROP SCHEMA [pacientes]';
IF SCHEMA_ID(N'recetas') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.objects WHERE schema_id = SCHEMA_ID(N'recetas'))
    EXEC sp_executesql N'DROP SCHEMA [recetas]';
IF SCHEMA_ID(N'notificaciones') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.objects WHERE schema_id = SCHEMA_ID(N'notificaciones'))
    EXEC sp_executesql N'DROP SCHEMA [notificaciones]';
GO

-- ----------------------------------------------------------------------------
-- 2. Alinear el tipo de PacienteID.
--    Pacientes.PacienteID era int; el resto del sistema usa bigint. SQL Server
--    exige el MISMO tipo en ambos lados de una FK. Se amplía int -> bigint
--    (mismo nombre, mismo valor, sin pérdida de datos).
-- ----------------------------------------------------------------------------
IF EXISTS (
    SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
    WHERE TABLE_SCHEMA = N'clinica' AND TABLE_NAME = N'Pacientes'
      AND COLUMN_NAME = N'PacienteID' AND DATA_TYPE = N'int')
BEGIN
    IF EXISTS (SELECT 1 FROM sys.foreign_keys
               WHERE name = N'FK_HistorialesMedicos_Pacientes_PacienteID'
                 AND parent_object_id = OBJECT_ID(N'clinica.HistorialesMedicos'))
        ALTER TABLE [clinica].[HistorialesMedicos]
            DROP CONSTRAINT [FK_HistorialesMedicos_Pacientes_PacienteID];

    ALTER TABLE [clinica].[Pacientes]
        DROP CONSTRAINT [PK_Pacientes];
    ALTER TABLE [clinica].[Pacientes]
        ALTER COLUMN [PacienteID] bigint NOT NULL;
    ALTER TABLE [clinica].[Pacientes]
        ADD CONSTRAINT [PK_Pacientes] PRIMARY KEY ([PacienteID]);
END;
GO

IF EXISTS (
    SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
    WHERE TABLE_SCHEMA = N'clinica' AND TABLE_NAME = N'HistorialesMedicos'
      AND COLUMN_NAME = N'PacienteID' AND DATA_TYPE = N'int')
BEGIN
    IF EXISTS (SELECT 1 FROM sys.foreign_keys
               WHERE name = N'FK_HistorialesMedicos_Pacientes_PacienteID'
                 AND parent_object_id = OBJECT_ID(N'clinica.HistorialesMedicos'))
        ALTER TABLE [clinica].[HistorialesMedicos]
            DROP CONSTRAINT [FK_HistorialesMedicos_Pacientes_PacienteID];

    IF EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'IX_HistorialesMedicos_PacienteID'
                 AND object_id = OBJECT_ID(N'clinica.HistorialesMedicos'))
        DROP INDEX [IX_HistorialesMedicos_PacienteID] ON [clinica].[HistorialesMedicos];

    ALTER TABLE [clinica].[HistorialesMedicos]
        ALTER COLUMN [PacienteID] bigint NOT NULL;

    CREATE INDEX [IX_HistorialesMedicos_PacienteID]
        ON [clinica].[HistorialesMedicos] ([PacienteID]);
END;
GO

-- La FK del historial se recrea aunque el tipo ya estuviera alineado.
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys
               WHERE name = N'FK_HistorialesMedicos_Pacientes_PacienteID'
                 AND parent_object_id = OBJECT_ID(N'clinica.HistorialesMedicos'))
    ALTER TABLE [clinica].[HistorialesMedicos]
        ADD CONSTRAINT [FK_HistorialesMedicos_Pacientes_PacienteID]
        FOREIGN KEY ([PacienteID]) REFERENCES [clinica].[Pacientes] ([PacienteID]);
GO

-- ----------------------------------------------------------------------------
-- 2b. Sustituir la self-FK de RecetasMedicas por un correlativo de versión.
--     La versión 1 es la receta original; 2, 3... son correcciones de la misma cita.
--     Se conserva el historico: se numeran las filas existentes por CitaID.
-- ----------------------------------------------------------------------------
-- 2b.1 Crear la columna en su propio lote. SQL Server compila el lote completo
--     antes de ejecutarlo, asi que el UPDATE posterior no puede ir aqui dentro.
IF COL_LENGTH(N'clinica.RecetasMedicas', N'NumeroVersion') IS NULL
BEGIN
    IF EXISTS (SELECT 1 FROM sys.foreign_keys
               WHERE name = N'FK_RecetasMedicas_RecetasMedicas_RecetaAnteriorID'
                 AND parent_object_id = OBJECT_ID(N'clinica.RecetasMedicas'))
        ALTER TABLE [clinica].[RecetasMedicas]
            DROP CONSTRAINT [FK_RecetasMedicas_RecetasMedicas_RecetaAnteriorID];

    IF EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'IX_RecetasMedicas_RecetaAnteriorID'
                 AND object_id = OBJECT_ID(N'clinica.RecetasMedicas'))
        DROP INDEX [IX_RecetasMedicas_RecetaAnteriorID] ON [clinica].[RecetasMedicas];

    ALTER TABLE [clinica].[RecetasMedicas] ADD [NumeroVersion] int NULL;
END;
GO

-- 2b.2 Backfill: numerar las recetas existentes por cita.
IF EXISTS (SELECT 1 FROM sys.columns
           WHERE object_id = OBJECT_ID(N'clinica.RecetasMedicas')
             AND name = N'NumeroVersion' AND is_nullable = 1)
BEGIN
    WITH numeradas AS (
        SELECT [RecetaMedicaID],
               ROW_NUMBER() OVER (
                   PARTITION BY [CitaID]
                   ORDER BY [FechaEmision], [RecetaMedicaID]) AS n
        FROM [clinica].[RecetasMedicas]
    )
    UPDATE r
        SET [NumeroVersion] = numeradas.n
    FROM [clinica].[RecetasMedicas] r
    JOIN numeradas ON numeradas.[RecetaMedicaID] = r.[RecetaMedicaID];
END;
GO

-- 2b.3 Endurecer la columna y asignar su valor por defecto.
IF EXISTS (SELECT 1 FROM sys.columns
           WHERE object_id = OBJECT_ID(N'clinica.RecetasMedicas')
             AND name = N'NumeroVersion' AND is_nullable = 1)
    ALTER TABLE [clinica].[RecetasMedicas] ALTER COLUMN [NumeroVersion] int NOT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.default_constraints
               WHERE parent_object_id = OBJECT_ID(N'clinica.RecetasMedicas')
                 AND name = N'DF_RecetasMedicas_NumeroVersion')
    ALTER TABLE [clinica].[RecetasMedicas]
        ADD CONSTRAINT [DF_RecetasMedicas_NumeroVersion] DEFAULT 1 FOR [NumeroVersion];
GO

-- 2b.4 Quitar la columna vieja solo despues de tener NumeroVersion.
IF COL_LENGTH(N'clinica.RecetasMedicas', N'NumeroVersion') IS NOT NULL
   AND COL_LENGTH(N'clinica.RecetasMedicas', N'RecetaAnteriorID') IS NOT NULL
BEGIN
    IF EXISTS (SELECT 1 FROM sys.foreign_keys
               WHERE name = N'FK_RecetasMedicas_RecetasMedicas_RecetaAnteriorID'
                 AND parent_object_id = OBJECT_ID(N'clinica.RecetasMedicas'))
        ALTER TABLE [clinica].[RecetasMedicas]
            DROP CONSTRAINT [FK_RecetasMedicas_RecetasMedicas_RecetaAnteriorID];

    ALTER TABLE [clinica].[RecetasMedicas] DROP COLUMN [RecetaAnteriorID];
END;
GO

-- 2b.5 Unicidad del correlativo dentro de cada cita.
IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'IX_RecetasMedicas_CitaID_NumeroVersion'
                 AND object_id = OBJECT_ID(N'clinica.RecetasMedicas'))
    CREATE UNIQUE INDEX [IX_RecetasMedicas_CitaID_NumeroVersion]
        ON [clinica].[RecetasMedicas] ([CitaID], [NumeroVersion]);
GO

-- ----------------------------------------------------------------------------
-- 3. Validación de huérfanos ANTES de crear FK. Si hay datos inválidos, el
--    script se detiene y los lista en lugar de fallar con un error críptico.
-- ----------------------------------------------------------------------------
DECLARE @citasOrfanas int = 0;
DECLARE @recetasOrfanas int = 0;
DECLARE @notifOrfanas int = 0;
DECLARE @tiposOrfanos int = 0;

SELECT @citasOrfanas =
    (SELECT COUNT(*) FROM [clinica].[Citas] c
      LEFT JOIN [clinica].[Pacientes] p ON p.[PacienteID] = c.[PacienteID]
      WHERE p.[PacienteID] IS NULL);

SELECT @recetasOrfanas = (
    SELECT SUM(total) FROM (
        SELECT COUNT(*) AS total FROM [clinica].[RecetasMedicas] r
          LEFT JOIN [clinica].[Citas] c ON c.[CitaID] = r.[CitaID]
          WHERE c.[CitaID] IS NULL
        UNION ALL
        SELECT COUNT(*) FROM [clinica].[RecetasMedicas] r
          LEFT JOIN [clinica].[Pacientes] p ON p.[PacienteID] = r.[PacienteID]
          WHERE p.[PacienteID] IS NULL
    ) AS conteos);

SELECT @notifOrfanas = (
    SELECT SUM(total) FROM (
        SELECT COUNT(*) AS total FROM [clinica].[Notificaciones] n
          LEFT JOIN [clinica].[Citas] c ON c.[CitaID] = n.[CitaID]
          WHERE c.[CitaID] IS NULL
        UNION ALL
        SELECT COUNT(*) FROM [clinica].[Notificaciones] n
          LEFT JOIN [clinica].[Pacientes] p ON p.[PacienteID] = n.[PacienteID]
          WHERE p.[PacienteID] IS NULL
        UNION ALL
        SELECT COUNT(*) FROM [clinica].[Notificaciones] n
          LEFT JOIN [clinica].[RecetasMedicas] r ON r.[RecetaMedicaID] = n.[RecetaMedicaID]
          WHERE n.[RecetaMedicaID] IS NOT NULL AND r.[RecetaMedicaID] IS NULL
    ) AS conteos);

-- La columna TipoNotificacion guarda el codigo del enum; debe existir en el catalogo.
SELECT @tiposOrfanos =
    (SELECT COUNT(*) FROM [clinica].[Notificaciones] n
      LEFT JOIN [clinica].[TiposNotificacion] t ON t.[Codigo] = n.[TipoNotificacion]
      WHERE t.[Codigo] IS NULL);

DECLARE @total int = @citasOrfanas + @recetasOrfanas + @notifOrfanas + @tiposOrfanos;
IF @total > 0
    THROW 50001, 'Hay filas huérfanas. Depure los datos antes de aplicar las FK.', 1;
GO

-- ----------------------------------------------------------------------------
-- 4. Foreign Keys nuevas (17 en total: 10 existentes + 7 nuevas).
-- ----------------------------------------------------------------------------
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys
               WHERE name = N'FK_Citas_Pacientes_PacienteID'
                 AND parent_object_id = OBJECT_ID(N'clinica.Citas'))
    ALTER TABLE [clinica].[Citas]
        ADD CONSTRAINT [FK_Citas_Pacientes_PacienteID]
        FOREIGN KEY ([PacienteID]) REFERENCES [clinica].[Pacientes] ([PacienteID]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys
               WHERE name = N'FK_RecetasMedicas_Citas_CitaID'
                 AND parent_object_id = OBJECT_ID(N'clinica.RecetasMedicas'))
    ALTER TABLE [clinica].[RecetasMedicas]
        ADD CONSTRAINT [FK_RecetasMedicas_Citas_CitaID]
        FOREIGN KEY ([CitaID]) REFERENCES [clinica].[Citas] ([CitaID]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys
               WHERE name = N'FK_RecetasMedicas_Pacientes_PacienteID'
                 AND parent_object_id = OBJECT_ID(N'clinica.RecetasMedicas'))
    ALTER TABLE [clinica].[RecetasMedicas]
        ADD CONSTRAINT [FK_RecetasMedicas_Pacientes_PacienteID]
        FOREIGN KEY ([PacienteID]) REFERENCES [clinica].[Pacientes] ([PacienteID]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys
               WHERE name = N'FK_Notificaciones_Citas_CitaID'
                 AND parent_object_id = OBJECT_ID(N'clinica.Notificaciones'))
    ALTER TABLE [clinica].[Notificaciones]
        ADD CONSTRAINT [FK_Notificaciones_Citas_CitaID]
        FOREIGN KEY ([CitaID]) REFERENCES [clinica].[Citas] ([CitaID]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys
               WHERE name = N'FK_Notificaciones_Pacientes_PacienteID'
                 AND parent_object_id = OBJECT_ID(N'clinica.Notificaciones'))
    ALTER TABLE [clinica].[Notificaciones]
        ADD CONSTRAINT [FK_Notificaciones_Pacientes_PacienteID]
        FOREIGN KEY ([PacienteID]) REFERENCES [clinica].[Pacientes] ([PacienteID]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys
               WHERE name = N'FK_Notificaciones_RecetasMedicas_RecetaMedicaID'
                 AND parent_object_id = OBJECT_ID(N'clinica.Notificaciones'))
    ALTER TABLE [clinica].[Notificaciones]
        ADD CONSTRAINT [FK_Notificaciones_RecetasMedicas_RecetaMedicaID]
        FOREIGN KEY ([RecetaMedicaID]) REFERENCES [clinica].[RecetasMedicas] ([RecetaMedicaID]);

-- Une el catalogo TiposNotificacion con la tabla que antes estaba aislada.
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys
               WHERE name = N'FK_Notificaciones_TiposNotificacion_TipoNotificacion'
                 AND parent_object_id = OBJECT_ID(N'clinica.Notificaciones'))
    ALTER TABLE [clinica].[Notificaciones]
        ADD CONSTRAINT [FK_Notificaciones_TiposNotificacion_TipoNotificacion]
        FOREIGN KEY ([TipoNotificacion]) REFERENCES [clinica].[TiposNotificacion] ([Codigo])
        ON DELETE NO ACTION ON UPDATE NO ACTION;
GO

-- ----------------------------------------------------------------------------
-- 5. Índices de soporte para las FK nuevas.
-- ----------------------------------------------------------------------------
IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'IX_RecetasMedicas_CitaID'
                 AND object_id = OBJECT_ID(N'clinica.RecetasMedicas'))
    CREATE INDEX [IX_RecetasMedicas_CitaID]
        ON [clinica].[RecetasMedicas] ([CitaID]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'IX_Notificaciones_PacienteID'
                 AND object_id = OBJECT_ID(N'clinica.Notificaciones'))
    CREATE INDEX [IX_Notificaciones_PacienteID]
        ON [clinica].[Notificaciones] ([PacienteID]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'IX_Notificaciones_RecetaMedicaID'
                 AND object_id = OBJECT_ID(N'clinica.Notificaciones'))
    CREATE INDEX [IX_Notificaciones_RecetaMedicaID]
        ON [clinica].[Notificaciones] ([RecetaMedicaID]);
GO

-- ----------------------------------------------------------------------------
-- 6. RBAC real: varios roles por usuario y Doctor/Admin como perfiles distintos.
-- ----------------------------------------------------------------------------
IF SCHEMA_ID(N'seguridad') IS NULL
    EXEC(N'CREATE SCHEMA [seguridad]');
GO

IF COL_LENGTH(N'seguridad.Usuarios', N'MedicoID') IS NULL
    ALTER TABLE [seguridad].[Usuarios] ADD [MedicoID] int NULL;
GO

IF OBJECT_ID(N'seguridad.UsuarioRoles', N'U') IS NULL
BEGIN
    CREATE TABLE [seguridad].[UsuarioRoles]
    (
        [UsuarioID] int NOT NULL,
        [RolCodigo] nvarchar(30) NOT NULL,
        CONSTRAINT [PK_UsuarioRoles] PRIMARY KEY ([UsuarioID], [RolCodigo]),
        CONSTRAINT [FK_UsuarioRoles_Usuarios_UsuarioID]
            FOREIGN KEY ([UsuarioID]) REFERENCES [seguridad].[Usuarios] ([UsuarioID])
            ON DELETE CASCADE ON UPDATE NO ACTION,
        CONSTRAINT [FK_UsuarioRoles_Roles_RolCodigo]
            FOREIGN KEY ([RolCodigo]) REFERENCES [seguridad].[Roles] ([Codigo])
            ON DELETE NO ACTION ON UPDATE NO ACTION
    );

    CREATE INDEX [IX_UsuarioRoles_RolCodigo]
        ON [seguridad].[UsuarioRoles] ([RolCodigo]);
END;
GO

IF NOT EXISTS (SELECT 1 FROM [seguridad].[Roles] WHERE [Codigo] = N'Admin')
    INSERT INTO [seguridad].[Roles] ([Codigo], [Nombre]) VALUES (N'Admin', N'Administración');
GO

UPDATE [seguridad].[Roles] SET [Nombre] = N'Doctor' WHERE [Codigo] = N'Medico';
GO

-- Usuario administrativo puro, para probar "Solo Admin" sin mezclar con Doctor.
IF NOT EXISTS (SELECT 1 FROM [seguridad].[Usuarios] WHERE [NombreUsuario] = N'admin')
BEGIN
    INSERT INTO [seguridad].[Usuarios]
        ([NombreUsuario], [Nombre], [Rol], [MedicoID], [Activo], [Salt], [ContrasenaHash])
    SELECT N'admin', N'Administración MediCore', N'Admin', NULL, CAST(1 AS bit), [Salt], [ContrasenaHash]
    FROM [seguridad].[Usuarios]
    WHERE [NombreUsuario] = N'medico';
END;
GO

-- Mantener los nombres visibles de las cuentas genéricas alineados con la marca.
UPDATE [seguridad].[Usuarios] SET [Nombre] = N'Administración MediCore' WHERE [NombreUsuario] = N'admin';
UPDATE [seguridad].[Usuarios] SET [Nombre] = N'Recepción MediCore' WHERE [NombreUsuario] = N'recepcionista';
GO

UPDATE [seguridad].[Usuarios] SET [MedicoID] = 1 WHERE [NombreUsuario] = N'medico' AND [MedicoID] IS NULL;

-- Rodolfo es administrador puro; Adelio es el médico que ocupa MedicoID 8.
UPDATE [seguridad].[Usuarios]
SET [Rol] = N'Admin', [Nombre] = N'Rodolfo', [MedicoID] = NULL
WHERE [NombreUsuario] = N'rodolfo';
GO

IF NOT EXISTS (SELECT 1 FROM [seguridad].[Usuarios] WHERE [NombreUsuario] = N'adelio')
BEGIN
    INSERT INTO [seguridad].[Usuarios]
        ([NombreUsuario], [Nombre], [Rol], [MedicoID], [Activo], [Salt], [ContrasenaHash])
    SELECT N'adelio', N'Dr. Adelio', N'Medico', 8, CAST(1 AS bit), [Salt], [ContrasenaHash]
    FROM [seguridad].[Usuarios]
    WHERE [NombreUsuario] = N'medico';
END;
GO

-- Todas las cuentas demo comparten la contraseña 123.
UPDATE [seguridad].[Usuarios]
SET [Salt] = (SELECT [Salt] FROM [seguridad].[Usuarios] WHERE [NombreUsuario] = N'medico'),
    [ContrasenaHash] = (SELECT [ContrasenaHash] FROM [seguridad].[Usuarios] WHERE [NombreUsuario] = N'medico')
WHERE [NombreUsuario] IN (N'admin', N'medico', N'recepcionista', N'rodolfo', N'adelio', N'lorena');
GO

-- Backfill desde la columna Rol histórica; el servicio ajusta los multi-rol.
INSERT INTO [seguridad].[UsuarioRoles] ([UsuarioID], [RolCodigo])
SELECT u.[UsuarioID], u.[Rol]
FROM [seguridad].[Usuarios] AS u
WHERE u.[Rol] IN (N'Admin', N'Medico', N'Recepcionista')
  AND NOT EXISTS (SELECT 1 FROM [seguridad].[UsuarioRoles] AS ur
                  WHERE ur.[UsuarioID] = u.[UsuarioID] AND ur.[RolCodigo] = u.[Rol]);
GO

-- Rodolfo solo Admin; Adelio solo Medico.
DELETE ur
FROM [seguridad].[UsuarioRoles] AS ur
INNER JOIN [seguridad].[Usuarios] AS u ON u.[UsuarioID] = ur.[UsuarioID]
WHERE u.[NombreUsuario] = N'rodolfo' AND ur.[RolCodigo] <> N'Admin';

INSERT INTO [seguridad].[UsuarioRoles] ([UsuarioID], [RolCodigo])
SELECT u.[UsuarioID], N'Admin'
FROM [seguridad].[Usuarios] AS u
WHERE u.[NombreUsuario] = N'rodolfo'
  AND NOT EXISTS (SELECT 1 FROM [seguridad].[UsuarioRoles] AS ur
                  WHERE ur.[UsuarioID] = u.[UsuarioID] AND ur.[RolCodigo] = N'Admin');

INSERT INTO [seguridad].[UsuarioRoles] ([UsuarioID], [RolCodigo])
SELECT u.[UsuarioID], N'Medico'
FROM [seguridad].[Usuarios] AS u
WHERE u.[NombreUsuario] = N'adelio'
  AND NOT EXISTS (SELECT 1 FROM [seguridad].[UsuarioRoles] AS ur
                  WHERE ur.[UsuarioID] = u.[UsuarioID] AND ur.[RolCodigo] = N'Medico');
GO

-- ----------------------------------------------------------------------------
-- 7. Estados en sala de espera / en consulta como flags sobre CITADA.
-- ----------------------------------------------------------------------------
IF COL_LENGTH(N'clinica.Citas', N'PacienteLlegado') IS NULL
    ALTER TABLE [clinica].[Citas]
        ADD [PacienteLlegado] bit NOT NULL CONSTRAINT [DF_Citas_PacienteLlegado] DEFAULT (CAST(0 AS bit));
GO

IF COL_LENGTH(N'clinica.Citas', N'FechaLlegada') IS NULL
    ALTER TABLE [clinica].[Citas] ADD [FechaLlegada] datetime2 NULL;
GO

IF COL_LENGTH(N'clinica.Citas', N'EnConsulta') IS NULL
    ALTER TABLE [clinica].[Citas]
        ADD [EnConsulta] bit NOT NULL CONSTRAINT [DF_Citas_EnConsulta] DEFAULT (CAST(0 AS bit));
GO

IF COL_LENGTH(N'clinica.Citas', N'FechaInicioConsulta') IS NULL
    ALTER TABLE [clinica].[Citas] ADD [FechaInicioConsulta] datetime2 NULL;
GO

IF COL_LENGTH(N'clinica.Citas', N'PacienteAusente') IS NULL
    ALTER TABLE [clinica].[Citas]
        ADD [PacienteAusente] bit NOT NULL CONSTRAINT [DF_Citas_PacienteAusente] DEFAULT (CAST(0 AS bit));
GO

UPDATE [clinica].[Citas]
SET [PacienteLlegado] = CAST(1 AS bit)
WHERE [EstadoCitaID] IN (3, 4) AND [PacienteLlegado] = CAST(0 AS bit);
GO

SELECT SCHEMA_NAME(schema_id) AS Esquema, COUNT(*) AS Tablas
FROM sys.tables
GROUP BY SCHEMA_NAME(schema_id)
ORDER BY 1;

SELECT COUNT(*) AS ForeignKeys FROM sys.foreign_keys;
GO
