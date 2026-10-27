ALTER PROCEDURE [RH].[sp_CalcularLiquidacionEmpleado]
(
    @EmpleadoId INT,
    @FechaSalida DATE,
    @TipoSalidaId INT,
    @FechaInicioSalarioPendiente DATE = NULL,
    @FechaFinSalarioPendiente DATE = NULL,
    @DiasVacacionesPendientes DECIMAL(10,2) = NULL,
    @AplicaPreaviso BIT = NULL,
    @AjustesJson NVARCHAR(MAX) = NULL,
    @AplicaSalarioProporcional BIT = 1
)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @FechaIngreso DATE;
    DECLARE @FechaSalidaCalculo DATE;
    DECLARE @CedulaEmpleado NVARCHAR(50);
    DECLARE @SalarioBase DECIMAL(18,2);
    DECLARE @BonoFijo DECIMAL(18,2);
    DECLARE @SalarioContrato DECIMAL(18,2);
    DECLARE @SalarioBaseAguinaldo DECIMAL(18,2);

    DECLARE @SalarioPromedio6Meses DECIMAL(18,2) = 0;
    DECLARE @SalarioMasAlto6Meses DECIMAL(18,2) = 0;
    DECLARE @UltimoSalarioOrdinario DECIMAL(18,2) = 0;

    DECLARE @SalarioDiarioPromedio DECIMAL(18,2);
    DECLARE @SalarioDiarioMasAlto DECIMAL(18,2);
    DECLARE @SalarioDiarioUltimo DECIMAL(18,2);

    DECLARE @CodigoTipoSalida VARCHAR(30);
    DECLARE @NombreTipoSalida NVARCHAR(150);
    DECLARE @DescripcionTipoSalida NVARCHAR(300);

    DECLARE @ReglaAplicaVacaciones BIT;
    DECLARE @ReglaAplicaAguinaldo BIT;
    DECLARE @ReglaAplicaIndemnizacion BIT;
    DECLARE @ReglaAplicaPreaviso BIT;
    DECLARE @ReglaAplicaSalarioPendiente BIT;
    DECLARE @ReglaAplicaINSSVacaciones BIT;
    DECLARE @ReglaAplicaINSSSalario BIT;
    DECLARE @TopeMesesIndemnizacion DECIMAL(10,2);

    DECLARE @DiasAntiguedad INT;
    DECLARE @AntiguedadAnios DECIMAL(10,4);
    DECLARE @MesesLaborados INT;
    DECLARE @DiasMesIncompleto INT;

    DECLARE @DiasAguinaldo DECIMAL(10,2) = 0;
    DECLARE @FechaInicioAguinaldo DATE;
    DECLARE @FechaInicioAguinaldoEfectiva DATE;
    DECLARE @FechaFinAguinaldoEfectiva DATE;
    DECLARE @DiasAguinaldoPeriodo INT = 0;
    DECLARE @Vacaciones DECIMAL(18,2) = 0;
    DECLARE @AguinaldoProporcional DECIMAL(18,2) = 0;

    DECLARE @DiasIndemnizacion DECIMAL(10,2) = 0;
    DECLARE @Indemnizacion DECIMAL(18,2) = 0;

    DECLARE @DiasPreaviso INT = 0;
    DECLARE @Preaviso DECIMAL(18,2) = 0;

    DECLARE @DiasSalarioPendiente INT = 0;
    DECLARE @SalarioProporcional DECIMAL(18,2) = 0;

    DECLARE @INSSVacaciones DECIMAL(18,2) = 0;
    DECLARE @INSSSalario DECIMAL(18,2) = 0;
    DECLARE @TotalINSS DECIMAL(18,2) = 0;

    DECLARE @TotalIR DECIMAL(18,2) = 0;
    DECLARE @SaldoPrestamos DECIMAL(18,2) = 0;
    DECLARE @OtrasDeducciones DECIMAL(18,2) = 0;

    DECLARE @TotalIngresos DECIMAL(18,2) = 0;
    DECLARE @TotalDeducciones DECIMAL(18,2) = 0;
    DECLARE @NetoPagar DECIMAL(18,2) = 0;
    DECLARE @TotalIngresosManuales DECIMAL(18,2) = 0;
    DECLARE @TotalDeduccionesManuales DECIMAL(18,2) = 0;

    DECLARE @Observacion NVARCHAR(700);

    DECLARE @Ajustes TABLE
    (
        ConceptoNominaId INT NOT NULL,
        Tipo CHAR(1) NOT NULL,
        Concepto NVARCHAR(200) NOT NULL,
        Monto DECIMAL(18,2) NOT NULL
    );

    IF ISNULL(@AjustesJson, '') <> ''
    BEGIN
        IF ISJSON(@AjustesJson) <> 1
            THROW 52620, 'El detalle de ingresos/deducciones manuales no tiene formato valido.', 1;

        INSERT INTO @Ajustes
        (
            ConceptoNominaId,
            Tipo,
            Concepto,
            Monto
        )
        SELECT
            A.ConceptoNominaId,
            UPPER(C.Tipo),
            C.Nombre,
            A.Monto
        FROM OPENJSON(@AjustesJson)
        WITH
        (
            ConceptoNominaId INT '$.conceptoNominaId',
            Tipo CHAR(1) '$.tipo',
            Monto DECIMAL(18,2) '$.monto'
        ) A
        INNER JOIN RH.ConceptosNomina C
            ON C.Id = A.ConceptoNominaId
           AND C.Activo = 1
           AND C.Tipo = UPPER(A.Tipo)
           AND C.Tipo IN ('I', 'D')
        WHERE ISNULL(A.Monto, 0) > 0;

        IF EXISTS
        (
            SELECT 1
            FROM OPENJSON(@AjustesJson)
            WITH
            (
                ConceptoNominaId INT '$.conceptoNominaId',
                Tipo CHAR(1) '$.tipo',
                Monto DECIMAL(18,2) '$.monto'
            ) A
            LEFT JOIN RH.ConceptosNomina C
                ON C.Id = A.ConceptoNominaId
               AND C.Activo = 1
               AND C.Tipo = UPPER(A.Tipo)
               AND C.Tipo IN ('I', 'D')
            WHERE C.Id IS NULL
               OR ISNULL(A.Monto, 0) <= 0
        )
            THROW 52621, 'Los ajustes manuales de liquidacion requieren un concepto activo de ingreso o deduccion y un monto mayor a cero.', 1;
    END

    SELECT
        @FechaIngreso = ISNULL(E.FechaIngreso, E.FechaContratacion),
        @CedulaEmpleado = E.Cedula,
        @SalarioBase = ISNULL(E.SalarioBase, 0),
        @BonoFijo = ISNULL(E.Bonofijo, 0)
    FROM RH.Empleados E
    WHERE E.Id = @EmpleadoId;

    IF @FechaIngreso IS NULL
        THROW 52601, 'El empleado no tiene fecha de ingreso.', 1;

    IF @FechaSalida < @FechaIngreso
        THROW 52603, 'La fecha de salida no puede ser menor que la fecha de ingreso.', 1;

    SET @FechaSalidaCalculo = DATEADD(DAY, -1, @FechaSalida);

    IF @FechaSalidaCalculo < @FechaIngreso
        SET @FechaSalidaCalculo = @FechaIngreso;

    SET @SalarioContrato = ISNULL(@SalarioBase, 0) + ISNULL(@BonoFijo, 0);
    SET @SalarioBaseAguinaldo = @SalarioContrato;

    SELECT
        @CodigoTipoSalida = T.Codigo,
        @NombreTipoSalida = T.Nombre,
        @DescripcionTipoSalida = T.Descripcion,
        @ReglaAplicaVacaciones = T.AplicaVacaciones,
        @ReglaAplicaAguinaldo = T.AplicaAguinaldo,
        @ReglaAplicaIndemnizacion = T.AplicaIndemnizacion,
        @ReglaAplicaPreaviso = T.AplicaPreaviso,
        @ReglaAplicaSalarioPendiente = T.AplicaSalarioPendiente,
        @ReglaAplicaINSSVacaciones = T.AplicaINSSVacaciones,
        @ReglaAplicaINSSSalario = T.AplicaINSSSalario,
        @TopeMesesIndemnizacion = T.TopeMesesIndemnizacion
    FROM RH.TipoSalida T
    WHERE T.Id = @TipoSalidaId
      AND T.Activo = 1;

    IF @CodigoTipoSalida IS NULL
        THROW 52604, 'Tipo de salida invalido o inactivo.', 1;

    IF @AplicaPreaviso IS NOT NULL
        SET @ReglaAplicaPreaviso = @AplicaPreaviso;

    SET @DiasAntiguedad = DATEDIFF(DAY, @FechaIngreso, @FechaSalida) + 1;
    SET @AntiguedadAnios = ROUND(@DiasAntiguedad / 360.00, 4);

    SET @MesesLaborados = DATEDIFF(MONTH, @FechaIngreso, @FechaSalida);

    IF DAY(@FechaSalida) < DAY(@FechaIngreso)
        SET @MesesLaborados = @MesesLaborados - 1;

    IF @MesesLaborados < 0
        SET @MesesLaborados = 0;

    SET @DiasMesIncompleto = DATEDIFF(DAY, DATEADD(MONTH, @MesesLaborados, @FechaIngreso), @FechaSalida);

    IF @DiasMesIncompleto < 0
        SET @DiasMesIncompleto = 0;

    ;WITH MesesNomina AS
    (
        SELECT
            DATEFROMPARTS(YEAR(NP.FechaFin), MONTH(NP.FechaFin), 1) AS MesReferencia,
            COUNT(*) AS CantidadNominas,
            SUM(
                ISNULL(NE.TotalIngresosBase, 0)
              + ISNULL(NE.TotalIngresosBono, 0)
            ) AS TotalMes
        FROM RH.NominaEmpleados NE
        INNER JOIN RH.NominaPeriodos NP
            ON NP.Id = NE.NominaPeriodoId
        WHERE NE.EmpleadoId = @EmpleadoId
          AND NP.FechaFin < @FechaSalida
          AND ISNULL(NP.TipoNomina, 'EMPLEADO') IN ('EMPLEADO','COMISION','PERIODO_PRUEBA')
        GROUP BY YEAR(NP.FechaFin), MONTH(NP.FechaFin)
    ),
    DeduccionesPrestaciones AS
    (
        SELECT
            DATEFROMPARTS(YEAR(ISNULL(D.Fecha, D.FechaInicio)), MONTH(ISNULL(D.Fecha, D.FechaInicio)), 1) AS MesReferencia,
            SUM(
                CASE
                    WHEN ISNULL(D.MontoAplicadoBase, 0) + ISNULL(D.MontoAplicadoBono, 0) > 0
                        THEN ISNULL(D.MontoAplicadoBase, 0) + ISNULL(D.MontoAplicadoBono, 0)
                    ELSE ISNULL(D.Monto, 0)
                END
            ) AS TotalDeduccionPrestaciones
        FROM RH.Deducciones D
        WHERE D.EmpleadoId = @EmpleadoId
          AND ISNULL(D.Aprobado, 0) = 1
          AND ISNULL(D.PrestacionesLey, 0) = 1
          AND ISNULL(D.TipoNomina, 'EMPLEADO') IN ('EMPLEADO','COMISION','PERIODO_PRUEBA')
          AND ISNULL(D.Monto, 0) > 0
          AND ISNULL(D.Fecha, D.FechaInicio) < @FechaSalida
        GROUP BY YEAR(ISNULL(D.Fecha, D.FechaInicio)), MONTH(ISNULL(D.Fecha, D.FechaInicio))
    ),
    MesesCompletos AS
    (
        SELECT
            M.MesReferencia,
            M.CantidadNominas,
            CASE
                WHEN M.TotalMes - ISNULL(DP.TotalDeduccionPrestaciones, 0) < 0 THEN 0
                ELSE M.TotalMes - ISNULL(DP.TotalDeduccionPrestaciones, 0)
            END AS TotalMes
        FROM MesesNomina M
        LEFT JOIN DeduccionesPrestaciones DP
            ON DP.MesReferencia = M.MesReferencia
        WHERE M.CantidadNominas >= 2
    ),
    Ultimos6 AS
    (
        SELECT TOP 6
            MesReferencia,
            TotalMes
        FROM MesesCompletos
        ORDER BY MesReferencia DESC
    )
    SELECT
        @SalarioPromedio6Meses = ROUND(AVG(TotalMes), 2),
        @SalarioMasAlto6Meses = MAX(TotalMes)
    FROM Ultimos6;

    SELECT TOP 1
        @UltimoSalarioOrdinario =
            ISNULL(NE.TotalIngresosBase, 0)
          + ISNULL(NE.TotalIngresosBono, 0)
    FROM RH.NominaEmpleados NE
    INNER JOIN RH.NominaPeriodos NP
        ON NP.Id = NE.NominaPeriodoId
    WHERE NE.EmpleadoId = @EmpleadoId
      AND NP.FechaFin < @FechaSalida
    ORDER BY NP.FechaFin DESC;

    IF ISNULL(@SalarioPromedio6Meses, 0) < @SalarioContrato
        SET @SalarioPromedio6Meses = @SalarioContrato;

    IF ISNULL(@SalarioMasAlto6Meses, 0) < @SalarioContrato
        SET @SalarioMasAlto6Meses = @SalarioContrato;

    IF ISNULL(@UltimoSalarioOrdinario, 0) < @SalarioContrato
        SET @UltimoSalarioOrdinario = @SalarioContrato;

    SET @SalarioBaseAguinaldo = @SalarioMasAlto6Meses;

    IF @SalarioContrato <= 0
        THROW 52602, 'El empleado no tiene salario valido para liquidacion.', 1;

    SET @SalarioDiarioPromedio = ROUND(@SalarioPromedio6Meses / 30.00, 2);
    SET @SalarioDiarioMasAlto = ROUND(@SalarioMasAlto6Meses / 30.00, 2);
    SET @SalarioDiarioUltimo = ROUND(@UltimoSalarioOrdinario / 30.00, 2);

