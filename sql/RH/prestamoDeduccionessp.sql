CREATE OR ALTER PROCEDURE [RH].[SP_AplicarDeduccionesNomina]
(
    @NominaEmpleadoId INT,
    @EmpleadoId INT,
    @FechaInicio DATE,
    @FechaFin DATE,
 
    @TotalIngresosBase DECIMAL(18,2),
    @TotalIngresosBono DECIMAL(18,2),
 
    @DeduccionesBase DECIMAL(18,2) OUTPUT,
    @DeduccionesBono DECIMAL(18,2) OUTPUT,
    @TipoNomina VARCHAR(20) = 'EMPLEADO'
)
AS
BEGIN
    SET NOCOUNT ON;
 
    BEGIN TRY
 
        SET @TipoNomina = UPPER(LTRIM(RTRIM(ISNULL(@TipoNomina, 'EMPLEADO'))));

        DECLARE
            @TotalDistribucion DECIMAL(18,2) = 0,
            @EstadoGeneradoId INT = NULL,
            @EstadoAprobadoId INT = NULL;
 
        SET @DeduccionesBase = 0;
        SET @DeduccionesBono = 0;
 
        SET @TotalDistribucion =
              ISNULL(@TotalIngresosBase,0)
            + ISNULL(@TotalIngresosBono,0);

        SELECT @EstadoGeneradoId = Id
        FROM RH.EstadoProcesoRH
        WHERE Codigo = 'GENERADO';

        SELECT @EstadoAprobadoId = Id
        FROM RH.EstadoProcesoRH
        WHERE Codigo = 'APROBADO';
 
        /* =========================================================
           TABLA TEMPORAL DE DEDUCCIONES APLICABLES
           ========================================================= */
        CREATE TABLE #DeduccionesAplicables
        (
            Id INT IDENTITY(1,1),
            DeduccionId INT NULL,
            PrestamoDetalleId INT NULL,
            PrestamoEmpleadoId INT NULL,
 
            Concepto NVARCHAR(200),
            TipoDeduccion VARCHAR(20),
            TipoAplicacion VARCHAR(20),
 
            Monto DECIMAL(18,2),
 
            MontoBase DECIMAL(18,2) DEFAULT(0),
            MontoBono DECIMAL(18,2) DEFAULT(0)
        );
 
        /* =========================================================
           1. DEDUCCIONES UNICAS
           ========================================================= */
        INSERT INTO #DeduccionesAplicables
        (
            DeduccionId,
            Concepto,
            TipoDeduccion,
            TipoAplicacion,
            Monto
        )
        SELECT
            d.Id,
            d.Concepto,
            d.TipoDeduccion,
            d.TipoAplicacion,
            ISNULL(d.Monto,0)
        FROM RH.Deducciones d
        WHERE d.EmpleadoId = @EmpleadoId
          AND d.Aprobado = 1
          AND d.Activa = 1
          AND UPPER(LTRIM(RTRIM(ISNULL(d.TipoNomina, 'EMPLEADO')))) = @TipoNomina
          AND d.TipoDeduccion = 'UNICA'
          AND d.Fecha BETWEEN @FechaInicio AND @FechaFin;
 
        /* =========================================================
           2. DEDUCCIONES CICLICAS
           ========================================================= */
        INSERT INTO #DeduccionesAplicables
        (
            DeduccionId,
            Concepto,
            TipoDeduccion,
            TipoAplicacion,
            Monto
        )
        SELECT
            d.Id,
            d.Concepto,
            d.TipoDeduccion,
            d.TipoAplicacion,
            ISNULL(d.Monto,0)
        FROM RH.Deducciones d
        WHERE d.EmpleadoId = @EmpleadoId
          AND d.Aprobado = 1
          AND d.Activa = 1
          AND UPPER(LTRIM(RTRIM(ISNULL(d.TipoNomina, 'EMPLEADO')))) = @TipoNomina
          AND d.TipoDeduccion = 'CICLICA'
          AND @FechaFin >= ISNULL(d.FechaInicio, d.Fecha)
          AND @FechaInicio <= ISNULL(d.FechaFin, @FechaFin);
 
        /* =========================================================
           3. DEDUCCIONES PORCENTUALES
           ========================================================= */
        INSERT INTO #DeduccionesAplicables
        (
            DeduccionId,
            Concepto,
            TipoDeduccion,
            TipoAplicacion,
            Monto
        )
        SELECT
            d.Id,
            d.Concepto,
            d.TipoDeduccion,
            d.TipoAplicacion,
            ROUND
            (
                CASE 
                    WHEN d.TipoAplicacion = 'BASE' THEN
                        @TotalIngresosBase * (ISNULL(d.Porcentaje,0) / 100.00)
 
                    WHEN d.TipoAplicacion = 'BONO' THEN
                        @TotalIngresosBono * (ISNULL(d.Porcentaje,0) / 100.00)
 
                    WHEN d.TipoAplicacion = 'MIXTO' THEN
                        (@TotalIngresosBase + @TotalIngresosBono) * (ISNULL(d.Porcentaje,0) / 100.00)
 
                    ELSE
                        0
                END
            ,2)
        FROM RH.Deducciones d
        WHERE d.EmpleadoId = @EmpleadoId
          AND d.Aprobado = 1
          AND d.Activa = 1
          AND UPPER(LTRIM(RTRIM(ISNULL(d.TipoNomina, 'EMPLEADO')))) = @TipoNomina
          AND d.TipoDeduccion = 'PORCENTUAL'
          AND @FechaFin >= ISNULL(d.FechaInicio, d.Fecha)
          AND @FechaInicio <= ISNULL(d.FechaFin, @FechaFin);
 
        /* =========================================================
           4. PRESTAMOS POR CUOTAS
           ========================================================= */
        INSERT INTO #DeduccionesAplicables
        (
            PrestamoDetalleId,
            PrestamoEmpleadoId,
            Concepto,
            TipoDeduccion,
            TipoAplicacion,
            Monto
        )
        SELECT
            pd.Id,
            pe.Id,
            CONCAT('Cuota préstamo #', pd.NumeroCuota),
            'CUOTAS',
            pe.TipoAplicacion,
            ISNULL(pd.Monto,0) - ISNULL(pd.MontoPagado,0)
        FROM RH.PrestamosDetalle pd
        INNER JOIN RH.PrestamosEmpleados pe
            ON pe.Id = pd.PrestamoEmpleadoId
        WHERE pe.EmpleadoId = @EmpleadoId
          AND @TipoNomina IN ('EMPLEADO','PERIODO_PRUEBA')
          AND pe.EstadoProcesoId IN (ISNULL(@EstadoGeneradoId, -1), ISNULL(@EstadoAprobadoId, -1))
          AND pd.Pagado = 0
          AND pd.NominaEmpleadoId IS NULL
          AND pd.FechaVencimiento BETWEEN @FechaInicio AND @FechaFin
          AND (ISNULL(pd.Monto,0) - ISNULL(pd.MontoPagado,0)) > 0;
 
        /* =========================================================
           DISTRIBUIR BASE
           ========================================================= */
        UPDATE #DeduccionesAplicables
        SET
            MontoBase = Monto,
            MontoBono = 0
        WHERE TipoAplicacion = 'BASE';
 
        /* =========================================================
           DISTRIBUIR BONO
           ========================================================= */
        UPDATE #DeduccionesAplicables
        SET
            MontoBase = 0,
            MontoBono = Monto
        WHERE TipoAplicacion = 'BONO';
 
        /* =========================================================
           DISTRIBUIR MIXTO PROPORCIONAL
           ========================================================= */
        UPDATE #DeduccionesAplicables
        SET
            MontoBase =
                CASE 
                    WHEN @TotalDistribucion > 0 THEN
                        ROUND((@TotalIngresosBase / @TotalDistribucion) * Monto, 2)
                    ELSE 0
                END,
 
            MontoBono =
                CASE 
                    WHEN @TotalDistribucion > 0 THEN
                        Monto - ROUND((@TotalIngresosBase / @TotalDistribucion) * Monto, 2)
                    ELSE 0
                END
        WHERE TipoAplicacion = 'MIXTO';
 
        /* =========================================================
           ACUMULAR RESULTADOS
           ========================================================= */
        SELECT
            @DeduccionesBase = ISNULL(SUM(MontoBase),0),
            @DeduccionesBono = ISNULL(SUM(MontoBono),0)
        FROM #DeduccionesAplicables;
 
        /* =========================================================
           ACTUALIZAR DEDUCCIONES NORMALES
           ========================================================= */
        UPDATE d
        SET
            d.MontoAplicadoBase = a.MontoBase,
            d.MontoAplicadoBono = a.MontoBono
        FROM RH.Deducciones d
        INNER JOIN #DeduccionesAplicables a
            ON a.DeduccionId = d.Id
        WHERE a.DeduccionId IS NOT NULL;
 
        /* =========================================================
           MARCAR DEDUCCIONES UNICAS COMO INACTIVAS
           ========================================================= */
        UPDATE d
        SET
            d.Activa = 0
        FROM RH.Deducciones d
        INNER JOIN #DeduccionesAplicables a
            ON a.DeduccionId = d.Id
        WHERE d.TipoDeduccion = 'UNICA';
 
        /* =========================================================
           ACTUALIZAR CUOTAS DE PRESTAMOS
           ========================================================= */
        UPDATE pd
        SET
            pd.MontoPagado = pd.Monto,
            pd.Pagado = 1,
            pd.FechaPago = @FechaFin,
            pd.NominaEmpleadoId = @NominaEmpleadoId
        FROM RH.PrestamosDetalle pd
        INNER JOIN #DeduccionesAplicables a
            ON a.PrestamoDetalleId = pd.Id
        WHERE a.PrestamoDetalleId IS NOT NULL;
 
        /* =========================================================
           ACTUALIZAR SALDO DEL PRESTAMO
           ========================================================= */
        UPDATE pe
        SET
            pe.Saldo =
                CASE 
                    WHEN pe.Saldo - x.TotalPagado < 0 THEN 0
                    ELSE pe.Saldo - x.TotalPagado
                END
        FROM RH.PrestamosEmpleados pe
        INNER JOIN
        (
            SELECT
                PrestamoEmpleadoId,
                SUM(Monto) AS TotalPagado
            FROM #DeduccionesAplicables
            WHERE PrestamoEmpleadoId IS NOT NULL
            GROUP BY PrestamoEmpleadoId
        ) x
            ON x.PrestamoEmpleadoId = pe.Id;
 
        /* =========================================================
           RESULTADO OPCIONAL
           ========================================================= */
        SELECT
            Concepto,
            TipoDeduccion,
            TipoAplicacion,
            Monto,
            MontoBase,
            MontoBono
        FROM #DeduccionesAplicables;
 
    END TRY
    BEGIN CATCH
 
        DECLARE @Mensaje NVARCHAR(MAX) = ERROR_MESSAGE();
        RAISERROR(@Mensaje,16,1);
 
    END CATCH
