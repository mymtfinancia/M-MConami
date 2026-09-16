/* ============================================================
   07. VACACIONES - ESTRUCTURA NUEVA
   Acumulacion diaria + cierre mensual + trazabilidad.
   ============================================================ */

/* ==========================================
   1. RESUMEN POR EMPLEADO / ANIO
   ========================================== */

IF OBJECT_ID('RH.VacacionEmpleado', 'U') IS NULL
BEGIN
    CREATE TABLE [RH].[VacacionEmpleado]
    (
        [Id] [int] IDENTITY(1,1) NOT NULL,
        [EmpleadoId] [int] NOT NULL,
        [Anio] [int] NOT NULL,
        [DiasGanados] [decimal](10, 4) NOT NULL,
        [DiasTomados] [decimal](10, 4) NOT NULL,
        [DiasPagados] [decimal](10, 4) NOT NULL,
        [DiasLiquidados] [decimal](10, 4) NOT NULL,
        [SaldoDias] AS (CAST(([DiasGanados] - [DiasTomados] - [DiasPagados] - [DiasLiquidados]) AS DECIMAL(13,4))),
        [CreadoEn] [datetime2](0) NOT NULL,
        [ActualizadoEn] [datetime2](0) NULL,
        CONSTRAINT [PK_VacacionEmpleado] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [UQ_VacacionEmpleado_Empleado_Anio] UNIQUE ([EmpleadoId], [Anio])
    );
END
GO

IF COL_LENGTH('RH.VacacionEmpleado', 'DiasGanados') IS NULL
BEGIN
    ALTER TABLE [RH].[VacacionEmpleado]
        ADD [DiasGanados] [decimal](10, 4) NOT NULL
            CONSTRAINT [DF_VacacionEmpleado_DiasGanados_Temp] DEFAULT ((0));
END
GO

IF COL_LENGTH('RH.VacacionEmpleado', 'DiasTomados') IS NULL
BEGIN
    ALTER TABLE [RH].[VacacionEmpleado]
        ADD [DiasTomados] [decimal](10, 4) NOT NULL
            CONSTRAINT [DF_VacacionEmpleado_DiasTomados_Temp] DEFAULT ((0));
END
GO

IF COL_LENGTH('RH.VacacionEmpleado', 'DiasPagados') IS NULL
BEGIN
    ALTER TABLE [RH].[VacacionEmpleado]
        ADD [DiasPagados] [decimal](10, 4) NOT NULL
            CONSTRAINT [DF_VacacionEmpleado_DiasPagados_Temp] DEFAULT ((0));
END
GO

IF COL_LENGTH('RH.VacacionEmpleado', 'DiasLiquidados') IS NULL
BEGIN
    ALTER TABLE [RH].[VacacionEmpleado]
        ADD [DiasLiquidados] [decimal](10, 4) NOT NULL
            CONSTRAINT [DF_VacacionEmpleado_DiasLiquidados_Temp] DEFAULT ((0));
END
GO

IF COL_LENGTH('RH.VacacionEmpleado', 'CreadoEn') IS NULL
BEGIN
    ALTER TABLE [RH].[VacacionEmpleado]
        ADD [CreadoEn] [datetime2](0) NOT NULL
            CONSTRAINT [DF_VacacionEmpleado_CreadoEn_Temp] DEFAULT (sysdatetime());
END
GO

IF COL_LENGTH('RH.VacacionEmpleado', 'ActualizadoEn') IS NULL
BEGIN
    ALTER TABLE [RH].[VacacionEmpleado]
        ADD [ActualizadoEn] [datetime2](0) NULL;
END
GO

IF COL_LENGTH('RH.VacacionEmpleado', 'SaldoDias') IS NOT NULL
BEGIN
    ALTER TABLE [RH].[VacacionEmpleado]
        DROP COLUMN [SaldoDias];
END
GO