-- Las prestaciones aplican desde que se cumple un mes de antiguedad.
IF @FechaSalida < DATEADD(MONTH, 1, @FechaIngreso)
    BEGIN
        SET @ReglaAplicaAguinaldo = 0;
        SET @ReglaAplicaIndemnizacion = 0;
    END

    IF @DiasVacacionesPendientes IS NULL
    BEGIN
        SELECT
            @DiasVacacionesPendientes = ISNULL(SUM(VE.SaldoDias), 0)
        FROM RH.VacacionEmpleado VE
        WHERE VE.EmpleadoId = @EmpleadoId;
    END

    SET @DiasVacacionesPendientes = ISNULL(@DiasVacacionesPendientes, 0);

    IF @ReglaAplicaVacaciones = 1
        SET @Vacaciones = ROUND(@SalarioDiarioPromedio * @DiasVacacionesPendientes, 2);

    IF @ReglaAplicaAguinaldo = 1
    BEGIN
        SET @FechaInicioAguinaldo =
            CASE
                WHEN @FechaSalida >= DATEFROMPARTS(YEAR(@FechaSalida), 12, 1)
                    THEN DATEFROMPARTS(YEAR(@FechaSalida), 12, 1)
                ELSE DATEFROMPARTS(YEAR(@FechaSalida) - 1, 12, 1)
            END;

        SET @FechaInicioAguinaldoEfectiva =
            CASE
                WHEN @FechaIngreso > @FechaInicioAguinaldo THEN @FechaIngreso
                ELSE @FechaInicioAguinaldo
            END;