END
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

        /* =====================================================
           VALIDACIONES
           ===================================================== */

        IF NOT EXISTS
        (
            SELECT 1
            FROM RH.Empleados
            WHERE Id = @EmpleadoId
        )
        BEGIN
            RAISERROR('El empleado no existe.',16,1);
            RETURN;
        END

        IF ISNULL(@Monto,0) <= 0
        BEGIN
            RAISERROR('El monto debe ser mayor a cero.',16,1);
            RETURN;
        END

        IF ISNULL(@Concepto,'') = ''
        BEGIN
            RAISERROR('Debe ingresar un concepto.',16,1);
            RETURN;
        END

        IF @FechaFin IS NULL
        BEGIN
            RAISERROR('Debe ingresar la fecha final.',16,1);
            RETURN;
        END

        IF @FechaFin < @FechaInicio
        BEGIN
            RAISERROR('La fecha final no puede ser menor a la inicial.',16,1);
            RETURN;
        END

        IF @TipoAplicacion NOT IN ('BASE','BONO','MIXTO')
        BEGIN
            RAISERROR('Tipo de aplicación inválido.',16,1);
            RETURN;
        END

        IF @TipoNomina NOT IN ('EMPLEADO','COMISION','PERIODO_PRUEBA')
        BEGIN
            RAISERROR('Tipo de nómina inválido.',16,1);
            RETURN;
        END

        /* =====================================================
           EVITAR DUPLICADOS
           ===================================================== */

        IF EXISTS
        (
            SELECT 1
            FROM RH.Deducciones
            WHERE EmpleadoId = @EmpleadoId
              AND TipoDeduccion = 'CICLICA'
              AND Concepto = @Concepto
              AND FechaInicio = @FechaInicio
              AND FechaFin = @FechaFin
              AND ISNULL(TipoNomina, 'EMPLEADO') = @TipoNomina
              AND Activa = 1
        )
        BEGIN
            RAISERROR('Ya existe una deducción cíclica similar.',16,1);
            RETURN;
        END

        /* =====================================================
           INSERTAR
           ===================================================== */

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

        SELECT
            Mensaje = 'Deducción cíclica registrada correctamente.';

    END TRY
    BEGIN CATCH

        DECLARE @Error NVARCHAR(MAX);

        SET @Error = ERROR_MESSAGE();

        RAISERROR(@Error,16,1);

    END CATCH

