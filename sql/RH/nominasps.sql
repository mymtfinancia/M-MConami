IF OBJECT_ID('RH.Deducciones', 'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('RH.Deducciones', 'EstadoProcesoId') IS NULL
        ALTER TABLE RH.Deducciones ADD EstadoProcesoId INT NULL;

    IF COL_LENGTH('RH.Deducciones', 'CreadoPorId') IS NULL
        ALTER TABLE RH.Deducciones ADD CreadoPorId UNIQUEIDENTIFIER NULL;

    IF COL_LENGTH('RH.Deducciones', 'CreadoEn') IS NULL
        ALTER TABLE RH.Deducciones ADD CreadoEn DATETIME2(0) NULL;

    IF COL_LENGTH('RH.Deducciones', 'RevisadoPorId') IS NULL
        ALTER TABLE RH.Deducciones ADD RevisadoPorId UNIQUEIDENTIFIER NULL;

    IF COL_LENGTH('RH.Deducciones', 'RevisadoEn') IS NULL
        ALTER TABLE RH.Deducciones ADD RevisadoEn DATETIME2(0) NULL;

    IF COL_LENGTH('RH.Deducciones', 'ObservacionRevision') IS NULL
        ALTER TABLE RH.Deducciones ADD ObservacionRevision NVARCHAR(500) NULL;
END
GO

ALTER   PROCEDURE [RH].[sp_AplicarCuotaPrestamoNomina]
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
ALTER   PROCEDURE [RH].[SP_AplicarDeduccionesNomina]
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
CREATE OR ALTER PROCEDURE [RH].[SP_SincronizarBonificacionesComisionNomina]
(
    @NominaPeriodoId INT
)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE
        @FechaInicio DATE,
        @FechaFin DATE,
        @TipoNomina VARCHAR(20);

    SELECT
        @FechaInicio = FechaInicio,
        @FechaFin = FechaFin,
        @TipoNomina = ISNULL(TipoNomina, 'EMPLEADO')
    FROM RH.NominaPeriodos
    WHERE Id = @NominaPeriodoId;

    SET @TipoNomina = UPPER(LTRIM(RTRIM(ISNULL(@TipoNomina, 'EMPLEADO'))));

    IF @FechaInicio IS NULL OR @FechaFin IS NULL
        RETURN;

    IF @TipoNomina <> 'COMISION'
        RETURN;

    /* =========================================================
       LIMPIEZA DE REGISTROS AUTOMATICOS DEL PERIODO
       No toca bonificaciones manuales.
       ========================================================= */
    DELETE B
    FROM RH.Bonificaciones B
    WHERE B.TipoNomina = 'COMISION'
      AND ISNULL(B.TipoBonificacion, 'UNICA') = 'UNICA'
      AND B.Fecha BETWEEN @FechaInicio AND @FechaFin
      AND
      (
          ISNULL(B.Observacion, '') LIKE N'AUTO_COMISION_RH:%'
          OR ISNULL(B.Observacion, '') LIKE N'AUTO_VIATICO_EXTRA_COMISION:%'
          OR ISNULL(B.Observacion, '') LIKE N'AUTO_VIATICO_EXTRA |%'
      );

    ;WITH ViaticosDuplicados AS
    (
        SELECT
            B.Id,
            ROW_NUMBER() OVER
            (
                PARTITION BY B.EmpleadoId, B.Fecha, B.Monto, B.Concepto, B.TipoAplicacion, B.TipoNomina
                ORDER BY B.Id DESC
            ) AS Fila
        FROM RH.Bonificaciones B
        WHERE B.TipoNomina = 'COMISION'
          AND ISNULL(B.TipoBonificacion, 'UNICA') = 'UNICA'
          AND B.Fecha BETWEEN @FechaInicio AND @FechaFin
          AND ISNULL(B.Activa, 1) = 1
          AND UPPER(LTRIM(RTRIM(ISNULL(B.Concepto, '')))) = N'VIATICO EXTRA'
          AND UPPER(LTRIM(RTRIM(ISNULL(B.TipoAplicacion, '')))) = N'BONO'
    )
    DELETE B
    FROM RH.Bonificaciones B
    INNER JOIN ViaticosDuplicados D
        ON D.Id = B.Id
    WHERE D.Fila > 1;

    UPDATE B
    SET
        B.Monto = ISNULL(E.ViaticoExtra, 0),
        B.Habitual = 0,
        B.AfectaINSS = 0,
        B.AfectaIR = 0,
        B.Aprobado = 1,
        B.AfectaPrestaciones = 1,
        B.Observacion = CONCAT(N'AUTO_VIATICO_EXTRA_COMISION:', E.Id),
        B.FechaInicio = NULL,
        B.FechaFin = NULL,
        B.Activa = 1
    FROM RH.Bonificaciones B
    INNER JOIN RH.Empleados E
        ON E.Id = B.EmpleadoId
    WHERE B.TipoNomina = 'COMISION'
      AND ISNULL(B.TipoBonificacion, 'UNICA') = 'UNICA'
      AND B.Fecha = @FechaInicio
      AND UPPER(LTRIM(RTRIM(ISNULL(B.Concepto, '')))) = N'VIATICO EXTRA'
      AND UPPER(LTRIM(RTRIM(ISNULL(B.TipoAplicacion, '')))) = N'BONO'
      AND E.EstadoId = 2
      AND ISNULL(E.ViaticoExtra, 0) > 0;

    /* =========================================================
       COMISION TITULAR DESDE REVISION RH
       Si EmpleadoId es NULL no crea registro.
       ========================================================= */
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
    SELECT
        R.EmpleadoId,
        CASE
            WHEN R.FechaComision BETWEEN @FechaInicio AND @FechaFin THEN R.FechaComision
            ELSE @FechaFin
        END,
        ISNULL(R.MontoTitular, 0),
        N'Comision',
        0,
        0,
        0,
        1,
        'BONO',
        'COMISION',
        1,
        CONCAT(N'AUTO_COMISION_RH:TITULAR:', R.ComisionMensualId),
        'UNICA',
        NULL,
        NULL,
        1
    FROM Comisiones.ComisionesRevisionRH R
    WHERE R.FechaComision BETWEEN @FechaInicio AND @FechaFin
      AND R.EmpleadoId IS NOT NULL
      AND ISNULL(R.MontoTitular, 0) > 0;

    /* =========================================================
       COMISION DE APOYO DESDE REVISION RH
       Si EmpleadoApoyoId no es NULL crea la linea de apoyo.
       ========================================================= */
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
    SELECT
        R.EmpleadoApoyoId,
        CASE
            WHEN R.FechaComision BETWEEN @FechaInicio AND @FechaFin THEN R.FechaComision
            ELSE @FechaFin
        END,
        ISNULL(R.MontoApoyo, 0),
        N'Comision apoyo',
        0,
        0,
        0,
        1,
        'BONO',
        'COMISION',
        1,
        CONCAT(N'AUTO_COMISION_RH:APOYO:', R.ComisionMensualId),
        'UNICA',
        NULL,
        NULL,
        1
    FROM Comisiones.ComisionesRevisionRH R
    WHERE R.FechaComision BETWEEN @FechaInicio AND @FechaFin
      AND R.EmpleadoApoyoId IS NOT NULL
      AND ISNULL(R.MontoApoyo, 0) > 0;

    /* =========================================================
       VIATICO EXTRA AUTOMATICO
       ========================================================= */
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
    SELECT
        E.Id,
        @FechaInicio,
        ISNULL(E.ViaticoExtra, 0),
        N'Viatico extra',
        0,
        0,
        0,
        1,
        'BONO',
        'COMISION',
        1,
        CONCAT(N'AUTO_VIATICO_EXTRA_COMISION:', E.Id),
        'UNICA',
        NULL,
        NULL,
        1
    FROM RH.Empleados E
    WHERE E.EstadoId = 2
      AND ISNULL(E.ViaticoExtra, 0) > 0
      AND NOT EXISTS
      (
          SELECT 1
          FROM RH.Bonificaciones B
          WHERE B.EmpleadoId = E.Id
            AND B.TipoNomina = 'COMISION'
            AND ISNULL(B.TipoBonificacion, 'UNICA') = 'UNICA'
            AND B.Fecha = @FechaInicio
            AND ISNULL(B.Activa, 1) = 1
            AND UPPER(LTRIM(RTRIM(ISNULL(B.Concepto, '')))) = N'VIATICO EXTRA'
            AND UPPER(LTRIM(RTRIM(ISNULL(B.TipoAplicacion, '')))) = N'BONO'
      );
END
GO  

CREATE OR ALTER PROCEDURE [RH].[SP_LimpiarDeduccionesCreditoNomina]
(
    @NominaPeriodoId INT,
    @EmpleadoId INT = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE
        @FechaInicio DATE,
        @FechaFin DATE,
        @TipoNomina VARCHAR(20);

    SELECT
        @FechaInicio = FechaInicio,
        @FechaFin = FechaFin,
        @TipoNomina = ISNULL(TipoNomina, 'EMPLEADO')
    FROM RH.NominaPeriodos
    WHERE Id = @NominaPeriodoId;

    IF @FechaInicio IS NULL OR @FechaFin IS NULL
        RETURN;

    SET @TipoNomina = UPPER(LTRIM(RTRIM(ISNULL(@TipoNomina, 'EMPLEADO'))));

    DELETE D
    FROM RH.Deducciones D
    WHERE ISNULL(D.Referencia, '') LIKE N'AUTO_CREDITO_NOMINA:%'
      AND UPPER(LTRIM(RTRIM(ISNULL(D.TipoNomina, 'EMPLEADO')))) = @TipoNomina
      AND D.Fecha BETWEEN @FechaInicio AND @FechaFin
      AND (@EmpleadoId IS NULL OR D.EmpleadoId = @EmpleadoId);
END
GO

CREATE OR ALTER PROCEDURE [RH].[SP_SincronizarDeduccionesCreditoNomina]
(
    @NominaPeriodoId INT,
    @EmpleadoId INT,
    @FechaInicio DATE,
    @FechaFin DATE,
    @BonoFijoPeriodo DECIMAL(18,2) = 0,
    @DisponibleBase DECIMAL(18,2) = NULL,
    @DisponibleBono DECIMAL(18,2) = NULL,
    @UsuarioId UNIQUEIDENTIFIER = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    IF OBJECT_ID('Credito.Cartera', 'U') IS NULL
       OR OBJECT_ID('Credito.PlanDePago', 'U') IS NULL
        RETURN;

    DECLARE
        @CedulaEmpleado NVARCHAR(50),
        @ExcluirPrestamos BIT = 0,
        @EstadoAprobadoId INT = NULL,
        @TipoNomina VARCHAR(20) = 'EMPLEADO',
        @SaldoColumn SYSNAME,
        @CodigoColumn SYSNAME,
        @IdCreditoColumn SYSNAME,
        @Sql NVARCHAR(MAX);
    DECLARE
        @DisponibleBaseActual DECIMAL(18,2),
        @DisponibleBonoActual DECIMAL(18,2);

    SELECT
        @CedulaEmpleado = Cedula,
        @ExcluirPrestamos = ISNULL(ExcluirPrestamos, 0)
    FROM RH.Empleados
    WHERE Id = @EmpleadoId;

    SELECT @TipoNomina = UPPER(LTRIM(RTRIM(ISNULL(TipoNomina, 'EMPLEADO'))))
    FROM RH.NominaPeriodos
    WHERE Id = @NominaPeriodoId;

    SET @TipoNomina = UPPER(LTRIM(RTRIM(ISNULL(@TipoNomina, 'EMPLEADO'))));

    EXEC RH.SP_LimpiarDeduccionesCreditoNomina
        @NominaPeriodoId = @NominaPeriodoId,
        @EmpleadoId = @EmpleadoId;

    IF ISNULL(@ExcluirPrestamos, 0) = 1
        RETURN;

    IF ISNULL(@CedulaEmpleado, '') = ''
        RETURN;

    SELECT @EstadoAprobadoId = Id
    FROM RH.EstadoProcesoRH
    WHERE Codigo = 'APROBADO';

    SET @SaldoColumn =
        CASE
            WHEN COL_LENGTH('Credito.Cartera', 'Saldo') IS NOT NULL THEN 'Saldo'
            WHEN COL_LENGTH('Credito.Cartera', 'SaldoActual') IS NOT NULL THEN 'SaldoActual'
            ELSE NULL
        END;

    SET @CodigoColumn =
        CASE
            WHEN COL_LENGTH('Credito.Cartera', 'CodCredito') IS NOT NULL THEN 'CodCredito'
            WHEN COL_LENGTH('Credito.Cartera', 'CodigoCredito') IS NOT NULL THEN 'CodigoCredito'
            WHEN COL_LENGTH('Credito.Cartera', 'IdCredito') IS NOT NULL THEN 'IdCredito'
            WHEN COL_LENGTH('Credito.Cartera', 'Id') IS NOT NULL THEN 'Id'
            ELSE NULL
        END;

    SET @IdCreditoColumn =
        CASE
            WHEN COL_LENGTH('Credito.Cartera', 'IdCredito') IS NOT NULL THEN 'IdCredito'
            WHEN COL_LENGTH('Credito.Cartera', 'Id') IS NOT NULL THEN 'Id'
            ELSE NULL
        END;

    IF @SaldoColumn IS NULL OR @CodigoColumn IS NULL OR @IdCreditoColumn IS NULL
        RETURN;

    SET @DisponibleBaseActual = CASE WHEN ISNULL(@DisponibleBase, 999999999.00) < 0 THEN 0 ELSE ISNULL(@DisponibleBase, 999999999.00) END;
    SET @DisponibleBonoActual = CASE WHEN ISNULL(@DisponibleBono, @BonoFijoPeriodo) < 0 THEN 0 ELSE ISNULL(@DisponibleBono, @BonoFijoPeriodo) END;

    CREATE TABLE #CreditosPersonales
    (
        Orden INT NOT NULL,
        CodigoCredito NVARCHAR(100) NOT NULL,
        MontoCuota DECIMAL(18,2) NOT NULL,
        Saldo DECIMAL(18,2) NOT NULL
    );

    SET @Sql = N'
        INSERT INTO #CreditosPersonales
        (
            Orden,
            CodigoCredito,
            MontoCuota,
            Saldo
        )
        SELECT
            ROW_NUMBER() OVER (ORDER BY CONVERT(NVARCHAR(100), C.' + QUOTENAME(@CodigoColumn) + N')) AS Orden,
            CONVERT(NVARCHAR(100), C.' + QUOTENAME(@CodigoColumn) + N') AS CodigoCredito,
            CAST(CASE
                    WHEN C.' + QUOTENAME(@SaldoColumn) + N' <= 0 OR P.Id IS NULL THEN 0
                    WHEN C.' + QUOTENAME(@SaldoColumn) + N' < P.MontoPlanPago
                    THEN C.' + QUOTENAME(@SaldoColumn) + N'
                    ELSE P.MontoPlanPago
                 END AS DECIMAL(18,2)) AS MontoCuota,
            CAST(ISNULL(C.' + QUOTENAME(@SaldoColumn) + N', 0) AS DECIMAL(18,2)) AS Saldo
        FROM Credito.Cartera C
        OUTER APPLY
        (
            SELECT
                MIN(PP.Id) AS Id,
                MIN(PP.NumeroCuota) AS NumeroCuota,
                MIN(PP.FechaPago) AS FechaPago,
                SUM(CASE WHEN ISNULL(PP.MontoPendiente, 0) > 0 THEN PP.MontoPendiente ELSE PP.Cuota END) AS MontoPlanPago
            FROM Credito.PlanDePago PP
            WHERE PP.IdCredito = C.' + QUOTENAME(@IdCreditoColumn) + N'
              AND PP.IdEstadoCuota = 1
              AND CONVERT(DATE, PP.FechaPago) BETWEEN @FechaInicio AND @FechaFin
        ) P
        WHERE REPLACE(REPLACE(ISNULL(C.Cedula, ''''), ''-'', ''''), '' '', '''')
            = REPLACE(REPLACE(ISNULL(@CedulaEmpleado, ''''), ''-'', ''''), '' '', '''')
          AND ISNULL(C.' + QUOTENAME(@SaldoColumn) + N', 0) > 0
          AND P.Id IS NOT NULL';

    EXEC sp_executesql
        @Sql,
        N'@CedulaEmpleado NVARCHAR(50), @FechaInicio DATE, @FechaFin DATE',
        @CedulaEmpleado = @CedulaEmpleado,
        @FechaInicio = @FechaInicio,
        @FechaFin = @FechaFin;

    CREATE TABLE #DeduccionesCredito
    (
        CodigoCredito NVARCHAR(100) NOT NULL,
        Monto DECIMAL(18,2) NOT NULL,
        TipoAplicacion VARCHAR(20) NOT NULL,
        Saldo DECIMAL(18,2) NOT NULL
    );

    DECLARE
        @OrdenCredito INT,
        @CodigoCredito NVARCHAR(100),
        @MontoCuota DECIMAL(18,2),
        @SaldoCredito DECIMAL(18,2),
        @TipoPreferido VARCHAR(20),
        @MontoAplicar DECIMAL(18,2),
        @MontoPendiente DECIMAL(18,2);

    DECLARE curCreditos CURSOR LOCAL FAST_FORWARD FOR
        SELECT Orden, CodigoCredito, MontoCuota, Saldo
        FROM #CreditosPersonales
        WHERE MontoCuota > 0
        ORDER BY Orden;

    OPEN curCreditos;

    FETCH NEXT FROM curCreditos
    INTO @OrdenCredito, @CodigoCredito, @MontoCuota, @SaldoCredito;

    WHILE @@FETCH_STATUS = 0
    BEGIN
        SET @MontoPendiente = @MontoCuota;
        SET @TipoPreferido =
            CASE
                WHEN ISNULL(@BonoFijoPeriodo, 0) <= 0 THEN 'BASE'
                WHEN @OrdenCredito % 2 = 1 THEN 'BONO'
                ELSE 'BASE'
            END;

        IF @TipoPreferido = 'BONO'
        BEGIN
            SET @MontoAplicar =
                CASE
                    WHEN @MontoPendiente <= @DisponibleBonoActual THEN @MontoPendiente
                    ELSE @DisponibleBonoActual
                END;

            IF @MontoAplicar > 0
            BEGIN
                INSERT INTO #DeduccionesCredito (CodigoCredito, Monto, TipoAplicacion, Saldo)
                VALUES (@CodigoCredito, @MontoAplicar, 'BONO', @SaldoCredito);

                SET @DisponibleBonoActual = @DisponibleBonoActual - @MontoAplicar;
                SET @MontoPendiente = @MontoPendiente - @MontoAplicar;
            END;

            SET @MontoAplicar =
                CASE
                    WHEN @MontoPendiente <= @DisponibleBaseActual THEN @MontoPendiente
                    ELSE @DisponibleBaseActual
                END;

            IF @MontoAplicar > 0
            BEGIN
                INSERT INTO #DeduccionesCredito (CodigoCredito, Monto, TipoAplicacion, Saldo)
                VALUES (@CodigoCredito, @MontoAplicar, 'BASE', @SaldoCredito);

                SET @DisponibleBaseActual = @DisponibleBaseActual - @MontoAplicar;
            END;
        END
        ELSE
        BEGIN
            SET @MontoAplicar =
                CASE
                    WHEN @MontoPendiente <= @DisponibleBaseActual THEN @MontoPendiente
                    ELSE @DisponibleBaseActual
                END;

            IF @MontoAplicar > 0
            BEGIN
                INSERT INTO #DeduccionesCredito (CodigoCredito, Monto, TipoAplicacion, Saldo)
                VALUES (@CodigoCredito, @MontoAplicar, 'BASE', @SaldoCredito);

                SET @DisponibleBaseActual = @DisponibleBaseActual - @MontoAplicar;
                SET @MontoPendiente = @MontoPendiente - @MontoAplicar;
            END;

            SET @MontoAplicar =
                CASE
                    WHEN @MontoPendiente <= @DisponibleBonoActual THEN @MontoPendiente
                    ELSE @DisponibleBonoActual
                END;

            IF @MontoAplicar > 0
            BEGIN
                INSERT INTO #DeduccionesCredito (CodigoCredito, Monto, TipoAplicacion, Saldo)
                VALUES (@CodigoCredito, @MontoAplicar, 'BONO', @SaldoCredito);

                SET @DisponibleBonoActual = @DisponibleBonoActual - @MontoAplicar;
            END;
        END;

        FETCH NEXT FROM curCreditos
        INTO @OrdenCredito, @CodigoCredito, @MontoCuota, @SaldoCredito;
    END;

    CLOSE curCreditos;
    DEALLOCATE curCreditos;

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
        Referencia,
        Observacion,
        Activa,
        EstadoProcesoId,
        CreadoPorId,
        CreadoEn
    )
    SELECT
        @EmpleadoId,
        @FechaInicio,
        DC.Monto,
        CONCAT(N'Pago de prestamo - ', DC.CodigoCredito),
        0,
        1,
        DC.TipoAplicacion,
        0,
        0,
        'UNICA',
        @TipoNomina,
        CONCAT(N'AUTO_CREDITO_NOMINA:', DC.CodigoCredito),
        CONCAT(N'AUTO_CREDITO_NOMINA | Credito ', DC.CodigoCredito, N' | Aplicado a ', DC.TipoAplicacion, N' | Saldo: C$ ', CONVERT(NVARCHAR(30), DC.Saldo)),
        1,
        @EstadoAprobadoId,
        @UsuarioId,
        SYSDATETIME()
    FROM #DeduccionesCredito DC
    WHERE DC.Monto > 0;
END
GO

ALTER   PROCEDURE [RH].[SP_CalcularNominaEmpleado]
(
    @NominaPeriodoId INT,
    @EmpleadoId INT,
    @UsuarioId UNIQUEIDENTIFIER,
    @CicloSalarialId INT = 1
)
AS
BEGIN
    SET NOCOUNT ON;
 
    BEGIN TRY
 
        /* =========================================================
           VARIABLES GENERALES
           ========================================================= */
        DECLARE
 
            /* -------------------------
               DATOS BASE
               ------------------------- */
            @SalarioBaseMensual     DECIMAL(18,2),
            @BonoFijoMensual        DECIMAL(18,2),
 
            @FactorProrrateo        DECIMAL(10,6),
            @FactorAnual            INT,
 
            /* -------------------------
               FECHAS EMPLEADO
               ------------------------- */
            @FechaIngreso           DATE,
            @DiasPeriodo            INT,
            @DiasLaboradosPeriodo   INT,
            @EsProporcional         BIT = 0,
 
            /* -------------------------
               VALORES DEL PERIODO
               ------------------------- */
            @SalarioPeriodo         DECIMAL(18,2),
            @BonoFijoPeriodo        DECIMAL(18,2),
 
            @ValorDia               DECIMAL(18,6),
            @ValorHora              DECIMAL(18,6),
 
            /* -------------------------
               INGRESOS VARIABLES
               ------------------------- */
            @MontoHorasExtras       DECIMAL(18,2) = 0,
            @MontoVacaciones        DECIMAL(18,2) = 0,
 
            /* -------------------------
               BONIFICACIONES
               ------------------------- */
            @BonificacionesBase     DECIMAL(18,2) = 0,
            @BonificacionesBono     DECIMAL(18,2) = 0,
            @BonificacionesMixto    DECIMAL(18,2) = 0,
 
            /* -------------------------
               INGRESOS SEGMENTADOS
               ------------------------- */
            @TotalIngresosBase      DECIMAL(18,2) = 0,
            @TotalIngresosBono      DECIMAL(18,2) = 0,
            @TotalIngresos          DECIMAL(18,2) = 0,
 
            /* -------------------------
               DEDUCCIONES
               ------------------------- */
            @INSS                   DECIMAL(18,2) = 0,
            @IR                     DECIMAL(18,2) = 0,
 
            @DeduccionesBase        DECIMAL(18,2) = 0,
            @DeduccionesBono        DECIMAL(18,2) = 0,
 
            @TotalDeduccionesBase   DECIMAL(18,2) = 0,
            @TotalDeduccionesBono   DECIMAL(18,2) = 0,
            @TotalDeducciones       DECIMAL(18,2) = 0,
 
            /* -------------------------
               NETOS
               ------------------------- */
            @NetoBase               DECIMAL(18,2) = 0,
            @NetoBono               DECIMAL(18,2) = 0,
            @NetoPagar              DECIMAL(18,2) = 0,
 
            /* -------------------------
               FECHAS NOMINA
               ------------------------- */
            @FechaInicio            DATE,
            @FechaFin               DATE,
            @TipoNomina             VARCHAR(20),
 
            /* -------------------------
               AUXILIARES
               ------------------------- */
            @NominaEmpleadoId       INT;
 
        /* =========================================================
           VALIDAR PERIODO
           ========================================================= */
        IF NOT EXISTS
        (
            SELECT 1
            FROM RH.NominaPeriodos
            WHERE Id = @NominaPeriodoId
        )
        BEGIN
            RAISERROR('El periodo de nómina no existe.',16,1);
            RETURN;
        END
 
        IF EXISTS
        (
            SELECT 1
            FROM RH.NominaPeriodos
            WHERE Id = @NominaPeriodoId
              AND EstadoId <> 1
        )
        BEGIN
            RAISERROR('El período de nómina no está abierto.',16,1);
            RETURN;
        END
 
        /* =========================================================
           DATOS DEL PERIODO
           ========================================================= */
        SELECT
            @FechaInicio = FechaInicio,
            @FechaFin    = FechaFin,
            @TipoNomina  = ISNULL(TipoNomina, 'EMPLEADO')
        FROM RH.NominaPeriodos
        WHERE Id = @NominaPeriodoId;

        SET @TipoNomina = UPPER(LTRIM(RTRIM(ISNULL(@TipoNomina, 'EMPLEADO'))));

        IF @TipoNomina NOT IN ('EMPLEADO','COMISION','PERIODO_PRUEBA')
        BEGIN
            RAISERROR('Tipo de nomina invalido.',16,1);
            RETURN;
        END
 
        /* =========================================================
           FACTOR PRORRATEO
           ========================================================= */
        SELECT
            @FactorProrrateo = FactorProrrateo
        FROM RH.CiclosSalariales
        WHERE Id = @CicloSalarialId;
 
        IF @FactorProrrateo IS NULL
            SET @FactorProrrateo = 1;
 
        /* =========================================================
           DATOS EMPLEADO
           ========================================================= */
        SELECT
            @SalarioBaseMensual = ISNULL(e.SalarioBase,0),
            @BonoFijoMensual    = ISNULL(e.BonoFijo,0),
            @FechaIngreso       = ISNULL(e.FechaIngreso,e.FechaContratacion)
        FROM RH.Empleados e
        WHERE e.Id = @EmpleadoId
          AND e.EstadoId = 2;
 
        IF @SalarioBaseMensual IS NULL
        BEGIN
            RAISERROR('El empleado no tiene salario configurado.',16,1);
            RETURN;
        END
 
        /* =========================================================
           FACTOR ANUAL IR
           ========================================================= */
        IF @CicloSalarialId = 3
            SET @FactorAnual = 12;
        ELSE IF @CicloSalarialId = 2
            SET @FactorAnual = 24;
        ELSE IF @CicloSalarialId = 1
            SET @FactorAnual = 52;
        ELSE
            SET @FactorAnual = 12;
 
        /* =========================================================
           DIAS DEL PERIODO
           ========================================================= */
        SET @DiasPeriodo =
            DATEDIFF(DAY,@FechaInicio,@FechaFin) + 1;
 
        /* =========================================================
           VALOR DIA / HORA
           ========================================================= */
        SET @ValorDia =
            @SalarioBaseMensual / 30.0;
 
        SET @ValorHora =
            @ValorDia / 8.0;
 
        /* =========================================================
           VALIDAR SI ES PROPORCIONAL POR FECHA INGRESO
           ========================================================= */
        IF @FechaIngreso BETWEEN @FechaInicio AND @FechaFin
        BEGIN
            SET @EsProporcional = 1;
 
            SET @DiasLaboradosPeriodo =
                DATEDIFF(DAY,@FechaIngreso,@FechaFin) + 1;
        END
        ELSE
        BEGIN
            SET @DiasLaboradosPeriodo =
                @DiasPeriodo;
        END
 
        /* =========================================================
           CALCULOS BASE
           ========================================================= */
        IF @EsProporcional = 1
        BEGIN
 
            SET @SalarioPeriodo =
                ROUND
                (
                    @ValorDia * @DiasLaboradosPeriodo
                ,2);
 
            SET @BonoFijoPeriodo =
                ROUND
                (
                    (@BonoFijoMensual / 30.0)
                    * @DiasLaboradosPeriodo
                ,2);
 
        END
        ELSE
        BEGIN
 
            SET @SalarioPeriodo =
                ROUND(@SalarioBaseMensual * @FactorProrrateo, 2);
 
            SET @BonoFijoPeriodo =
                ROUND(@BonoFijoMensual * @FactorProrrateo, 2);
 
        END
 
        IF @TipoNomina = 'COMISION'
        BEGIN
            SET @SalarioPeriodo = 0;
            SET @BonoFijoPeriodo = 0;
        END

        /* =========================================================
           BONIFICACIONES BASE
           ========================================================= */
        SELECT
            @BonificacionesBase =
                ISNULL(SUM(Monto),0)
        FROM RH.Bonificaciones
        WHERE EmpleadoId = @EmpleadoId
          AND Aprobado = 1
          AND ISNULL(Activa, 1) = 1
          AND ISNULL(TipoNomina, 'EMPLEADO') = @TipoNomina
          AND TipoAplicacion = 'BASE'
          AND
          (
              (ISNULL(TipoBonificacion, 'UNICA') = 'UNICA' AND Fecha BETWEEN @FechaInicio AND @FechaFin)
              OR
              (ISNULL(TipoBonificacion, 'UNICA') = 'CICLICA'
               AND @FechaFin >= ISNULL(FechaInicio, Fecha)
               AND @FechaInicio <= ISNULL(FechaFin, @FechaFin))
          );
 
        /* =========================================================
           BONIFICACIONES BONO
           ========================================================= */
        SELECT
            @BonificacionesBono =
                ISNULL(SUM(Monto),0)
        FROM RH.Bonificaciones
        WHERE EmpleadoId = @EmpleadoId
          AND Aprobado = 1
          AND ISNULL(Activa, 1) = 1
          AND ISNULL(TipoNomina, 'EMPLEADO') = @TipoNomina
          AND TipoAplicacion = 'BONO'
          AND
          (
              (ISNULL(TipoBonificacion, 'UNICA') = 'UNICA' AND Fecha BETWEEN @FechaInicio AND @FechaFin)
              OR
              (ISNULL(TipoBonificacion, 'UNICA') = 'CICLICA'
               AND @FechaFin >= ISNULL(FechaInicio, Fecha)
               AND @FechaInicio <= ISNULL(FechaFin, @FechaFin))
          );

        /* =========================================================
           BONIFICACIONES MIXTAS
           ========================================================= */
        SELECT
            @BonificacionesMixto =
                ISNULL(SUM(Monto),0)
        FROM RH.Bonificaciones
        WHERE EmpleadoId = @EmpleadoId
          AND Aprobado = 1
          AND ISNULL(Activa, 1) = 1
          AND ISNULL(TipoNomina, 'EMPLEADO') = @TipoNomina
          AND TipoAplicacion = 'MIXTO'
          AND
          (
              (ISNULL(TipoBonificacion, 'UNICA') = 'UNICA' AND Fecha BETWEEN @FechaInicio AND @FechaFin)
              OR
              (ISNULL(TipoBonificacion, 'UNICA') = 'CICLICA'
               AND @FechaFin >= ISNULL(FechaInicio, Fecha)
               AND @FechaInicio <= ISNULL(FechaFin, @FechaFin))
          );

        IF ISNULL(@BonificacionesMixto, 0) > 0
        BEGIN
            IF ISNULL(@SalarioPeriodo, 0) + ISNULL(@BonoFijoPeriodo, 0) > 0
            BEGIN
                SET @BonificacionesBase =
                    @BonificacionesBase
                    + ROUND((ISNULL(@SalarioPeriodo, 0) / (ISNULL(@SalarioPeriodo, 0) + ISNULL(@BonoFijoPeriodo, 0))) * @BonificacionesMixto, 2);

                SET @BonificacionesBono =
                    @BonificacionesBono
                    + (@BonificacionesMixto - ROUND((ISNULL(@SalarioPeriodo, 0) / (ISNULL(@SalarioPeriodo, 0) + ISNULL(@BonoFijoPeriodo, 0))) * @BonificacionesMixto, 2));
            END
            ELSE
            BEGIN
                SET @BonificacionesBono = @BonificacionesBono + @BonificacionesMixto;
            END
        END
 
        /* =========================================================
           INGRESOS BASE
           ========================================================= */
        SET @TotalIngresosBase =
              ISNULL(@SalarioPeriodo,0)
            + ISNULL(@BonificacionesBase,0);
 
        /* =========================================================
           INGRESOS BONO
           ========================================================= */
        SET @TotalIngresosBono =
              ISNULL(@BonoFijoPeriodo,0)
            + ISNULL(@BonificacionesBono,0);
 
        /* =========================================================
           TOTAL INGRESOS
           ========================================================= */
        SET @TotalIngresos =
              @TotalIngresosBase
            + @TotalIngresosBono;

        IF @TipoNomina = 'COMISION' AND @TotalIngresos <= 0
            RETURN;
 
        /* =========================================================
           INSERT CABECERA NOMINA EMPLEADO
           ========================================================= */
        INSERT INTO RH.NominaEmpleados
        (
            NominaPeriodoId,
            EmpleadoId,
 
            SalarioBase,
            BonoFijo,
 
            TotalIngresosBase,
            TotalIngresosBono,
            TotalIngresos,
 
            TotalDeduccionesBase,
            TotalDeduccionesBono,
            TotalDeducciones,
 
            NetoBase,
            NetoBono,
            NetoPagar
        )
        VALUES
        (
            @NominaPeriodoId,
            @EmpleadoId,
 
            @SalarioPeriodo,
            @BonoFijoPeriodo,
 
            @TotalIngresosBase,
            @TotalIngresosBono,
            @TotalIngresos,
 
            0,
            0,
            0,
 
            0,
            0,
            0
        );
 
        SET @NominaEmpleadoId = SCOPE_IDENTITY();
 
        IF @TipoNomina IN ('EMPLEADO','PERIODO_PRUEBA')
        BEGIN
            /* =========================================================
               INSS
               ========================================================= */
            EXEC RH.SP_GenerarINSS
                @NominaEmpleadoId,
                @EmpleadoId,
                @INSS OUTPUT;
 
            /* =========================================================
               IR
               ========================================================= */
            EXEC RH.SP_GenerarIR
                @NominaEmpleadoId,
                @EmpleadoId,
                @IR OUTPUT;

            /* =========================================================
               CREDITOS PERSONALES AUTOMATICOS
               Se regeneran en cada calculo para reflejar cuotas/saldos
               actualizados.
               ========================================================= */
			DECLARE @DisponibleBase DECIMAL(18,2);

			SET @DisponibleBase =
				@TotalIngresosBase
				- ISNULL(@INSS,0)
				- ISNULL(@IR,0);

            EXEC RH.SP_SincronizarDeduccionesCreditoNomina
                @NominaPeriodoId = @NominaPeriodoId,
                @EmpleadoId = @EmpleadoId,
                @FechaInicio = @FechaInicio,
                @FechaFin = @FechaFin,
                @BonoFijoPeriodo = @BonoFijoPeriodo,
                @DisponibleBase = @DisponibleBase,
                @DisponibleBono = @TotalIngresosBono,
                @UsuarioId = @UsuarioId;
 
        END

        /* =========================================================
           MOTOR DE DEDUCCIONES
           UNICAS / CICLICAS / CUOTAS / PORCENTUALES
           BASE / BONO / MIXTO
           Aplica tambien a COMISION cuando existan ingresos.
           ========================================================= */
        EXEC RH.SP_AplicarDeduccionesNomina
            @NominaEmpleadoId = @NominaEmpleadoId,
            @EmpleadoId = @EmpleadoId,
            @FechaInicio = @FechaInicio,
            @FechaFin = @FechaFin,

            @TotalIngresosBase = @TotalIngresosBase,
            @TotalIngresosBono = @TotalIngresosBono,

            @DeduccionesBase = @DeduccionesBase OUTPUT,
            @DeduccionesBono = @DeduccionesBono OUTPUT,
            @TipoNomina = @TipoNomina;
 
        /* =========================================================
           TOTALES DEDUCCIONES
           ========================================================= */
        SET @TotalDeduccionesBase =
              ISNULL(@INSS,0)
            + ISNULL(@IR,0)
            + ISNULL(@DeduccionesBase,0);
 
        SET @TotalDeduccionesBono =
              ISNULL(@DeduccionesBono,0);
 
        SET @TotalDeducciones =
              @TotalDeduccionesBase
            + @TotalDeduccionesBono;
 
        /* =========================================================
           NETOS
           ========================================================= */
        SET @NetoBase =
              @TotalIngresosBase
            - @TotalDeduccionesBase;
 
        SET @NetoBono =
              @TotalIngresosBono
            - @TotalDeduccionesBono;
 
        SET @NetoPagar =
              @NetoBase
            + @NetoBono;
 
        IF @NetoPagar < 0
            SET @NetoPagar = 0;
 
        /* =========================================================
           UPDATE FINAL
           ========================================================= */
        UPDATE RH.NominaEmpleados
        SET
            TotalIngresosBase     = @TotalIngresosBase,
            TotalIngresosBono     = @TotalIngresosBono,
            TotalIngresos         = @TotalIngresos,
 
            TotalDeduccionesBase  = @TotalDeduccionesBase,
            TotalDeduccionesBono  = @TotalDeduccionesBono,
            TotalDeducciones      = @TotalDeducciones,
 
            NetoBase              = @NetoBase,
            NetoBono              = @NetoBono,
            NetoPagar             = @NetoPagar
        WHERE Id = @NominaEmpleadoId;

        /* =========================================================
           RESULTADO
           ========================================================= */
        SELECT
            @NominaEmpleadoId AS NominaEmpleadoId,
            @NominaPeriodoId AS NominaPeriodoId,
            @EmpleadoId AS EmpleadoId,
 
            @SalarioPeriodo AS SalarioBase,
            @BonoFijoPeriodo AS BonoFijo,
 
            @TotalIngresosBase AS TotalIngresosBase,
            @TotalIngresosBono AS TotalIngresosBono,
            @TotalIngresos AS TotalIngresos,
 
            @INSS AS INSS,
            @IR AS IR,
 
            @DeduccionesBase AS DeduccionesBase,
            @DeduccionesBono AS DeduccionesBono,
 
            @TotalDeduccionesBase AS TotalDeduccionesBase,
            @TotalDeduccionesBono AS TotalDeduccionesBono,
            @TotalDeducciones AS TotalDeducciones,
 
            @NetoBase AS NetoBase,
            @NetoBono AS NetoBono,
            @NetoPagar AS NetoPagar;
 
    END TRY
    BEGIN CATCH
 
        DECLARE @MensajeError NVARCHAR(MAX);
 
        SET @MensajeError = ERROR_MESSAGE();
 
        RAISERROR(@MensajeError,16,1);
 
    END CATCH
 
END
GO
ALTER PROCEDURE [RH].[SP_CalcularNominaPeriodo]
(
    @NominaPeriodoId INT,
    @UsuarioId UNIQUEIDENTIFIER
)
AS
BEGIN

    SET NOCOUNT ON;

    /* ==========================================
       VALIDAR PERIODO
    ========================================== */

    IF EXISTS
    (
        SELECT 1
        FROM RH.NominaPeriodos
        WHERE Id = @NominaPeriodoId
          AND EstadoId <> 1
    )
    BEGIN

        RAISERROR('El período de nómina no está abierto.',16,1);
        RETURN;

    END

    /* ==========================================
       ELIMINAR CALCULOS ANTERIORES
       ORDEN IMPORTANTE POR FK
    ========================================== */

    -- IR
    DELETE ir
    FROM RH.IR_Movimientos ir
    INNER JOIN RH.NominaEmpleados ne
        ON ne.Id = ir.NominaEmpleadoId
    WHERE ne.NominaPeriodoId = @NominaPeriodoId;

    -- INSS
    DELETE im
    FROM RH.INSS_Movimientos im
    INNER JOIN RH.NominaEmpleados ne
        ON ne.Id = im.NominaEmpleadoId
    WHERE ne.NominaPeriodoId = @NominaPeriodoId;

    -- DETALLE NOMINA
    DELETE nd
    FROM RH.NominaDetalle nd
    INNER JOIN RH.NominaEmpleados ne
        ON ne.Id = nd.NominaEmpleadoId
    WHERE ne.NominaPeriodoId = @NominaPeriodoId;

    -- COLA DE COLILLAS WHATSAPP
    DELETE cwq
    FROM RH.ColillaWhatsappQueue cwq
    INNER JOIN RH.NominaEmpleados ne
        ON ne.Id = cwq.NominaEmpleadoId
    WHERE ne.NominaPeriodoId = @NominaPeriodoId;

    DELETE
    FROM RH.ColillaWhatsappQueue
    WHERE NominaPeriodoId = @NominaPeriodoId;

    -- DEDUCCIONES AUTOMATICAS DE CREDITOS PERSONALES
    EXEC RH.SP_LimpiarDeduccionesCreditoNomina
        @NominaPeriodoId = @NominaPeriodoId;

    -- NOMINA EMPLEADO
    DELETE
    FROM RH.NominaEmpleados
    WHERE NominaPeriodoId = @NominaPeriodoId;

    /* ==========================================
       VARIABLES
    ========================================== */

    DECLARE @EmpleadoId INT;
    DECLARE @CicloSalarialId INT;
    DECLARE @TipoNomina VARCHAR(20);

    SELECT
        @CicloSalarialId = CicloSalarialId,
        @TipoNomina = ISNULL(TipoNomina, 'EMPLEADO')
    FROM RH.NominaPeriodos
    WHERE Id = @NominaPeriodoId;

    SET @TipoNomina = UPPER(LTRIM(RTRIM(ISNULL(@TipoNomina, 'EMPLEADO'))));

    EXEC RH.SP_SincronizarBonificacionesComisionNomina
        @NominaPeriodoId = @NominaPeriodoId;

    /* ==========================================
       CURSOR EMPLEADOS
    ========================================== */

    DECLARE cur_empleados CURSOR FOR

    SELECT
        Id
    FROM RH.Empleados
    WHERE EstadoId = 2 -- Activo
      AND
      (
          (@TipoNomina = 'EMPLEADO' AND ISNULL(PeriodoPrueba, 0) = 0)
          OR (@TipoNomina = 'PERIODO_PRUEBA' AND ISNULL(PeriodoPrueba, 0) = 1)
          OR (@TipoNomina = 'COMISION')
      );

    OPEN cur_empleados;

    FETCH NEXT FROM cur_empleados
    INTO @EmpleadoId;

    WHILE @@FETCH_STATUS = 0
    BEGIN

        EXEC RH.SP_CalcularNominaEmpleado
            @NominaPeriodoId,
            @EmpleadoId,
            @UsuarioId;

        FETCH NEXT FROM cur_empleados
        INTO @EmpleadoId;

    END

    CLOSE cur_empleados;
    DEALLOCATE cur_empleados;

END
GO
ALTER PROCEDURE [RH].[SP_CerrarPeriodoNomina]
(
    @NominaPeriodoId INT,
    @UsuarioId UNIQUEIDENTIFIER
)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE
        @FechaInicio DATE,
        @FechaFin DATE,
        @TipoNomina VARCHAR(20);

    SELECT
        @FechaInicio = FechaInicio,
        @FechaFin = FechaFin,
        @TipoNomina = ISNULL(TipoNomina, 'EMPLEADO')
    FROM RH.NominaPeriodos
    WHERE Id = @NominaPeriodoId;

    IF @FechaInicio IS NULL OR @FechaFin IS NULL
    BEGIN
        RAISERROR('No existe el periodo de nomina indicado.',16,1);
        RETURN;
    END

    UPDATE D
    SET D.Activa = 0
    FROM RH.Deducciones D
    INNER JOIN RH.NominaEmpleados NE
        ON NE.EmpleadoId = D.EmpleadoId
       AND NE.NominaPeriodoId = @NominaPeriodoId
    WHERE D.Aprobado = 1
      AND ISNULL(D.Activa, 1) = 1
      AND ISNULL(D.TipoDeduccion, 'UNICA') = 'UNICA'
      AND ISNULL(D.TipoNomina, 'EMPLEADO') = @TipoNomina
      AND D.Fecha BETWEEN @FechaInicio AND @FechaFin;

    UPDATE B
    SET B.Activa = 0
    FROM RH.Bonificaciones B
    INNER JOIN RH.NominaEmpleados NE
        ON NE.EmpleadoId = B.EmpleadoId
       AND NE.NominaPeriodoId = @NominaPeriodoId
    WHERE B.Aprobado = 1
      AND ISNULL(B.Activa, 1) = 1
      AND ISNULL(B.TipoNomina, 'EMPLEADO') = @TipoNomina
      AND ISNULL(B.TipoBonificacion, 'UNICA') = 'UNICA'
      AND B.Fecha BETWEEN @FechaInicio AND @FechaFin;

    UPDATE RH.NominaPeriodos
    SET EstadoId = 2 -- Cerrado
    WHERE Id = @NominaPeriodoId

    INSERT INTO RH.BitacoraCambios
    (
        Tabla,
        RegistroId,
        Accion,
        UsuarioId
    )
    VALUES
    (
        'NominaPeriodos',
        @NominaPeriodoId,
        'Cierre de nómina',
        @UsuarioId
    )
END
GO
ALTER PROCEDURE [RH].[SP_CrearPeriodoNomina]
(
    @FechaInicio DATE,
    @FechaFin DATE,
    @CicloId INT,
    @UsuarioId UNIQUEIDENTIFIER,
    @TipoNomina VARCHAR(20) = 'EMPLEADO'
)
AS
BEGIN
    SET NOCOUNT ON;

    IF @TipoNomina NOT IN ('EMPLEADO','COMISION','PERIODO_PRUEBA')
    BEGIN
        RAISERROR('Tipo de nomina invalido.',16,1);
        RETURN;
    END

    INSERT INTO RH.NominaPeriodos
    (
        FechaInicio,
        FechaFin,
        CicloSalarialId,
        TipoNomina,
        EstadoId,
        CreadoEn
    )
    VALUES
    (
        @FechaInicio,
        @FechaFin,
        @CicloId,
        @TipoNomina,
        1,
        GETDATE()
    );
END
GO
ALTER   PROCEDURE [RH].[sp_GuardarConfiguracionNomina]
    @Codigo NVARCHAR(100),
    @Descripcion NVARCHAR(250),
    @ValorDecimal DECIMAL(18,6) = NULL,
    @ValorTexto NVARCHAR(500) = NULL,
    @ValorBit BIT = NULL,
    @VigenteDesde DATE = NULL,
    @VigenteHasta DATE = NULL,
    @UsuarioId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (SELECT 1 FROM RH.ConfiguracionNomina WHERE Codigo = @Codigo)
    BEGIN
        UPDATE RH.ConfiguracionNomina
        SET Descripcion = @Descripcion,
            ValorDecimal = @ValorDecimal,
            ValorTexto = @ValorTexto,
            ValorBit = @ValorBit,
            VigenteDesde = @VigenteDesde,
            VigenteHasta = @VigenteHasta,
            ModificadoPorId = @UsuarioId,
            ModificadoEn = SYSDATETIME(),
            Activo = 1
        WHERE Codigo = @Codigo;
    END
    ELSE
    BEGIN
        INSERT INTO RH.ConfiguracionNomina
        (
            Codigo,
            Descripcion,
            ValorDecimal,
            ValorTexto,
            ValorBit,
            VigenteDesde,
            VigenteHasta,
            CreadoPorId,
            Activo
        )
        VALUES
        (
            @Codigo,
            @Descripcion,
            @ValorDecimal,
            @ValorTexto,
            @ValorBit,
            @VigenteDesde,
            @VigenteHasta,
            @UsuarioId,
            1
        );
    END
END
/* ============================================================
   04. NOMINA BASE
   Estos SP se adaptan a estructuras existentes simples.
   Si tu RH.Nomina tiene columnas NOT NULL adicionales sin default,
   agrega esos campos al INSERT.
   ============================================================ */
GO
ALTER   PROCEDURE [RH].[sp_InsertarDetalleNomina]
    @NominaEmpleadoId INT,
    @CodigoConcepto NVARCHAR(50),
    @Monto DECIMAL(18,2),
    @Cantidad DECIMAL(18,2) = NULL,
    @ValorUnitario DECIMAL(18,2) = NULL,
    @Descripcion NVARCHAR(250) = NULL,
    @Referencia NVARCHAR(100) = NULL,
    @FechaMovimiento DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF OBJECT_ID('RH.NominaDetalle', 'U') IS NULL
        THROW 52200, 'No existe la tabla RH.NominaDetalle.', 1;

    DECLARE @ConceptoId INT;
    DECLARE @Tipo CHAR(1);
    DECLARE @AfectaINSS BIT;
    DECLARE @AfectaIR BIT;

    SELECT TOP 1
        @ConceptoId = Id,
        @Tipo = Tipo,
        @AfectaINSS = AfectaINSS,
        @AfectaIR = AfectaIR
    FROM RH.ConceptosNomina
    WHERE Codigo = @CodigoConcepto
      AND Activo = 1;

    IF @ConceptoId IS NULL
        THROW 52201, 'Concepto de nomina no existe o esta inactivo.', 1;

    INSERT INTO RH.NominaDetalle
    (
        NominaEmpleadoId,
        ConceptoId,
        Tipo,
        Monto,
        Cantidad,
        ValorUnitario,
        Descripcion,
        Referencia,
        FechaMovimiento,
        AfectaINSS,
        AfectaIR
    )
    VALUES
    (
        @NominaEmpleadoId,
        @ConceptoId,
        @Tipo,
        @Monto,
        @Cantidad,
        @ValorUnitario,
        @Descripcion,
        @Referencia,
        ISNULL(@FechaMovimiento, CONVERT(DATE, GETDATE())),
        @AfectaINSS,
        @AfectaIR
    );
END
GO
ALTER   PROCEDURE [RH].[sp_ObtenerConceptosNomina]
    @Tipo CHAR(1) = NULL,
    @SoloActivos BIT = 1,
    @SoloVisibles BIT = 0
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        Id,
        Codigo,
        Nombre,
        Tipo,
        AfectaINSS,
        AfectaIR,
        EsFijo,
        EsFormula,
        Formula,
        OrdenVisualizacion,
        Activo,
        VerEnPantalla
    FROM RH.ConceptosNomina
    WHERE (@Tipo IS NULL OR Tipo = @Tipo)
      AND (@SoloActivos = 0 OR Activo = 1)
      AND (@SoloVisibles = 0 OR VerEnPantalla = 1)
    ORDER BY ISNULL(OrdenVisualizacion, 9999), Nombre;
END
/* ============================================================
   01. CONFIGURACION Y UTILIDADES
   ============================================================ */
GO
ALTER   PROCEDURE [RH].[sp_ObtenerConfiguracionNomina]
    @Codigo NVARCHAR(100) = NULL,
    @SoloActivos BIT = 1
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        Id,
        Codigo,
        Descripcion,
        ValorDecimal,
        ValorTexto,
        ValorBit,
        VigenteDesde,
        VigenteHasta,
        Activo
    FROM RH.ConfiguracionNomina
    WHERE (@Codigo IS NULL OR Codigo = @Codigo)
      AND (@SoloActivos = 0 OR Activo = 1)
    ORDER BY Codigo;
END
GO
ALTER   PROCEDURE [RH].[sp_RecalcularTotalesNominaEmpleado]
    @NominaEmpleadoId INT
AS
BEGIN
    SET NOCOUNT ON;

    IF OBJECT_ID('RH.NominaEmpleados', 'U') IS NULL
        THROW 52210, 'No existe la tabla RH.NominaEmpleados.', 1;

    IF OBJECT_ID('RH.NominaDetalle', 'U') IS NULL
        THROW 52211, 'No existe la tabla RH.NominaDetalle.', 1;

    DECLARE @TotalIngresos DECIMAL(18,2) = 0;
    DECLARE @TotalDeducciones DECIMAL(18,2) = 0;
    DECLARE @NetoPagar DECIMAL(18,2) = 0;
    DECLARE @Sql NVARCHAR(MAX);

    SELECT
        @TotalIngresos = SUM(CASE WHEN Tipo = 'I' THEN ISNULL(Monto, 0) ELSE 0 END),
        @TotalDeducciones = SUM(CASE WHEN Tipo = 'D' THEN ISNULL(Monto, 0) ELSE 0 END)
    FROM RH.NominaDetalle
    WHERE NominaEmpleadoId = @NominaEmpleadoId;

    SET @TotalIngresos = ISNULL(@TotalIngresos, 0);
    SET @TotalDeducciones = ISNULL(@TotalDeducciones, 0);
    SET @NetoPagar = @TotalIngresos - @TotalDeducciones;

    SET @Sql = N'UPDATE RH.NominaEmpleados SET ';

    IF COL_LENGTH('RH.NominaEmpleados', 'TotalIngresos') IS NOT NULL
        SET @Sql += N'TotalIngresos = @TotalIngresos,';

    IF COL_LENGTH('RH.NominaEmpleados', 'TotalDeducciones') IS NOT NULL
        SET @Sql += N'TotalDeducciones = @TotalDeducciones,';

    IF COL_LENGTH('RH.NominaEmpleados', 'NetoPagar') IS NOT NULL
        SET @Sql += N'NetoPagar = @NetoPagar,';

    IF COL_LENGTH('RH.NominaEmpleados', 'ModificadoEn') IS NOT NULL
        SET @Sql += N'ModificadoEn = SYSDATETIME(),';

    SET @Sql = LEFT(@Sql, LEN(@Sql) - 1) + N' WHERE Id = @NominaEmpleadoId;';

    EXEC sp_executesql
        @Sql,
        N'@NominaEmpleadoId INT, @TotalIngresos DECIMAL(18,2), @TotalDeducciones DECIMAL(18,2), @NetoPagar DECIMAL(18,2)',
        @NominaEmpleadoId,
        @TotalIngresos,
        @TotalDeducciones,
        @NetoPagar;

    SELECT
        @NominaEmpleadoId AS NominaEmpleadoId,
        @TotalIngresos AS TotalIngresos,
        @TotalDeducciones AS TotalDeducciones,
        @NetoPagar AS NetoPagar;
END
