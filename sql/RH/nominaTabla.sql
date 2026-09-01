CREATE TABLE [RH].[NominaPeriodos](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[FechaInicio] [date] NULL,
	[FechaFin] [date] NULL,
	[EstadoId] [int] NULL,
	[CreadoEn] [datetime] NULL,
	[CicloSalarialId] [int] NULL,
	[TipoNomina] [varchar](20) NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO

ALTER TABLE [RH].[NominaPeriodos] ADD  DEFAULT (getdate()) FOR [CreadoEn]
GO

ALTER TABLE [RH].[NominaPeriodos]  WITH CHECK ADD  CONSTRAINT [FK_NominaPeriodos_CicloSalarial] FOREIGN KEY([CicloSalarialId])
REFERENCES [RH].[CiclosSalariales] ([Id])
GO

ALTER TABLE [RH].[NominaPeriodos] CHECK CONSTRAINT [FK_NominaPeriodos_CicloSalarial]
GO

IF COL_LENGTH('RH.NominaPeriodos', 'TipoNomina') IS NULL
BEGIN
    ALTER TABLE RH.NominaPeriodos
        ADD TipoNomina VARCHAR(20) NOT NULL
            CONSTRAINT DF_NominaPeriodos_TipoNomina_Temporal DEFAULT ('EMPLEADO');
END
GO

IF OBJECT_ID('DF_NominaPeriodos_TipoNomina_Temporal', 'D') IS NOT NULL
BEGIN
    ALTER TABLE RH.NominaPeriodos DROP CONSTRAINT DF_NominaPeriodos_TipoNomina_Temporal;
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
      AND t.name = 'NominaPeriodos'
      AND c.name = 'TipoNomina'
)
BEGIN
    ALTER TABLE RH.NominaPeriodos
        ADD CONSTRAINT DF_NominaPeriodos_TipoNomina DEFAULT ('EMPLEADO') FOR TipoNomina;
END
GO

IF EXISTS
(
    SELECT 1
    FROM sys.check_constraints ck
    INNER JOIN sys.tables t ON t.object_id = ck.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE ck.name = 'CK_NominaPeriodos_TipoNomina'
      AND s.name = 'RH'
      AND t.name = 'NominaPeriodos'
)
BEGIN
    ALTER TABLE RH.NominaPeriodos DROP CONSTRAINT CK_NominaPeriodos_TipoNomina;
END
GO

UPDATE RH.NominaPeriodos
SET TipoNomina = 'COMISION'
WHERE TipoNomina = 'DEPRECIACION';
GO

ALTER TABLE RH.NominaPeriodos WITH CHECK
    ADD CONSTRAINT CK_NominaPeriodos_TipoNomina
        CHECK (TipoNomina IN ('EMPLEADO','COMISION','PERIODO_PRUEBA'));
GO

CREATE TABLE [RH].[NominaEmpleados](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[NominaPeriodoId] [int] NOT NULL,
	[EmpleadoId] [int] NOT NULL,
	[SalarioBase] [decimal](18, 2) NULL,
	[TotalIngresos] [decimal](18, 2) NULL,
	[TotalDeducciones] [decimal](18, 2) NULL,
	[NetoPagar] [decimal](18, 2) NULL,
	[Bonofijo] [decimal](12, 2) NULL,
	[TotalIngresosBase] [decimal](18, 2) NULL,
	[TotalIngresosBono] [decimal](18, 2) NULL,
	[TotalDeduccionesBase] [decimal](18, 2) NULL,
	[TotalDeduccionesBono] [decimal](18, 2) NULL,
	[NetoBase] [decimal](18, 2) NULL,
	[NetoBono] [decimal](18, 2) NULL,
PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO

ALTER TABLE [RH].[NominaEmpleados] ADD  DEFAULT ((0)) FOR [TotalIngresosBase]
GO

ALTER TABLE [RH].[NominaEmpleados] ADD  DEFAULT ((0)) FOR [TotalIngresosBono]
GO

ALTER TABLE [RH].[NominaEmpleados] ADD  DEFAULT ((0)) FOR [TotalDeduccionesBase]
GO

ALTER TABLE [RH].[NominaEmpleados] ADD  DEFAULT ((0)) FOR [TotalDeduccionesBono]
GO

ALTER TABLE [RH].[NominaEmpleados] ADD  DEFAULT ((0)) FOR [NetoBase]
GO

ALTER TABLE [RH].[NominaEmpleados] ADD  DEFAULT ((0)) FOR [NetoBono]
GO

ALTER TABLE [RH].[NominaEmpleados]  WITH CHECK ADD  CONSTRAINT [FK_NomEmp_Empleado] FOREIGN KEY([EmpleadoId])
REFERENCES [RH].[Empleados] ([Id])
GO

ALTER TABLE [RH].[NominaEmpleados] CHECK CONSTRAINT [FK_NomEmp_Empleado]
GO

/* ============================================================
   COLA DE ENVIO DE COLILLAS POR WHATSAPP
   ============================================================ */

IF OBJECT_ID('RH.ColillaWhatsappQueue', 'U') IS NULL
BEGIN
    CREATE TABLE [RH].[ColillaWhatsappQueue]
    (
        [Id] [int] IDENTITY(1,1) NOT NULL,
        [NominaPeriodoId] [int] NOT NULL,
        [NominaEmpleadoId] [int] NOT NULL,
        [EmpleadoId] [int] NOT NULL,
        [TelefonoDestino] [varchar](25) NOT NULL,
        [CorreoDestino] [nvarchar](255) NULL,
        [CanalEnvio] [varchar](20) NOT NULL,
        [Estado] [varchar](20) NOT NULL,
        [Intentos] [int] NOT NULL,
        [FechaProgramada] [datetime2](0) NOT NULL,
        [ProcesandoEn] [datetime2](0) NULL,
        [EnviadoEn] [datetime2](0) NULL,
        [ErrorMensaje] [nvarchar](1000) NULL,
        [MediaUrl] [nvarchar](1000) NULL,
        [RutaArchivoLocal] [nvarchar](500) NULL,
        [Caption] [nvarchar](250) NULL,
        [FileName] [nvarchar](150) NULL,
        [RespuestaApi] [nvarchar](max) NULL,
        [CreadoPorId] [uniqueidentifier] NULL,
        [CreadoEn] [datetime2](0) NOT NULL,
        [ActualizadoEn] [datetime2](0) NOT NULL,
        CONSTRAINT [PK_ColillaWhatsappQueue] PRIMARY KEY CLUSTERED ([Id] ASC)
    ) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY];