END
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

        /* =========================================================
           VALIDACIONES
           ========================================================= */

        IF NOT EXISTS
        (
            SELECT 1
            FROM RH.Empleados
            WHERE Id = @EmpleadoId
        )
        BEGIN
            RAISERROR('El empleado no existe.',16,1);
            RETURN;
        END

        IF ISNULL(@Monto,0) <= 0
        BEGIN
            RAISERROR('El monto debe ser mayor a cero.',16,1);
            RETURN;
        END

        IF ISNULL(@Concepto,'') = ''
        BEGIN
            RAISERROR('Debe ingresar un concepto.',16,1);
            RETURN;
        END

        IF @TipoAplicacion NOT IN ('BASE','BONO','MIXTO')
        BEGIN
            RAISERROR('Tipo de aplicación inválido.',16,1);
            RETURN;
        END

        IF @TipoNomina NOT IN ('EMPLEADO','COMISION','PERIODO_PRUEBA')
        BEGIN
            RAISERROR('Tipo de nómina inválido.',16,1);
            RETURN;
        END

        /* =========================================================
           EVITAR DUPLICADOS EXACTOS
           ========================================================= */

        IF EXISTS
        (
            SELECT 1
            FROM RH.Deducciones
            WHERE EmpleadoId = @EmpleadoId
              AND Fecha = @Fecha
              AND Monto = @Monto
              AND Concepto = @Concepto
              AND TipoAplicacion = @TipoAplicacion
              AND ISNULL(TipoNomina, 'EMPLEADO') = @TipoNomina
              AND Aprobado = 1
        )
        BEGIN
            RAISERROR('Ya existe una deducción similar registrada.',16,1);
            RETURN;
        END

        /* =========================================================
           INSERTAR DEDUCCION
           ========================================================= */

        INSERT INTO RH.Deducciones
        (
            EmpleadoId,
            Fecha,
            Monto,
            Concepto,
            AfectaIR,
            Aprobado,
            TipoAplicacion,
            TipoNomina,
            PrestacionesLey,
            MontoAplicadoBase,
            MontoAplicadoBono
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
            @TipoNomina,
            ISNULL(@PrestacionesLey,0),
            0,
            0
        );

        DECLARE @DeduccionId INT;

        SET @DeduccionId = SCOPE_IDENTITY();

        /* =========================================================
           RESULTADO
           ========================================================= */

        SELECT
            d.Id,
            d.EmpleadoId,
            e.CodigoEmpleado,
            Empleado =
                e.Nombres + ' ' + e.Apellidos,
            d.Fecha,
            d.Monto,
            d.Concepto,
            d.TipoAplicacion,
            d.TipoNomina,
            d.PrestacionesLey,
            d.AfectaIR,
            d.Aprobado
        FROM RH.Deducciones d
        INNER JOIN RH.Empleados e
            ON e.Id = d.EmpleadoId
        WHERE d.Id = @DeduccionId;

    END TRY
    BEGIN CATCH

        DECLARE @MensajeError NVARCHAR(MAX);

        SET @MensajeError = ERROR_MESSAGE();

        RAISERROR(@MensajeError,16,1);

    END CATCH

