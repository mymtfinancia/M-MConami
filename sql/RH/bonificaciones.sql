/* ============================================================
   10. BONIFICACIONES
   Estructura y SPs base para bonificaciones unicas y ciclicas.
   ============================================================ */

/* ==========================================
   1. TABLA
   ========================================== */

IF OBJECT_ID('RH.Bonificaciones', 'U') IS NULL
BEGIN
    CREATE TABLE [RH].[Bonificaciones]
    (
        [Id] [int] IDENTITY(1,1) NOT NULL,
        [EmpleadoId] [int] NOT NULL,
        [Fecha] [date] NOT NULL,
        [Monto] [decimal](18, 2) NULL,
        [Concepto] [nvarchar](200) NULL,
        [Habitual] [bit] NULL,
        [AfectaINSS] [bit] NULL,
        [AfectaIR] [bit] NULL,
        [Aprobado] [bit] NULL,
        [TipoAplicacion] [varchar](20) NOT NULL,
        [AfectaPrestaciones] [bit] NOT NULL,
        [Observacion] [nvarchar](500) NULL,
        [TipoBonificacion] [varchar](20) NOT NULL,
        [TipoNomina] [varchar](20) NOT NULL,
        [FechaInicio] [date] NULL,
        [FechaFin] [date] NULL,
        [Activa] [bit] NOT NULL,
        CONSTRAINT [PK_Bonificaciones] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

IF COL_LENGTH('RH.Bonificaciones', 'EmpleadoId') IS NULL
BEGIN
    ALTER TABLE RH.Bonificaciones ADD EmpleadoId INT NOT NULL;
END
GO

IF COL_LENGTH('RH.Bonificaciones', 'Fecha') IS NULL
BEGIN
    ALTER TABLE RH.Bonificaciones ADD Fecha DATE NOT NULL;
END
GO

IF COL_LENGTH('RH.Bonificaciones', 'Monto') IS NULL
BEGIN
    ALTER TABLE RH.Bonificaciones ADD Monto DECIMAL(18,2) NULL;
END
GO

IF COL_LENGTH('RH.Bonificaciones', 'Concepto') IS NULL
BEGIN
    ALTER TABLE RH.Bonificaciones ADD Concepto NVARCHAR(200) NULL;
END
GO

IF COL_LENGTH('RH.Bonificaciones', 'Habitual') IS NULL
BEGIN
    ALTER TABLE RH.Bonificaciones ADD Habitual BIT NULL;
END
GO

IF COL_LENGTH('RH.Bonificaciones', 'AfectaINSS') IS NULL
BEGIN
    ALTER TABLE RH.Bonificaciones ADD AfectaINSS BIT NULL;
END
GO

IF COL_LENGTH('RH.Bonificaciones', 'AfectaIR') IS NULL
BEGIN
    ALTER TABLE RH.Bonificaciones ADD AfectaIR BIT NULL;
END
GO

IF COL_LENGTH('RH.Bonificaciones', 'Aprobado') IS NULL
BEGIN
    ALTER TABLE RH.Bonificaciones ADD Aprobado BIT NULL;
END
GO

IF COL_LENGTH('RH.Bonificaciones', 'TipoAplicacion') IS NULL
BEGIN
    ALTER TABLE RH.Bonificaciones ADD TipoAplicacion VARCHAR(20) NOT NULL
        CONSTRAINT DF_Bonificaciones_TipoAplicacion_Temporal DEFAULT ('BONO');
END
GO

IF OBJECT_ID('DF_Bonificaciones_TipoAplicacion_Temporal', 'D') IS NOT NULL
BEGIN
    ALTER TABLE RH.Bonificaciones DROP CONSTRAINT DF_Bonificaciones_TipoAplicacion_Temporal;
END
GO

IF COL_LENGTH('RH.Bonificaciones', 'AfectaPrestaciones') IS NULL
BEGIN
    ALTER TABLE RH.Bonificaciones ADD AfectaPrestaciones BIT NOT NULL
        CONSTRAINT DF_Bonificaciones_AfectaPrestaciones_Temporal DEFAULT ((1));
END
GO

IF OBJECT_ID('DF_Bonificaciones_AfectaPrestaciones_Temporal', 'D') IS NOT NULL
BEGIN
    ALTER TABLE RH.Bonificaciones DROP CONSTRAINT DF_Bonificaciones_AfectaPrestaciones_Temporal;
END
GO

IF COL_LENGTH('RH.Bonificaciones', 'Observacion') IS NULL
BEGIN
    ALTER TABLE RH.Bonificaciones ADD Observacion NVARCHAR(500) NULL;
END
GO

IF COL_LENGTH('RH.Bonificaciones', 'TipoBonificacion') IS NULL
BEGIN
    ALTER TABLE RH.Bonificaciones ADD TipoBonificacion VARCHAR(20) NOT NULL
        CONSTRAINT DF_Bonificaciones_TipoBonificacion_Temporal DEFAULT ('UNICA');
END
GO

IF OBJECT_ID('DF_Bonificaciones_TipoBonificacion_Temporal', 'D') IS NOT NULL
BEGIN
    ALTER TABLE RH.Bonificaciones DROP CONSTRAINT DF_Bonificaciones_TipoBonificacion_Temporal;
END
GO

IF COL_LENGTH('RH.Bonificaciones', 'TipoNomina') IS NULL
BEGIN
    ALTER TABLE RH.Bonificaciones ADD TipoNomina VARCHAR(20) NOT NULL
        CONSTRAINT DF_Bonificaciones_TipoNomina_Temporal DEFAULT ('EMPLEADO');
END
GO

IF OBJECT_ID('DF_Bonificaciones_TipoNomina_Temporal', 'D') IS NOT NULL
BEGIN
    ALTER TABLE RH.Bonificaciones DROP CONSTRAINT DF_Bonificaciones_TipoNomina_Temporal;
END
GO

IF COL_LENGTH('RH.Bonificaciones', 'FechaInicio') IS NULL
BEGIN
    ALTER TABLE RH.Bonificaciones ADD FechaInicio DATE NULL;
END
GO

IF COL_LENGTH('RH.Bonificaciones', 'FechaFin') IS NULL
BEGIN
    ALTER TABLE RH.Bonificaciones ADD FechaFin DATE NULL;
END
GO

IF COL_LENGTH('RH.Bonificaciones', 'Activa') IS NULL
BEGIN
    ALTER TABLE RH.Bonificaciones ADD Activa BIT NOT NULL
        CONSTRAINT DF_Bonificaciones_Activa_Temporal DEFAULT ((1));
END
GO

IF OBJECT_ID('DF_Bonificaciones_Activa_Temporal', 'D') IS NOT NULL
BEGIN
    ALTER TABLE RH.Bonificaciones DROP CONSTRAINT DF_Bonificaciones_Activa_Temporal;
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    INNER JOIN sys.tables t ON t.object_id = c.object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = 'RH' AND t.name = 'Bonificaciones' AND c.name = 'Aprobado'
)
BEGIN
    ALTER TABLE RH.Bonificaciones
        ADD CONSTRAINT DF_Bonificaciones_Aprobado DEFAULT ((0)) FOR Aprobado;
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    INNER JOIN sys.tables t ON t.object_id = c.object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = 'RH' AND t.name = 'Bonificaciones' AND c.name = 'TipoAplicacion'
)
BEGIN
    ALTER TABLE RH.Bonificaciones
        ADD CONSTRAINT DF_Bonificaciones_TipoAplicacion DEFAULT ('BONO') FOR TipoAplicacion;
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    INNER JOIN sys.tables t ON t.object_id = c.object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = 'RH' AND t.name = 'Bonificaciones' AND c.name = 'AfectaPrestaciones'
)
BEGIN
    ALTER TABLE RH.Bonificaciones
        ADD CONSTRAINT DF_Bonificaciones_AfectaPrestaciones DEFAULT ((1)) FOR AfectaPrestaciones;
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    INNER JOIN sys.tables t ON t.object_id = c.object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = 'RH' AND t.name = 'Bonificaciones' AND c.name = 'TipoBonificacion'
)
BEGIN
    ALTER TABLE RH.Bonificaciones
        ADD CONSTRAINT DF_Bonificaciones_TipoBonificacion DEFAULT ('UNICA') FOR TipoBonificacion;
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    INNER JOIN sys.tables t ON t.object_id = c.object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = 'RH' AND t.name = 'Bonificaciones' AND c.name = 'TipoNomina'
)
BEGIN
    ALTER TABLE RH.Bonificaciones
        ADD CONSTRAINT DF_Bonificaciones_TipoNomina DEFAULT ('EMPLEADO') FOR TipoNomina;
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    INNER JOIN sys.tables t ON t.object_id = c.object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = 'RH' AND t.name = 'Bonificaciones' AND c.name = 'Activa'
)
BEGIN
    ALTER TABLE RH.Bonificaciones
        ADD CONSTRAINT DF_Bonificaciones_Activa DEFAULT ((1)) FOR Activa;
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.foreign_keys fk
    INNER JOIN sys.tables t ON t.object_id = fk.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE fk.name = 'FK_Bon_Empleado'
      AND s.name = 'RH'
      AND t.name = 'Bonificaciones'
)
BEGIN
    ALTER TABLE RH.Bonificaciones WITH CHECK
        ADD CONSTRAINT FK_Bon_Empleado FOREIGN KEY(EmpleadoId)
            REFERENCES RH.Empleados(Id);
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.check_constraints ck
    INNER JOIN sys.tables t ON t.object_id = ck.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE ck.name = 'CK_Bonificaciones_TipoAplicacion'
      AND s.name = 'RH'
      AND t.name = 'Bonificaciones'
)
BEGIN
    ALTER TABLE RH.Bonificaciones WITH CHECK
        ADD CONSTRAINT CK_Bonificaciones_TipoAplicacion
            CHECK (TipoAplicacion IN ('BASE','BONO','MIXTO'));
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.check_constraints ck
    INNER JOIN sys.tables t ON t.object_id = ck.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE ck.name = 'CK_Bonificaciones_TipoBonificacion'
      AND s.name = 'RH'
      AND t.name = 'Bonificaciones'
)
BEGIN
    ALTER TABLE RH.Bonificaciones WITH CHECK
        ADD CONSTRAINT CK_Bonificaciones_TipoBonificacion
            CHECK (TipoBonificacion IN ('UNICA','CICLICA'));
