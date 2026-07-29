/* ============================================================
   RH V2 - Excluir prestamos automaticos en nomina de empleado
   ============================================================ */

IF COL_LENGTH('RH.Empleados', 'ExcluirPrestamos') IS NULL
BEGIN
    ALTER TABLE RH.Empleados
        ADD ExcluirPrestamos BIT NOT NULL
            CONSTRAINT DF_Empleados_ExcluirPrestamos DEFAULT ((0));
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
            SET @MontoAplicar = CASE WHEN @MontoPendiente <= @DisponibleBonoActual THEN @MontoPendiente ELSE @DisponibleBonoActual END;

            IF @MontoAplicar > 0
            BEGIN
                INSERT INTO #DeduccionesCredito (CodigoCredito, Monto, TipoAplicacion, Saldo)
                VALUES (@CodigoCredito, @MontoAplicar, 'BONO', @SaldoCredito);

                SET @DisponibleBonoActual = @DisponibleBonoActual - @MontoAplicar;
                SET @MontoPendiente = @MontoPendiente - @MontoAplicar;
            END;

            SET @MontoAplicar = CASE WHEN @MontoPendiente <= @DisponibleBaseActual THEN @MontoPendiente ELSE @DisponibleBaseActual END;

            IF @MontoAplicar > 0
            BEGIN
                INSERT INTO #DeduccionesCredito (CodigoCredito, Monto, TipoAplicacion, Saldo)
                VALUES (@CodigoCredito, @MontoAplicar, 'BASE', @SaldoCredito);

                SET @DisponibleBaseActual = @DisponibleBaseActual - @MontoAplicar;
            END;
        END
        ELSE
        BEGIN
            SET @MontoAplicar = CASE WHEN @MontoPendiente <= @DisponibleBaseActual THEN @MontoPendiente ELSE @DisponibleBaseActual END;

            IF @MontoAplicar > 0
            BEGIN
                INSERT INTO #DeduccionesCredito (CodigoCredito, Monto, TipoAplicacion, Saldo)
                VALUES (@CodigoCredito, @MontoAplicar, 'BASE', @SaldoCredito);

                SET @DisponibleBaseActual = @DisponibleBaseActual - @MontoAplicar;
                SET @MontoPendiente = @MontoPendiente - @MontoAplicar;
            END;

            SET @MontoAplicar = CASE WHEN @MontoPendiente <= @DisponibleBonoActual THEN @MontoPendiente ELSE @DisponibleBonoActual END;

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
