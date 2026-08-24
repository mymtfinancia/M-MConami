CREATE OR ALTER PROCEDURE [RH].[sp_CalcularAguinaldoEmpleado]
(
    @EmpleadoId INT,
    @Anio INT
)
AS
BEGIN
    SET NOCOUNT ON;

    BEGIN TRY

        DECLARE
            @FechaInicioPeriodo DATE,
            @FechaCorte DATE,
            @FechaIngresoOriginal DATE,
            @FechaIngreso DATE,
            @FechaInicioPromedio DATE,

            @DiasLaborados INT = 0,
            @MesesCompletosPeriodo INT = 0,
            @DiasResidualesPeriodo INT = 0,
            @FechaDespuesMeses DATE,
            @MesesLaborados DECIMAL(10,2) = 0,

            @SalarioBaseMensual DECIMAL(18,2) = 0,
            @BonoFijoMensual DECIMAL(18,2) = 0,
            @SalarioContrato DECIMAL(18,2) = 0,

            @SalarioMasAlto6Meses DECIMAL(18,2) = 0,
            @SalarioMensualAguinaldo DECIMAL(18,2) = 0,
            @ComisionMasAlta DECIMAL(18,2) = 0,

            @MontoAguinaldo DECIMAL(18,2) = 0,
            @AdelantoAguinaldo DECIMAL(18,2) = 0,
            @INSS DECIMAL(18,2) = 0,
            @IR DECIMAL(18,2) = 0,
            @NetoPagar DECIMAL(18,2) = 0;

        IF NOT EXISTS
        (
            SELECT 1
            FROM RH.Empleados
            WHERE Id = @EmpleadoId
        )
        BEGIN
            RAISERROR('El empleado no existe.', 16, 1);
            RETURN;
        END;

        SET @FechaInicioPeriodo = DATEFROMPARTS(@Anio - 1, 12, 1);
        SET @FechaCorte = DATEFROMPARTS(@Anio, 11, 30);

        SELECT
            @FechaIngresoOriginal = ISNULL(FechaIngreso, FechaContratacion),
            @SalarioBaseMensual = ISNULL(SalarioBase, 0),
            @BonoFijoMensual = ISNULL(BonoFijo, 0)
        FROM RH.Empleados
        WHERE Id = @EmpleadoId;

        IF @FechaIngresoOriginal IS NULL
            SET @FechaIngresoOriginal = @FechaInicioPeriodo;

        SET @FechaIngreso = @FechaIngresoOriginal;

        IF @FechaIngreso < @FechaInicioPeriodo
            SET @FechaIngreso = @FechaInicioPeriodo;

        SET @SalarioContrato =
              ISNULL(@SalarioBaseMensual, 0)
            + ISNULL(@BonoFijoMensual, 0);

        IF @FechaIngreso > @FechaCorte
        BEGIN
            SET @DiasLaborados = 0;
            SET @MesesLaborados = 0;
        END
        ELSE
        BEGIN
            SET @DiasLaborados = DATEDIFF(DAY, @FechaIngreso, @FechaCorte) + 1;

            SET @MesesCompletosPeriodo = DATEDIFF(MONTH, @FechaIngreso, @FechaCorte);

            IF DATEADD(MONTH, @MesesCompletosPeriodo, @FechaIngreso) > @FechaCorte
                SET @MesesCompletosPeriodo = @MesesCompletosPeriodo - 1;

            IF @MesesCompletosPeriodo < 0
                SET @MesesCompletosPeriodo = 0;

            SET @FechaDespuesMeses = DATEADD(MONTH, @MesesCompletosPeriodo, @FechaIngreso);
            SET @DiasResidualesPeriodo = DATEDIFF(DAY, @FechaDespuesMeses, @FechaCorte);

            IF @FechaDespuesMeses < @FechaCorte
                SET @DiasResidualesPeriodo = @DiasResidualesPeriodo + 1;

            IF @DiasResidualesPeriodo < 0
                SET @DiasResidualesPeriodo = 0;

            SET @MesesLaborados = ROUND(@MesesCompletosPeriodo + (@DiasResidualesPeriodo / 30.00), 2);
        END;

        IF @MesesLaborados > 12
            SET @MesesLaborados = 12;

        IF @MesesLaborados < 0
            SET @MesesLaborados = 0;

        IF @MesesLaborados >= 6
            SET @FechaInicioPromedio = DATEADD(DAY, 1, EOMONTH(@FechaCorte, -6));
        ELSE
            SET @FechaInicioPromedio = @FechaIngreso;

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
              AND NP.FechaFin BETWEEN @FechaInicioPromedio AND @FechaCorte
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
              AND ISNULL(D.Fecha, D.FechaInicio) BETWEEN @FechaInicioPromedio AND @FechaCorte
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
            @SalarioMasAlto6Meses = MAX(TotalMes)
        FROM Ultimos6;

        IF ISNULL(@SalarioMasAlto6Meses, 0) < @SalarioContrato
            SET @SalarioMensualAguinaldo = @SalarioContrato;
        ELSE
            SET @SalarioMensualAguinaldo = @SalarioMasAlto6Meses;

        SET @ComisionMasAlta =
            CASE
                WHEN @SalarioMensualAguinaldo - @SalarioContrato < 0 THEN 0
                ELSE @SalarioMensualAguinaldo - @SalarioContrato
            END;

        SET @MontoAguinaldo =
            ROUND
            (
                (@SalarioMensualAguinaldo / 12.00) * @MesesLaborados,
                2
            );

        SET @INSS = 0;
        SET @IR = 0;

        SELECT
            @AdelantoAguinaldo = ISNULL(SUM(AA.MontoSolicitado), 0)
        FROM RH.AdelantoAguinaldoSolicitudes AA
        INNER JOIN RH.EstadoProcesoRH EP
            ON EP.Id = AA.EstadoProcesoId
        WHERE AA.EmpleadoId = @EmpleadoId
          AND AA.Anio = @Anio
          AND EP.Codigo = 'APROBADO';

        SET @NetoPagar = @MontoAguinaldo - @AdelantoAguinaldo - @INSS - @IR;

        IF @NetoPagar < 0
            SET @NetoPagar = 0;

        SELECT
            @EmpleadoId AS EmpleadoId,
            @FechaIngresoOriginal AS FechaIngresoOriginal,
            @FechaIngreso AS FechaIngresoPeriodo,
            @FechaInicioPeriodo AS FechaInicioPeriodo,
            @FechaCorte AS FechaCorte,
            @FechaInicioPromedio AS FechaInicioPromedio,

            @SalarioBaseMensual AS SalarioBase,
            @BonoFijoMensual AS BonoFijo,
            @SalarioContrato AS SalarioContrato,

            @SalarioMasAlto6Meses AS SalarioMasAlto6Meses,
            @SalarioMensualAguinaldo AS SalarioMensualAguinaldo,
            @BonoFijoMensual AS Viatico,
            @ComisionMasAlta AS ComisionMasAlta,

            @DiasLaborados AS DiasLaborados,
            @MesesLaborados AS MesesLaborados,

            @MontoAguinaldo AS MontoAguinaldo,
            @AdelantoAguinaldo AS AdelantoAguinaldo,
            @INSS AS INSS,
            @IR AS IR,
            @NetoPagar AS NetoPagar;

    END TRY
    BEGIN CATCH

        DECLARE @MensajeError NVARCHAR(MAX);
        SET @MensajeError = ERROR_MESSAGE();
        RAISERROR(@MensajeError, 16, 1);

    END CATCH