IF COL_LENGTH('RH.VacacionEmpleado', 'DiasGanados') IS NOT NULL
BEGIN
    ALTER TABLE [RH].[VacacionEmpleado]
        ALTER COLUMN [DiasGanados] DECIMAL(10,4) NOT NULL;
END
GO

IF COL_LENGTH('RH.VacacionEmpleado', 'DiasTomados') IS NOT NULL
BEGIN
    ALTER TABLE [RH].[VacacionEmpleado]
        ALTER COLUMN [DiasTomados] DECIMAL(10,4) NOT NULL;
END
GO

IF COL_LENGTH('RH.VacacionEmpleado', 'DiasPagados') IS NOT NULL
BEGIN
    ALTER TABLE [RH].[VacacionEmpleado]
        ALTER COLUMN [DiasPagados] DECIMAL(10,4) NOT NULL;
END
GO

IF COL_LENGTH('RH.VacacionEmpleado', 'DiasLiquidados') IS NOT NULL
BEGIN
    ALTER TABLE [RH].[VacacionEmpleado]
        ALTER COLUMN [DiasLiquidados] DECIMAL(10,4) NOT NULL;
END
GO

IF COL_LENGTH('RH.VacacionEmpleado', 'SaldoDias') IS NULL
BEGIN
    ALTER TABLE [RH].[VacacionEmpleado]
        ADD [SaldoDias] AS
            CAST(([DiasGanados] - [DiasTomados] - [DiasPagados] - [DiasLiquidados]) AS DECIMAL(13,4));
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    INNER JOIN sys.tables t ON t.object_id = c.object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = 'RH'
      AND t.name = 'VacacionEmpleado'
      AND c.name = 'DiasGanados'
)
BEGIN
    ALTER TABLE [RH].[VacacionEmpleado]
        ADD CONSTRAINT [DF_VacacionEmpleado_DiasGanados]
            DEFAULT ((0)) FOR [DiasGanados];
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    INNER JOIN sys.tables t ON t.object_id = c.object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = 'RH'
      AND t.name = 'VacacionEmpleado'
      AND c.name = 'DiasTomados'
)
BEGIN
    ALTER TABLE [RH].[VacacionEmpleado]
        ADD CONSTRAINT [DF_VacacionEmpleado_DiasTomados]
            DEFAULT ((0)) FOR [DiasTomados];
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    INNER JOIN sys.tables t ON t.object_id = c.object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = 'RH'
      AND t.name = 'VacacionEmpleado'
      AND c.name = 'DiasPagados'
)
BEGIN
    ALTER TABLE [RH].[VacacionEmpleado]
        ADD CONSTRAINT [DF_VacacionEmpleado_DiasPagados]
            DEFAULT ((0)) FOR [DiasPagados];
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    INNER JOIN sys.tables t ON t.object_id = c.object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = 'RH'
      AND t.name = 'VacacionEmpleado'
      AND c.name = 'DiasLiquidados'
)
BEGIN
    ALTER TABLE [RH].[VacacionEmpleado]
        ADD CONSTRAINT [DF_VacacionEmpleado_DiasLiquidados]
            DEFAULT ((0)) FOR [DiasLiquidados];
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    INNER JOIN sys.tables t ON t.object_id = c.object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = 'RH'
      AND t.name = 'VacacionEmpleado'
      AND c.name = 'CreadoEn'
)
BEGIN
    ALTER TABLE [RH].[VacacionEmpleado]
        ADD CONSTRAINT [DF_VacacionEmpleado_CreadoEn]
            DEFAULT (sysdatetime()) FOR [CreadoEn];
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.foreign_keys fk
    INNER JOIN sys.tables t ON t.object_id = fk.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE fk.name = 'FK_VacacionEmpleado_Empleado'
      AND s.name = 'RH'
      AND t.name = 'VacacionEmpleado'
)
BEGIN
    ALTER TABLE [RH].[VacacionEmpleado] WITH CHECK
        ADD CONSTRAINT [FK_VacacionEmpleado_Empleado]
            FOREIGN KEY([EmpleadoId]) REFERENCES [RH].[Empleados]([Id]);
