/* ============================================================
   RH V2 - Deducciones por tipo de nomina y prestaciones de ley

   - TipoNomina: define si la deduccion pertenece a nomina de empleado
     o nomina de comision.
   - PrestacionesLey: marca si la deduccion debe considerarse para
     calculos legales como liquidacion y aguinaldo.
   ============================================================ */

IF OBJECT_ID('RH.Deducciones', 'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('RH.Deducciones', 'TipoNomina') IS NULL
    BEGIN
        ALTER TABLE RH.Deducciones
            ADD TipoNomina VARCHAR(20) NOT NULL
                CONSTRAINT DF_Deducciones_TipoNomina_Temporal DEFAULT ('EMPLEADO');
    END;

    IF OBJECT_ID('DF_Deducciones_TipoNomina_Temporal', 'D') IS NOT NULL
    BEGIN
        ALTER TABLE RH.Deducciones
            DROP CONSTRAINT DF_Deducciones_TipoNomina_Temporal;
    END;

    IF COL_LENGTH('RH.Deducciones', 'PrestacionesLey') IS NULL
    BEGIN
        ALTER TABLE RH.Deducciones
            ADD PrestacionesLey BIT NOT NULL
                CONSTRAINT DF_Deducciones_PrestacionesLey_Temporal DEFAULT ((0));
    END;

    IF OBJECT_ID('DF_Deducciones_PrestacionesLey_Temporal', 'D') IS NOT NULL
    BEGIN
        ALTER TABLE RH.Deducciones
            DROP CONSTRAINT DF_Deducciones_PrestacionesLey_Temporal;
    END;
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    INNER JOIN sys.tables t ON t.object_id = c.object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = 'RH'
      AND t.name = 'Deducciones'
      AND c.name = 'TipoNomina'
)
BEGIN
    ALTER TABLE RH.Deducciones
        ADD CONSTRAINT DF_Deducciones_TipoNomina DEFAULT ('EMPLEADO') FOR TipoNomina;
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    INNER JOIN sys.tables t ON t.object_id = c.object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = 'RH'
      AND t.name = 'Deducciones'
      AND c.name = 'PrestacionesLey'
)
BEGIN
    ALTER TABLE RH.Deducciones
        ADD CONSTRAINT DF_Deducciones_PrestacionesLey DEFAULT ((0)) FOR PrestacionesLey;
END;
GO

IF EXISTS
(
    SELECT 1
    FROM sys.check_constraints ck
    INNER JOIN sys.tables t ON t.object_id = ck.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE ck.name = 'CK_Deducciones_TipoNomina'
      AND s.name = 'RH'
      AND t.name = 'Deducciones'
)
BEGIN
    ALTER TABLE RH.Deducciones
        DROP CONSTRAINT CK_Deducciones_TipoNomina;
END;
GO

ALTER TABLE RH.Deducciones WITH CHECK
    ADD CONSTRAINT CK_Deducciones_TipoNomina
        CHECK (TipoNomina IN ('EMPLEADO','COMISION','PERIODO_PRUEBA'));
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = 'IX_Deducciones_Empleado_TipoNomina_Estado_Fecha'
      AND object_id = OBJECT_ID('RH.Deducciones')
)
BEGIN
    CREATE INDEX IX_Deducciones_Empleado_TipoNomina_Estado_Fecha
        ON RH.Deducciones(EmpleadoId, TipoNomina, Activa, Aprobado, TipoDeduccion, Fecha, FechaInicio, FechaFin);
END;
GO

