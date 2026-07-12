/* ============================================================
   09. DEDUCCIONES / PRESTAMOS - ESTRUCTURA BASE
   Script idempotente para tablas, defaults, FKs, CHECKs e indices.
   ============================================================ */

/* ==========================================
   1. DEDUCCIONES
   ========================================== */

IF OBJECT_ID('RH.Deducciones', 'U') IS NULL
BEGIN
    CREATE TABLE [RH].[Deducciones]
    (
        [Id] [int] IDENTITY(1,1) NOT NULL,
        [EmpleadoId] [int] NOT NULL,
        [Fecha] [date] NOT NULL,
        [Monto] [decimal](18, 2) NULL,
        [Concepto] [nvarchar](200) NULL,
        [AfectaIR] [bit] NULL,
        [Aprobado] [bit] NULL,
        [TipoAplicacion] [varchar](20) NOT NULL,
        [MontoAplicadoBase] [decimal](18, 2) NULL,
        [MontoAplicadoBono] [decimal](18, 2) NULL,
        [TipoDeduccion] [varchar](20) NOT NULL,
        [FechaInicio] [date] NULL,
        [FechaFin] [date] NULL,
        [Porcentaje] [decimal](10, 4) NULL,
        [Referencia] [nvarchar](100) NULL,
        [Observacion] [nvarchar](500) NULL,
        [Activa] [bit] NOT NULL,
        CONSTRAINT [PK_Deducciones] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

IF COL_LENGTH('RH.Deducciones', 'EmpleadoId') IS NULL
BEGIN
    ALTER TABLE RH.Deducciones ADD EmpleadoId INT NOT NULL;
END
GO

IF COL_LENGTH('RH.Deducciones', 'Fecha') IS NULL
BEGIN
    ALTER TABLE RH.Deducciones ADD Fecha DATE NOT NULL;
END
GO

IF COL_LENGTH('RH.Deducciones', 'Monto') IS NULL
BEGIN
    ALTER TABLE RH.Deducciones ADD Monto DECIMAL(18,2) NULL;
END
GO

IF COL_LENGTH('RH.Deducciones', 'Concepto') IS NULL
BEGIN
    ALTER TABLE RH.Deducciones ADD Concepto NVARCHAR(200) NULL;
END
GO

IF COL_LENGTH('RH.Deducciones', 'AfectaIR') IS NULL
BEGIN
    ALTER TABLE RH.Deducciones ADD AfectaIR BIT NULL;
END
GO

IF COL_LENGTH('RH.Deducciones', 'Aprobado') IS NULL
BEGIN
    ALTER TABLE RH.Deducciones ADD Aprobado BIT NULL;
END
GO

IF COL_LENGTH('RH.Deducciones', 'TipoAplicacion') IS NULL
BEGIN
    ALTER TABLE RH.Deducciones ADD TipoAplicacion VARCHAR(20) NOT NULL
        CONSTRAINT DF_Deducciones_TipoAplicacion_Temporal DEFAULT ('BASE');
END
GO

IF OBJECT_ID('DF_Deducciones_TipoAplicacion_Temporal', 'D') IS NOT NULL
BEGIN
    ALTER TABLE RH.Deducciones DROP CONSTRAINT DF_Deducciones_TipoAplicacion_Temporal;
END
GO

IF COL_LENGTH('RH.Deducciones', 'MontoAplicadoBase') IS NULL
BEGIN
    ALTER TABLE RH.Deducciones ADD MontoAplicadoBase DECIMAL(18,2) NULL;
END
GO

IF COL_LENGTH('RH.Deducciones', 'MontoAplicadoBono') IS NULL
BEGIN
    ALTER TABLE RH.Deducciones ADD MontoAplicadoBono DECIMAL(18,2) NULL;
END
GO

IF COL_LENGTH('RH.Deducciones', 'TipoDeduccion') IS NULL
BEGIN
    ALTER TABLE RH.Deducciones ADD TipoDeduccion VARCHAR(20) NOT NULL
        CONSTRAINT DF_Deducciones_TipoDeduccion_Temporal DEFAULT ('UNICA');
END
GO

IF OBJECT_ID('DF_Deducciones_TipoDeduccion_Temporal', 'D') IS NOT NULL
BEGIN
    ALTER TABLE RH.Deducciones DROP CONSTRAINT DF_Deducciones_TipoDeduccion_Temporal;
END
GO

IF COL_LENGTH('RH.Deducciones', 'FechaInicio') IS NULL
BEGIN
    ALTER TABLE RH.Deducciones ADD FechaInicio DATE NULL;
END
GO

IF COL_LENGTH('RH.Deducciones', 'FechaFin') IS NULL
BEGIN
    ALTER TABLE RH.Deducciones ADD FechaFin DATE NULL;
END
GO

IF COL_LENGTH('RH.Deducciones', 'Porcentaje') IS NULL
BEGIN
    ALTER TABLE RH.Deducciones ADD Porcentaje DECIMAL(10,4) NULL;
END
GO

IF COL_LENGTH('RH.Deducciones', 'Referencia') IS NULL
BEGIN
    ALTER TABLE RH.Deducciones ADD Referencia NVARCHAR(100) NULL;
END
GO

IF COL_LENGTH('RH.Deducciones', 'Observacion') IS NULL
BEGIN
    ALTER TABLE RH.Deducciones ADD Observacion NVARCHAR(500) NULL;
END
GO

IF COL_LENGTH('RH.Deducciones', 'Activa') IS NULL
BEGIN
    ALTER TABLE RH.Deducciones ADD Activa BIT NOT NULL
        CONSTRAINT DF_Deducciones_Activa_Temporal DEFAULT ((1));
END
GO

IF COL_LENGTH('RH.Deducciones', 'EstadoProcesoId') IS NULL
BEGIN
    ALTER TABLE RH.Deducciones ADD EstadoProcesoId INT NULL;
END
GO

IF COL_LENGTH('RH.Deducciones', 'CreadoPorId') IS NULL
BEGIN
    ALTER TABLE RH.Deducciones ADD CreadoPorId UNIQUEIDENTIFIER NULL;
END
GO

IF COL_LENGTH('RH.Deducciones', 'CreadoEn') IS NULL
BEGIN
    ALTER TABLE RH.Deducciones ADD CreadoEn DATETIME2(0) NULL
        CONSTRAINT DF_Deducciones_CreadoEn_Temporal DEFAULT (SYSDATETIME());
END
GO

IF OBJECT_ID('DF_Deducciones_CreadoEn_Temporal', 'D') IS NOT NULL
BEGIN
    ALTER TABLE RH.Deducciones DROP CONSTRAINT DF_Deducciones_CreadoEn_Temporal;
END
GO

IF COL_LENGTH('RH.Deducciones', 'RevisadoPorId') IS NULL
BEGIN
    ALTER TABLE RH.Deducciones ADD RevisadoPorId UNIQUEIDENTIFIER NULL;
END
GO

IF COL_LENGTH('RH.Deducciones', 'RevisadoEn') IS NULL
BEGIN
    ALTER TABLE RH.Deducciones ADD RevisadoEn DATETIME2(0) NULL;
END
GO

IF COL_LENGTH('RH.Deducciones', 'ObservacionRevision') IS NULL
BEGIN
    ALTER TABLE RH.Deducciones ADD ObservacionRevision NVARCHAR(500) NULL;
END
GO

IF OBJECT_ID('DF_Deducciones_Activa_Temporal', 'D') IS NOT NULL
BEGIN
    ALTER TABLE RH.Deducciones DROP CONSTRAINT DF_Deducciones_Activa_Temporal;
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    INNER JOIN sys.tables t ON t.object_id = c.object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = 'RH' AND t.name = 'Deducciones' AND c.name = 'AfectaIR'
)
BEGIN
    ALTER TABLE RH.Deducciones ADD CONSTRAINT DF_Deducciones_AfectaIR DEFAULT ((0)) FOR AfectaIR;
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    INNER JOIN sys.tables t ON t.object_id = c.object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = 'RH' AND t.name = 'Deducciones' AND c.name = 'CreadoEn'
)
BEGIN
    ALTER TABLE RH.Deducciones ADD CONSTRAINT DF_Deducciones_CreadoEn DEFAULT (SYSDATETIME()) FOR CreadoEn;
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.foreign_keys fk
    INNER JOIN sys.tables t ON t.object_id = fk.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE fk.name = 'FK_Deducciones_EstadoProcesoRH'
      AND s.name = 'RH'
      AND t.name = 'Deducciones'
)
BEGIN
    ALTER TABLE RH.Deducciones WITH CHECK
        ADD CONSTRAINT FK_Deducciones_EstadoProcesoRH
            FOREIGN KEY(EstadoProcesoId) REFERENCES RH.EstadoProcesoRH(Id);
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    INNER JOIN sys.tables t ON t.object_id = c.object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = 'RH' AND t.name = 'Deducciones' AND c.name = 'Aprobado'
)
BEGIN
    ALTER TABLE RH.Deducciones ADD CONSTRAINT DF_Deducciones_Aprobado DEFAULT ((0)) FOR Aprobado;
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    INNER JOIN sys.tables t ON t.object_id = c.object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = 'RH' AND t.name = 'Deducciones' AND c.name = 'TipoAplicacion'
)
BEGIN
    ALTER TABLE RH.Deducciones ADD CONSTRAINT DF_Deducciones_TipoAplicacion DEFAULT ('BASE') FOR TipoAplicacion;
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    INNER JOIN sys.tables t ON t.object_id = c.object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = 'RH' AND t.name = 'Deducciones' AND c.name = 'MontoAplicadoBase'
)
BEGIN
    ALTER TABLE RH.Deducciones ADD CONSTRAINT DF_Deducciones_MontoAplicadoBase DEFAULT ((0)) FOR MontoAplicadoBase;
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    INNER JOIN sys.tables t ON t.object_id = c.object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = 'RH' AND t.name = 'Deducciones' AND c.name = 'MontoAplicadoBono'
)
BEGIN
    ALTER TABLE RH.Deducciones ADD CONSTRAINT DF_Deducciones_MontoAplicadoBono DEFAULT ((0)) FOR MontoAplicadoBono;
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    INNER JOIN sys.tables t ON t.object_id = c.object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = 'RH' AND t.name = 'Deducciones' AND c.name = 'TipoDeduccion'
)
BEGIN
    ALTER TABLE RH.Deducciones ADD CONSTRAINT DF_Deducciones_TipoDeduccion DEFAULT ('UNICA') FOR TipoDeduccion;
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    INNER JOIN sys.tables t ON t.object_id = c.object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = 'RH' AND t.name = 'Deducciones' AND c.name = 'Activa'
)
BEGIN
    ALTER TABLE RH.Deducciones ADD CONSTRAINT DF_Deducciones_Activa DEFAULT ((1)) FOR Activa;
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.foreign_keys fk
    INNER JOIN sys.tables t ON t.object_id = fk.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE fk.name = 'FK_Ded_Empleado'
      AND s.name = 'RH'
      AND t.name = 'Deducciones'
)
BEGIN
    ALTER TABLE RH.Deducciones WITH CHECK
        ADD CONSTRAINT FK_Ded_Empleado FOREIGN KEY(EmpleadoId) REFERENCES RH.Empleados(Id);