END
GO

IF EXISTS
(
    SELECT 1
    FROM sys.check_constraints ck
    INNER JOIN sys.tables t ON t.object_id = ck.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE ck.name = 'CK_Bonificaciones_TipoNomina'
      AND s.name = 'RH'
      AND t.name = 'Bonificaciones'
)
BEGIN
    ALTER TABLE RH.Bonificaciones DROP CONSTRAINT CK_Bonificaciones_TipoNomina;
END
GO

UPDATE RH.Bonificaciones
SET TipoNomina = 'COMISION'
WHERE TipoNomina = 'DEPRECIACION';
GO

ALTER TABLE RH.Bonificaciones WITH CHECK
    ADD CONSTRAINT CK_Bonificaciones_TipoNomina
        CHECK (TipoNomina IN ('EMPLEADO','COMISION','PERIODO_PRUEBA'));
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.check_constraints ck
    INNER JOIN sys.tables t ON t.object_id = ck.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE ck.name = 'CK_Bonificaciones_Monto'
      AND s.name = 'RH'
      AND t.name = 'Bonificaciones'
)
BEGIN
    ALTER TABLE RH.Bonificaciones WITH CHECK
        ADD CONSTRAINT CK_Bonificaciones_Monto CHECK (Monto IS NULL OR Monto >= 0);
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.check_constraints ck
    INNER JOIN sys.tables t ON t.object_id = ck.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE ck.name = 'CK_Bonificaciones_Fechas'
      AND s.name = 'RH'
      AND t.name = 'Bonificaciones'
)
BEGIN
    ALTER TABLE RH.Bonificaciones WITH CHECK
        ADD CONSTRAINT CK_Bonificaciones_Fechas
            CHECK (FechaFin IS NULL OR FechaInicio IS NULL OR FechaFin >= FechaInicio);
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = 'IX_Bonificaciones_Empleado_Estado_Tipo_Fecha'
      AND object_id = OBJECT_ID('RH.Bonificaciones')
)
BEGIN
    CREATE INDEX IX_Bonificaciones_Empleado_Estado_Tipo_Fecha
        ON RH.Bonificaciones(EmpleadoId, Activa, Aprobado, TipoBonificacion, Fecha, FechaInicio, FechaFin);