END
GO

/* ==========================================
   2. MOVIMIENTOS DE VACACIONES
   ========================================== */

IF OBJECT_ID('RH.VacacionMovimiento', 'U') IS NULL
BEGIN
    CREATE TABLE [RH].[VacacionMovimiento]
    (
        [Id] [int] IDENTITY(1,1) NOT NULL,
        [VacacionEmpleadoId] [int] NOT NULL,
        [FechaMovimiento] [date] NOT NULL,
        [TipoMovimiento] [varchar](20) NOT NULL,
        [Dias] [decimal](10, 4) NOT NULL,
        [Referencia] [varchar](50) NULL,
        [Observacion] [nvarchar](500) NULL,
        [EsCierreMensual] [bit] NOT NULL,
        [CreadoPorId] [uniqueidentifier] NULL,
        [CreadoEn] [datetime2](0) NOT NULL,
        CONSTRAINT [PK_VacacionMovimiento] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

IF EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = 'IX_VacacionMovimiento_Empleado_Fecha'
      AND object_id = OBJECT_ID('RH.VacacionMovimiento')
)
BEGIN
    DROP INDEX [IX_VacacionMovimiento_Empleado_Fecha]
        ON [RH].[VacacionMovimiento];
END
GO

IF COL_LENGTH('RH.VacacionMovimiento', 'Dias') IS NOT NULL
BEGIN
    ALTER TABLE [RH].[VacacionMovimiento]
        ALTER COLUMN [Dias] DECIMAL(10,4) NOT NULL;
END
GO

IF COL_LENGTH('RH.VacacionMovimiento', 'EsCierreMensual') IS NULL
BEGIN
    ALTER TABLE [RH].[VacacionMovimiento]
        ADD [EsCierreMensual] [bit] NOT NULL
            CONSTRAINT [DF_VacacionMovimiento_EsCierreMensual_Temp] DEFAULT ((0));
END
GO

IF COL_LENGTH('RH.VacacionMovimiento', 'CreadoPorId') IS NULL
BEGIN
    ALTER TABLE [RH].[VacacionMovimiento]
        ADD [CreadoPorId] [uniqueidentifier] NULL;
END
GO

IF COL_LENGTH('RH.VacacionMovimiento', 'CreadoEn') IS NULL
BEGIN
    ALTER TABLE [RH].[VacacionMovimiento]
        ADD [CreadoEn] [datetime2](0) NOT NULL
            CONSTRAINT [DF_VacacionMovimiento_CreadoEn_Temp] DEFAULT (sysdatetime());
END
GO

IF COL_LENGTH('RH.VacacionMovimiento', 'EmpleadoId') IS NULL
BEGIN
    ALTER TABLE [RH].[VacacionMovimiento]
        ADD [EmpleadoId] [int] NULL;
END
GO

UPDATE VM
SET VM.EmpleadoId = VE.EmpleadoId
FROM [RH].[VacacionMovimiento] VM
INNER JOIN [RH].[VacacionEmpleado] VE
    ON VE.Id = VM.VacacionEmpleadoId