END
GO

/* ==========================================
   2. PRESTAMOS EMPLEADOS
   ========================================== */

IF OBJECT_ID('RH.PrestamosEmpleados', 'U') IS NULL
BEGIN
    CREATE TABLE [RH].[PrestamosEmpleados]
    (
        [Id] [int] IDENTITY(1,1) NOT NULL,
        [EmpleadoId] [int] NOT NULL,
        [Fecha] [date] NOT NULL,
        [Monto] [decimal](18, 2) NOT NULL,
        [Cuotas] [int] NOT NULL,
        [CuotaMonto] [decimal](18, 2) NOT NULL,
        [Saldo] [decimal](18, 2) NOT NULL,
        [EstadoProcesoId] [int] NOT NULL,
        [Observacion] [nvarchar](500) NULL,
        [CreadoPorId] [uniqueidentifier] NULL,
        [CreadoEn] [datetime2](0) NOT NULL,
        [TipoAplicacion] [varchar](20) NOT NULL,
        [Frecuencia] [varchar](20) NOT NULL,
        CONSTRAINT [PK_PrestamosEmpleados] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

IF COL_LENGTH('RH.PrestamosEmpleados', 'EmpleadoId') IS NULL
BEGIN
    ALTER TABLE RH.PrestamosEmpleados ADD EmpleadoId INT NOT NULL;
END
GO

IF COL_LENGTH('RH.PrestamosEmpleados', 'Fecha') IS NULL
BEGIN
    ALTER TABLE RH.PrestamosEmpleados ADD Fecha DATE NOT NULL;
END
GO

IF COL_LENGTH('RH.PrestamosEmpleados', 'Monto') IS NULL
BEGIN
    ALTER TABLE RH.PrestamosEmpleados ADD Monto DECIMAL(18,2) NOT NULL
        CONSTRAINT DF_PrestamosEmpleados_Monto_Temporal DEFAULT ((0));
END
GO

IF OBJECT_ID('DF_PrestamosEmpleados_Monto_Temporal', 'D') IS NOT NULL
BEGIN
    ALTER TABLE RH.PrestamosEmpleados DROP CONSTRAINT DF_PrestamosEmpleados_Monto_Temporal;
END
GO

IF COL_LENGTH('RH.PrestamosEmpleados', 'Cuotas') IS NULL
BEGIN
    ALTER TABLE RH.PrestamosEmpleados ADD Cuotas INT NOT NULL
        CONSTRAINT DF_PrestamosEmpleados_Cuotas_Temporal DEFAULT ((1));
END
GO

IF OBJECT_ID('DF_PrestamosEmpleados_Cuotas_Temporal', 'D') IS NOT NULL
BEGIN
    ALTER TABLE RH.PrestamosEmpleados DROP CONSTRAINT DF_PrestamosEmpleados_Cuotas_Temporal;
END
GO

IF COL_LENGTH('RH.PrestamosEmpleados', 'CuotaMonto') IS NULL
BEGIN
    ALTER TABLE RH.PrestamosEmpleados ADD CuotaMonto DECIMAL(18,2) NOT NULL
        CONSTRAINT DF_PrestamosEmpleados_CuotaMonto_Temporal DEFAULT ((0));
END
GO

IF OBJECT_ID('DF_PrestamosEmpleados_CuotaMonto_Temporal', 'D') IS NOT NULL
BEGIN
    ALTER TABLE RH.PrestamosEmpleados DROP CONSTRAINT DF_PrestamosEmpleados_CuotaMonto_Temporal;
END
GO

IF COL_LENGTH('RH.PrestamosEmpleados', 'Saldo') IS NULL
BEGIN
    ALTER TABLE RH.PrestamosEmpleados ADD Saldo DECIMAL(18,2) NOT NULL
        CONSTRAINT DF_PrestamosEmpleados_Saldo_Temporal DEFAULT ((0));
END
GO

IF OBJECT_ID('DF_PrestamosEmpleados_Saldo_Temporal', 'D') IS NOT NULL
BEGIN
    ALTER TABLE RH.PrestamosEmpleados DROP CONSTRAINT DF_PrestamosEmpleados_Saldo_Temporal;
END
GO

IF COL_LENGTH('RH.PrestamosEmpleados', 'EstadoProcesoId') IS NULL
BEGIN
    ALTER TABLE RH.PrestamosEmpleados ADD EstadoProcesoId INT NOT NULL
        CONSTRAINT DF_PrestamosEmpleados_Estado_Temporal DEFAULT ((1));
END
GO

IF OBJECT_ID('DF_PrestamosEmpleados_Estado_Temporal', 'D') IS NOT NULL
BEGIN
    ALTER TABLE RH.PrestamosEmpleados DROP CONSTRAINT DF_PrestamosEmpleados_Estado_Temporal;
END
GO

IF COL_LENGTH('RH.PrestamosEmpleados', 'Observacion') IS NULL
BEGIN
    ALTER TABLE RH.PrestamosEmpleados ADD Observacion NVARCHAR(500) NULL;
END
GO

IF COL_LENGTH('RH.PrestamosEmpleados', 'CreadoPorId') IS NULL
BEGIN
    ALTER TABLE RH.PrestamosEmpleados ADD CreadoPorId UNIQUEIDENTIFIER NULL;
END
GO

IF COL_LENGTH('RH.PrestamosEmpleados', 'CreadoEn') IS NULL
BEGIN
    ALTER TABLE RH.PrestamosEmpleados ADD CreadoEn DATETIME2(0) NOT NULL
        CONSTRAINT DF_PrestamosEmpleados_CreadoEn_Temporal DEFAULT (sysdatetime());
END
GO

IF OBJECT_ID('DF_PrestamosEmpleados_CreadoEn_Temporal', 'D') IS NOT NULL
BEGIN
    ALTER TABLE RH.PrestamosEmpleados DROP CONSTRAINT DF_PrestamosEmpleados_CreadoEn_Temporal;
END
GO

IF COL_LENGTH('RH.PrestamosEmpleados', 'TipoAplicacion') IS NULL
BEGIN
    ALTER TABLE RH.PrestamosEmpleados ADD TipoAplicacion VARCHAR(20) NOT NULL
        CONSTRAINT DF_PrestamosEmpleados_TipoAplicacion_Temporal DEFAULT ('BASE');
END
GO

IF OBJECT_ID('DF_PrestamosEmpleados_TipoAplicacion_Temporal', 'D') IS NOT NULL
BEGIN
    ALTER TABLE RH.PrestamosEmpleados DROP CONSTRAINT DF_PrestamosEmpleados_TipoAplicacion_Temporal;
END
GO

IF COL_LENGTH('RH.PrestamosEmpleados', 'Frecuencia') IS NULL
BEGIN
    ALTER TABLE RH.PrestamosEmpleados
        ADD Frecuencia VARCHAR(20) NOT NULL
            CONSTRAINT DF_PrestamosEmpleados_Frecuencia_Temporal DEFAULT ('QUINCENAL');
END
GO

IF OBJECT_ID('DF_PrestamosEmpleados_Frecuencia_Temporal', 'D') IS NOT NULL
BEGIN
    ALTER TABLE RH.PrestamosEmpleados DROP CONSTRAINT DF_PrestamosEmpleados_Frecuencia_Temporal;
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    INNER JOIN sys.tables t ON t.object_id = c.object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = 'RH' AND t.name = 'PrestamosEmpleados' AND c.name = 'EstadoProcesoId'
)
BEGIN
    ALTER TABLE RH.PrestamosEmpleados ADD CONSTRAINT DF_PrestamosEmpleados_Estado DEFAULT ((1)) FOR EstadoProcesoId;
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    INNER JOIN sys.tables t ON t.object_id = c.object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = 'RH' AND t.name = 'PrestamosEmpleados' AND c.name = 'CreadoEn'
)
BEGIN
    ALTER TABLE RH.PrestamosEmpleados ADD CONSTRAINT DF_PrestamosEmpleados_CreadoEn DEFAULT (sysdatetime()) FOR CreadoEn;
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    INNER JOIN sys.tables t ON t.object_id = c.object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = 'RH' AND t.name = 'PrestamosEmpleados' AND c.name = 'TipoAplicacion'
)
BEGIN
    ALTER TABLE RH.PrestamosEmpleados ADD CONSTRAINT DF_PrestamosEmpleados_TipoAplicacion DEFAULT ('BASE') FOR TipoAplicacion;
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    INNER JOIN sys.tables t ON t.object_id = c.object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = 'RH' AND t.name = 'PrestamosEmpleados' AND c.name = 'Frecuencia'
)
BEGIN
    ALTER TABLE RH.PrestamosEmpleados ADD CONSTRAINT DF_PrestamosEmpleados_Frecuencia DEFAULT ('QUINCENAL') FOR Frecuencia;
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.foreign_keys fk
    INNER JOIN sys.tables t ON t.object_id = fk.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE fk.name = 'FK_PrestamosEmpleados_Empleado'
      AND s.name = 'RH'
      AND t.name = 'PrestamosEmpleados'
)
BEGIN
    ALTER TABLE RH.PrestamosEmpleados WITH CHECK
        ADD CONSTRAINT FK_PrestamosEmpleados_Empleado FOREIGN KEY(EmpleadoId) REFERENCES RH.Empleados(Id);
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.foreign_keys fk
    INNER JOIN sys.tables t ON t.object_id = fk.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE fk.name = 'FK_PrestamosEmpleados_EstadoProcesoRH'
      AND s.name = 'RH'
      AND t.name = 'PrestamosEmpleados'
)
BEGIN
    ALTER TABLE RH.PrestamosEmpleados WITH CHECK
        ADD CONSTRAINT FK_PrestamosEmpleados_EstadoProcesoRH FOREIGN KEY(EstadoProcesoId) REFERENCES RH.EstadoProcesoRH(Id);