END
GO

/* ==========================================
   2. STORED PROCEDURES
   ========================================== */

CREATE OR ALTER PROCEDURE [RH].[SP_CrearBonificacionUnica]
(
    @EmpleadoId INT,
    @Fecha DATE,
    @Monto DECIMAL(18,2),
    @Concepto NVARCHAR(200),
    @Habitual BIT = 0,
    @AfectaINSS BIT = 0,
    @AfectaIR BIT = 0,
    @TipoAplicacion VARCHAR(20) = 'BONO',
    @TipoNomina VARCHAR(20) = 'EMPLEADO',
    @AfectaPrestaciones BIT = 1,
    @Observacion NVARCHAR(500) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    BEGIN TRY
        IF NOT EXISTS (SELECT 1 FROM RH.Empleados WHERE Id = @EmpleadoId)
            THROW 52560, 'El empleado no existe.', 1;

        IF ISNULL(@Monto,0) <= 0
            THROW 52561, 'El monto debe ser mayor a cero.', 1;

        IF ISNULL(@Concepto,'') = ''
            THROW 52562, 'Debe ingresar un concepto.', 1;

        IF @TipoAplicacion NOT IN ('BASE','BONO','MIXTO')
            THROW 52563, 'Tipo de aplicacion invalido.', 1;

        IF @TipoNomina NOT IN ('EMPLEADO','COMISION','PERIODO_PRUEBA')
            THROW 52572, 'Tipo de nomina invalido.', 1;

        IF EXISTS
        (
            SELECT 1
            FROM RH.Bonificaciones
            WHERE EmpleadoId = @EmpleadoId
              AND TipoBonificacion = 'UNICA'
              AND Fecha = @Fecha
              AND Monto = @Monto
              AND Concepto = @Concepto
              AND TipoAplicacion = @TipoAplicacion
              AND TipoNomina = @TipoNomina
              AND Aprobado = 1
              AND Activa = 1
        )
            THROW 52564, 'Ya existe una bonificacion similar registrada.', 1;

        INSERT INTO RH.Bonificaciones
        (
            EmpleadoId,
            Fecha,
            Monto,
            Concepto,
            Habitual,
            AfectaINSS,
            AfectaIR,
            Aprobado,
            TipoAplicacion,
            TipoNomina,
            AfectaPrestaciones,
            Observacion,
            TipoBonificacion,
            FechaInicio,
            FechaFin,
            Activa
        )
        VALUES
        (
            @EmpleadoId,
            @Fecha,
            @Monto,
            @Concepto,
            ISNULL(@Habitual,0),
            ISNULL(@AfectaINSS,0),
            ISNULL(@AfectaIR,0),
            1,
            @TipoAplicacion,
            @TipoNomina,
            ISNULL(@AfectaPrestaciones,1),
            @Observacion,
            'UNICA',
            NULL,
            NULL,
            1
        );
    END TRY
    BEGIN CATCH
        THROW;
    END CATCH
END
GO

CREATE OR ALTER PROCEDURE [RH].[SP_CrearBonificacionCiclica]
(
    @EmpleadoId INT,
    @FechaInicio DATE,
    @FechaFin DATE,
    @Monto DECIMAL(18,2),
    @Concepto NVARCHAR(200),
    @Habitual BIT = 0,
    @AfectaINSS BIT = 0,
    @AfectaIR BIT = 0,
    @TipoAplicacion VARCHAR(20) = 'BONO',
    @TipoNomina VARCHAR(20) = 'EMPLEADO',
    @AfectaPrestaciones BIT = 1,
    @Observacion NVARCHAR(500) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    BEGIN TRY
        IF NOT EXISTS (SELECT 1 FROM RH.Empleados WHERE Id = @EmpleadoId)
            THROW 52565, 'El empleado no existe.', 1;

        IF ISNULL(@Monto,0) <= 0
            THROW 52566, 'El monto debe ser mayor a cero.', 1;

        IF ISNULL(@Concepto,'') = ''
            THROW 52567, 'Debe ingresar un concepto.', 1;

        IF @FechaFin IS NULL OR @FechaFin < @FechaInicio
            THROW 52568, 'La fecha final no puede ser menor a la inicial.', 1;

        IF @TipoAplicacion NOT IN ('BASE','BONO','MIXTO')
            THROW 52569, 'Tipo de aplicacion invalido.', 1;

        IF @TipoNomina NOT IN ('EMPLEADO','COMISION','PERIODO_PRUEBA')
            THROW 52573, 'Tipo de nomina invalido.', 1;

        IF EXISTS
        (
            SELECT 1
            FROM RH.Bonificaciones
            WHERE EmpleadoId = @EmpleadoId
              AND TipoBonificacion = 'CICLICA'
              AND Concepto = @Concepto
              AND FechaInicio = @FechaInicio
              AND FechaFin = @FechaFin
              AND TipoAplicacion = @TipoAplicacion
              AND TipoNomina = @TipoNomina
              AND Activa = 1
        )
            THROW 52570, 'Ya existe una bonificacion ciclica similar.', 1;

        INSERT INTO RH.Bonificaciones
        (
            EmpleadoId,
            Fecha,
            Monto,
            Concepto,
            Habitual,
            AfectaINSS,
            AfectaIR,
            Aprobado,
            TipoAplicacion,
            TipoNomina,
            AfectaPrestaciones,
            Observacion,
            TipoBonificacion,
            FechaInicio,
            FechaFin,
            Activa
        )
        VALUES
        (
            @EmpleadoId,
            @FechaInicio,
            @Monto,
            @Concepto,
            ISNULL(@Habitual,0),
            ISNULL(@AfectaINSS,0),
            ISNULL(@AfectaIR,0),
            1,
            @TipoAplicacion,
            @TipoNomina,
            ISNULL(@AfectaPrestaciones,1),
            @Observacion,
            'CICLICA',
            @FechaInicio,
            @FechaFin,
            1
        );
    END TRY
    BEGIN CATCH
        THROW;
    END CATCH
END
GO

CREATE OR ALTER PROCEDURE [RH].[SP_ObtenerBonificacionesEmpleado]
(
    @EmpleadoId INT
)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        B.Id,
        B.EmpleadoId,
        B.Fecha,
        B.Monto,
        B.Concepto,
        B.Habitual,
        B.AfectaINSS,
        B.AfectaIR,
        B.Aprobado,
        B.TipoAplicacion,
        B.TipoNomina,
        B.AfectaPrestaciones,
        B.Observacion,
        B.TipoBonificacion,
        B.FechaInicio,
        B.FechaFin,
        B.Activa
    FROM RH.Bonificaciones B
    WHERE B.EmpleadoId = @EmpleadoId
    ORDER BY B.Fecha DESC, B.Id DESC;
END
GO

CREATE OR ALTER PROCEDURE [RH].[SP_DescartarBonificacion]
(
    @BonificacionId INT,
    @Motivo NVARCHAR(500) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS
    (
        SELECT 1
        FROM RH.Bonificaciones
        WHERE Id = @BonificacionId
    )
        THROW 52571, 'La bonificacion no existe.', 1;

    UPDATE RH.Bonificaciones
    SET
        Activa = 0,
        Aprobado = 0,
        Observacion =
            CASE
                WHEN ISNULL(@Motivo,'') = '' THEN Observacion
                WHEN ISNULL(Observacion,'') = '' THEN CONCAT('DESCARTADA: ', @Motivo)
                ELSE CONCAT(Observacion, ' | DESCARTADA: ', @Motivo)
            END
    WHERE Id = @BonificacionId;
END
GO
