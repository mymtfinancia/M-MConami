/* ============================================================
   08. LIQUIDACION - STORED PROCEDURES
   Diseno orientado a TipoSalidaId para que el front solo elija
   el motivo y la BD aplique la regla correspondiente.
   ============================================================ */

/* ==========================================
   1. CATALOGO DE TIPOS DE SALIDA
   ========================================== */

CREATE OR ALTER PROCEDURE [RH].[sp_ObtenerTiposSalidaActivos]
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        Id,
        Codigo,
        Nombre,
        Descripcion,
        Orden,
        AplicaVacaciones,
        AplicaAguinaldo,
        AplicaIndemnizacion,
        AplicaPreaviso,
        AplicaSalarioPendiente,
        DiasIndemnizacionPorAnio,
        TopeMesesIndemnizacion
    FROM RH.TipoSalida
    WHERE Activo = 1
    ORDER BY Orden, Nombre;
END
GO

/* ==========================================
   2. CALCULO DE LIQUIDACION
   ==========================================
   NOTA:
   - Se deja el parametro @AplicaPreaviso para compatibilidad.
   - Si viene NULL se usa la regla del tipo de salida.
   - Si viene con valor, sobreescribe la regla del catalogo.
   ========================================== */

ALTER PROCEDURE [RH].[sp_CalcularLiquidacionEmpleado]
(
    @EmpleadoId INT,
    @FechaSalida DATE,
    @TipoSalidaId INT,
    @DiasVacacionesPendientes DECIMAL(10,2) = NULL,
    @AplicaPreaviso BIT = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @FechaIngreso DATE;
    DECLARE @SalarioBase DECIMAL(18,2);
    DECLARE @BonoFijo DECIMAL(18,2);
    DECLARE @SalarioContrato DECIMAL(18,2);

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
    DECLARE @ReglaAplicaINSSSalario BIT;
    DECLARE @ReglaAplicaIRVacaciones BIT;
    DECLARE @ReglaAplicaIRSalario BIT;
    DECLARE @TopeMesesIndemnizacion DECIMAL(10,2);

    DECLARE @DiasAntiguedad INT;
    DECLARE @AntiguedadAnios DECIMAL(10,4);
    DECLARE @MesesLaborados INT;
    DECLARE @DiasMesIncompleto INT;

    DECLARE @DiasAguinaldo DECIMAL(10,2) = 0;
    DECLARE @Vacaciones DECIMAL(18,2) = 0;
    DECLARE @AguinaldoProporcional DECIMAL(18,2) = 0;

    DECLARE @DiasIndemnizacion DECIMAL(10,2) = 0;
    DECLARE @Indemnizacion DECIMAL(18,2) = 0;

    DECLARE @DiasPreaviso INT = 0;
    DECLARE @Preaviso DECIMAL(18,2) = 0;

    DECLARE @DiasSalarioPendiente INT = 0;
    DECLARE @SalarioProporcional DECIMAL(18,2) = 0;

    DECLARE @INSSSalario DECIMAL(18,2) = 0;
    DECLARE @TotalINSS DECIMAL(18,2) = 0;

    DECLARE @IRVacaciones DECIMAL(18,2) = 0;
    DECLARE @IRSalario DECIMAL(18,2) = 0;
    DECLARE @TotalIR DECIMAL(18,2) = 0;

    DECLARE @TotalIngresos DECIMAL(18,2) = 0;
    DECLARE @TotalDeducciones DECIMAL(18,2) = 0;
    DECLARE @NetoPagar DECIMAL(18,2) = 0;

    DECLARE @Observacion NVARCHAR(700);

    SELECT
        @FechaIngreso = ISNULL(E.FechaIngreso, E.FechaContratacion),
        @SalarioBase = ISNULL(E.SalarioBase, 0),
        @BonoFijo = ISNULL(E.Bonofijo, 0)
    FROM RH.Empleados E
    WHERE E.Id = @EmpleadoId;

    IF @FechaIngreso IS NULL
        THROW 52601, 'El empleado no tiene fecha de ingreso.', 1;

    IF @FechaSalida < @FechaIngreso
        THROW 52603, 'La fecha de salida no puede ser menor que la fecha de ingreso.', 1;

    SET @SalarioContrato = ISNULL(@SalarioBase, 0) + ISNULL(@BonoFijo, 0);

    SELECT
        @CodigoTipoSalida = T.Codigo,
        @NombreTipoSalida = T.Nombre,
        @DescripcionTipoSalida = T.Descripcion,
        @ReglaAplicaVacaciones = T.AplicaVacaciones,
        @ReglaAplicaAguinaldo = T.AplicaAguinaldo,
        @ReglaAplicaIndemnizacion = T.AplicaIndemnizacion,
        @ReglaAplicaPreaviso = T.AplicaPreaviso,
        @ReglaAplicaSalarioPendiente = T.AplicaSalarioPendiente,
        @ReglaAplicaINSSSalario = T.AplicaINSSSalario,
        @ReglaAplicaIRVacaciones = T.AplicaIRVacaciones,
        @ReglaAplicaIRSalario = T.AplicaIRSalario,
        @TopeMesesIndemnizacion = T.TopeMesesIndemnizacion
    FROM RH.TipoSalida T
    WHERE T.Id = @TipoSalidaId
      AND T.Activo = 1;

    IF @CodigoTipoSalida IS NULL
        THROW 52604, 'Tipo de salida invalido o inactivo.', 1;

    IF @AplicaPreaviso IS NOT NULL
        SET @ReglaAplicaPreaviso = @AplicaPreaviso;

    SET @DiasAntiguedad = DATEDIFF(DAY, @FechaIngreso, @FechaSalida);
    SET @AntiguedadAnios = ROUND(@DiasAntiguedad / 360.00, 4);

    SET @MesesLaborados = DATEDIFF(MONTH, @FechaIngreso, @FechaSalida);

    IF DAY(@FechaSalida) < DAY(@FechaIngreso)
        SET @MesesLaborados = @MesesLaborados - 1;

    IF @MesesLaborados < 0
        SET @MesesLaborados = 0;

    SET @DiasMesIncompleto = DATEDIFF(DAY, DATEADD(MONTH, @MesesLaborados, @FechaIngreso), @FechaSalida);

    IF @DiasMesIncompleto < 0
        SET @DiasMesIncompleto = 0;

    ;WITH MesesCompletos AS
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
        GROUP BY YEAR(NP.FechaFin), MONTH(NP.FechaFin)
        HAVING COUNT(*) >= 2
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

    IF @SalarioContrato <= 0
        THROW 52602, 'El empleado no tiene salario valido para liquidacion.', 1;

    SET @SalarioDiarioPromedio = ROUND(@SalarioPromedio6Meses / 30.00, 2);
    SET @SalarioDiarioMasAlto = ROUND(@SalarioMasAlto6Meses / 30.00, 2);
    SET @SalarioDiarioUltimo = ROUND(@UltimoSalarioOrdinario / 30.00, 2);

    IF @MesesLaborados < 3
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

        IF ISNULL(@DiasVacacionesPendientes, 0) = 0
        BEGIN
            SET @DiasVacacionesPendientes =
                ROUND((@MesesLaborados * 2.50) + (@DiasMesIncompleto * 0.0833), 2);
        END
    END

    SET @DiasVacacionesPendientes = ISNULL(@DiasVacacionesPendientes, 0);

    IF @ReglaAplicaVacaciones = 1
        SET @Vacaciones = ROUND(@SalarioDiarioPromedio * @DiasVacacionesPendientes, 2);

    IF @ReglaAplicaAguinaldo = 1
    BEGIN
        SET @DiasAguinaldo = ROUND(@MesesLaborados * 2.50, 2);
        SET @AguinaldoProporcional = ROUND(@SalarioDiarioMasAlto * @DiasAguinaldo, 2);
    END

    IF @ReglaAplicaIndemnizacion = 1
    BEGIN
        DECLARE @AniosPrimerTramo DECIMAL(10,4);
        DECLARE @AniosSegundoTramo DECIMAL(10,4);

        SET @AniosPrimerTramo =
            CASE 
                WHEN @AntiguedadAnios >= 3 THEN 3
                ELSE @AntiguedadAnios
            END;

        SET @AniosSegundoTramo =
            CASE 
                WHEN @AntiguedadAnios > 3 THEN @AntiguedadAnios - 3
                ELSE 0
            END;

        SET @DiasIndemnizacion =
              (@AniosPrimerTramo * 30.00)
            + (@AniosSegundoTramo * 20.00);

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

    IF @ReglaAplicaSalarioPendiente = 1
    BEGIN
        IF @CodigoTipoSalida = 'RENUNCIA_15_DIAS'
        BEGIN
            SET @DiasSalarioPendiente = 0;
            SET @SalarioProporcional = 0;
        END
        ELSE
        BEGIN
            IF DAY(@FechaSalida) <= 15
                SET @DiasSalarioPendiente = DAY(@FechaSalida);
            ELSE
                SET @DiasSalarioPendiente = DAY(@FechaSalida) - 15;

            SET @SalarioProporcional = ROUND(@SalarioDiarioUltimo * @DiasSalarioPendiente, 2);
        END
    END

    SET @INSSSalario = 0;
    SET @IRSalario = 0;
    SET @IRVacaciones = 0;

    IF @ReglaAplicaINSSSalario = 1
        SET @INSSSalario = ROUND(@SalarioProporcional * 0.07, 2);

    IF @ReglaAplicaIRSalario = 1
        SET @IRSalario = ROUND(@SalarioProporcional * 0.0456, 2);

    IF @ReglaAplicaIRVacaciones = 1
        SET @IRVacaciones = ROUND(@Vacaciones * 0.1395, 2);

    SET @TotalINSS = @INSSSalario;
    SET @TotalIR = @IRSalario + @IRVacaciones;

    SET @TotalIngresos =
          @Vacaciones
        + @AguinaldoProporcional
        + @Indemnizacion
        + @Preaviso
        + @SalarioProporcional;

    SET @TotalDeducciones = @TotalINSS + @TotalIR;
    SET @NetoPagar = @TotalIngresos - @TotalDeducciones;

    SET @Observacion =
        CONCAT(
            N'Tipo de salida: ', @NombreTipoSalida,
            N'. ', ISNULL(@DescripcionTipoSalida, N''),
            N' Salario contrato: C$', CONVERT(NVARCHAR(30), CAST(@SalarioContrato AS DECIMAL(18,2))),
            N'. Promedio 6 meses: C$', CONVERT(NVARCHAR(30), CAST(@SalarioPromedio6Meses AS DECIMAL(18,2))),
            N'. Salario mas alto 6 meses: C$', CONVERT(NVARCHAR(30), CAST(@SalarioMasAlto6Meses AS DECIMAL(18,2))),
            N'. Ultimo salario ordinario: C$', CONVERT(NVARCHAR(30), CAST(@UltimoSalarioOrdinario AS DECIMAL(18,2))),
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

        0 AS INSSVacaciones,
        @INSSSalario AS INSSSalario,
        @TotalINSS AS TotalINSS,

        @IRVacaciones AS IRVacaciones,
        @IRSalario AS IRSalario,
        @TotalIR AS TotalIR,

        @TotalIngresos AS TotalIngresos,
        @TotalDeducciones AS TotalDeducciones,
        @NetoPagar AS NetoPagar,
        @Observacion AS Observacion;
END
go

/* ==========================================
   3. APROBACION
   ========================================== */

CREATE OR ALTER PROCEDURE [RH].[sp_AprobarLiquidacion]
    @LiquidacionId INT,
    @UsuarioId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE RH.Liquidaciones
    SET EstadoProcesoId = (SELECT TOP 1 Id FROM RH.EstadoProcesoRH WHERE Codigo = 'APROBADO'),
        AprobadoPorId = @UsuarioId,
        AprobadoEn = SYSDATETIME()
    WHERE Id = @LiquidacionId;
END
GO

CREATE OR ALTER PROCEDURE [RH].[sp_AnularLiquidacion]
    @LiquidacionId INT,
    @UsuarioId UNIQUEIDENTIFIER = NULL,
    @Observacion NVARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE RH.Liquidaciones
    SET EstadoProcesoId = (SELECT TOP 1 Id FROM RH.EstadoProcesoRH WHERE Codigo = 'ANULADO'),
        AprobadoPorId = @UsuarioId,
        AprobadoEn = SYSDATETIME(),
        Motivo = CASE
                    WHEN ISNULL(@Observacion, '') = '' THEN Motivo
                    WHEN ISNULL(Motivo, '') = '' THEN @Observacion
                    ELSE CONCAT(Motivo, ' | RECHAZADA: ', @Observacion)
                 END
    WHERE Id = @LiquidacionId;
END
GO

/* ==========================================
   4. GENERACION Y PERSISTENCIA
   ========================================== */

CREATE OR ALTER PROCEDURE [RH].[sp_GenerarLiquidacionEmpleado]
    @EmpleadoId INT,
    @FechaSalida DATE,
    @TipoSalidaId INT,
    @DiasVacacionesPendientes DECIMAL(10,2) = NULL,
    @AplicaPreaviso BIT = NULL,
    @GeneradoPorId UNIQUEIDENTIFIER = NULL,
    @Observacion NVARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        IF OBJECT_ID('RH.Liquidaciones', 'U') IS NULL
            THROW 52610, 'No existe la tabla RH.Liquidaciones.', 1;

        DECLARE @EstadoGeneradoId INT;
        DECLARE @LiquidacionId INT;

        SELECT @EstadoGeneradoId = Id
        FROM RH.EstadoProcesoRH
        WHERE Codigo = 'GENERADO';

        DECLARE @Calc TABLE
        (
            EmpleadoId INT,
            TipoSalidaId INT,
            TipoSalidaCodigo VARCHAR(30),
            TipoSalidaNombre NVARCHAR(150),
            FechaIngreso DATE,
            FechaSalida DATE,
            SalarioContrato DECIMAL(18,2),
            SalarioPromedio6Meses DECIMAL(18,2),
            SalarioMasAlto6Meses DECIMAL(18,2),
            UltimoSalarioOrdinario DECIMAL(18,2),
            SalarioDiarioPromedio DECIMAL(18,2),
            SalarioDiarioMasAlto DECIMAL(18,2),
            SalarioDiarioUltimo DECIMAL(18,2),
            DiasAntiguedad INT,
            AntiguedadAnios DECIMAL(10,4),
            MesesLaborados INT,
            DiasMesIncompleto INT,
            DiasVacacionesPendientes DECIMAL(10,2),
            Vacaciones DECIMAL(18,2),
            DiasAguinaldo DECIMAL(10,2),
            Aguinaldo DECIMAL(18,2),
            DiasIndemnizacion DECIMAL(10,2),
            Indemnizacion DECIMAL(18,2),
            DiasPreaviso INT,
            Preaviso DECIMAL(18,2),
            DiasSalarioPendiente INT,
            SalarioProporcional DECIMAL(18,2),
            INSSVacaciones DECIMAL(18,2),
            INSSSalario DECIMAL(18,2),
            TotalINSS DECIMAL(18,2),
            IRVacaciones DECIMAL(18,2),
            IRSalario DECIMAL(18,2),
            TotalIR DECIMAL(18,2),
            TotalIngresos DECIMAL(18,2),
            TotalDeducciones DECIMAL(18,2),
            NetoPagar DECIMAL(18,2),
            Observacion NVARCHAR(500)
        );

        INSERT INTO @Calc
        EXEC RH.sp_CalcularLiquidacionEmpleado
            @EmpleadoId = @EmpleadoId,
            @FechaSalida = @FechaSalida,
            @TipoSalidaId = @TipoSalidaId,
            @DiasVacacionesPendientes = @DiasVacacionesPendientes,
            @AplicaPreaviso = @AplicaPreaviso;

        BEGIN TRAN;

        INSERT INTO RH.Liquidaciones
        (
            EmpleadoId,
            FechaLiquidacion,
            Motivo,
            Aguinaldo,
            VacacionesPendientes,
            Indemnizacion,
            TotalPagar,
            FechaIngreso,
            FechaSalida,
            TipoSalidaId,
            SalarioPromedio,
            DiasVacacionesPendientes,
            DiasAguinaldoPendiente,
            Preaviso,
            DiasPreaviso,
            DiasIndemnizacion,
            AntiguedadAnios,
            DiasSalarioPendiente,
            SalarioPendiente,
            TotalIngresos,
            TotalDeducciones,
            NetoPagar,
            EstadoProcesoId,
            GeneradoPorId,
            GeneradoEn,
            ObservacionCalculo
        )
        SELECT
            EmpleadoId,
            CONVERT(DATE, GETDATE()),
            @Observacion,
            Aguinaldo,
            Vacaciones,
            Indemnizacion,
            TotalIngresos,
            FechaIngreso,
            FechaSalida,
            TipoSalidaId,
            SalarioPromedio6Meses,
            DiasVacacionesPendientes,
            DiasAguinaldo,
            Preaviso,
            DiasPreaviso,
            DiasIndemnizacion,
            AntiguedadAnios,
            DiasSalarioPendiente,
            SalarioProporcional,
            TotalIngresos,
            TotalDeducciones,
            NetoPagar,
            @EstadoGeneradoId,
            @GeneradoPorId,
            SYSDATETIME(),
            Observacion
        FROM @Calc;

        SET @LiquidacionId = SCOPE_IDENTITY();

        INSERT INTO RH.LiquidacionDetalle
        (
            LiquidacionId,
            ConceptoNominaId,
            Tipo,
            Monto,
            Observacion
        )
        SELECT
            @LiquidacionId,
            C.Id,
            'I',
            X.Monto,
            X.Observacion
        FROM
        (
            SELECT 'LIQ_VACACIONES' AS Codigo, Vacaciones AS Monto, N'Vacaciones pendientes' AS Observacion FROM @Calc
            UNION ALL
            SELECT 'LIQ_AGUINALDO', Aguinaldo, N'Aguinaldo proporcional' FROM @Calc
            UNION ALL
            SELECT 'LIQ_INDEMNIZACION', Indemnizacion, N'Indemnizacion' FROM @Calc
            UNION ALL
            SELECT 'LIQ_SALARIO_PENDIENTE', SalarioProporcional, N'Salario proporcional' FROM @Calc
        ) X
        INNER JOIN RH.ConceptosNomina C
            ON C.Codigo = X.Codigo
        WHERE ISNULL(X.Monto, 0) > 0;

        INSERT INTO RH.LiquidacionDetalle
        (
            LiquidacionId,
            ConceptoNominaId,
            Tipo,
            Monto,
            Observacion
        )
        SELECT
            @LiquidacionId,
            C.Id,
            'D',
            X.Monto,
            X.Observacion
        FROM
        (
            SELECT 'INSS_LABORAL' AS Codigo, TotalINSS AS Monto, N'Deduccion INSS' AS Observacion FROM @Calc
            UNION ALL
            SELECT 'IR', TotalIR, N'Impuesto sobre la renta' FROM @Calc
        ) X
        INNER JOIN RH.ConceptosNomina C
            ON C.Codigo = X.Codigo
        WHERE ISNULL(X.Monto, 0) > 0;

        COMMIT;

        SELECT @LiquidacionId AS LiquidacionId;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK;

        THROW;
    END CATCH
END
GO