END
GO

IF COL_LENGTH('Parametros.DatosInstitucion', 'MandarColillaInterna') IS NULL
BEGIN
    ALTER TABLE Parametros.DatosInstitucion
        ADD MandarColillaInterna BIT NOT NULL
            CONSTRAINT DF_DatosInstitucion_MandarColillaInterna_Temporal DEFAULT ((1));
END
GO

IF OBJECT_ID('DF_DatosInstitucion_MandarColillaInterna_Temporal', 'D') IS NOT NULL
BEGIN
    ALTER TABLE Parametros.DatosInstitucion DROP CONSTRAINT DF_DatosInstitucion_MandarColillaInterna_Temporal;
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    INNER JOIN sys.tables t ON t.object_id = c.object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = 'Parametros'
      AND t.name = 'DatosInstitucion'
      AND c.name = 'MandarColillaInterna'
)
BEGIN
    ALTER TABLE Parametros.DatosInstitucion
        ADD CONSTRAINT DF_DatosInstitucion_MandarColillaInterna DEFAULT ((1)) FOR MandarColillaInterna;
END
GO

IF COL_LENGTH('RH.ColillaWhatsappQueue', 'CorreoDestino') IS NULL
BEGIN
    ALTER TABLE RH.ColillaWhatsappQueue
        ADD CorreoDestino NVARCHAR(255) NULL;
END
GO

IF COL_LENGTH('RH.ColillaWhatsappQueue', 'CanalEnvio') IS NULL
BEGIN
    ALTER TABLE RH.ColillaWhatsappQueue
        ADD CanalEnvio VARCHAR(20) NOT NULL
            CONSTRAINT DF_ColillaWhatsappQueue_CanalEnvio_Temporal DEFAULT ('WHATSAPP');
END
GO

IF OBJECT_ID('DF_ColillaWhatsappQueue_CanalEnvio_Temporal', 'D') IS NOT NULL
BEGIN
    ALTER TABLE RH.ColillaWhatsappQueue DROP CONSTRAINT DF_ColillaWhatsappQueue_CanalEnvio_Temporal;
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
      AND t.name = 'ColillaWhatsappQueue'
      AND c.name = 'Estado'
)
BEGIN
    ALTER TABLE RH.ColillaWhatsappQueue
        ADD CONSTRAINT DF_ColillaWhatsappQueue_Estado DEFAULT ('PENDIENTE') FOR Estado;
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
      AND t.name = 'ColillaWhatsappQueue'
      AND c.name = 'CanalEnvio'
)
BEGIN
    ALTER TABLE RH.ColillaWhatsappQueue
        ADD CONSTRAINT DF_ColillaWhatsappQueue_CanalEnvio DEFAULT ('WHATSAPP') FOR CanalEnvio;
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.check_constraints ck
    INNER JOIN sys.tables t ON t.object_id = ck.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE ck.name = 'CK_ColillaWhatsappQueue_CanalEnvio'
      AND s.name = 'RH'
      AND t.name = 'ColillaWhatsappQueue'
)
BEGIN
    ALTER TABLE RH.ColillaWhatsappQueue WITH CHECK
        ADD CONSTRAINT CK_ColillaWhatsappQueue_CanalEnvio
            CHECK (CanalEnvio IN ('WHATSAPP','EMAIL'));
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
      AND t.name = 'ColillaWhatsappQueue'
      AND c.name = 'Intentos'
)
BEGIN
    ALTER TABLE RH.ColillaWhatsappQueue
        ADD CONSTRAINT DF_ColillaWhatsappQueue_Intentos DEFAULT ((0)) FOR Intentos;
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
      AND t.name = 'ColillaWhatsappQueue'
      AND c.name = 'FechaProgramada'
)
BEGIN
    ALTER TABLE RH.ColillaWhatsappQueue
        ADD CONSTRAINT DF_ColillaWhatsappQueue_FechaProgramada DEFAULT (SYSDATETIME()) FOR FechaProgramada;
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
      AND t.name = 'ColillaWhatsappQueue'
      AND c.name = 'CreadoEn'
)
BEGIN
    ALTER TABLE RH.ColillaWhatsappQueue
        ADD CONSTRAINT DF_ColillaWhatsappQueue_CreadoEn DEFAULT (SYSDATETIME()) FOR CreadoEn;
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
      AND t.name = 'ColillaWhatsappQueue'
      AND c.name = 'ActualizadoEn'
)
BEGIN
    ALTER TABLE RH.ColillaWhatsappQueue
        ADD CONSTRAINT DF_ColillaWhatsappQueue_ActualizadoEn DEFAULT (SYSDATETIME()) FOR ActualizadoEn;
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.foreign_keys fk
    INNER JOIN sys.tables t ON t.object_id = fk.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE fk.name = 'FK_ColillaWhatsappQueue_NominaPeriodo'
      AND s.name = 'RH'
      AND t.name = 'ColillaWhatsappQueue'
)
BEGIN
    ALTER TABLE RH.ColillaWhatsappQueue WITH CHECK
        ADD CONSTRAINT FK_ColillaWhatsappQueue_NominaPeriodo
            FOREIGN KEY(NominaPeriodoId) REFERENCES RH.NominaPeriodos(Id);