END
GO

CREATE OR ALTER PROCEDURE [RH].[sp_GenerarAguinaldo]
(
    @Anio INT,
    @UsuarioId UNIQUEIDENTIFIER = NULL,
    @Observacion NVARCHAR(500) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY

        /* =====================================================
           VARIABLES
           ===================================================== */
        DECLARE
            @AguinaldoId INT,
            @AguinaldoExistenteId INT,

            @EmpleadoId INT,

            @TotalBruto DECIMAL(18,2) = 0,
            @TotalDeducciones DECIMAL(18,2) = 0,
            @TotalNeto DECIMAL(18,2) = 0;

        /* =====================================================
           VALIDAR SI EXISTE APROBADO / PAGADO
           ===================================================== */
        IF EXISTS
        (
            SELECT 1
            FROM RH.Aguinaldos
            WHERE Anio = @Anio
              AND EstadoProcesoId IN (3,4)
        )
        BEGIN

            RAISERROR(
                'El aguinaldo ya fue aprobado o pagado y no puede regenerarse.',
                16,
                1
            );

            RETURN;

        END

        /* =====================================================
           BUSCAR AGUINALDO EXISTENTE
           NO APROBADO
           ===================================================== */
        SELECT TOP 1
            @AguinaldoExistenteId = Id
        FROM RH.Aguinaldos
        WHERE Anio = @Anio
          AND EstadoProcesoId NOT IN (3,4);

        /* =====================================================
           ELIMINAR ANTERIOR
           ===================================================== */
        IF @AguinaldoExistenteId IS NOT NULL
        BEGIN

            DELETE FROM RH.AguinaldoDetalle
            WHERE AguinaldoId = @AguinaldoExistenteId;

            DELETE FROM RH.Aguinaldos
            WHERE Id = @AguinaldoExistenteId;

        END

        /* =====================================================
           CREAR CABECERA
           ===================================================== */
        INSERT INTO RH.Aguinaldos
        (
            Anio,
            FechaGeneracion,
            EstadoProcesoId,

            TotalBruto,
            TotalDeducciones,
            TotalNeto,

            Observacion,
            CreadoPorId
        )
        VALUES
        (
            @Anio,
            GETDATE(),
            1,

            0,
            0,
            0,

            @Observacion,
            @UsuarioId
        );

        SET @AguinaldoId = SCOPE_IDENTITY();

        /* =====================================================
           TABLA TEMPORAL
           ===================================================== */
        CREATE TABLE #ResultadoAguinaldo
        (
            EmpleadoId INT,
            FechaIngresoOriginal DATE,
            FechaIngresoPeriodo DATE,
            FechaInicioPeriodo DATE,
            FechaCorte DATE,
            FechaInicioPromedio DATE,

            SalarioBase DECIMAL(18,2),
            BonoFijo DECIMAL(18,2),
            SalarioContrato DECIMAL(18,2),
            SalarioMasAlto6Meses DECIMAL(18,2),
            SalarioMensualAguinaldo DECIMAL(18,2),
            Viatico DECIMAL(18,2),
            ComisionMasAlta DECIMAL(18,2),

            DiasLaborados INT,
            MesesLaborados DECIMAL(10,2),

            MontoAguinaldo DECIMAL(18,2),

            AdelantoAguinaldo DECIMAL(18,2),
            INSS DECIMAL(18,2),
            IR DECIMAL(18,2),

            NetoPagar DECIMAL(18,2)
        );

        BEGIN TRAN;

        /* =====================================================
           CURSOR EMPLEADOS ACTIVOS
           ===================================================== */
        DECLARE empleados_cursor CURSOR FOR

            SELECT E.Id
            FROM RH.Empleados E
            WHERE E.EstadoId = 2;

        OPEN empleados_cursor;

        FETCH NEXT FROM empleados_cursor
        INTO @EmpleadoId;

        WHILE @@FETCH_STATUS = 0
        BEGIN

            DELETE FROM #ResultadoAguinaldo;

            /* ================================================
               CALCULAR AGUINALDO
               ================================================ */
            INSERT INTO #ResultadoAguinaldo
            EXEC RH.sp_CalcularAguinaldoEmpleado
                @EmpleadoId = @EmpleadoId,
                @Anio = @Anio;

            /* ================================================
               INSERTAR DETALLE
               ================================================ */
            INSERT INTO RH.AguinaldoDetalle
            (
                AguinaldoId,
                EmpleadoId,

                FechaIngreso,
                FechaCorte,

                SalarioBase,
                SalarioPromedio,
                Viatico,
                ComisionMasAlta,

                DiasLaborados,
                MesesLaborados,

                MontoAguinaldo,

                AdelantoAguinaldo,
                INSS,
                IR,

                Observacion,

                NetoPagar
            )
            SELECT
                @AguinaldoId,
                EmpleadoId,

                FechaIngresoOriginal,
                FechaCorte,

                SalarioBase,
                SalarioMensualAguinaldo,
                Viatico,
                ComisionMasAlta,

                DiasLaborados,
                MesesLaborados,

                MontoAguinaldo,

                AdelantoAguinaldo,
                INSS,
                IR,

                CONCAT(
                    N'Ingreso original: ', CONVERT(NVARCHAR(10), FechaIngresoOriginal, 23),
                    N' | Ingreso periodo: ', CONVERT(NVARCHAR(10), FechaIngresoPeriodo, 23),
                    N' | Inicio periodo: ', CONVERT(NVARCHAR(10), FechaInicioPeriodo, 23),
                    N' | Inicio promedio: ', CONVERT(NVARCHAR(10), FechaInicioPromedio, 23),
                    N' | Bono fijo: C$', CONVERT(NVARCHAR(30), CAST(BonoFijo AS DECIMAL(18,2))),
                    N' | Salario contrato: C$', CONVERT(NVARCHAR(30), CAST(SalarioContrato AS DECIMAL(18,2))),
                    N' | Salario mas alto 6 meses: C$', CONVERT(NVARCHAR(30), CAST(SalarioMasAlto6Meses AS DECIMAL(18,2))),
                    N' | Salario usado para aguinaldo: C$', CONVERT(NVARCHAR(30), CAST(SalarioMensualAguinaldo AS DECIMAL(18,2))),
                    N' | Adelantos aplicados: C$', CONVERT(NVARCHAR(30), CAST(AdelantoAguinaldo AS DECIMAL(18,2)))
                ),

                NetoPagar
            FROM #ResultadoAguinaldo;

            /* ================================================
               ACUMULAR TOTALES
               ================================================ */
            SELECT
                @TotalBruto =
                    @TotalBruto + ISNULL(MontoAguinaldo,0),

                @TotalDeducciones =
                    @TotalDeducciones
                    + ISNULL(AdelantoAguinaldo,0)
                    + ISNULL(INSS,0)
                    + ISNULL(IR,0),

                @TotalNeto =
                    @TotalNeto + ISNULL(NetoPagar,0)

            FROM #ResultadoAguinaldo;

            FETCH NEXT FROM empleados_cursor
            INTO @EmpleadoId;

        END

        CLOSE empleados_cursor;
        DEALLOCATE empleados_cursor;

        /* =====================================================
           ACTUALIZAR CABECERA
           ===================================================== */
        UPDATE RH.Aguinaldos
        SET
            TotalBruto = @TotalBruto,
            TotalDeducciones = @TotalDeducciones,
            TotalNeto = @TotalNeto
        WHERE Id = @AguinaldoId;

        COMMIT;

        /* =====================================================
           RESULTADO
           ===================================================== */
        SELECT
            @AguinaldoId AS AguinaldoId,
            @TotalBruto AS TotalBruto,
            @TotalDeducciones AS TotalDeducciones,
            @TotalNeto AS TotalNeto;

    END TRY
    BEGIN CATCH

        IF @@TRANCOUNT > 0
            ROLLBACK;

        DECLARE @MensajeError NVARCHAR(MAX);

        SET @MensajeError = ERROR_MESSAGE();

        RAISERROR(@MensajeError,16,1);

    END CATCH

END
GO


CREATE OR ALTER PROCEDURE [RH].[sp_AprobarAguinaldo]
    @AguinaldoId INT,
    @UsuarioId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;

    EXEC RH.sp_CambiarEstadoProcesoRH
        @Tabla = 'RH.Aguinaldos',
        @RegistroId = @AguinaldoId,
        @CodigoEstado = 'APROBADO',
        @UsuarioId = @UsuarioId;
END