END
GO

CREATE OR ALTER PROCEDURE [RH].[SP_DescartarDeduccion]
(
    @DeduccionId INT,
    @Motivo NVARCHAR(500) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS
    (
        SELECT 1
        FROM RH.Deducciones
        WHERE Id = @DeduccionId
    )
    BEGIN
        RAISERROR('La deduccion no existe.',16,1);
        RETURN;
    END

    UPDATE RH.Deducciones
    SET
        Activa = 0,
        Aprobado = 0,
        MontoAplicadoBase = 0,
        MontoAplicadoBono = 0,
        Observacion =
            CASE
                WHEN ISNULL(@Motivo,'') = '' THEN Observacion
                WHEN ISNULL(Observacion,'') = '' THEN CONCAT('DESCARTADA: ', @Motivo)
                ELSE CONCAT(Observacion, ' | DESCARTADA: ', @Motivo)
            END
    WHERE Id = @DeduccionId;
END
GO

CREATE OR ALTER PROCEDURE [RH].[sp_AplicarCuotaPrestamoNomina]
    @NominaEmpleadoId INT,
    @EmpleadoId INT,
    @FechaProceso DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        IF @FechaProceso IS NULL
            SET @FechaProceso = CONVERT(DATE, GETDATE());

        DECLARE @PrestamoDetalleId INT;
        DECLARE @PrestamoEmpleadoId INT;
        DECLARE @Monto DECIMAL(18,2);
        DECLARE @EstadoGeneradoId INT = NULL;
        DECLARE @EstadoAprobadoId INT = NULL;

        SELECT @EstadoGeneradoId = Id
        FROM RH.EstadoProcesoRH
        WHERE Codigo = 'GENERADO';

        SELECT @EstadoAprobadoId = Id
        FROM RH.EstadoProcesoRH
        WHERE Codigo = 'APROBADO';

        SELECT TOP 1
            @PrestamoDetalleId = PD.Id,
            @PrestamoEmpleadoId = PE.Id,
            @Monto = PD.Monto - PD.MontoPagado
        FROM RH.PrestamosDetalle PD
        INNER JOIN RH.PrestamosEmpleados PE ON PE.Id = PD.PrestamoEmpleadoId
        WHERE PE.EmpleadoId = @EmpleadoId
          AND PE.Saldo > 0
          AND PE.EstadoProcesoId IN (ISNULL(@EstadoGeneradoId, -1), ISNULL(@EstadoAprobadoId, -1))
          AND PD.Pagado = 0
          AND PD.FechaVencimiento <= @FechaProceso
        ORDER BY PD.FechaVencimiento, PD.NumeroCuota;

        IF @PrestamoDetalleId IS NULL
        BEGIN
            SELECT CAST(0 AS BIT) AS Aplicado, CAST(0 AS DECIMAL(18,2)) AS Monto;
            RETURN;
        END

        BEGIN TRAN;

        EXEC RH.sp_InsertarDetalleNomina
            @NominaEmpleadoId = @NominaEmpleadoId,
            @CodigoConcepto = 'PRESTAMO',
            @Monto = @Monto,
            @Cantidad = 1,
            @ValorUnitario = @Monto,
            @Descripcion = 'Cuota de prestamo empleado',
            @Referencia = 'PRESTAMO_EMPLEADO',
            @FechaMovimiento = @FechaProceso;

        UPDATE RH.PrestamosDetalle
        SET MontoPagado = Monto,
            Pagado = 1,
            FechaPago = @FechaProceso,
            NominaEmpleadoId = @NominaEmpleadoId
        WHERE Id = @PrestamoDetalleId;

        UPDATE RH.PrestamosEmpleados
        SET Saldo = CASE WHEN Saldo - @Monto < 0 THEN 0 ELSE Saldo - @Monto END
        WHERE Id = @PrestamoEmpleadoId;

        EXEC RH.sp_RecalcularTotalesNominaEmpleado @NominaEmpleadoId = @NominaEmpleadoId;

        COMMIT;

        SELECT CAST(1 AS BIT) AS Aplicado, @Monto AS Monto;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        THROW;
    END CATCH
END
GO
-- =====================================================
-- Frecuencia de pago de préstamos: quincenal
CREATE OR ALTER PROCEDURE [RH].[sp_CrearPrestamoEmpleado]
(
    @EmpleadoId INT,
    @Monto DECIMAL(18,2),
    @Cuotas INT,
    @Fecha DATE,

    @Frecuencia VARCHAR(20) = 'QUINCENAL',

    @Observacion NVARCHAR(500) = NULL,
    @UsuarioId UNIQUEIDENTIFIER = NULL
)
AS
BEGIN

    SET NOCOUNT ON;

    BEGIN TRY

        /* =====================================================
           VALIDACIONES
           ===================================================== */

        IF NOT EXISTS
        (
            SELECT 1
            FROM RH.Empleados
            WHERE Id = @EmpleadoId
        )
        BEGIN
            RAISERROR('El empleado no existe.',16,1);
            RETURN;
        END

        IF ISNULL(@Monto,0) <= 0
        BEGIN
            RAISERROR('El monto debe ser mayor a cero.',16,1);
            RETURN;
        END

        IF ISNULL(@Cuotas,0) <= 0
        BEGIN
            RAISERROR('Las cuotas deben ser mayor a cero.',16,1);
            RETURN;
        END

        IF @Frecuencia NOT IN
        (
            'SEMANAL',
            'QUINCENAL',
            'MENSUAL'
        )
        BEGIN
            RAISERROR('Frecuencia inválida.',16,1);
            RETURN;
        END

        /* =====================================================
           VARIABLES
           ===================================================== */

        DECLARE @PrestamoId INT;
        DECLARE @EstadoGeneradoId INT = NULL;

        DECLARE @MontoCuota DECIMAL(18,2);

        DECLARE @CuotaActual INT = 1;

        DECLARE @FechaVencimiento DATE;

        DECLARE @FechaBase DATE;

        DECLARE @MontoRestante DECIMAL(18,2);

        SELECT @EstadoGeneradoId = Id
        FROM RH.EstadoProcesoRH
        WHERE Codigo = 'GENERADO';

        /* =====================================================
           CALCULO CUOTA
           ===================================================== */

        SET @MontoCuota =
            ROUND(@Monto / @Cuotas,2);

        SET @MontoRestante = @Monto;

        SET @FechaBase = @Fecha;

        /* =====================================================
           CREAR PRESTAMO
           ===================================================== */

        INSERT INTO RH.PrestamosEmpleados
        (
            EmpleadoId,
            Fecha,
            Monto,
            Cuotas,
            CuotaMonto,
            Saldo,
            EstadoProcesoId,
            Observacion,
            CreadoPorId,
            Frecuencia
        )
        VALUES
        (
            @EmpleadoId,
            @Fecha,
            @Monto,
            @Cuotas,
            @MontoCuota,
            @Monto,
            ISNULL(@EstadoGeneradoId, 1),
            @Observacion,
            @UsuarioId,
            @Frecuencia
        );

        SET @PrestamoId = SCOPE_IDENTITY();

        /* =====================================================
           GENERAR CUOTAS
           ===================================================== */

        WHILE @CuotaActual <= @Cuotas
        BEGIN

            /* ================================================
               SEMANAL
               ================================================ */

            IF @Frecuencia = 'SEMANAL'
            BEGIN

                SET @FechaVencimiento =
                    DATEADD(DAY,7,@FechaBase);

                SET @FechaBase = @FechaVencimiento;

            END

            /* ================================================
               QUINCENAL
               15 Y ULTIMO DIA DEL MES
               ================================================ */

            IF @Frecuencia = 'QUINCENAL'
            BEGIN

                IF DAY(@FechaBase) < 15
                BEGIN

                    SET @FechaVencimiento =
                        DATEFROMPARTS
                        (
                            YEAR(@FechaBase),
                            MONTH(@FechaBase),
                            15
                        );

                END
                ELSE
                BEGIN

                    SET @FechaVencimiento =
                        EOMONTH(@FechaBase);

                END

                SET @FechaBase =
                    DATEADD(DAY,1,@FechaVencimiento);

            END

            /* ================================================
               MENSUAL
               ================================================ */

            IF @Frecuencia = 'MENSUAL'
            BEGIN

                SET @FechaVencimiento =
                    EOMONTH(@FechaBase);

                SET @FechaBase =
                    DATEADD(DAY,1,@FechaVencimiento);

            END

            /* ================================================
               AJUSTE ULTIMA CUOTA
               ================================================ */

            DECLARE @MontoCuotaActual DECIMAL(18,2);

            SET @MontoCuotaActual = @MontoCuota;

            IF @CuotaActual = @Cuotas
            BEGIN

                SET @MontoCuotaActual =
                    @MontoRestante;

            END

            /* ================================================
               INSERTAR CUOTA
               ================================================ */

            INSERT INTO RH.PrestamosDetalle
            (
                PrestamoEmpleadoId,
                NumeroCuota,
                FechaVencimiento,
                Monto,
                MontoPagado,
                Pagado
            )
            VALUES
            (
                @PrestamoId,
                @CuotaActual,
                @FechaVencimiento,
                @MontoCuotaActual,
                0,
                0
            );

            /* ================================================
               SIGUIENTE
               ================================================ */

            SET @MontoRestante =
                @MontoRestante - @MontoCuotaActual;

            SET @CuotaActual =
                @CuotaActual + 1;

        END

        /* =====================================================
           RESULTADO
           ===================================================== */

        SELECT
            pe.Id,
            pe.EmpleadoId,

            Empleado =
                e.Nombres + ' ' + e.Apellidos,

            pe.Monto,
            pe.Cuotas,
            pe.CuotaMonto,
            pe.Saldo,
            pe.Fecha,

            Frecuencia = @Frecuencia,

            pe.Observacion

        FROM RH.PrestamosEmpleados pe

        INNER JOIN RH.Empleados e
            ON e.Id = pe.EmpleadoId

        WHERE pe.Id = @PrestamoId;

    END TRY
    BEGIN CATCH

        DECLARE @Error NVARCHAR(MAX);

        SET @Error = ERROR_MESSAGE();

        RAISERROR(@Error,16,1);

    END CATCH

END
GO
