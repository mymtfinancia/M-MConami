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
                            WHEN C.' + QUOTENAME(@SaldoColumn) + N' <
                                CASE WHEN ISNULL(P.MontoPendiente, 0) > 0 THEN P.MontoPendiente ELSE P.Cuota END
                            THEN C.' + QUOTENAME(@SaldoColumn) + N'
                            ELSE CASE WHEN ISNULL(P.MontoPendiente, 0) > 0 THEN P.MontoPendiente ELSE P.Cuota END
                         END AS DECIMAL(18,2)) AS MontoCuota,
                    CAST(ISNULL(C.' + QUOTENAME(@SaldoColumn) + N', 0) AS DECIMAL(18,2)) AS Saldo
                FROM RH.Empleados E
                INNER JOIN Credito.Cartera C
                    ON REPLACE(REPLACE(ISNULL(C.Cedula, ''''), ''-'', ''''), '' '', '''')
                     = REPLACE(REPLACE(ISNULL(E.Cedula, ''''), ''-'', ''''), '' '', '''')
                OUTER APPLY
                (
                    SELECT TOP 1
                        PP.Id,
                        PP.NumeroCuota,
                        PP.FechaPago,
                        PP.Cuota,
                        PP.MontoPendiente
                    FROM Credito.PlanDePago PP
                    WHERE PP.IdCredito = C.' + QUOTENAME(@IdCreditoColumn) + N'
                      AND PP.IdEstadoCuota = 1
                    ORDER BY PP.FechaPago, PP.NumeroCuota, PP.Id
                ) P
                WHERE E.EstadoId = 2
                  AND ISNULL(E.ExcluirPrestamos, 0) = 0
                  AND (@EmpleadoId IS NULL OR E.Id = @EmpleadoId)
                  AND (@SucursalTrabajoId IS NULL OR E.SucursalTrabajoId = @SucursalTrabajoId)
                  AND ISNULL(C.' + QUOTENAME(@SaldoColumn) + N', 0) > 0
                  AND P.Id IS NOT NULL';

            EXEC sp_executesql
                @SqlCreditos,
                N'@EmpleadoId INT, @SucursalTrabajoId INT',
                @EmpleadoId = @EmpleadoId,
                @SucursalTrabajoId = @SucursalTrabajoId;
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
            ISNULL(E.AfectoIr, 0) AS AfectoIr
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
          AND ISNULL(B.TipoNomina,'EMPLEADO') = 'EMPLEADO'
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
          AND ISNULL(D.TipoNomina,'EMPLEADO') = 'EMPLEADO'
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
        CAST(0 AS INT) AS NominaEmpleadoId,
        CAST(0 AS INT) AS NominaPeriodoId,
        E.CodigoEmpleado,
        E.NombreEmpleado,
        E.CargoId,
        E.Cargo,
        E.SucursalTrabajoId,
        E.Sucursal,
        'QUINCENAL' AS FrecuenciaPago,
        @FechaInicio AS FechaInicio,
        @FechaFin AS FechaFin,
        E.SalarioBase,
        E.BonoFijo,
        CAST(X.BonificacionesBase AS DECIMAL(18,2)) AS BonificacionesBase,
        CAST(X.BonificacionesBono AS DECIMAL(18,2)) AS BonificacionesBono,
        CAST(X.IngresosBase AS DECIMAL(18,2)) AS IngresosBase,
        CAST(X.IngresosBono AS DECIMAL(18,2)) AS IngresosBono,
        CAST(X.INSS AS DECIMAL(18,2)) AS INSS,
        CAST(F.IR AS DECIMAL(18,2)) AS IR,
        CAST(X.DeduccionesBase AS DECIMAL(18,2)) AS DeduccionesBase,
        CAST(X.DeduccionesBono AS DECIMAL(18,2)) AS DeduccionesBono,
        CAST(X.IngresosBase - X.INSS - F.IR - X.DeduccionesBase AS DECIMAL(18,2)) AS NetoBase,
        CAST(X.IngresosBono - X.DeduccionesBono AS DECIMAL(18,2)) AS NetoBono,
        CAST(ISNULL(A.AdelantoActual,0) AS DECIMAL(18,2)) AS AdelantoActual,
        A.AdelantoDeduccionId
    FROM EmpleadosActivos E
    LEFT JOIN BonificacionesDistribuidas B
        ON B.EmpleadoId = E.EmpleadoId
    LEFT JOIN DeduccionesDistribuidas D
        ON D.EmpleadoId = E.EmpleadoId
    LEFT JOIN AdelantosActivos A
        ON A.EmpleadoId = E.EmpleadoId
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
    @MontoAprobado DECIMAL(12,2)
)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE
        @MovimientoId INT = 2, -- Egreso
        @IdMoneda INT = 2, -- Cordobas
        @TipoTransaccionId INT = NULL,
        @Descripcion VARCHAR(100) = 'Adelanto de salario aprobado',
        @Referencia VARCHAR(50) = 'RH_ADELANTO',
        @FechaTransaccion DATETIME = GETDATE();

    IF ISNULL(@MontoAprobado, 0) <= 0
        THROW 52720, 'El monto aprobado debe ser mayor a cero.', 1;

    IF NOT EXISTS
    (
        SELECT 1
        FROM Caja.Cajas C
        WHERE C.Id = @IdCaja
          AND C.IdEstado = 3
    )
        THROW 52722, 'La caja seleccionada no existe o no esta abierta.', 1;

    SELECT TOP 1
        @TipoTransaccionId = TT.Id
    FROM Catalogo.TipoTransaccion TT
    WHERE TT.Movimiento_id = @MovimientoId
      AND
      (
            UPPER(ISNULL(TT.Codigo, '')) IN ('RH_ADELANTO', 'ADELANTO', 'ADELANTO_SALARIO')
         OR UPPER(ISNULL(TT.Nombre, '')) LIKE '%ADELANTO%'
         OR UPPER(ISNULL(TT.Descripcion, '')) LIKE '%ADELANTO%'
      )
    ORDER BY
        CASE
            WHEN UPPER(ISNULL(TT.Codigo, '')) = 'RH_ADELANTO' THEN 1
            WHEN UPPER(ISNULL(TT.Codigo, '')) = 'ADELANTO_SALARIO' THEN 2
            WHEN UPPER(ISNULL(TT.Codigo, '')) = 'ADELANTO' THEN 3
            ELSE 9
        END,
        TT.Id;

    IF @TipoTransaccionId IS NULL
        THROW 52721, 'No existe un tipo de transaccion de caja para adelanto de salario.', 1;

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
END
GO