WHERE VM.EmpleadoId IS NULL;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    INNER JOIN sys.tables t ON t.object_id = c.object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = 'RH'
      AND t.name = 'VacacionMovimiento'
      AND c.name = 'EsCierreMensual'
)
AND COL_LENGTH('RH.VacacionMovimiento', 'EsCierreMensual') IS NOT NULL
BEGIN
    ALTER TABLE [RH].[VacacionMovimiento]
        ADD CONSTRAINT [DF_VacacionMovimiento_EsCierreMensual]
            DEFAULT ((0)) FOR [EsCierreMensual];
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    INNER JOIN sys.tables t ON t.object_id = c.object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = 'RH'
      AND t.name = 'VacacionMovimiento'
      AND c.name = 'CreadoEn'
)
AND COL_LENGTH('RH.VacacionMovimiento', 'CreadoEn') IS NOT NULL
BEGIN
    ALTER TABLE [RH].[VacacionMovimiento]
        ADD CONSTRAINT [DF_VacacionMovimiento_CreadoEn]
            DEFAULT (sysdatetime()) FOR [CreadoEn];
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.foreign_keys fk
    INNER JOIN sys.tables t ON t.object_id = fk.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE fk.name = 'FK_VacacionMovimiento_VacacionEmpleado'
      AND s.name = 'RH'
      AND t.name = 'VacacionMovimiento'
)
BEGIN
    ALTER TABLE [RH].[VacacionMovimiento] WITH CHECK
        ADD CONSTRAINT [FK_VacacionMovimiento_VacacionEmpleado]
            FOREIGN KEY([VacacionEmpleadoId]) REFERENCES [RH].[VacacionEmpleado]([Id]);
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.foreign_keys fk
    INNER JOIN sys.tables t ON t.object_id = fk.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE fk.name = 'FK_VacacionMovimiento_Empleado'
      AND s.name = 'RH'
      AND t.name = 'VacacionMovimiento'
)
BEGIN
    ALTER TABLE [RH].[VacacionMovimiento] WITH CHECK
        ADD CONSTRAINT [FK_VacacionMovimiento_Empleado]
            FOREIGN KEY([EmpleadoId]) REFERENCES [RH].[Empleados]([Id]);
END
GO

IF EXISTS
(
    SELECT 1
    FROM sys.check_constraints ck
    INNER JOIN sys.tables t ON t.object_id = ck.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE ck.name = 'CK_VacacionMovimiento_Tipo'
      AND s.name = 'RH'
      AND t.name = 'VacacionMovimiento'
)
BEGIN
    ALTER TABLE [RH].[VacacionMovimiento]
        DROP CONSTRAINT [CK_VacacionMovimiento_Tipo];
END
GO

UPDATE RH.VacacionMovimiento
SET TipoMovimiento =
    CASE UPPER(LTRIM(RTRIM(TipoMovimiento)))
        WHEN 'GANADO' THEN 'GANADO_DIARIO'
        WHEN 'GANADO_MENSUAL' THEN 'GANADO_DIARIO'
        WHEN 'SALDO' THEN 'SALDO_INICIAL'
        WHEN 'INICIAL' THEN 'SALDO_INICIAL'
        WHEN 'SALDO INICIAL' THEN 'SALDO_INICIAL'
        WHEN 'CIERRE' THEN 'AJUSTE_CIERRE'
        WHEN 'AJUSTE' THEN 'AJUSTE_MANUAL'
        WHEN 'TOMADAS' THEN 'TOMADO'
        WHEN 'PAGADAS' THEN 'PAGADO'
        WHEN 'LIQUIDADAS' THEN 'LIQUIDADO'
        ELSE UPPER(LTRIM(RTRIM(TipoMovimiento)))
    END
WHERE TipoMovimiento IS NOT NULL;
GO

IF EXISTS
(
    SELECT 1
    FROM RH.VacacionMovimiento
    WHERE TipoMovimiento NOT IN ('SALDO_INICIAL', 'GANADO_DIARIO', 'AJUSTE_CIERRE', 'TOMADO', 'PAGADO', 'LIQUIDADO', 'AJUSTE_MANUAL')
)
BEGIN
    SELECT DISTINCT TipoMovimiento
    FROM RH.VacacionMovimiento
    WHERE TipoMovimiento NOT IN ('SALDO_INICIAL', 'GANADO_DIARIO', 'AJUSTE_CIERRE', 'TOMADO', 'PAGADO', 'LIQUIDADO', 'AJUSTE_MANUAL');

    THROW 52550, 'Existen tipos de movimiento de vacaciones no validos. Revisa el SELECT anterior y normaliza esos valores antes de recrear el CHECK.', 1;
END
GO