END
GO

/* ==========================================
   3. PRESTAMOS DETALLE
   ========================================== */

IF OBJECT_ID('RH.PrestamosDetalle', 'U') IS NULL
BEGIN
    CREATE TABLE [RH].[PrestamosDetalle]
    (
        [Id] [int] IDENTITY(1,1) NOT NULL,
        [PrestamoEmpleadoId] [int] NOT NULL,
        [NumeroCuota] [int] NOT NULL,
        [FechaVencimiento] [date] NOT NULL,
        [Monto] [decimal](18, 2) NOT NULL,
        [MontoPagado] [decimal](18, 2) NOT NULL,
        [Pagado] [bit] NOT NULL,
        [FechaPago] [date] NULL,
        [NominaEmpleadoId] [int] NULL,
        [CreadoEn] [datetime2](0) NOT NULL,
        CONSTRAINT [PK_PrestamosDetalle] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

IF COL_LENGTH('RH.PrestamosDetalle', 'PrestamoEmpleadoId') IS NULL
BEGIN
    ALTER TABLE RH.PrestamosDetalle ADD PrestamoEmpleadoId INT NOT NULL;
END
GO

IF COL_LENGTH('RH.PrestamosDetalle', 'NumeroCuota') IS NULL
BEGIN
    ALTER TABLE RH.PrestamosDetalle ADD NumeroCuota INT NOT NULL;
END
GO

IF COL_LENGTH('RH.PrestamosDetalle', 'FechaVencimiento') IS NULL
BEGIN
    ALTER TABLE RH.PrestamosDetalle ADD FechaVencimiento DATE NOT NULL;
END
GO

IF COL_LENGTH('RH.PrestamosDetalle', 'Monto') IS NULL
BEGIN
    ALTER TABLE RH.PrestamosDetalle ADD Monto DECIMAL(18,2) NOT NULL
        CONSTRAINT DF_PrestamosDetalle_Monto_Temporal DEFAULT ((0));
END
GO

IF OBJECT_ID('DF_PrestamosDetalle_Monto_Temporal', 'D') IS NOT NULL
BEGIN
    ALTER TABLE RH.PrestamosDetalle DROP CONSTRAINT DF_PrestamosDetalle_Monto_Temporal;
END
GO

IF COL_LENGTH('RH.PrestamosDetalle', 'MontoPagado') IS NULL
BEGIN
    ALTER TABLE RH.PrestamosDetalle ADD MontoPagado DECIMAL(18,2) NOT NULL
        CONSTRAINT DF_PrestamosDetalle_MontoPagado_Temporal DEFAULT ((0));
END
GO

IF OBJECT_ID('DF_PrestamosDetalle_MontoPagado_Temporal', 'D') IS NOT NULL
BEGIN
    ALTER TABLE RH.PrestamosDetalle DROP CONSTRAINT DF_PrestamosDetalle_MontoPagado_Temporal;
END
GO

IF COL_LENGTH('RH.PrestamosDetalle', 'Pagado') IS NULL
BEGIN
    ALTER TABLE RH.PrestamosDetalle ADD Pagado BIT NOT NULL
        CONSTRAINT DF_PrestamosDetalle_Pagado_Temporal DEFAULT ((0));
END
GO

IF OBJECT_ID('DF_PrestamosDetalle_Pagado_Temporal', 'D') IS NOT NULL
BEGIN
    ALTER TABLE RH.PrestamosDetalle DROP CONSTRAINT DF_PrestamosDetalle_Pagado_Temporal;
END
GO

IF COL_LENGTH('RH.PrestamosDetalle', 'FechaPago') IS NULL
BEGIN
    ALTER TABLE RH.PrestamosDetalle ADD FechaPago DATE NULL;
END
GO

IF COL_LENGTH('RH.PrestamosDetalle', 'NominaEmpleadoId') IS NULL
BEGIN
    ALTER TABLE RH.PrestamosDetalle ADD NominaEmpleadoId INT NULL;
END
GO

IF COL_LENGTH('RH.PrestamosDetalle', 'CreadoEn') IS NULL
BEGIN
    ALTER TABLE RH.PrestamosDetalle ADD CreadoEn DATETIME2(0) NOT NULL
        CONSTRAINT DF_PrestamosDetalle_CreadoEn_Temporal DEFAULT (sysdatetime());
END
GO

IF OBJECT_ID('DF_PrestamosDetalle_CreadoEn_Temporal', 'D') IS NOT NULL
BEGIN
    ALTER TABLE RH.PrestamosDetalle DROP CONSTRAINT DF_PrestamosDetalle_CreadoEn_Temporal;
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    INNER JOIN sys.tables t ON t.object_id = c.object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = 'RH' AND t.name = 'PrestamosDetalle' AND c.name = 'MontoPagado'
)
BEGIN
    ALTER TABLE RH.PrestamosDetalle ADD CONSTRAINT DF_PrestamosDetalle_MontoPagado DEFAULT ((0)) FOR MontoPagado;
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    INNER JOIN sys.tables t ON t.object_id = c.object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = 'RH' AND t.name = 'PrestamosDetalle' AND c.name = 'Pagado'
)
BEGIN
    ALTER TABLE RH.PrestamosDetalle ADD CONSTRAINT DF_PrestamosDetalle_Pagado DEFAULT ((0)) FOR Pagado;
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    INNER JOIN sys.tables t ON t.object_id = c.object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = 'RH' AND t.name = 'PrestamosDetalle' AND c.name = 'CreadoEn'
)
BEGIN
    ALTER TABLE RH.PrestamosDetalle ADD CONSTRAINT DF_PrestamosDetalle_CreadoEn DEFAULT (sysdatetime()) FOR CreadoEn;
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.foreign_keys fk
    INNER JOIN sys.tables t ON t.object_id = fk.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE fk.name = 'FK_PrestamosDetalle_Prestamo'
      AND s.name = 'RH'
      AND t.name = 'PrestamosDetalle'
)
BEGIN
    ALTER TABLE RH.PrestamosDetalle WITH CHECK
        ADD CONSTRAINT FK_PrestamosDetalle_Prestamo FOREIGN KEY(PrestamoEmpleadoId) REFERENCES RH.PrestamosEmpleados(Id);
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.foreign_keys fk
    INNER JOIN sys.tables t ON t.object_id = fk.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE fk.name = 'FK_PrestamosDetalle_NominaEmpleado'
      AND s.name = 'RH'
      AND t.name = 'PrestamosDetalle'
)
BEGIN
    ALTER TABLE RH.PrestamosDetalle WITH CHECK
        ADD CONSTRAINT FK_PrestamosDetalle_NominaEmpleado
            FOREIGN KEY(NominaEmpleadoId) REFERENCES RH.NominaEmpleados(Id);
