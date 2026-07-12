/* ============================================================
   08. LIQUIDACION - ESTRUCTURA BASE
   Enfoque DB first para soportar calculo por tipo de salida.
   ============================================================ */

/* ==========================================
   1. CATALOGO DE TIPOS DE SALIDA
   ========================================== */

IF OBJECT_ID('RH.TipoSalida', 'U') IS NULL
BEGIN
    CREATE TABLE [RH].[TipoSalida]
    (
        [Id] [int] IDENTITY(1,1) NOT NULL,
        [Codigo] [varchar](30) NOT NULL,
        [Nombre] [nvarchar](150) NOT NULL,
        [Descripcion] [nvarchar](300) NULL,
        [Orden] [int] NOT NULL,
        [AplicaVacaciones] [bit] NOT NULL,
        [AplicaAguinaldo] [bit] NOT NULL,
        [AplicaIndemnizacion] [bit] NOT NULL,
        [AplicaPreaviso] [bit] NOT NULL,
        [AplicaSalarioPendiente] [bit] NOT NULL,
        [AplicaINSSVacaciones] [bit] NOT NULL,
        [AplicaINSSSalario] [bit] NOT NULL,
        [AplicaIRVacaciones] [bit] NOT NULL,
        [AplicaIRSalario] [bit] NOT NULL,
        [DiasIndemnizacionPorAnio] [decimal](10,2) NOT NULL,
        [TopeMesesIndemnizacion] [decimal](10,2) NULL,
        [Activo] [bit] NOT NULL,
        [CreadoEn] [datetime2](0) NOT NULL,
        CONSTRAINT [PK_TipoSalida] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [UQ_TipoSalida_Codigo] UNIQUE ([Codigo])
    );
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints DC
    INNER JOIN sys.columns C
        ON C.default_object_id = DC.object_id
    INNER JOIN sys.tables T
        ON T.object_id = C.object_id
    INNER JOIN sys.schemas S
        ON S.schema_id = T.schema_id
    WHERE S.name = 'RH'
      AND T.name = 'TipoSalida'
      AND C.name = 'Orden'
)
BEGIN
    ALTER TABLE [RH].[TipoSalida]
        ADD CONSTRAINT [DF_TipoSalida_Orden]
            DEFAULT ((0)) FOR [Orden];
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints DC
    INNER JOIN sys.columns C
        ON C.default_object_id = DC.object_id
    INNER JOIN sys.tables T
        ON T.object_id = C.object_id
    INNER JOIN sys.schemas S
        ON S.schema_id = T.schema_id
    WHERE S.name = 'RH'
      AND T.name = 'TipoSalida'
      AND C.name = 'AplicaVacaciones'
)
BEGIN
    ALTER TABLE [RH].[TipoSalida]
        ADD CONSTRAINT [DF_TipoSalida_AplicaVacaciones]
            DEFAULT ((1)) FOR [AplicaVacaciones];
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints DC
    INNER JOIN sys.columns C
        ON C.default_object_id = DC.object_id
    INNER JOIN sys.tables T
        ON T.object_id = C.object_id
    INNER JOIN sys.schemas S
        ON S.schema_id = T.schema_id
    WHERE S.name = 'RH'
      AND T.name = 'TipoSalida'
      AND C.name = 'AplicaAguinaldo'
)
BEGIN
    ALTER TABLE [RH].[TipoSalida]
        ADD CONSTRAINT [DF_TipoSalida_AplicaAguinaldo]
            DEFAULT ((1)) FOR [AplicaAguinaldo];
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints DC
    INNER JOIN sys.columns C
        ON C.default_object_id = DC.object_id
    INNER JOIN sys.tables T
        ON T.object_id = C.object_id
    INNER JOIN sys.schemas S
        ON S.schema_id = T.schema_id
    WHERE S.name = 'RH'
      AND T.name = 'TipoSalida'
      AND C.name = 'AplicaIndemnizacion'
)
BEGIN
    ALTER TABLE [RH].[TipoSalida]
        ADD CONSTRAINT [DF_TipoSalida_AplicaIndemnizacion]
            DEFAULT ((0)) FOR [AplicaIndemnizacion];
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints DC
    INNER JOIN sys.columns C
        ON C.default_object_id = DC.object_id
    INNER JOIN sys.tables T
        ON T.object_id = C.object_id
    INNER JOIN sys.schemas S
        ON S.schema_id = T.schema_id
    WHERE S.name = 'RH'
      AND T.name = 'TipoSalida'
      AND C.name = 'AplicaPreaviso'
)
BEGIN
    ALTER TABLE [RH].[TipoSalida]
        ADD CONSTRAINT [DF_TipoSalida_AplicaPreaviso]
            DEFAULT ((0)) FOR [AplicaPreaviso];
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints DC
    INNER JOIN sys.columns C
        ON C.default_object_id = DC.object_id
    INNER JOIN sys.tables T
        ON T.object_id = C.object_id
    INNER JOIN sys.schemas S
        ON S.schema_id = T.schema_id
    WHERE S.name = 'RH'
      AND T.name = 'TipoSalida'
      AND C.name = 'AplicaSalarioPendiente'
)
BEGIN
    ALTER TABLE [RH].[TipoSalida]
        ADD CONSTRAINT [DF_TipoSalida_AplicaSalarioPendiente]
            DEFAULT ((1)) FOR [AplicaSalarioPendiente];
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints DC
    INNER JOIN sys.columns C
        ON C.default_object_id = DC.object_id
    INNER JOIN sys.tables T
        ON T.object_id = C.object_id
    INNER JOIN sys.schemas S
        ON S.schema_id = T.schema_id
    WHERE S.name = 'RH'
      AND T.name = 'TipoSalida'
      AND C.name = 'AplicaINSSVacaciones'
)
BEGIN
    ALTER TABLE [RH].[TipoSalida]
        ADD CONSTRAINT [DF_TipoSalida_AplicaINSSVacaciones]
            DEFAULT ((1)) FOR [AplicaINSSVacaciones];
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints DC
    INNER JOIN sys.columns C
        ON C.default_object_id = DC.object_id
    INNER JOIN sys.tables T
        ON T.object_id = C.object_id
    INNER JOIN sys.schemas S
        ON S.schema_id = T.schema_id
    WHERE S.name = 'RH'
      AND T.name = 'TipoSalida'
      AND C.name = 'AplicaINSSSalario'
)
BEGIN
    ALTER TABLE [RH].[TipoSalida]
        ADD CONSTRAINT [DF_TipoSalida_AplicaINSSSalario]
            DEFAULT ((1)) FOR [AplicaINSSSalario];
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints DC
    INNER JOIN sys.columns C
        ON C.default_object_id = DC.object_id
    INNER JOIN sys.tables T
        ON T.object_id = C.object_id
    INNER JOIN sys.schemas S
        ON S.schema_id = T.schema_id
    WHERE S.name = 'RH'
      AND T.name = 'TipoSalida'
      AND C.name = 'AplicaIRVacaciones'
)
BEGIN
    ALTER TABLE [RH].[TipoSalida]
        ADD CONSTRAINT [DF_TipoSalida_AplicaIRVacaciones]
            DEFAULT ((1)) FOR [AplicaIRVacaciones];
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints DC
    INNER JOIN sys.columns C
        ON C.default_object_id = DC.object_id
    INNER JOIN sys.tables T
        ON T.object_id = C.object_id
    INNER JOIN sys.schemas S
        ON S.schema_id = T.schema_id
    WHERE S.name = 'RH'
      AND T.name = 'TipoSalida'
      AND C.name = 'AplicaIRSalario'
)
BEGIN
    ALTER TABLE [RH].[TipoSalida]
        ADD CONSTRAINT [DF_TipoSalida_AplicaIRSalario]
            DEFAULT ((1)) FOR [AplicaIRSalario];
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints DC
    INNER JOIN sys.columns C
        ON C.default_object_id = DC.object_id
    INNER JOIN sys.tables T
        ON T.object_id = C.object_id
    INNER JOIN sys.schemas S
        ON S.schema_id = T.schema_id
    WHERE S.name = 'RH'
      AND T.name = 'TipoSalida'
      AND C.name = 'DiasIndemnizacionPorAnio'
)
BEGIN
    ALTER TABLE [RH].[TipoSalida]
        ADD CONSTRAINT [DF_TipoSalida_DiasIndemnizacionPorAnio]
            DEFAULT ((30)) FOR [DiasIndemnizacionPorAnio];
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints DC
    INNER JOIN sys.columns C
        ON C.default_object_id = DC.object_id
    INNER JOIN sys.tables T
        ON T.object_id = C.object_id
    INNER JOIN sys.schemas S
        ON S.schema_id = T.schema_id
    WHERE S.name = 'RH'
      AND T.name = 'TipoSalida'
      AND C.name = 'Activo'
)
BEGIN
    ALTER TABLE [RH].[TipoSalida]
        ADD CONSTRAINT [DF_TipoSalida_Activo]
            DEFAULT ((1)) FOR [Activo];
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints DC
    INNER JOIN sys.columns C
        ON C.default_object_id = DC.object_id
    INNER JOIN sys.tables T
        ON T.object_id = C.object_id
    INNER JOIN sys.schemas S
        ON S.schema_id = T.schema_id
    WHERE S.name = 'RH'
      AND T.name = 'TipoSalida'
      AND C.name = 'CreadoEn'
)
BEGIN
    ALTER TABLE [RH].[TipoSalida]
        ADD CONSTRAINT [DF_TipoSalida_CreadoEn]
            DEFAULT (sysdatetime()) FOR [CreadoEn];