ALTER TABLE [RH].[VacacionMovimiento] WITH CHECK
    ADD CONSTRAINT [CK_VacacionMovimiento_Tipo]
        CHECK ([TipoMovimiento] IN ('SALDO_INICIAL', 'GANADO_DIARIO', 'AJUSTE_CIERRE', 'TOMADO', 'PAGADO', 'LIQUIDADO', 'AJUSTE_MANUAL'));
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = 'IX_VacacionMovimiento_VacacionEmpleado_Fecha'
      AND object_id = OBJECT_ID('RH.VacacionMovimiento')
)
BEGIN
    CREATE INDEX [IX_VacacionMovimiento_VacacionEmpleado_Fecha]
        ON [RH].[VacacionMovimiento]([VacacionEmpleadoId], [FechaMovimiento]);
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = 'IX_VacacionMovimiento_Empleado_Fecha'
      AND object_id = OBJECT_ID('RH.VacacionMovimiento')
)
BEGIN
    CREATE INDEX [IX_VacacionMovimiento_Empleado_Fecha]
        ON [RH].[VacacionMovimiento]([EmpleadoId], [FechaMovimiento])
        INCLUDE ([TipoMovimiento], [Dias], [VacacionEmpleadoId]);
END
GO

/* ==========================================
   2.1 BITACORA DE ACUMULACION DIARIA
   ========================================== */

IF OBJECT_ID('RH.VacacionProcesoDiarioBitacora', 'U') IS NULL
BEGIN
    CREATE TABLE [RH].[VacacionProcesoDiarioBitacora]
    (
        [Id] [int] IDENTITY(1,1) NOT NULL,
        [FechaProceso] [date] NOT NULL,
        [Anio] [int] NOT NULL,
        [Mes] [int] NOT NULL,
        [DiasDelMes] [int] NOT NULL,
        [DiasVacacionesMes] [decimal](10,4) NOT NULL,
        [DiasDiarios] [decimal](10,8) NOT NULL,
        [NumeroEjecucion] [int] NOT NULL,
        [EmpleadosElegibles] [int] NOT NULL,
        [RegistrosVacacionCreados] [int] NOT NULL,
        [MovimientosEliminados] [int] NOT NULL,
        [MovimientosInsertados] [int] NOT NULL,
        [Estado] [varchar](20) NOT NULL,
        [Mensaje] [nvarchar](1000) NULL,
        [EjecutadoPorId] [uniqueidentifier] NULL,
        [EjecutadoEn] [datetime2](0) NOT NULL,
        [FinalizadoEn] [datetime2](0) NULL,
        CONSTRAINT [PK_VacacionProcesoDiarioBitacora] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    INNER JOIN sys.tables t ON t.object_id = c.object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = 'RH'
      AND t.name = 'VacacionProcesoDiarioBitacora'
      AND c.name = 'EjecutadoEn'
)
BEGIN
    ALTER TABLE [RH].[VacacionProcesoDiarioBitacora]
        ADD CONSTRAINT [DF_VacacionProcesoDiarioBitacora_EjecutadoEn]
            DEFAULT (sysdatetime()) FOR [EjecutadoEn];
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.check_constraints ck
    INNER JOIN sys.tables t ON t.object_id = ck.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE ck.name = 'CK_VacacionProcesoDiarioBitacora_Estado'
      AND s.name = 'RH'
      AND t.name = 'VacacionProcesoDiarioBitacora'
)
BEGIN
    ALTER TABLE [RH].[VacacionProcesoDiarioBitacora] WITH CHECK
        ADD CONSTRAINT [CK_VacacionProcesoDiarioBitacora_Estado]
            CHECK ([Estado] IN ('EN_PROCESO', 'COMPLETADO', 'ERROR'));
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = 'IX_VacacionProcesoDiarioBitacora_Fecha'
      AND object_id = OBJECT_ID('RH.VacacionProcesoDiarioBitacora')
)
BEGIN
    CREATE INDEX [IX_VacacionProcesoDiarioBitacora_Fecha]
        ON [RH].[VacacionProcesoDiarioBitacora]([FechaProceso], [NumeroEjecucion]);