END
GO

/* ============================================================
   4. REGLAS DE NEGOCIO E INDICES
   ============================================================ */

IF NOT EXISTS
(
    SELECT 1
    FROM sys.check_constraints ck
    INNER JOIN sys.tables t ON t.object_id = ck.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE ck.name = 'CK_Deducciones_TipoAplicacion'
      AND s.name = 'RH'
      AND t.name = 'Deducciones'
)
BEGIN
    ALTER TABLE RH.Deducciones WITH CHECK
        ADD CONSTRAINT CK_Deducciones_TipoAplicacion
            CHECK (TipoAplicacion IN ('BASE','BONO','MIXTO'));
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.check_constraints ck
    INNER JOIN sys.tables t ON t.object_id = ck.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE ck.name = 'CK_Deducciones_TipoDeduccion'
      AND s.name = 'RH'
      AND t.name = 'Deducciones'
)
BEGIN
    ALTER TABLE RH.Deducciones WITH CHECK
        ADD CONSTRAINT CK_Deducciones_TipoDeduccion
            CHECK (TipoDeduccion IN ('UNICA','CICLICA','PORCENTUAL'));
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.check_constraints ck
    INNER JOIN sys.tables t ON t.object_id = ck.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE ck.name = 'CK_Deducciones_MontoPorcentaje'
      AND s.name = 'RH'
      AND t.name = 'Deducciones'
)
BEGIN
    ALTER TABLE RH.Deducciones WITH CHECK
        ADD CONSTRAINT CK_Deducciones_MontoPorcentaje
            CHECK ((Monto IS NULL OR Monto >= 0) AND (Porcentaje IS NULL OR Porcentaje >= 0));
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.check_constraints ck
    INNER JOIN sys.tables t ON t.object_id = ck.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE ck.name = 'CK_Deducciones_Fechas'
      AND s.name = 'RH'
      AND t.name = 'Deducciones'
)
BEGIN
    ALTER TABLE RH.Deducciones WITH CHECK
        ADD CONSTRAINT CK_Deducciones_Fechas
            CHECK (FechaFin IS NULL OR FechaInicio IS NULL OR FechaFin >= FechaInicio);
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.check_constraints ck
    INNER JOIN sys.tables t ON t.object_id = ck.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE ck.name = 'CK_PrestamosEmpleados_Cuotas'
      AND s.name = 'RH'
      AND t.name = 'PrestamosEmpleados'
)
BEGIN
    ALTER TABLE RH.PrestamosEmpleados WITH CHECK
        ADD CONSTRAINT CK_PrestamosEmpleados_Cuotas CHECK (Cuotas > 0);
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.check_constraints ck
    INNER JOIN sys.tables t ON t.object_id = ck.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE ck.name = 'CK_PrestamosEmpleados_Monto'
      AND s.name = 'RH'
      AND t.name = 'PrestamosEmpleados'
)
BEGIN
    ALTER TABLE RH.PrestamosEmpleados WITH CHECK
        ADD CONSTRAINT CK_PrestamosEmpleados_Monto CHECK (Monto >= 0);
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.check_constraints ck
    INNER JOIN sys.tables t ON t.object_id = ck.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE ck.name = 'CK_PrestamosEmpleados_TipoAplicacion'
      AND s.name = 'RH'
      AND t.name = 'PrestamosEmpleados'
)
BEGIN
    ALTER TABLE RH.PrestamosEmpleados WITH CHECK
        ADD CONSTRAINT CK_PrestamosEmpleados_TipoAplicacion
            CHECK (TipoAplicacion IN ('BASE','BONO','MIXTO'));
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.check_constraints ck
    INNER JOIN sys.tables t ON t.object_id = ck.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE ck.name = 'CK_PrestamosEmpleados_Frecuencia'
      AND s.name = 'RH'
      AND t.name = 'PrestamosEmpleados'
)
BEGIN
    ALTER TABLE RH.PrestamosEmpleados WITH CHECK
        ADD CONSTRAINT CK_PrestamosEmpleados_Frecuencia
            CHECK (Frecuencia IN ('SEMANAL','QUINCENAL','MENSUAL'));
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.check_constraints ck
    INNER JOIN sys.tables t ON t.object_id = ck.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE ck.name = 'CK_PrestamosEmpleados_CuotaMonto'
      AND s.name = 'RH'
      AND t.name = 'PrestamosEmpleados'
)
BEGIN
    ALTER TABLE RH.PrestamosEmpleados WITH CHECK
        ADD CONSTRAINT CK_PrestamosEmpleados_CuotaMonto CHECK (CuotaMonto > 0);
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.check_constraints ck
    INNER JOIN sys.tables t ON t.object_id = ck.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE ck.name = 'CK_PrestamosEmpleados_Saldo'
      AND s.name = 'RH'
      AND t.name = 'PrestamosEmpleados'
)
BEGIN
    ALTER TABLE RH.PrestamosEmpleados WITH CHECK
        ADD CONSTRAINT CK_PrestamosEmpleados_Saldo CHECK (Saldo >= 0 AND Saldo <= Monto);
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.check_constraints ck
    INNER JOIN sys.tables t ON t.object_id = ck.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE ck.name = 'CK_PrestamosDetalle_NumeroCuota'
      AND s.name = 'RH'
      AND t.name = 'PrestamosDetalle'
)
BEGIN
    ALTER TABLE RH.PrestamosDetalle WITH CHECK
        ADD CONSTRAINT CK_PrestamosDetalle_NumeroCuota CHECK (NumeroCuota > 0);
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.check_constraints ck
    INNER JOIN sys.tables t ON t.object_id = ck.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE ck.name = 'CK_PrestamosDetalle_Monto'
      AND s.name = 'RH'
      AND t.name = 'PrestamosDetalle'
)
BEGIN
    ALTER TABLE RH.PrestamosDetalle WITH CHECK
        ADD CONSTRAINT CK_PrestamosDetalle_Monto CHECK (Monto > 0);
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.check_constraints ck
    INNER JOIN sys.tables t ON t.object_id = ck.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE ck.name = 'CK_PrestamosDetalle_MontoPagado'
      AND s.name = 'RH'
      AND t.name = 'PrestamosDetalle'
)
BEGIN
    ALTER TABLE RH.PrestamosDetalle WITH CHECK
        ADD CONSTRAINT CK_PrestamosDetalle_MontoPagado
            CHECK (MontoPagado >= 0 AND MontoPagado <= Monto);
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = 'UQ_PrestamosDetalle_Prestamo_NumeroCuota'
      AND object_id = OBJECT_ID('RH.PrestamosDetalle')
)
BEGIN
    CREATE UNIQUE INDEX UQ_PrestamosDetalle_Prestamo_NumeroCuota
        ON RH.PrestamosDetalle(PrestamoEmpleadoId, NumeroCuota);
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = 'IX_Deducciones_Empleado_Estado_Tipo_Fecha'
      AND object_id = OBJECT_ID('RH.Deducciones')
)
BEGIN
    CREATE INDEX IX_Deducciones_Empleado_Estado_Tipo_Fecha
        ON RH.Deducciones(EmpleadoId, Activa, Aprobado, TipoDeduccion, Fecha);
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = 'IX_PrestamosEmpleados_Empleado_Estado_Saldo'
      AND object_id = OBJECT_ID('RH.PrestamosEmpleados')
)
BEGIN
    CREATE INDEX IX_PrestamosEmpleados_Empleado_Estado_Saldo
        ON RH.PrestamosEmpleados(EmpleadoId, EstadoProcesoId, Saldo);
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = 'IX_PrestamosDetalle_Pendiente_Vencimiento'
      AND object_id = OBJECT_ID('RH.PrestamosDetalle')
)
BEGIN
    CREATE INDEX IX_PrestamosDetalle_Pendiente_Vencimiento
        ON RH.PrestamosDetalle(PrestamoEmpleadoId, Pagado, FechaVencimiento, NominaEmpleadoId);
END
GO