END
GO

MERGE RH.TipoSalida AS T
USING
(
    SELECT
        'RENUNCIA_15_DIAS' AS Codigo,
        N'Renuncia con 15 dias' AS Nombre,
        N'Renuncia presentada con aviso previo. Se pagan prestaciones acumuladas y salario pendiente laborado.' AS Descripcion,
        1 AS Orden,
        CAST(1 AS bit) AS AplicaVacaciones,
        CAST(1 AS bit) AS AplicaAguinaldo,
        CAST(1 AS bit) AS AplicaIndemnizacion,
        CAST(0 AS bit) AS AplicaPreaviso,
        CAST(1 AS bit) AS AplicaSalarioPendiente,
        CAST(1 AS bit) AS AplicaINSSVacaciones,
        CAST(1 AS bit) AS AplicaINSSSalario,
        CAST(1 AS bit) AS AplicaIRVacaciones,
        CAST(1 AS bit) AS AplicaIRSalario,
        CAST(30.00 AS decimal(10,2)) AS DiasIndemnizacionPorAnio,
        CAST(5.00 AS decimal(10,2)) AS TopeMesesIndemnizacion,
        CAST(1 AS bit) AS Activo
    UNION ALL
    SELECT
        'RENUNCIA_INMEDIATA',
        N'Renuncia inmediata',
        N'Renuncia sin preaviso. Se pagan prestaciones acumuladas y salario pendiente laborado.',
        2,
        1, 1, 0, 0, 1,
        1, 1, 1, 1,
        30.00, 5.00, 1
    UNION ALL
    SELECT
        'DESPIDO',
        N'Despido',
        N'Despido patronal. Se pagan prestaciones acumuladas, indemnizacion y preaviso cuando corresponda.',
        3,
        1, 1, 1, 1, 1,
        1, 1, 1, 1,
        30.00, 5.00, 1
    UNION ALL
    SELECT
        'ART48_CAUSA_JUSTA',
        N'Art. 48 Codigo del Trabajo - Causa Justa (Autorizado por el MITRAB)',
        N'Salida con causa justa autorizada. Se pagan prestaciones acumuladas sin indemnizacion ni preaviso patronal.',
        4,
        1, 1, 0, 0, 1,
        1, 1, 1, 1,
        30.00, 5.00, 1
    UNION ALL
    SELECT
        'FALLECIMIENTO',
        N'Fallecimiento',
        N'Pago de prestaciones acumuladas y salario pendiente a beneficiarios. Revisar soportes y destinatarios fuera del SP.',
        5,
        1, 1, 1, 0, 1,
        1, 1, 1, 1,
        30.00, 5.00, 1
) AS S
ON T.Codigo = S.Codigo
WHEN MATCHED THEN
    UPDATE SET
        T.Nombre = S.Nombre,
        T.Descripcion = S.Descripcion,
        T.Orden = S.Orden,
        T.AplicaVacaciones = S.AplicaVacaciones,
        T.AplicaAguinaldo = S.AplicaAguinaldo,
        T.AplicaIndemnizacion = S.AplicaIndemnizacion,
        T.AplicaPreaviso = S.AplicaPreaviso,
        T.AplicaSalarioPendiente = S.AplicaSalarioPendiente,
        T.AplicaINSSVacaciones = S.AplicaINSSVacaciones,
        T.AplicaINSSSalario = S.AplicaINSSSalario,
        T.AplicaIRVacaciones = S.AplicaIRVacaciones,
        T.AplicaIRSalario = S.AplicaIRSalario,
        T.DiasIndemnizacionPorAnio = S.DiasIndemnizacionPorAnio,
        T.TopeMesesIndemnizacion = S.TopeMesesIndemnizacion,
        T.Activo = S.Activo