END
GO

/* ==========================================
   3. CIERRE MENSUAL
   ========================================== */

IF OBJECT_ID('RH.VacacionCierreMensual', 'U') IS NULL
BEGIN
    CREATE TABLE [RH].[VacacionCierreMensual]
    (
        [Id] [int] IDENTITY(1,1) NOT NULL,
        [VacacionEmpleadoId] [int] NOT NULL,
        [Anio] [int] NOT NULL,
        [Mes] [int] NOT NULL,
        [DiasObjetivoMes] [decimal](10, 4) NOT NULL,
        [DiasGanadosMes] [decimal](10, 4) NOT NULL,
        [DiasAjusteCierre] [decimal](10, 4) NOT NULL,
        [FechaCierre] [date] NOT NULL,
        [CreadoPorId] [uniqueidentifier] NULL,
        [CreadoEn] [datetime2](0) NOT NULL,
        CONSTRAINT [PK_VacacionCierreMensual] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [UQ_VacacionCierreMensual_Unico] UNIQUE ([VacacionEmpleadoId], [Anio], [Mes])
    );
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    INNER JOIN sys.tables t ON t.object_id = c.object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = 'RH'
      AND t.name = 'VacacionCierreMensual'
      AND c.name = 'DiasObjetivoMes'
)
BEGIN
    ALTER TABLE [RH].[VacacionCierreMensual]
        ADD CONSTRAINT [DF_VacacionCierreMensual_DiasObjetivoMes]
            DEFAULT ((0)) FOR [DiasObjetivoMes];
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    INNER JOIN sys.tables t ON t.object_id = c.object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = 'RH'
      AND t.name = 'VacacionCierreMensual'
      AND c.name = 'DiasGanadosMes'
)
BEGIN
    ALTER TABLE [RH].[VacacionCierreMensual]
        ADD CONSTRAINT [DF_VacacionCierreMensual_DiasGanadosMes]
            DEFAULT ((0)) FOR [DiasGanadosMes];
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    INNER JOIN sys.tables t ON t.object_id = c.object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = 'RH'
      AND t.name = 'VacacionCierreMensual'
      AND c.name = 'DiasAjusteCierre'
)
BEGIN
    ALTER TABLE [RH].[VacacionCierreMensual]
        ADD CONSTRAINT [DF_VacacionCierreMensual_DiasAjusteCierre]
            DEFAULT ((0)) FOR [DiasAjusteCierre];
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    INNER JOIN sys.tables t ON t.object_id = c.object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = 'RH'
      AND t.name = 'VacacionCierreMensual'
      AND c.name = 'CreadoEn'
)
BEGIN
    ALTER TABLE [RH].[VacacionCierreMensual]
        ADD CONSTRAINT [DF_VacacionCierreMensual_CreadoEn]
            DEFAULT (sysdatetime()) FOR [CreadoEn];
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.foreign_keys fk
    INNER JOIN sys.tables t ON t.object_id = fk.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE fk.name = 'FK_VacacionCierreMensual_VacacionEmpleado'
      AND s.name = 'RH'
      AND t.name = 'VacacionCierreMensual'
)
BEGIN
    ALTER TABLE [RH].[VacacionCierreMensual] WITH CHECK
        ADD CONSTRAINT [FK_VacacionCierreMensual_VacacionEmpleado]
            FOREIGN KEY([VacacionEmpleadoId]) REFERENCES [RH].[VacacionEmpleado]([Id]);
END
GO

/* ==========================================
   3.1 DIAS FERIADOS NACIONALES
   ========================================== */