-- El corte de aguinaldo excluye los dos dias de frontera usados por la
-- liquidacion, para mantener el mismo criterio del calculo oficial.
SET @FechaFinAguinaldoEfectiva = DATEADD(DAY, -2, @FechaSalida);

        SET @DiasAguinaldoPeriodo = DATEDIFF(DAY, @FechaInicioAguinaldoEfectiva, @FechaFinAguinaldoEfectiva);

        IF @DiasAguinaldoPeriodo < 0
            SET @DiasAguinaldoPeriodo = 0;

        SET @DiasAguinaldo = @DiasAguinaldoPeriodo;
        SET @AguinaldoProporcional = ROUND((@SalarioBaseAguinaldo / 360.00) * @DiasAguinaldo, 2);
    END

    IF @ReglaAplicaIndemnizacion = 1
    BEGIN
        DECLARE @AniosCompletos INT;
        DECLARE @AniosSegundoTramo INT;
        DECLARE @MesesRestantes INT;
        DECLARE @DiasRestantes INT;
        DECLARE @FechaBaseIndemnizacion DATE;
        DECLARE @FechaDespuesMeses DATE;

        SET @AniosCompletos = DATEDIFF(YEAR, @FechaIngreso, @FechaSalida);

        IF DATEADD(YEAR, @AniosCompletos, @FechaIngreso) > @FechaSalida
            SET @AniosCompletos = @AniosCompletos - 1;

        IF @AniosCompletos < 0
            SET @AniosCompletos = 0;

        IF @AniosCompletos < 3
        BEGIN
            SET @FechaBaseIndemnizacion = DATEADD(YEAR, @AniosCompletos, @FechaIngreso);
            SET @MesesRestantes = DATEDIFF(MONTH, @FechaBaseIndemnizacion, @FechaSalida);

            IF DATEADD(MONTH, @MesesRestantes, @FechaBaseIndemnizacion) > @FechaSalida
                SET @MesesRestantes = @MesesRestantes - 1;

            IF @MesesRestantes < 0
                SET @MesesRestantes = 0;

            SET @FechaDespuesMeses = DATEADD(MONTH, @MesesRestantes, @FechaBaseIndemnizacion);
            SET @DiasRestantes = DATEDIFF(DAY, @FechaDespuesMeses, @FechaSalida);

            IF @DiasRestantes < 0
                SET @DiasRestantes = 0;

            SET @DiasIndemnizacion =
                  (@AniosCompletos * 30.00)
                + (@MesesRestantes * (30.00 / 12.00))
                + (@DiasRestantes * (30.00 / 360.00));
        END
        ELSE
        BEGIN
            SET @FechaBaseIndemnizacion = DATEADD(YEAR, 3, @FechaIngreso);
            SET @AniosSegundoTramo = DATEDIFF(YEAR, @FechaBaseIndemnizacion, @FechaSalida);

            IF DATEADD(YEAR, @AniosSegundoTramo, @FechaBaseIndemnizacion) > @FechaSalida
                SET @AniosSegundoTramo = @AniosSegundoTramo - 1;

            IF @AniosSegundoTramo < 0
                SET @AniosSegundoTramo = 0;

            SET @FechaBaseIndemnizacion = DATEADD(YEAR, @AniosSegundoTramo, @FechaBaseIndemnizacion);
            SET @MesesRestantes = DATEDIFF(MONTH, @FechaBaseIndemnizacion, @FechaSalida);

            IF DATEADD(MONTH, @MesesRestantes, @FechaBaseIndemnizacion) > @FechaSalida
                SET @MesesRestantes = @MesesRestantes - 1;

            IF @MesesRestantes < 0
                SET @MesesRestantes = 0;

            SET @FechaDespuesMeses = DATEADD(MONTH, @MesesRestantes, @FechaBaseIndemnizacion);
            SET @DiasRestantes = DATEDIFF(DAY, @FechaDespuesMeses, @FechaSalida);

            IF @DiasRestantes < 0
                SET @DiasRestantes = 0;

            SET @DiasIndemnizacion =
                  90.00
                + (@AniosSegundoTramo * 20.00)
                + (@MesesRestantes * (20.00 / 12.00))
                + (@DiasRestantes * (20.00 / 360.00));
        END

        SET @DiasIndemnizacion = ROUND(@DiasIndemnizacion, 2);

        IF ISNULL(@TopeMesesIndemnizacion, 0) > 0
        BEGIN
            IF @DiasIndemnizacion > (@TopeMesesIndemnizacion * 30.00)
                SET @DiasIndemnizacion = @TopeMesesIndemnizacion * 30.00;
        END
        ELSE
        BEGIN
            IF @DiasIndemnizacion > 150
                SET @DiasIndemnizacion = 150;
        END

        SET @Indemnizacion = ROUND(@SalarioDiarioPromedio * @DiasIndemnizacion, 2);
    END

    IF @ReglaAplicaPreaviso = 1
    BEGIN
        IF @DiasAntiguedad >= 90 AND @DiasAntiguedad < 180
            SET @DiasPreaviso = 7;
        ELSE IF @DiasAntiguedad >= 180 AND @DiasAntiguedad < 360
            SET @DiasPreaviso = 15;
        ELSE IF @DiasAntiguedad >= 360
            SET @DiasPreaviso = 30;

        SET @Preaviso = ROUND(@SalarioDiarioPromedio * @DiasPreaviso, 2);
    END

    IF @ReglaAplicaSalarioPendiente = 1 AND ISNULL(@AplicaSalarioProporcional, 1) = 1
    BEGIN
        IF @FechaInicioSalarioPendiente IS NOT NULL
           AND @FechaFinSalarioPendiente IS NOT NULL
           AND @FechaFinSalarioPendiente >= @FechaInicioSalarioPendiente
        BEGIN
            SET @DiasSalarioPendiente = DATEDIFF(
                DAY,
                CASE WHEN @FechaInicioSalarioPendiente < @FechaIngreso
                     THEN @FechaIngreso ELSE @FechaInicioSalarioPendiente END,
                @FechaFinSalarioPendiente
            ) + 1;

            IF @DiasSalarioPendiente < 0
                SET @DiasSalarioPendiente = 0;
        END

        SET @SalarioProporcional = ROUND(@SalarioDiarioUltimo * @DiasSalarioPendiente, 2);
    END

    SET @SaldoPrestamos = 0;

    IF OBJECT_ID('Credito.Cartera', 'U') IS NOT NULL
       AND ISNULL(@CedulaEmpleado, '') <> ''
    BEGIN
        DECLARE @SaldoCreditoColumn SYSNAME;
        DECLARE @SqlSaldoPrestamos NVARCHAR(MAX);

        SET @SaldoCreditoColumn =
            CASE
                WHEN COL_LENGTH('Credito.Cartera', 'Saldo') IS NOT NULL THEN 'Saldo'
                WHEN COL_LENGTH('Credito.Cartera', 'SaldoActual') IS NOT NULL THEN 'SaldoActual'
                ELSE NULL
            END;

        IF @SaldoCreditoColumn IS NOT NULL
        BEGIN
            SET @SqlSaldoPrestamos = N'
                SELECT
                    @SaldoPrestamosOut = ISNULL(SUM(CAST(ISNULL(C.' + QUOTENAME(@SaldoCreditoColumn) + N', 0) AS DECIMAL(18,2))), 0)
                FROM Credito.Cartera C
                WHERE REPLACE(REPLACE(ISNULL(C.Cedula, ''''), ''-'', ''''), '' '', '''')
                    = REPLACE(REPLACE(ISNULL(@CedulaEmpleadoIn, ''''), ''-'', ''''), '' '', '''')
                  AND ISNULL(C.' + QUOTENAME(@SaldoCreditoColumn) + N', 0) > 0';

            IF COL_LENGTH('Credito.Cartera', 'IdEstado') IS NOT NULL
                SET @SqlSaldoPrestamos = @SqlSaldoPrestamos + N'
                  AND ISNULL(C.IdEstado, 0) NOT IN (3, 5)';

            IF COL_LENGTH('Credito.Cartera', 'Estado') IS NOT NULL
                SET @SqlSaldoPrestamos = @SqlSaldoPrestamos + N'
                  AND UPPER(ISNULL(C.Estado, '''')) NOT IN (''CANCELADO'', ''CANCELADA'', ''SANEADO'', ''SANEADA'')';

            EXEC sp_executesql
                @SqlSaldoPrestamos,
                N'@CedulaEmpleadoIn NVARCHAR(50), @SaldoPrestamosOut DECIMAL(18,2) OUTPUT',
                @CedulaEmpleadoIn = @CedulaEmpleado,
                @SaldoPrestamosOut = @SaldoPrestamos OUTPUT;
        END
    END

    SELECT
        @OtrasDeducciones = ISNULL(SUM(
            CASE
                WHEN ISNULL(D.MontoAplicadoBase, 0) + ISNULL(D.MontoAplicadoBono, 0) > 0
                    THEN ISNULL(D.MontoAplicadoBase, 0) + ISNULL(D.MontoAplicadoBono, 0)
                ELSE ISNULL(D.Monto, 0)
            END
        ), 0)
    FROM RH.Deducciones D
    WHERE D.EmpleadoId = @EmpleadoId
      AND ISNULL(D.Aprobado, 0) = 1
      AND ISNULL(D.Activa, 1) = 1
      AND ISNULL(D.Monto, 0) > 0
      AND (
            (D.TipoDeduccion = 'UNICA' AND D.Fecha <= @FechaSalida)
         OR (D.TipoDeduccion IN ('CICLICA', 'PORCENTUAL')
             AND @FechaSalida >= ISNULL(D.FechaInicio, D.Fecha)
             AND @FechaSalida <= ISNULL(D.FechaFin, @FechaSalida))
      );

    SET @TotalIngresos =
          @Vacaciones
        + @AguinaldoProporcional
        + @Indemnizacion
        + @Preaviso
        + @SalarioProporcional;

    SELECT
        @TotalIngresosManuales = ISNULL(SUM(Monto), 0)
    FROM @Ajustes
    WHERE Tipo = 'I';

    SELECT
        @TotalDeduccionesManuales = ISNULL(SUM(Monto), 0)
    FROM @Ajustes
    WHERE Tipo = 'D';

    SET @INSSVacaciones = 0;
    SET @INSSSalario = 0;
    SET @TotalIR = 0;

    IF @ReglaAplicaINSSVacaciones = 1
        SET @INSSVacaciones = ROUND(@Vacaciones * 0.07, 2);

    IF @ReglaAplicaINSSSalario = 1
        SET @INSSSalario = ROUND((@SalarioProporcional + @TotalIngresosManuales) * 0.07, 2);

    SET @TotalINSS = @INSSVacaciones + @INSSSalario;
    SET @TotalIR = 0;

    SET @TotalIngresos = @TotalIngresos + @TotalIngresosManuales;
    SET @TotalDeducciones = @TotalINSS + @TotalIR + @SaldoPrestamos + @OtrasDeducciones + @TotalDeduccionesManuales;
    SET @NetoPagar = @TotalIngresos - @TotalDeducciones;

    SET @Observacion =
        CONCAT(
            N'Tipo de salida: ', @NombreTipoSalida,
            N'. ', ISNULL(@DescripcionTipoSalida, N''),
            N' Salario contrato: C$', CONVERT(NVARCHAR(30), CAST(@SalarioContrato AS DECIMAL(18,2))),
            N'. Salario base aguinaldo: C$', CONVERT(NVARCHAR(30), CAST(@SalarioBaseAguinaldo AS DECIMAL(18,2))),
            N'. Promedio 6 meses: C$', CONVERT(NVARCHAR(30), CAST(@SalarioPromedio6Meses AS DECIMAL(18,2))),
            N'. Salario mas alto 6 meses: C$', CONVERT(NVARCHAR(30), CAST(@SalarioMasAlto6Meses AS DECIMAL(18,2))),
            N'. Ultimo salario ordinario: C$', CONVERT(NVARCHAR(30), CAST(@UltimoSalarioOrdinario AS DECIMAL(18,2))),
            N'. Aguinaldo desde: ', ISNULL(CONVERT(NVARCHAR(10), @FechaInicioAguinaldoEfectiva, 103), N'No aplica'),
            N'. Meses laborados: ', CONVERT(NVARCHAR(20), @MesesLaborados),
            N'.'
        );

    SELECT
        @EmpleadoId AS EmpleadoId,
        @TipoSalidaId AS TipoSalidaId,
        @CodigoTipoSalida AS TipoSalidaCodigo,
        @NombreTipoSalida AS TipoSalidaNombre,
        @FechaIngreso AS FechaIngreso,
        @FechaSalida AS FechaSalida,

        @SalarioContrato AS SalarioContrato,
        @SalarioPromedio6Meses AS SalarioPromedio6Meses,
        @SalarioMasAlto6Meses AS SalarioMasAlto6Meses,
        @UltimoSalarioOrdinario AS UltimoSalarioOrdinario,

        @SalarioDiarioPromedio AS SalarioDiarioPromedio,
        @SalarioDiarioMasAlto AS SalarioDiarioMasAlto,
        @SalarioDiarioUltimo AS SalarioDiarioUltimo,

        @DiasAntiguedad AS DiasAntiguedad,
        @AntiguedadAnios AS AntiguedadAnios,
        @MesesLaborados AS MesesLaborados,
        @DiasMesIncompleto AS DiasMesIncompleto,

        @DiasVacacionesPendientes AS DiasVacacionesPendientes,
        @Vacaciones AS Vacaciones,

        @DiasAguinaldo AS DiasAguinaldo,
        @AguinaldoProporcional AS Aguinaldo,

        @DiasIndemnizacion AS DiasIndemnizacion,
        @Indemnizacion AS Indemnizacion,

        @DiasPreaviso AS DiasPreaviso,
        @Preaviso AS Preaviso,

        @DiasSalarioPendiente AS DiasSalarioPendiente,
        @SalarioProporcional AS SalarioProporcional,

        @INSSVacaciones AS INSSVacaciones,
        @INSSSalario AS INSSSalario,
        @TotalINSS AS TotalINSS,

        0 AS IRVacaciones,
        0 AS IRSalario,
        @TotalIR AS TotalIR,
        @SaldoPrestamos AS SaldoPrestamos,
        @OtrasDeducciones AS OtrasDeducciones,

        @TotalIngresos AS TotalIngresos,
        @TotalDeducciones AS TotalDeducciones,
        @NetoPagar AS NetoPagar,
        @Observacion AS Observacion;
END
