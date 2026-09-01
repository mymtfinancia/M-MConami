/* ============================================================
   ADELANTO DE SALARIO - PROYECCION QUINCENAL
   Calcula en el aire el disponible del colaborador sin requerir
   una nomina abierta.
   ============================================================ */

CREATE OR ALTER PROCEDURE [RH].[SP_ProyectarAdelantoSalario]
(
    @FechaProceso DATE = NULL,
    @SucursalTrabajoId INT = NULL,
    @EmpleadoId INT = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    SET @FechaProceso = ISNULL(@FechaProceso, CONVERT(DATE, GETDATE()));

    DECLARE
        @FechaInicio DATE,
        @FechaFin DATE,
        @TasaINSS DECIMAL(10,6) = 0.070000,
        @FactorIR DECIMAL(10,2) = 24.00;

    IF DAY(@FechaProceso) <= 15
    BEGIN
        SET @FechaInicio = DATEFROMPARTS(YEAR(@FechaProceso), MONTH(@FechaProceso), 1);
        SET @FechaFin = DATEFROMPARTS(YEAR(@FechaProceso), MONTH(@FechaProceso), 15);
    END
    ELSE
    BEGIN
        SET @FechaInicio = DATEFROMPARTS(YEAR(@FechaProceso), MONTH(@FechaProceso), 15);
        SET @FechaFin = EOMONTH(@FechaProceso);
    END;

    CREATE TABLE #CreditosPersonales
    (
        EmpleadoId INT NOT NULL,
        Orden INT NOT NULL,
        CodigoCredito NVARCHAR(100) NOT NULL,
        MontoCuota DECIMAL(18,2) NOT NULL,
        Saldo DECIMAL(18,2) NOT NULL
    );

    IF OBJECT_ID('Credito.Cartera', 'U') IS NOT NULL
       AND OBJECT_ID('Credito.PlanDePago', 'U') IS NOT NULL
    BEGIN
        DECLARE
            @SaldoColumn SYSNAME,
            @CodigoColumn SYSNAME,
            @IdCreditoColumn SYSNAME,
            @SqlCreditos NVARCHAR(MAX);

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

        IF @SaldoColumn IS NOT NULL AND @CodigoColumn IS NOT NULL AND @IdCreditoColumn IS NOT NULL
        BEGIN
            SET @SqlCreditos = N'
                INSERT INTO #CreditosPersonales
                (
                    EmpleadoId,
                    Orden,
                    CodigoCredito,
                    MontoCuota,
                    Saldo
                )
                SELECT
                    E.Id AS EmpleadoId,
                    ROW_NUMBER() OVER
                    (
                        PARTITION BY E.Id
                        ORDER BY CONVERT(NVARCHAR(100), C.' + QUOTENAME(@CodigoColumn) + N')
                    ) AS Orden,
                    CONVERT(NVARCHAR(100), C.' + QUOTENAME(@CodigoColumn) + N') AS CodigoCredito,
                    CAST(CASE
                            WHEN C.' + QUOTENAME(@SaldoColumn) + N' <= 0 OR P.Id IS NULL THEN 0
                            WHEN C.' + QUOTENAME(@SaldoColumn) + N' < P.MontoPlanPago
                            THEN C.' + QUOTENAME(@SaldoColumn) + N'
                            ELSE P.MontoPlanPago
                         END AS DECIMAL(18,2)) AS MontoCuota,
                    CAST(ISNULL(C.' + QUOTENAME(@SaldoColumn) + N', 0) AS DECIMAL(18,2)) AS Saldo
                FROM RH.Empleados E
                INNER JOIN Credito.Cartera C
                    ON REPLACE(REPLACE(ISNULL(C.Cedula, ''''), ''-'', ''''), '' '', '''')
                     = REPLACE(REPLACE(ISNULL(E.Cedula, ''''), ''-'', ''''), '' '', '''')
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
                WHERE E.EstadoId = 2
                  AND ISNULL(E.ExcluirPrestamos, 0) = 0
                  AND (@EmpleadoId IS NULL OR E.Id = @EmpleadoId)
                  AND (@SucursalTrabajoId IS NULL OR E.SucursalTrabajoId = @SucursalTrabajoId)
                  AND ISNULL(C.' + QUOTENAME(@SaldoColumn) + N', 0) > 0
                  AND P.Id IS NOT NULL';

            EXEC sp_executesql
                @SqlCreditos,
                N'@EmpleadoId INT, @SucursalTrabajoId INT, @FechaInicio DATE, @FechaFin DATE',
                @EmpleadoId = @EmpleadoId,
                @SucursalTrabajoId = @SucursalTrabajoId,
                @FechaInicio = @FechaInicio,
                @FechaFin = @FechaFin;
        END;
    END;

    ;WITH EmpleadosActivos AS
    (
        SELECT
            E.Id AS EmpleadoId,
            E.CodigoEmpleado,
            LTRIM(RTRIM(CONCAT(ISNULL(E.Nombres,''), ' ', ISNULL(E.Apellidos,'')))) AS NombreEmpleado,
            E.CargoId,
            ISNULL(C.Nombre, 'Sin cargo') AS Cargo,
            E.SucursalTrabajoId,
            ISNULL(S.Nombre, 'Sin sucursal') AS Sucursal,
            CAST(ROUND(ISNULL(E.SalarioBase,0) / 2.00, 2) AS DECIMAL(18,2)) AS SalarioBase,
            CAST(ROUND(ISNULL(E.Bonofijo,0) / 2.00, 2) AS DECIMAL(18,2)) AS BonoFijo,
            ISNULL(E.AfectoInss, 1) AS AfectoInss,
            ISNULL(E.AfectoIr, 0) AS AfectoIr,
            CAST(
                CASE
                    WHEN ISNULL(E.PeriodoPrueba, 0) = 1
                     AND EXISTS
                     (
                         SELECT 1
                         FROM RH.NominaPeriodos NP
                         WHERE NP.EstadoId = 1
                           AND ISNULL(NP.TipoNomina, 'EMPLEADO') = 'PERIODO_PRUEBA'
                     )
                        THEN 'PERIODO_PRUEBA'
                    ELSE 'EMPLEADO'
                END
            AS VARCHAR(20)) AS TipoNominaAplicable
        FROM RH.Empleados E
        LEFT JOIN RH.Cargos C
            ON C.Id = E.CargoId
        LEFT JOIN Catalogo.Sucursal S
            ON S.Id = E.SucursalTrabajoId
        WHERE E.EstadoId = 2
          AND (@EmpleadoId IS NULL OR E.Id = @EmpleadoId)
          AND (@SucursalTrabajoId IS NULL OR E.SucursalTrabajoId = @SucursalTrabajoId)
    ),
    BonificacionesAplicables AS
    (
        SELECT
            B.EmpleadoId,
            B.TipoAplicacion,
            SUM(ISNULL(B.Monto,0)) AS Monto
        FROM RH.Bonificaciones B
        INNER JOIN EmpleadosActivos E
            ON E.EmpleadoId = B.EmpleadoId
        WHERE ISNULL(B.Activa,1) = 1
          AND ISNULL(B.Aprobado,0) = 1
          AND ISNULL(B.TipoNomina,'EMPLEADO') = E.TipoNominaAplicable
          AND
          (
                (B.TipoBonificacion = 'UNICA' AND B.Fecha BETWEEN @FechaInicio AND @FechaFin)
             OR (B.TipoBonificacion = 'CICLICA'
                 AND @FechaFin >= ISNULL(B.FechaInicio, B.Fecha)
                 AND @FechaInicio <= ISNULL(B.FechaFin, @FechaFin))
          )
        GROUP BY B.EmpleadoId, B.TipoAplicacion
    ),
    BonificacionesDistribuidas AS
    (
        SELECT
            E.EmpleadoId,
            SUM(
                CASE
                    WHEN B.TipoAplicacion = 'BASE' THEN B.Monto
                    WHEN B.TipoAplicacion = 'MIXTO' AND (E.SalarioBase + E.BonoFijo) > 0
                        THEN ROUND((E.SalarioBase / (E.SalarioBase + E.BonoFijo)) * B.Monto, 2)
                    ELSE 0
                END
            ) AS BonificacionesBase,
            SUM(
                CASE
                    WHEN B.TipoAplicacion = 'BONO' THEN B.Monto
                    WHEN B.TipoAplicacion = 'MIXTO' AND (E.SalarioBase + E.BonoFijo) > 0
                        THEN B.Monto - ROUND((E.SalarioBase / (E.SalarioBase + E.BonoFijo)) * B.Monto, 2)
                    ELSE 0
                END
            ) AS BonificacionesBono
        FROM EmpleadosActivos E
        LEFT JOIN BonificacionesAplicables B
            ON B.EmpleadoId = E.EmpleadoId
        GROUP BY E.EmpleadoId
    ),
    DeduccionesAplicables AS
    (
        SELECT
            D.Id,
            D.EmpleadoId,
            D.TipoAplicacion,
            CASE
                WHEN D.TipoDeduccion = 'PORCENTUAL' THEN
                    ROUND(
                        CASE
                            WHEN D.TipoAplicacion = 'BASE' THEN E.SalarioBase
                            WHEN D.TipoAplicacion = 'BONO' THEN E.BonoFijo
                            WHEN D.TipoAplicacion = 'MIXTO' THEN E.SalarioBase + E.BonoFijo
                            ELSE 0
                        END * (ISNULL(D.Porcentaje,0) / 100.00),
                    2)
                ELSE ISNULL(D.Monto,0)
            END AS Monto,
            D.Concepto,
            D.Referencia
        FROM RH.Deducciones D
        INNER JOIN EmpleadosActivos E
            ON E.EmpleadoId = D.EmpleadoId
        WHERE ISNULL(D.Activa,1) = 1
          AND ISNULL(D.Aprobado,0) = 1
          AND ISNULL(D.TipoNomina,'EMPLEADO') = E.TipoNominaAplicable
          AND ISNULL(D.Referencia,'') NOT LIKE N'AUTO_CREDITO_NOMINA:%'
          AND
          (
                (D.TipoDeduccion = 'UNICA' AND D.Fecha BETWEEN @FechaInicio AND @FechaFin)
             OR (D.TipoDeduccion = 'CICLICA'
                 AND @FechaFin >= ISNULL(D.FechaInicio, D.Fecha)
                 AND @FechaInicio <= ISNULL(D.FechaFin, @FechaFin))
             OR (D.TipoDeduccion = 'PORCENTUAL'
                 AND @FechaFin >= ISNULL(D.FechaInicio, D.Fecha)
                 AND @FechaInicio <= ISNULL(D.FechaFin, @FechaFin))
          )
    ),
    CreditosAplicables AS
    (
        SELECT
            CP.EmpleadoId,
            V.TipoAplicacion,
            SUM(V.Monto) AS Monto
        FROM #CreditosPersonales CP
        INNER JOIN EmpleadosActivos E
            ON E.EmpleadoId = CP.EmpleadoId
        CROSS APPLY
        (
            VALUES
            (
                CASE
                    WHEN ISNULL(E.BonoFijo, 0) <= 0 THEN 'BASE'
                    WHEN CP.Orden % 2 = 1 AND CP.MontoCuota <= E.BonoFijo THEN 'BONO'
                    ELSE 'BASE'
                END,
                CASE
                    WHEN ISNULL(E.BonoFijo, 0) <= 0 THEN CP.MontoCuota
                    WHEN CP.Orden % 2 = 1 AND CP.MontoCuota > E.BonoFijo THEN CP.MontoCuota - E.BonoFijo
                    ELSE CP.MontoCuota
                END
            ),
            (
                'BONO',
                CASE
                    WHEN ISNULL(E.BonoFijo, 0) > 0
                     AND CP.Orden % 2 = 1
                     AND CP.MontoCuota > E.BonoFijo
                        THEN E.BonoFijo
                    ELSE 0
                END
            )
        ) V(TipoAplicacion, Monto)
        WHERE CP.MontoCuota > 0
          AND V.Monto > 0
        GROUP BY CP.EmpleadoId, V.TipoAplicacion
    ),
    DeduccionesTotales AS
    (
        SELECT
            D.EmpleadoId,
            D.TipoAplicacion,
            D.Monto,
            D.Concepto,
            D.Referencia
        FROM DeduccionesAplicables D

        UNION ALL

        SELECT
            C.EmpleadoId,
            C.TipoAplicacion,
            C.Monto,
            N'Pago de prestamo' AS Concepto,
            N'AUTO_CREDITO_NOMINA:PROYECCION_ADELANTO' AS Referencia
        FROM CreditosAplicables C
    ),
    DeduccionesDistribuidas AS
    (
        SELECT
            E.EmpleadoId,
            SUM(
                CASE
                    WHEN D.TipoAplicacion = 'BASE' THEN D.Monto
                    WHEN D.TipoAplicacion = 'MIXTO' AND (E.SalarioBase + E.BonoFijo) > 0
                        THEN ROUND((E.SalarioBase / (E.SalarioBase + E.BonoFijo)) * D.Monto, 2)
                    ELSE 0
                END
            ) AS DeduccionesBase,
            SUM(
                CASE
                    WHEN D.TipoAplicacion = 'BONO' THEN D.Monto
                    WHEN D.TipoAplicacion = 'MIXTO' AND (E.SalarioBase + E.BonoFijo) > 0
                        THEN D.Monto - ROUND((E.SalarioBase / (E.SalarioBase + E.BonoFijo)) * D.Monto, 2)
                    ELSE 0
                END
            ) AS DeduccionesBono
        FROM EmpleadosActivos E
        LEFT JOIN DeduccionesTotales D
            ON D.EmpleadoId = E.EmpleadoId
        GROUP BY E.EmpleadoId
    ),
    AdelantosActivos AS
    (
        SELECT
            D.EmpleadoId,
            MAX(D.Id) AS AdelantoDeduccionId,
            SUM(D.Monto) AS AdelantoActual
        FROM DeduccionesAplicables D
        WHERE UPPER(CONCAT(ISNULL(D.Referencia,''), ' ', ISNULL(D.Concepto,''))) LIKE '%ADELANTO%'
        GROUP BY D.EmpleadoId
    )
    SELECT
        E.EmpleadoId,
        CAST(ISNULL(NR.NominaEmpleadoId, 0) AS INT) AS NominaEmpleadoId,
        CAST(ISNULL(NR.NominaPeriodoId, 0) AS INT) AS NominaPeriodoId,
        E.CodigoEmpleado,
        E.NombreEmpleado,
        E.CargoId,
        E.Cargo,
        E.SucursalTrabajoId,
        E.Sucursal,
        'QUINCENAL' AS FrecuenciaPago,
        ISNULL(NR.FechaInicio, @FechaInicio) AS FechaInicio,
        ISNULL(NR.FechaFin, @FechaFin) AS FechaFin,
        CAST(ISNULL(NR.SalarioBase, E.SalarioBase) AS DECIMAL(18,2)) AS SalarioBase,
        CAST(ISNULL(NR.BonoFijo, E.BonoFijo) AS DECIMAL(18,2)) AS BonoFijo,
        CAST(
            CASE
                WHEN NR.NominaEmpleadoId IS NOT NULL
                    THEN CASE WHEN ISNULL(NR.TotalIngresosBase, 0) - ISNULL(NR.SalarioBase, 0) > 0 THEN ISNULL(NR.TotalIngresosBase, 0) - ISNULL(NR.SalarioBase, 0) ELSE 0 END
                ELSE X.BonificacionesBase
            END
        AS DECIMAL(18,2)) AS BonificacionesBase,
        CAST(
            CASE
                WHEN NR.NominaEmpleadoId IS NOT NULL
                    THEN CASE WHEN ISNULL(NR.TotalIngresosBono, 0) - ISNULL(NR.BonoFijo, 0) > 0 THEN ISNULL(NR.TotalIngresosBono, 0) - ISNULL(NR.BonoFijo, 0) ELSE 0 END
                ELSE X.BonificacionesBono
            END
        AS DECIMAL(18,2)) AS BonificacionesBono,
        CAST(ISNULL(NR.TotalIngresosBase, X.IngresosBase) AS DECIMAL(18,2)) AS IngresosBase,
        CAST(ISNULL(NR.TotalIngresosBono, X.IngresosBono) AS DECIMAL(18,2)) AS IngresosBono,
        CAST(ISNULL(NR.INSS, X.INSS) AS DECIMAL(18,2)) AS INSS,
        CAST(ISNULL(NR.IR, F.IR) AS DECIMAL(18,2)) AS IR,
        CAST(
            CASE
                WHEN NR.NominaEmpleadoId IS NOT NULL
                    THEN CASE WHEN ISNULL(NR.TotalDeduccionesBase, 0) - ISNULL(NR.INSS, 0) - ISNULL(NR.IR, 0) > 0 THEN ISNULL(NR.TotalDeduccionesBase, 0) - ISNULL(NR.INSS, 0) - ISNULL(NR.IR, 0) ELSE 0 END
                ELSE X.DeduccionesBase
            END
        AS DECIMAL(18,2)) AS DeduccionesBase,
        CAST(ISNULL(NR.TotalDeduccionesBono, X.DeduccionesBono) AS DECIMAL(18,2)) AS DeduccionesBono,
        CAST(ISNULL(NR.NetoBase, X.IngresosBase - X.INSS - F.IR - X.DeduccionesBase) AS DECIMAL(18,2)) AS NetoBase,
        CAST(ISNULL(NR.NetoBono, X.IngresosBono - X.DeduccionesBono) AS DECIMAL(18,2)) AS NetoBono,
        CAST(ISNULL(A.AdelantoActual,0) AS DECIMAL(18,2)) AS AdelantoActual,
        A.AdelantoDeduccionId
    FROM EmpleadosActivos E
    LEFT JOIN BonificacionesDistribuidas B
        ON B.EmpleadoId = E.EmpleadoId
    LEFT JOIN DeduccionesDistribuidas D
        ON D.EmpleadoId = E.EmpleadoId
    LEFT JOIN AdelantosActivos A
        ON A.EmpleadoId = E.EmpleadoId
    OUTER APPLY
    (
        SELECT TOP 1
            NE.Id AS NominaEmpleadoId,
            NP.Id AS NominaPeriodoId,
            NP.FechaInicio,
            NP.FechaFin,
            ISNULL(NE.SalarioBase, 0) AS SalarioBase,
            ISNULL(NE.BonoFijo, 0) AS BonoFijo,
            ISNULL(NE.TotalIngresosBase, 0) AS TotalIngresosBase,
            ISNULL(NE.TotalIngresosBono, 0) AS TotalIngresosBono,
            ISNULL(NE.TotalDeduccionesBase, 0) AS TotalDeduccionesBase,
            ISNULL(NE.TotalDeduccionesBono, 0) AS TotalDeduccionesBono,
            ISNULL(NE.NetoBase, 0) AS NetoBase,
            ISNULL(NE.NetoBono, 0) AS NetoBono,
            ISNULL(IM.INSS, 0) AS INSS,
            ISNULL(IRM.IR, 0) AS IR
        FROM RH.NominaPeriodos NP
        INNER JOIN RH.NominaEmpleados NE
            ON NE.NominaPeriodoId = NP.Id
           AND NE.EmpleadoId = E.EmpleadoId
        OUTER APPLY
        (
            SELECT SUM(ISNULL(AporteEmpleado, 0)) AS INSS
            FROM RH.InssMovimientos
            WHERE NominaEmpleadoId = NE.Id
        ) IM
        OUTER APPLY
        (
            SELECT SUM(ISNULL(MontoRetenido, 0)) AS IR
            FROM RH.IrMovimientos
            WHERE NominaEmpleadoId = NE.Id
        ) IRM
        WHERE NP.EstadoId = 1
          AND ISNULL(NP.TipoNomina, 'EMPLEADO') = E.TipoNominaAplicable
          AND @FechaProceso BETWEEN NP.FechaInicio AND NP.FechaFin
        ORDER BY NP.FechaInicio DESC, NP.Id DESC
    ) NR
    CROSS APPLY
    (
        SELECT
            ISNULL(B.BonificacionesBase,0) AS BonificacionesBase,
            ISNULL(B.BonificacionesBono,0) AS BonificacionesBono,
            E.SalarioBase + ISNULL(B.BonificacionesBase,0) AS IngresosBase,
            E.BonoFijo + ISNULL(B.BonificacionesBono,0) AS IngresosBono,
            CASE
                WHEN E.AfectoInss = 1 THEN ROUND((E.SalarioBase + ISNULL(B.BonificacionesBase,0)) * @TasaINSS, 2)
                ELSE 0
            END AS INSS,
            ISNULL(D.DeduccionesBase,0) AS DeduccionesBase,
            ISNULL(D.DeduccionesBono,0) AS DeduccionesBono
    ) X
    CROSS APPLY
    (
        SELECT
            CASE
                WHEN E.AfectoIr <> 1 THEN 0
                WHEN (X.IngresosBase * @FactorIR) <= 100000 THEN 0
                WHEN (X.IngresosBase * @FactorIR) <= 200000 THEN ROUND((((X.IngresosBase * @FactorIR) - 100000) * 0.15) / @FactorIR, 2)
                WHEN (X.IngresosBase * @FactorIR) <= 350000 THEN ROUND((15000 + (((X.IngresosBase * @FactorIR) - 200000) * 0.20)) / @FactorIR, 2)
                WHEN (X.IngresosBase * @FactorIR) <= 500000 THEN ROUND((45000 + (((X.IngresosBase * @FactorIR) - 350000) * 0.25)) / @FactorIR, 2)
                ELSE ROUND((82500 + (((X.IngresosBase * @FactorIR) - 500000) * 0.30)) / @FactorIR, 2)
            END AS IR
    ) F
    ORDER BY E.Sucursal, E.Cargo, E.NombreEmpleado;
END
GO

/* ============================================================
   ADELANTO DE SALARIO - TRANSACCION DE CAJA
   Registra el egreso en caja usando el SP central de Caja.
   ============================================================ */

CREATE OR ALTER PROCEDURE [RH].[sp_CrearTransaccionCajaAdelantoSalario]
(
    @IdCaja INT,
    @UsuarioId UNIQUEIDENTIFIER,
    @MontoAprobado DECIMAL(12,2),
    @DeduccionId INT,
    @Observacion NVARCHAR(500) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE
        @MovimientoId INT = 2, -- Egreso
        @IdMoneda INT = 2, -- Cordobas
        @TipoTransaccionId INT = 1, -- Adelanto de salario
        @Descripcion VARCHAR(100),
        @Referencia VARCHAR(50),
        @FechaTransaccion DATETIME = GETDATE();

    IF ISNULL(@MontoAprobado, 0) <= 0
        THROW 52720, 'El monto aprobado debe ser mayor a cero.', 1;

    IF EXISTS
    (
        SELECT 1
        FROM Caja.Cajas C
        WHERE C.Id = @IdCaja
          AND C.IdEstado IN (2,3)
    )
        THROW 52722, 'La caja seleccionada esta inactiva o no esta abierta.', 1;

    IF @TipoTransaccionId IS NULL
        THROW 52721, 'No existe un tipo de transaccion de caja para adelanto de salario.', 1;

    SELECT
        @Referencia =
            CASE
                WHEN DAY(D.Fecha) BETWEEN 1 AND 15
                    THEN 'ADELANTO PRIMERA QUINCENA DE '
                ELSE
                    'ADELANTO SEGUNDA QUINCENA DE '
            END
            +
            CASE MONTH(D.Fecha)
                WHEN 1 THEN 'ENERO'
                WHEN 2 THEN 'FEBRERO'
                WHEN 3 THEN 'MARZO'
                WHEN 4 THEN 'ABRIL'
                WHEN 5 THEN 'MAYO'
                WHEN 6 THEN 'JUNIO'
                WHEN 7 THEN 'JULIO'
                WHEN 8 THEN 'AGOSTO'
                WHEN 9 THEN 'SEPTIEMBRE'
                WHEN 10 THEN 'OCTUBRE'
                WHEN 11 THEN 'NOVIEMBRE'
                WHEN 12 THEN 'DICIEMBRE'
            END,
        @Descripcion = LEFT(EV.NombreCompleto, 100)
    FROM RH.Deducciones D
    INNER JOIN RH.Empleados_V EV
        ON D.EmpleadoId = EV.Id
    WHERE D.Id = @DeduccionId;

    IF @Descripcion IS NULL
        THROW 52723, 'No se encontro la solicitud de adelanto para confirmar en caja.', 1;

    BEGIN TRY
        BEGIN TRAN;

        EXEC [Caja].[CrearTransaccion]
            @IdCaja = @IdCaja,
            @MontoTransaccion = @MontoAprobado,
            @MovimientoId = @MovimientoId,
            @IdMoneda = @IdMoneda,
            @Descripcion = @Descripcion,
            @Referencia = @Referencia,
            @FechaTransaccion = @FechaTransaccion,
            @TipoTransaccionId = @TipoTransaccionId,
            @UsuarioId = @UsuarioId,
            @IdRerencia = NULL;

        UPDATE RH.Deducciones
        SET
            CajaConfirmada = 1,
            CajaConfirmadaPorId = @UsuarioId,
            CajaConfirmadaEn = SYSDATETIME(),
            CajaConfirmacionObservacion = @Observacion
        WHERE Id = @DeduccionId;

        COMMIT;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK;

        THROW;
    END CATCH
END
GO