IF OBJECT_ID('RH.DiasFeriadosNacionales', 'U') IS NULL
BEGIN
    CREATE TABLE [RH].[DiasFeriadosNacionales]
    (
        [Id] [int] IDENTITY(1,1) NOT NULL,
        [Mes] [tinyint] NOT NULL,
        [Dia] [tinyint] NOT NULL,
        [Nombre] [nvarchar](100) NOT NULL,
        [Activo] [bit] NOT NULL,
        [CreadoEn] [datetime2](0) NOT NULL,
        [ActualizadoEn] [datetime2](0) NULL,
        CONSTRAINT [PK_DiasFeriadosNacionales] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

IF COL_LENGTH('RH.DiasFeriadosNacionales', 'Activo') IS NOT NULL
AND NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    INNER JOIN sys.tables t ON t.object_id = c.object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = 'RH'
      AND t.name = 'DiasFeriadosNacionales'
      AND c.name = 'Activo'
)
BEGIN
    ALTER TABLE [RH].[DiasFeriadosNacionales]
        ADD CONSTRAINT [DF_DiasFeriadosNacionales_Activo]
            DEFAULT ((1)) FOR [Activo];
END
GO

IF COL_LENGTH('RH.DiasFeriadosNacionales', 'CreadoEn') IS NOT NULL
AND NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    INNER JOIN sys.tables t ON t.object_id = c.object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = 'RH'
      AND t.name = 'DiasFeriadosNacionales'
      AND c.name = 'CreadoEn'
)
BEGIN
    ALTER TABLE [RH].[DiasFeriadosNacionales]
        ADD CONSTRAINT [DF_DiasFeriadosNacionales_CreadoEn]
            DEFAULT (sysdatetime()) FOR [CreadoEn];
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.check_constraints ck
    INNER JOIN sys.tables t ON t.object_id = ck.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE ck.name = 'CK_DiasFeriadosNacionales_Mes'
      AND s.name = 'RH'
      AND t.name = 'DiasFeriadosNacionales'
)
BEGIN
    ALTER TABLE [RH].[DiasFeriadosNacionales] WITH CHECK
        ADD CONSTRAINT [CK_DiasFeriadosNacionales_Mes]
            CHECK ([Mes] BETWEEN 1 AND 12);
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.check_constraints ck
    INNER JOIN sys.tables t ON t.object_id = ck.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE ck.name = 'CK_DiasFeriadosNacionales_Dia'
      AND s.name = 'RH'
      AND t.name = 'DiasFeriadosNacionales'
)
BEGIN
    ALTER TABLE [RH].[DiasFeriadosNacionales] WITH CHECK
        ADD CONSTRAINT [CK_DiasFeriadosNacionales_Dia]
            CHECK ([Dia] BETWEEN 1 AND 31);
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = 'UX_DiasFeriadosNacionales_Mes_Dia'
      AND object_id = OBJECT_ID('RH.DiasFeriadosNacionales')
)
BEGIN
    CREATE UNIQUE INDEX [UX_DiasFeriadosNacionales_Mes_Dia]
        ON [RH].[DiasFeriadosNacionales]([Mes], [Dia]);
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM RH.DiasFeriadosNacionales
    WHERE Mes = 9
      AND Dia = 14
)
BEGIN
    INSERT INTO RH.DiasFeriadosNacionales (Mes, Dia, Nombre, Activo)
    VALUES (9, 14, N'Batalla de San Jacinto', 1);
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM RH.DiasFeriadosNacionales
    WHERE Mes = 9
      AND Dia = 15
)
BEGIN
    INSERT INTO RH.DiasFeriadosNacionales (Mes, Dia, Nombre, Activo)
    VALUES (9, 15, N'Independencia de Nicaragua', 1);
END
GO

/* ==========================================
   4. SOLICITUDES DE VACACIONES
   ========================================== */