WHEN NOT MATCHED BY TARGET THEN
    INSERT
    (
        Codigo,
        Nombre,
        Descripcion,
        Orden,
        AplicaVacaciones,
        AplicaAguinaldo,
        AplicaIndemnizacion,
        AplicaPreaviso,
        AplicaSalarioPendiente,
        AplicaINSSVacaciones,
        AplicaINSSSalario,
        AplicaIRVacaciones,
        AplicaIRSalario,
        DiasIndemnizacionPorAnio,
        TopeMesesIndemnizacion,
        Activo
    )
    VALUES
    (
        S.Codigo,
        S.Nombre,
        S.Descripcion,
        S.Orden,
        S.AplicaVacaciones,
        S.AplicaAguinaldo,
        S.AplicaIndemnizacion,
        S.AplicaPreaviso,
        S.AplicaSalarioPendiente,
        S.AplicaINSSVacaciones,
        S.AplicaINSSSalario,
        S.AplicaIRVacaciones,
        S.AplicaIRSalario,
        S.DiasIndemnizacionPorAnio,
        S.TopeMesesIndemnizacion,
        S.Activo
    )
WHEN NOT MATCHED BY SOURCE THEN
    UPDATE SET
        T.Activo = 0,
        T.Orden = CASE WHEN T.Orden < 900 THEN T.Orden + 900 ELSE T.Orden END;