CREATE OR ALTER PROCEDURE [RH].[SP_CrearDeduccionUnica]
(
    @EmpleadoId INT,
    @Fecha DATE,
    @Monto DECIMAL(18,2),
    @Concepto NVARCHAR(200),
    @AfectaIR BIT = 0,
    @TipoAplicacion VARCHAR(20) = 'BASE',
    @TipoNomina VARCHAR(20) = 'EMPLEADO',
    @PrestacionesLey BIT = 0
)
AS
BEGIN
    SET NOCOUNT ON;

    BEGIN TRY
        IF NOT EXISTS (SELECT 1 FROM RH.Empleados WHERE Id = @EmpleadoId)
        BEGIN
            RAISERROR('El empleado no existe.',16,1);
            RETURN;
        END;

        IF ISNULL(@Monto,0) <= 0
        BEGIN
            RAISERROR('El monto debe ser mayor a cero.',16,1);
            RETURN;
        END;

        IF ISNULL(@Concepto,'') = ''
        BEGIN
            RAISERROR('Debe ingresar un concepto.',16,1);
            RETURN;
        END;

        IF @TipoAplicacion NOT IN ('BASE','BONO','MIXTO')
        BEGIN
            RAISERROR('Tipo de aplicacion invalido.',16,1);
            RETURN;
        END;

        IF @TipoNomina NOT IN ('EMPLEADO','COMISION','PERIODO_PRUEBA')
        BEGIN
            RAISERROR('Tipo de nomina invalido.',16,1);
            RETURN;
        END;

        IF EXISTS
        (
            SELECT 1
            FROM RH.Deducciones
            WHERE EmpleadoId = @EmpleadoId
              AND Fecha = @Fecha
              AND Monto = @Monto
              AND Concepto = @Concepto
              AND TipoAplicacion = @TipoAplicacion
              AND TipoNomina = @TipoNomina
              AND Aprobado = 1
              AND Activa = 1
        )
        BEGIN
            RAISERROR('Ya existe una deduccion similar registrada.',16,1);
            RETURN;
        END;

        INSERT INTO RH.Deducciones
        (
            EmpleadoId,
            Fecha,
            Monto,
            Concepto,
            AfectaIR,
            Aprobado,
            TipoAplicacion,
            MontoAplicadoBase,
            MontoAplicadoBono,
            TipoDeduccion,
            TipoNomina,
            PrestacionesLey,
            Activa
        )
        VALUES
        (
            @EmpleadoId,
            @Fecha,
            @Monto,
            @Concepto,
            ISNULL(@AfectaIR,0),
            1,
            @TipoAplicacion,
            0,
            0,
            'UNICA',
            @TipoNomina,
            ISNULL(@PrestacionesLey,0),
            1
        );

        DECLARE @DeduccionId INT = SCOPE_IDENTITY();

        SELECT
            d.Id,
            d.EmpleadoId,
            e.CodigoEmpleado,
            Empleado = e.Nombres + ' ' + e.Apellidos,
            d.Fecha,
            d.Monto,
            d.Concepto,
            d.TipoAplicacion,
            d.TipoNomina,
            d.PrestacionesLey,
            d.AfectaIR,
            d.Aprobado
        FROM RH.Deducciones d
        INNER JOIN RH.Empleados e ON e.Id = d.EmpleadoId
        WHERE d.Id = @DeduccionId;
    END TRY
    BEGIN CATCH
        DECLARE @MensajeError NVARCHAR(MAX) = ERROR_MESSAGE();
        RAISERROR(@MensajeError,16,1);
    END CATCH
END;
GO

CREATE OR ALTER PROCEDURE [RH].[SP_CrearDeduccionCiclica]
(
    @EmpleadoId INT,
    @FechaInicio DATE,
    @FechaFin DATE,
    @Monto DECIMAL(18,2),
    @Concepto NVARCHAR(200),
    @AfectaIR BIT = 0,
    @TipoAplicacion VARCHAR(20) = 'BASE',
    @TipoNomina VARCHAR(20) = 'EMPLEADO',
    @PrestacionesLey BIT = 0
)
AS
BEGIN
    SET NOCOUNT ON;

    BEGIN TRY
        IF NOT EXISTS (SELECT 1 FROM RH.Empleados WHERE Id = @EmpleadoId)
        BEGIN
            RAISERROR('El empleado no existe.',16,1);
            RETURN;
        END;

        IF ISNULL(@Monto,0) <= 0
        BEGIN
            RAISERROR('El monto debe ser mayor a cero.',16,1);
            RETURN;
        END;

        IF ISNULL(@Concepto,'') = ''
        BEGIN
            RAISERROR('Debe ingresar un concepto.',16,1);
            RETURN;
        END;

        IF @FechaFin IS NULL OR @FechaFin < @FechaInicio
        BEGIN
            RAISERROR('La fecha final no puede ser menor a la inicial.',16,1);
            RETURN;
        END;

        IF @TipoAplicacion NOT IN ('BASE','BONO','MIXTO')
        BEGIN
            RAISERROR('Tipo de aplicacion invalido.',16,1);
            RETURN;
        END;

        IF @TipoNomina NOT IN ('EMPLEADO','COMISION','PERIODO_PRUEBA')
        BEGIN
            RAISERROR('Tipo de nomina invalido.',16,1);
            RETURN;
        END;

        IF EXISTS
        (
            SELECT 1
            FROM RH.Deducciones
            WHERE EmpleadoId = @EmpleadoId
              AND TipoDeduccion = 'CICLICA'
              AND Concepto = @Concepto
              AND FechaInicio = @FechaInicio
              AND FechaFin = @FechaFin
              AND TipoNomina = @TipoNomina
              AND Activa = 1
        )
        BEGIN
            RAISERROR('Ya existe una deduccion ciclica similar.',16,1);
            RETURN;
        END;

        INSERT INTO RH.Deducciones
        (
            EmpleadoId,
            Fecha,
            FechaInicio,
            FechaFin,
            Monto,
            Concepto,
            TipoDeduccion,
            TipoAplicacion,
            TipoNomina,
            PrestacionesLey,
            AfectaIR,
            Aprobado,
            Activa,
            MontoAplicadoBase,
            MontoAplicadoBono
        )
        VALUES
        (
            @EmpleadoId,
            @FechaInicio,
            @FechaInicio,
            @FechaFin,
            @Monto,
            @Concepto,
            'CICLICA',
            @TipoAplicacion,
            @TipoNomina,
            ISNULL(@PrestacionesLey,0),
            ISNULL(@AfectaIR,0),
            1,
            1,
            0,
            0
        );

        SELECT Mensaje = 'Deduccion ciclica registrada correctamente.';
    END TRY
    BEGIN CATCH
        DECLARE @Error NVARCHAR(MAX) = ERROR_MESSAGE();
        RAISERROR(@Error,16,1);
    END CATCH
END;
GO