END
GO

IF EXISTS
(
    SELECT 1
    FROM sys.foreign_keys fk
    INNER JOIN sys.tables t ON t.object_id = fk.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE fk.name = 'FK_ColillaWhatsappQueue_NominaEmpleado'
      AND s.name = 'RH'
      AND t.name = 'ColillaWhatsappQueue'
      AND fk.delete_referential_action <> 1
)
BEGIN
    ALTER TABLE RH.ColillaWhatsappQueue
        DROP CONSTRAINT FK_ColillaWhatsappQueue_NominaEmpleado;
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.foreign_keys fk
    INNER JOIN sys.tables t ON t.object_id = fk.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE fk.name = 'FK_ColillaWhatsappQueue_NominaEmpleado'
      AND s.name = 'RH'
      AND t.name = 'ColillaWhatsappQueue'
)
BEGIN
    ALTER TABLE RH.ColillaWhatsappQueue WITH CHECK
        ADD CONSTRAINT FK_ColillaWhatsappQueue_NominaEmpleado
            FOREIGN KEY(NominaEmpleadoId) REFERENCES RH.NominaEmpleados(Id)
            ON DELETE CASCADE;
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.foreign_keys fk
    INNER JOIN sys.tables t ON t.object_id = fk.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE fk.name = 'FK_ColillaWhatsappQueue_Empleado'
      AND s.name = 'RH'
      AND t.name = 'ColillaWhatsappQueue'
)
BEGIN
    ALTER TABLE RH.ColillaWhatsappQueue WITH CHECK
        ADD CONSTRAINT FK_ColillaWhatsappQueue_Empleado
            FOREIGN KEY(EmpleadoId) REFERENCES RH.Empleados(Id);
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.check_constraints ck
    INNER JOIN sys.tables t ON t.object_id = ck.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE ck.name = 'CK_ColillaWhatsappQueue_Estado'
      AND s.name = 'RH'
      AND t.name = 'ColillaWhatsappQueue'
)
BEGIN
    ALTER TABLE RH.ColillaWhatsappQueue WITH CHECK
        ADD CONSTRAINT CK_ColillaWhatsappQueue_Estado
            CHECK (Estado IN ('PENDIENTE','PROCESANDO','ENVIADO','ERROR','ANULADO'));
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.check_constraints ck
    INNER JOIN sys.tables t ON t.object_id = ck.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE ck.name = 'CK_ColillaWhatsappQueue_Intentos'
      AND s.name = 'RH'
      AND t.name = 'ColillaWhatsappQueue'
)
BEGIN
    ALTER TABLE RH.ColillaWhatsappQueue WITH CHECK
        ADD CONSTRAINT CK_ColillaWhatsappQueue_Intentos
            CHECK (Intentos >= 0);
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = 'IX_ColillaWhatsappQueue_Estado_FechaProgramada'
      AND object_id = OBJECT_ID('RH.ColillaWhatsappQueue')
)
BEGIN
    CREATE INDEX IX_ColillaWhatsappQueue_Estado_FechaProgramada
        ON RH.ColillaWhatsappQueue(Estado, FechaProgramada, Id);
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = 'IX_ColillaWhatsappQueue_NominaPeriodo'
      AND object_id = OBJECT_ID('RH.ColillaWhatsappQueue')
)
BEGIN
    CREATE INDEX IX_ColillaWhatsappQueue_NominaPeriodo
        ON RH.ColillaWhatsappQueue(NominaPeriodoId, NominaEmpleadoId);
END
GO