GO

/* ==========================================
   2. TABLA DE LIQUIDACIONES
   ========================================== */

IF OBJECT_ID('RH.Liquidaciones', 'U') IS NULL
BEGIN
    CREATE TABLE [RH].[Liquidaciones]
    (
        [Id] [int] IDENTITY(1,1) NOT NULL,
        [EmpleadoId] [int] NULL,
        [FechaLiquidacion] [date] NULL,
        [Motivo] [nvarchar](100) NULL,
        [Aguinaldo] [decimal](18, 2) NULL,
        [VacacionesPendientes] [decimal](18, 2) NULL,
        [Indemnizacion] [decimal](18, 2) NULL,
        [TotalPagar] [decimal](18, 2) NULL,
        [FechaIngreso] [date] NULL,
        [FechaSalida] [date] NULL,
        [TipoSalidaId] [int] NULL,
        [SalarioPromedio] [decimal](18, 2) NULL,
        [DiasVacacionesPendientes] [decimal](10, 2) NULL,
        [DiasAguinaldoPendiente] [decimal](10, 2) NULL,
        [Preaviso] [decimal](18, 2) NULL,
        [AntiguedadAnios] [decimal](10, 2) NULL,
        [TotalIngresos] [decimal](18, 2) NULL,
        [TotalDeducciones] [decimal](18, 2) NULL,
        [NetoPagar] [decimal](18, 2) NULL,
        [EstadoProcesoId] [int] NULL,
        [GeneradoPorId] [uniqueidentifier] NULL,
        [GeneradoEn] [datetime2](0) NULL,
        [AprobadoPorId] [uniqueidentifier] NULL,
        [AprobadoEn] [datetime2](0) NULL,
        CONSTRAINT [PK_Liquidaciones] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

IF COL_LENGTH('RH.Liquidaciones', 'DiasPreaviso') IS NULL
BEGIN
    ALTER TABLE RH.Liquidaciones
        ADD DiasPreaviso INT NULL;
END
GO

IF COL_LENGTH('RH.Liquidaciones', 'DiasIndemnizacion') IS NULL
BEGIN
    ALTER TABLE RH.Liquidaciones
        ADD DiasIndemnizacion DECIMAL(10,2) NULL;
END
GO

IF COL_LENGTH('RH.Liquidaciones', 'DiasSalarioPendiente') IS NULL
BEGIN
    ALTER TABLE RH.Liquidaciones
        ADD DiasSalarioPendiente INT NULL;
END
GO

IF COL_LENGTH('RH.Liquidaciones', 'SalarioPendiente') IS NULL
BEGIN
    ALTER TABLE RH.Liquidaciones
        ADD SalarioPendiente DECIMAL(18,2) NULL;
END
GO

IF COL_LENGTH('RH.Liquidaciones', 'ObservacionCalculo') IS NULL
BEGIN
    ALTER TABLE RH.Liquidaciones
        ADD ObservacionCalculo NVARCHAR(500) NULL;
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.foreign_keys FK
    INNER JOIN sys.tables T
        ON T.object_id = FK.parent_object_id
    INNER JOIN sys.schemas S
        ON S.schema_id = T.schema_id
    WHERE FK.name = 'FK_Liq_Empleado'
      AND S.name = 'RH'
      AND T.name = 'Liquidaciones'
)
BEGIN
    ALTER TABLE [RH].[Liquidaciones]  WITH CHECK
        ADD CONSTRAINT [FK_Liq_Empleado]
            FOREIGN KEY([EmpleadoId]) REFERENCES [RH].[Empleados] ([Id]);