IF OBJECT_ID('RH.SolicitudVacacion', 'U') IS NULL
BEGIN
    CREATE TABLE [RH].[SolicitudVacacion]
    (
        [Id] [int] IDENTITY(1,1) NOT NULL,
        [EmpleadoId] [int] NOT NULL,
        [FechaSolicitud] [date] NOT NULL,
        [FechaInicio] [date] NOT NULL,
        [FechaFin] [date] NOT NULL,
        [DiasSolicitados] [decimal](10, 4) NOT NULL,
        [EstadoProcesoId] [int] NOT NULL,
        [ObservacionEmpleado] [nvarchar](500) NULL,
        [ObservacionRevision] [nvarchar](500) NULL,
        [FechaResolucion] [datetime2](0) NULL,
        [CreadoPorId] [uniqueidentifier] NULL,
        [AprobadoPorId] [uniqueidentifier] NULL,
        [RechazadoPorId] [uniqueidentifier] NULL,
        [AnuladoPorId] [uniqueidentifier] NULL,
        [CreadoEn] [datetime2](0) NOT NULL,
        [ModificadoEn] [datetime2](0) NULL,
        CONSTRAINT [PK_SolicitudVacacion] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    INNER JOIN sys.tables t ON t.object_id = c.object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = 'RH'
      AND t.name = 'SolicitudVacacion'
      AND c.name = 'FechaSolicitud'
)
BEGIN
    ALTER TABLE [RH].[SolicitudVacacion]
        ADD CONSTRAINT [DF_SolicitudVacacion_FechaSolicitud]
            DEFAULT (CONVERT(date, GETDATE())) FOR [FechaSolicitud];
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    INNER JOIN sys.tables t ON t.object_id = c.object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = 'RH'
      AND t.name = 'SolicitudVacacion'
      AND c.name = 'CreadoEn'
)
BEGIN
    ALTER TABLE [RH].[SolicitudVacacion]
        ADD CONSTRAINT [DF_SolicitudVacacion_CreadoEn]
            DEFAULT (sysdatetime()) FOR [CreadoEn];
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.foreign_keys fk
    INNER JOIN sys.tables t ON t.object_id = fk.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE fk.name = 'FK_SolicitudVacacion_Empleado'
      AND s.name = 'RH'
      AND t.name = 'SolicitudVacacion'
)
BEGIN
    ALTER TABLE [RH].[SolicitudVacacion] WITH CHECK
        ADD CONSTRAINT [FK_SolicitudVacacion_Empleado]
            FOREIGN KEY([EmpleadoId]) REFERENCES [RH].[Empleados]([Id]);
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.foreign_keys fk
    INNER JOIN sys.tables t ON t.object_id = fk.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE fk.name = 'FK_SolicitudVacacion_EstadoProcesoRH'
      AND s.name = 'RH'
      AND t.name = 'SolicitudVacacion'
)
BEGIN
    ALTER TABLE [RH].[SolicitudVacacion] WITH CHECK
        ADD CONSTRAINT [FK_SolicitudVacacion_EstadoProcesoRH]
            FOREIGN KEY([EstadoProcesoId]) REFERENCES [RH].[EstadoProcesoRH]([Id]);
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.check_constraints ck
    INNER JOIN sys.tables t ON t.object_id = ck.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE ck.name = 'CK_SolicitudVacacion_Fechas'
      AND s.name = 'RH'
      AND t.name = 'SolicitudVacacion'
)
BEGIN
    ALTER TABLE [RH].[SolicitudVacacion] WITH CHECK
        ADD CONSTRAINT [CK_SolicitudVacacion_Fechas]
            CHECK ([FechaFin] >= [FechaInicio]);
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = 'IX_SolicitudVacacion_Empleado_Estado'
      AND object_id = OBJECT_ID('RH.SolicitudVacacion')
)
BEGIN
    CREATE INDEX [IX_SolicitudVacacion_Empleado_Estado]
        ON [RH].[SolicitudVacacion]([EmpleadoId], [EstadoProcesoId], [FechaInicio], [FechaFin]);
END
GO

/* ==========================================
   5. CONFIGURACION
   ==========================================
   Esperado en RH.ConfiguracionNomina:
   - DIAS_VACACIONES_MES = 2.5
   ========================================== */