END
GO

IF EXISTS
(
    SELECT 1
    FROM sys.foreign_keys FK
    INNER JOIN sys.tables T
        ON T.object_id = FK.parent_object_id
    INNER JOIN sys.schemas S
        ON S.schema_id = T.schema_id
    WHERE FK.name = 'FK_Liq_Empleado'
      AND S.name = 'RH'
      AND T.name = 'Liquidaciones'
)
    ALTER TABLE [RH].[Liquidaciones] CHECK CONSTRAINT [FK_Liq_Empleado];
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.foreign_keys FK
    INNER JOIN sys.tables T
        ON T.object_id = FK.parent_object_id
    INNER JOIN sys.schemas S
        ON S.schema_id = T.schema_id
    WHERE FK.name = 'FK_Liquidaciones_EstadoProcesoRH'
      AND S.name = 'RH'
      AND T.name = 'Liquidaciones'
)
BEGIN
    ALTER TABLE [RH].[Liquidaciones]  WITH CHECK
        ADD CONSTRAINT [FK_Liquidaciones_EstadoProcesoRH]
            FOREIGN KEY([EstadoProcesoId]) REFERENCES [RH].[EstadoProcesoRH] ([Id]);
END
GO

IF EXISTS
(
    SELECT 1
    FROM sys.foreign_keys FK
    INNER JOIN sys.tables T
        ON T.object_id = FK.parent_object_id
    INNER JOIN sys.schemas S
        ON S.schema_id = T.schema_id
    WHERE FK.name = 'FK_Liquidaciones_EstadoProcesoRH'
      AND S.name = 'RH'
      AND T.name = 'Liquidaciones'
)
    ALTER TABLE [RH].[Liquidaciones] CHECK CONSTRAINT [FK_Liquidaciones_EstadoProcesoRH];
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.foreign_keys FK
    INNER JOIN sys.tables T
        ON T.object_id = FK.parent_object_id
    INNER JOIN sys.schemas S
        ON S.schema_id = T.schema_id
    WHERE FK.name = 'FK_Liquidaciones_TipoSalida'
      AND S.name = 'RH'
      AND T.name = 'Liquidaciones'
)
BEGIN
    ALTER TABLE [RH].[Liquidaciones]  WITH CHECK
        ADD CONSTRAINT [FK_Liquidaciones_TipoSalida]
            FOREIGN KEY([TipoSalidaId]) REFERENCES [RH].[TipoSalida] ([Id]);
END
GO

IF EXISTS
(
    SELECT 1
    FROM sys.foreign_keys FK
    INNER JOIN sys.tables T
        ON T.object_id = FK.parent_object_id
    INNER JOIN sys.schemas S
        ON S.schema_id = T.schema_id
    WHERE FK.name = 'FK_Liquidaciones_TipoSalida'
      AND S.name = 'RH'
      AND T.name = 'Liquidaciones'
)
    ALTER TABLE [RH].[Liquidaciones] CHECK CONSTRAINT [FK_Liquidaciones_TipoSalida];
GO

/* ==========================================
   3. TABLA DE DETALLE
   ========================================== */

IF OBJECT_ID('RH.LiquidacionDetalle', 'U') IS NULL
BEGIN
    CREATE TABLE [RH].[LiquidacionDetalle]
    (
        [Id] [int] IDENTITY(1,1) NOT NULL,
        [LiquidacionId] [int] NOT NULL,
        [ConceptoNominaId] [int] NOT NULL,
        [Tipo] [char](1) NOT NULL,
        [Monto] [decimal](18, 2) NOT NULL,
        [Observacion] [nvarchar](500) NULL,
        [CreadoEn] [datetime2](0) NOT NULL,
        CONSTRAINT [PK_LiquidacionDetalle] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints DC
    INNER JOIN sys.columns C
        ON C.default_object_id = DC.object_id
    INNER JOIN sys.tables T
        ON T.object_id = C.object_id
    INNER JOIN sys.schemas S
        ON S.schema_id = T.schema_id
    WHERE S.name = 'RH'
      AND T.name = 'LiquidacionDetalle'
      AND C.name = 'CreadoEn'
)
BEGIN
    ALTER TABLE [RH].[LiquidacionDetalle]
        ADD CONSTRAINT [DF_LiquidacionDetalle_CreadoEn]
            DEFAULT (sysdatetime()) FOR [CreadoEn];
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.foreign_keys FK
    INNER JOIN sys.tables T
        ON T.object_id = FK.parent_object_id
    INNER JOIN sys.schemas S
        ON S.schema_id = T.schema_id
    WHERE FK.name = 'FK_LiquidacionDetalle_Concepto'
      AND S.name = 'RH'
      AND T.name = 'LiquidacionDetalle'
)
BEGIN
    ALTER TABLE [RH].[LiquidacionDetalle]  WITH CHECK
        ADD CONSTRAINT [FK_LiquidacionDetalle_Concepto]
            FOREIGN KEY([ConceptoNominaId]) REFERENCES [RH].[ConceptosNomina] ([Id]);
END
GO

IF EXISTS
(
    SELECT 1
    FROM sys.foreign_keys FK
    INNER JOIN sys.tables T
        ON T.object_id = FK.parent_object_id
    INNER JOIN sys.schemas S
        ON S.schema_id = T.schema_id
    WHERE FK.name = 'FK_LiquidacionDetalle_Concepto'
      AND S.name = 'RH'
      AND T.name = 'LiquidacionDetalle'
)
    ALTER TABLE [RH].[LiquidacionDetalle] CHECK CONSTRAINT [FK_LiquidacionDetalle_Concepto];
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.foreign_keys FK
    INNER JOIN sys.tables T
        ON T.object_id = FK.parent_object_id
    INNER JOIN sys.schemas S
        ON S.schema_id = T.schema_id
    WHERE FK.name = 'FK_LiquidacionDetalle_Liquidacion'
      AND S.name = 'RH'
      AND T.name = 'LiquidacionDetalle'
)
BEGIN
    ALTER TABLE [RH].[LiquidacionDetalle]  WITH CHECK
        ADD CONSTRAINT [FK_LiquidacionDetalle_Liquidacion]
            FOREIGN KEY([LiquidacionId]) REFERENCES [RH].[Liquidaciones] ([Id]);
END
GO

IF EXISTS
(
    SELECT 1
    FROM sys.foreign_keys FK
    INNER JOIN sys.tables T
        ON T.object_id = FK.parent_object_id
    INNER JOIN sys.schemas S
        ON S.schema_id = T.schema_id
    WHERE FK.name = 'FK_LiquidacionDetalle_Liquidacion'
      AND S.name = 'RH'
      AND T.name = 'LiquidacionDetalle'
)
    ALTER TABLE [RH].[LiquidacionDetalle] CHECK CONSTRAINT [FK_LiquidacionDetalle_Liquidacion];
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.check_constraints CK
    INNER JOIN sys.tables T
        ON T.object_id = CK.parent_object_id
    INNER JOIN sys.schemas S
        ON S.schema_id = T.schema_id
    WHERE CK.name = 'CK_LiquidacionDetalle_Tipo'
      AND S.name = 'RH'
      AND T.name = 'LiquidacionDetalle'
)
BEGIN
    ALTER TABLE [RH].[LiquidacionDetalle]  WITH CHECK
        ADD CONSTRAINT [CK_LiquidacionDetalle_Tipo]
            CHECK (([Tipo] = 'D' OR [Tipo] = 'I'));
END
GO

IF EXISTS
(
    SELECT 1
    FROM sys.check_constraints CK
    INNER JOIN sys.tables T
        ON T.object_id = CK.parent_object_id
    INNER JOIN sys.schemas S
        ON S.schema_id = T.schema_id
    WHERE CK.name = 'CK_LiquidacionDetalle_Tipo'
      AND S.name = 'RH'
      AND T.name = 'LiquidacionDetalle'
)
    ALTER TABLE [RH].[LiquidacionDetalle] CHECK CONSTRAINT [CK_LiquidacionDetalle_Tipo];
GO

/* ==========================================
   4. APOYO PARA UI
   ==========================================
   Recomendado: crear en ConceptosNomina el codigo LIQ_PREAVISO
   si quieren mostrar el preaviso tambien como detalle.
   ========================================== */
