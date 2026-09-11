/* ============================================================
   07. VACACIONES
   Acumulacion diaria + cierre mensual + trazabilidad.
   ============================================================ */

/* ==========================================
   1. RECONSTRUIR RESUMEN
   ========================================== */

CREATE OR ALTER PROCEDURE [RH].[sp_RecalcularVacacionEmpleado]
    @VacacionEmpleadoId INT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE VE
    SET
        DiasGanados =
            ISNULL((
                SELECT SUM(M.Dias)
                FROM RH.VacacionMovimiento M
                WHERE M.VacacionEmpleadoId = VE.Id
                  AND M.TipoMovimiento IN ('SALDO_INICIAL', 'GANADO_DIARIO', 'AJUSTE_CIERRE')
            ), 0),
        DiasTomados =
            ISNULL((
                SELECT SUM(M.Dias)
                FROM RH.VacacionMovimiento M
                WHERE M.VacacionEmpleadoId = VE.Id
                  AND M.TipoMovimiento = 'TOMADO'
            ), 0),
        DiasPagados =
            ISNULL((
                SELECT SUM(M.Dias)
                FROM RH.VacacionMovimiento M
                WHERE M.VacacionEmpleadoId = VE.Id
                  AND M.TipoMovimiento = 'PAGADO'
            ), 0),
        DiasLiquidados =
            ISNULL((
                SELECT SUM(M.Dias)
                FROM RH.VacacionMovimiento M
                WHERE M.VacacionEmpleadoId = VE.Id
                  AND M.TipoMovimiento = 'LIQUIDADO'
            ), 0),
        ActualizadoEn = SYSDATETIME()
    FROM RH.VacacionEmpleado VE
    WHERE VE.Id = @VacacionEmpleadoId;
END
GO

/* ==========================================
   2. ASEGURAR RESUMEN ANUAL
   ========================================== */

CREATE OR ALTER PROCEDURE [RH].[sp_AsegurarVacacionEmpleado]
    @EmpleadoId INT,
    @Anio INT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @VacacionEmpleadoId INT;
    DECLARE @SaldoAnterior DECIMAL(10,4) = 0;
    DECLARE @ReferenciaTraslado VARCHAR(50) = 'TRASLADO-' + CONVERT(VARCHAR(4), @Anio);

    IF NOT EXISTS
    (
        SELECT 1
        FROM RH.VacacionEmpleado
        WHERE EmpleadoId = @EmpleadoId
          AND Anio = @Anio
    )
    BEGIN
        INSERT INTO RH.VacacionEmpleado
        (
            EmpleadoId,
            Anio,
            DiasGanados,
            DiasTomados,
            DiasPagados,
            DiasLiquidados
        )
        VALUES
        (
            @EmpleadoId,
            @Anio,
            0, 0, 0, 0
        );

        SELECT
            @VacacionEmpleadoId = Id
        FROM RH.VacacionEmpleado
        WHERE EmpleadoId = @EmpleadoId
          AND Anio = @Anio;

        SELECT
            @SaldoAnterior = ISNULL(SaldoDias, 0)
        FROM RH.VacacionEmpleado
        WHERE EmpleadoId = @EmpleadoId
          AND Anio = @Anio - 1;

        IF @SaldoAnterior > 0
           AND NOT EXISTS
           (
               SELECT 1
               FROM RH.VacacionMovimiento
               WHERE VacacionEmpleadoId = @VacacionEmpleadoId
                 AND TipoMovimiento = 'SALDO_INICIAL'
                 AND Referencia = @ReferenciaTraslado
           )
        BEGIN
            INSERT INTO RH.VacacionMovimiento
            (
                VacacionEmpleadoId,
                EmpleadoId,
                FechaMovimiento,
                TipoMovimiento,
                Dias,
                Referencia,
                Observacion,
                EsCierreMensual,
                CreadoPorId
            )
            VALUES
            (
                @VacacionEmpleadoId,
                @EmpleadoId,
                DATEFROMPARTS(@Anio, 1, 1),
                'SALDO_INICIAL',
                @SaldoAnterior,
                @ReferenciaTraslado,
                'Saldo trasladado del anio anterior',
                0,
                NULL
            );

            EXEC RH.sp_RecalcularVacacionEmpleado
                @VacacionEmpleadoId = @VacacionEmpleadoId;
        END
    END

    SELECT Id
    FROM RH.VacacionEmpleado
    WHERE EmpleadoId = @EmpleadoId
      AND Anio = @Anio;
END
GO

/* ==========================================
   3. ACUMULACION DIARIA
   ==========================================
   Genera el proporcional diario del mes.
   Para un empleado activo todo el mes, el total mensual sera 2.5.
   ========================================== */

CREATE OR ALTER PROCEDURE [RH].[sp_GenerarVacacionesDiarias]
    @FechaProceso DATE,
    @UsuarioId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        IF @FechaProceso IS NULL
            THROW 52520, 'La fecha de proceso es requerida.', 1;

        DECLARE @Anio INT = YEAR(@FechaProceso);
        DECLARE @Mes INT = MONTH(@FechaProceso);
        DECLARE @FechaInicioMes DATE = DATEFROMPARTS(@Anio, @Mes, 1);
        DECLARE @FechaFinMes DATE = EOMONTH(@FechaProceso);
        DECLARE @DiasDelMes INT = DAY(@FechaFinMes);
        DECLARE @DiasVacacionesMes DECIMAL(10,4) = 2.5;
        DECLARE @DiasDiarios DECIMAL(10,8);
        DECLARE @BitacoraId INT = NULL;
        DECLARE @NumeroEjecucion INT = 1;
        DECLARE @EmpleadosElegibles INT = 0;
        DECLARE @RegistrosVacacionCreados INT = 0;
        DECLARE @MovimientosEliminados INT = 0;
        DECLARE @MovimientosInsertados INT = 0;

        SELECT TOP 1 @DiasVacacionesMes = ISNULL(ValorDecimal, 2.5)
        FROM RH.ConfiguracionNomina
        WHERE Codigo = 'DIAS_VACACIONES_MES'
          AND Activo = 1;

        SET @DiasDiarios = @DiasVacacionesMes / NULLIF(@DiasDelMes, 0);

        SELECT
            @NumeroEjecucion = ISNULL(MAX(NumeroEjecucion), 0) + 1
        FROM RH.VacacionProcesoDiarioBitacora WITH (UPDLOCK, HOLDLOCK)
        WHERE FechaProceso = @FechaProceso;

        INSERT INTO RH.VacacionProcesoDiarioBitacora
        (
            FechaProceso,
            Anio,
            Mes,
            DiasDelMes,
            DiasVacacionesMes,
            DiasDiarios,
            NumeroEjecucion,
            EmpleadosElegibles,
            RegistrosVacacionCreados,
            MovimientosEliminados,
            MovimientosInsertados,
            Estado,
            Mensaje,
            EjecutadoPorId
        )
        VALUES
        (
            @FechaProceso,
            @Anio,
            @Mes,
            @DiasDelMes,
            @DiasVacacionesMes,
            @DiasDiarios,
            @NumeroEjecucion,
            0,
            0,
            0,
            0,
            'EN_PROCESO',
            N'Proceso iniciado.',
            @UsuarioId
        );

        SET @BitacoraId = SCOPE_IDENTITY();

        BEGIN TRAN;

        CREATE TABLE #EmpleadosActivos
        (
            EmpleadoId INT NOT NULL PRIMARY KEY,
            FechaIngreso DATE NOT NULL,
            FechaInicioDevengo DATE NOT NULL,
            DiasElegiblesMes INT NOT NULL
        );

        INSERT INTO #EmpleadosActivos
        (
            EmpleadoId,
            FechaIngreso,
            FechaInicioDevengo,
            DiasElegiblesMes
        )
        SELECT
            E.Id,
            F.FechaIngreso,
            D.FechaInicioDevengo,
            DATEDIFF(DAY, D.FechaInicioDevengo, @FechaProceso) + 1
        FROM RH.Empleados E
        CROSS APPLY
        (
            SELECT CONVERT(DATE, ISNULL(E.FechaIngreso, E.FechaContratacion)) AS FechaIngreso
        ) F
        CROSS APPLY
        (
            SELECT
                CASE
                    WHEN F.FechaIngreso > @FechaInicioMes THEN F.FechaIngreso
                    ELSE @FechaInicioMes
                END AS FechaInicioDevengo
        ) D
        WHERE F.FechaIngreso <= @FechaProceso
          AND (E.FechaFinalizacion IS NULL OR CONVERT(DATE, E.FechaFinalizacion) >= @FechaProceso)
          AND ISNULL(E.EstadoId, 2) = 2;

        SELECT @EmpleadosElegibles = COUNT(1)
        FROM #EmpleadosActivos;

        DECLARE @VacacionEmpleadoIds TABLE
        (
            VacacionEmpleadoId INT NOT NULL
        );

        DECLARE @VacacionesAfectadas TABLE
        (
            VacacionEmpleadoId INT NOT NULL
        );

        DECLARE @VacacionesCreadas TABLE
        (
            VacacionEmpleadoId INT NOT NULL PRIMARY KEY
        );

        MERGE RH.VacacionEmpleado AS T
        USING
        (
            SELECT EmpleadoId, @Anio AS Anio
            FROM #EmpleadosActivos
        ) AS S
        ON T.EmpleadoId = S.EmpleadoId
       AND T.Anio = S.Anio
        WHEN NOT MATCHED THEN
            INSERT
            (
                EmpleadoId,
                Anio,
                DiasGanados,
                DiasTomados,
                DiasPagados,
                DiasLiquidados
            )
            VALUES
            (
                S.EmpleadoId,
                S.Anio,
                0, 0, 0, 0
            )
        OUTPUT INSERTED.Id INTO @VacacionesCreadas(VacacionEmpleadoId);

        SELECT @RegistrosVacacionCreados = COUNT(1)
        FROM @VacacionesCreadas;

        INSERT INTO RH.VacacionMovimiento
        (
            VacacionEmpleadoId,
            EmpleadoId,
            FechaMovimiento,
            TipoMovimiento,
            Dias,
            Referencia,
            Observacion,
            EsCierreMensual,
            CreadoPorId
        )
        OUTPUT INSERTED.VacacionEmpleadoId INTO @VacacionesAfectadas(VacacionEmpleadoId)
        SELECT
            VE.Id,
            VE.EmpleadoId,
            DATEFROMPARTS(@Anio, 1, 1),
            'SALDO_INICIAL',
            CAST(VEAnterior.SaldoDias AS DECIMAL(10,4)),
            'TRASLADO-' + CONVERT(VARCHAR(4), @Anio),
            'Saldo trasladado del anio anterior',
            0,
            @UsuarioId
        FROM @VacacionesCreadas VC
        INNER JOIN RH.VacacionEmpleado VE
            ON VE.Id = VC.VacacionEmpleadoId
        INNER JOIN RH.VacacionEmpleado VEAnterior
            ON VEAnterior.EmpleadoId = VE.EmpleadoId
           AND VEAnterior.Anio = @Anio - 1
        WHERE ISNULL(VEAnterior.SaldoDias, 0) > 0
          AND NOT EXISTS
          (
              SELECT 1
              FROM RH.VacacionMovimiento VM WITH (UPDLOCK, HOLDLOCK)
              WHERE VM.VacacionEmpleadoId = VE.Id
                AND VM.TipoMovimiento = 'SALDO_INICIAL'
                AND VM.Referencia = 'TRASLADO-' + CONVERT(VARCHAR(4), @Anio)
          );

        SET @MovimientosInsertados = @MovimientosInsertados + @@ROWCOUNT;

        DELETE VM
        OUTPUT DELETED.VacacionEmpleadoId INTO @VacacionesAfectadas(VacacionEmpleadoId)
        FROM RH.VacacionMovimiento VM
        INNER JOIN RH.VacacionEmpleado VE
            ON VE.Id = VM.VacacionEmpleadoId
        WHERE VM.TipoMovimiento = 'GANADO_DIARIO'
          AND VM.FechaMovimiento = @FechaProceso
          AND VE.Anio = @Anio;

        SET @MovimientosEliminados = @@ROWCOUNT;

        CREATE TABLE #AcumulacionVacaciones
        (
            VacacionEmpleadoId INT NOT NULL PRIMARY KEY,
            EmpleadoId INT NOT NULL,
            DiasEsperados DECIMAL(18,10) NOT NULL,
            DiasRegistrados DECIMAL(18,10) NOT NULL,
            DiasPendientes DECIMAL(18,10) NOT NULL
        );

        INSERT INTO #AcumulacionVacaciones
        (
            VacacionEmpleadoId,
            EmpleadoId,
            DiasEsperados,
            DiasRegistrados,
            DiasPendientes
        )
        SELECT
            VE.Id,
            EA.EmpleadoId,
            CAST(
                CASE
                    WHEN EA.FechaInicioDevengo = @FechaInicioMes
                         AND @FechaProceso = @FechaFinMes
                        THEN @DiasVacacionesMes
                    ELSE @DiasDiarios * EA.DiasElegiblesMes
                END AS DECIMAL(18,10)
            ),
            CAST(ISNULL(M.DiasRegistrados, 0) AS DECIMAL(18,10)),
            CAST(
                CASE
                    WHEN EA.FechaInicioDevengo = @FechaInicioMes
                         AND @FechaProceso = @FechaFinMes
                        THEN @DiasVacacionesMes
                    ELSE @DiasDiarios * EA.DiasElegiblesMes
                END - ISNULL(M.DiasRegistrados, 0) AS DECIMAL(18,10)
            )
        FROM RH.VacacionEmpleado VE
        INNER JOIN #EmpleadosActivos EA
            ON EA.EmpleadoId = VE.EmpleadoId
        OUTER APPLY
        (
            SELECT SUM(VM.Dias) AS DiasRegistrados
            FROM RH.VacacionMovimiento VM
            WHERE VM.VacacionEmpleadoId = VE.Id
              AND VM.TipoMovimiento = 'GANADO_DIARIO'
              AND VM.FechaMovimiento >= @FechaInicioMes
              AND VM.FechaMovimiento <= @FechaProceso
        ) M
        WHERE VE.Anio = @Anio;

        INSERT INTO RH.VacacionMovimiento
        (
            VacacionEmpleadoId,
            EmpleadoId,
            FechaMovimiento,
            TipoMovimiento,
            Dias,
            Referencia,
            Observacion,
            EsCierreMensual,
            CreadoPorId
        )
        OUTPUT INSERTED.VacacionEmpleadoId INTO @VacacionEmpleadoIds(VacacionEmpleadoId)
        SELECT
            AV.VacacionEmpleadoId,
            AV.EmpleadoId,
            @FechaProceso,
            'GANADO_DIARIO',
            AV.DiasPendientes,
            CONCAT('VAC-D-', CONVERT(VARCHAR(8), @FechaProceso, 112)),
            CASE
                WHEN AV.DiasPendientes > @DiasDiarios THEN 'Acumulacion diaria y recuperacion de dias pendientes'
                ELSE 'Acumulacion diaria de vacaciones'
            END,
            CASE WHEN @FechaProceso = @FechaFinMes THEN 1 ELSE 0 END,
            @UsuarioId
        FROM #AcumulacionVacaciones AV
        WHERE AV.DiasPendientes > 0.00000001;

        SET @MovimientosInsertados = @MovimientosInsertados + @@ROWCOUNT;

        INSERT INTO @VacacionEmpleadoIds (VacacionEmpleadoId)
        SELECT DISTINCT VA.VacacionEmpleadoId
        FROM @VacacionesAfectadas
        AS VA
        WHERE NOT EXISTS
        (
            SELECT 1
            FROM @VacacionEmpleadoIds X
            WHERE X.VacacionEmpleadoId = VA.VacacionEmpleadoId
        );

        DECLARE @VacacionEmpleadoId INT;
        DECLARE recalc_cursor CURSOR LOCAL FAST_FORWARD FOR
            SELECT DISTINCT VacacionEmpleadoId
            FROM @VacacionEmpleadoIds;

        OPEN recalc_cursor;
        FETCH NEXT FROM recalc_cursor INTO @VacacionEmpleadoId;

        WHILE @@FETCH_STATUS = 0
        BEGIN
            EXEC RH.sp_RecalcularVacacionEmpleado @VacacionEmpleadoId = @VacacionEmpleadoId;
            FETCH NEXT FROM recalc_cursor INTO @VacacionEmpleadoId;
        END

        CLOSE recalc_cursor;
        DEALLOCATE recalc_cursor;

        COMMIT;

        UPDATE RH.VacacionProcesoDiarioBitacora
        SET
            EmpleadosElegibles = @EmpleadosElegibles,
            RegistrosVacacionCreados = @RegistrosVacacionCreados,
            MovimientosEliminados = @MovimientosEliminados,
            MovimientosInsertados = @MovimientosInsertados,
            Estado = 'COMPLETADO',
            Mensaje = CONCAT(
                N'Proceso completado. Dia mensual: ',
                CONVERT(NVARCHAR(30), CAST(@DiasDiarios AS DECIMAL(10,8))),
                N'. Reejecucion segura aplicada.'
            ),
            FinalizadoEn = SYSDATETIME()
        WHERE Id = @BitacoraId;

        SELECT
            @FechaProceso AS FechaProceso,
            @NumeroEjecucion AS NumeroEjecucion,
            @DiasDelMes AS DiasDelMes,
            @DiasVacacionesMes AS DiasVacacionesMes,
            @DiasDiarios AS DiasDiarios,
            @EmpleadosElegibles AS EmpleadosElegibles,
            @RegistrosVacacionCreados AS RegistrosVacacionCreados,
            @MovimientosEliminados AS MovimientosEliminados,
            @MovimientosInsertados AS MovimientosInsertados;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK;

        IF @BitacoraId IS NOT NULL
        BEGIN
            UPDATE RH.VacacionProcesoDiarioBitacora
            SET
                Estado = 'ERROR',
                Mensaje = ERROR_MESSAGE(),
                FinalizadoEn = SYSDATETIME()
            WHERE Id = @BitacoraId;
        END

        THROW;
    END CATCH
END
GO

/* ==========================================
   4. CIERRE MENSUAL
   ==========================================
   Ajusta redondeo para que el mes cierre en 2.5
   o en el proporcional exacto trabajado dentro del mes.
   ========================================== */

CREATE OR ALTER PROCEDURE [RH].[sp_CerrarVacacionesMes]
    @Anio INT,
    @Mes INT,
    @UsuarioId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        IF @Mes NOT BETWEEN 1 AND 12
            THROW 52521, 'Mes no valido.', 1;

        DECLARE @FechaInicioMes DATE = DATEFROMPARTS(@Anio, @Mes, 1);
        DECLARE @FechaFinMes DATE = EOMONTH(@FechaInicioMes);
        DECLARE @DiasDelMes INT = DAY(@FechaFinMes);
        DECLARE @DiasVacacionesMes DECIMAL(10,4) = 2.5;

        SELECT TOP 1 @DiasVacacionesMes = ISNULL(ValorDecimal, 2.5)
        FROM RH.ConfiguracionNomina
        WHERE Codigo = 'DIAS_VACACIONES_MES'
          AND Activo = 1;

        BEGIN TRAN;

        CREATE TABLE #Cierre
        (
            VacacionEmpleadoId INT NOT NULL PRIMARY KEY,
            DiasObjetivoMes DECIMAL(10,4) NOT NULL,
            DiasGanadosMes DECIMAL(10,4) NOT NULL,
            DiasAjuste DECIMAL(10,4) NOT NULL
        );

        INSERT INTO #Cierre
        (
            VacacionEmpleadoId,
            DiasObjetivoMes,
            DiasGanadosMes,
            DiasAjuste
        )
        SELECT
            VE.Id,
            ROUND(
                @DiasVacacionesMes
                *
                (
                    (
                        DATEDIFF(
                            DAY,
                            CASE
                                WHEN CONVERT(DATE, ISNULL(E.FechaIngreso, E.FechaContratacion)) > @FechaInicioMes
                                    THEN CONVERT(DATE, ISNULL(E.FechaIngreso, E.FechaContratacion))
                                ELSE @FechaInicioMes
                            END,
                            CASE
                                WHEN E.FechaFinalizacion IS NOT NULL AND CONVERT(DATE, E.FechaFinalizacion) < @FechaFinMes
                                    THEN CONVERT(DATE, E.FechaFinalizacion)
                                ELSE @FechaFinMes
                            END
                        ) + 1
                    ) / CONVERT(DECIMAL(10,4), @DiasDelMes)
                ),
                4
            ) AS DiasObjetivoMes,
            ISNULL(SUM(CASE WHEN VM.TipoMovimiento = 'GANADO_DIARIO' THEN VM.Dias ELSE 0 END), 0) AS DiasGanadosMes,
            0
        FROM RH.VacacionEmpleado VE
        INNER JOIN RH.Empleados E
            ON E.Id = VE.EmpleadoId
        LEFT JOIN RH.VacacionMovimiento VM
            ON VM.VacacionEmpleadoId = VE.Id
           AND YEAR(VM.FechaMovimiento) = @Anio
           AND MONTH(VM.FechaMovimiento) = @Mes
           AND VM.TipoMovimiento = 'GANADO_DIARIO'
        WHERE VE.Anio = @Anio
          AND CONVERT(DATE, ISNULL(E.FechaIngreso, E.FechaContratacion)) <= @FechaFinMes
          AND (E.FechaFinalizacion IS NULL OR CONVERT(DATE, E.FechaFinalizacion) >= @FechaInicioMes)
          AND NOT EXISTS
          (
              SELECT 1
              FROM RH.VacacionCierreMensual CM
              WHERE CM.VacacionEmpleadoId = VE.Id
                AND CM.Anio = @Anio
                AND CM.Mes = @Mes
          )
        GROUP BY
            VE.Id,
            E.FechaIngreso,
            E.FechaContratacion,
            E.FechaFinalizacion;

        UPDATE #Cierre
        SET DiasAjuste = ROUND(DiasObjetivoMes - DiasGanadosMes, 4);

        INSERT INTO RH.VacacionMovimiento
        (
            VacacionEmpleadoId,
            EmpleadoId,
            FechaMovimiento,
            TipoMovimiento,
            Dias,
            Referencia,
            Observacion,
            EsCierreMensual,
            CreadoPorId
        )
        SELECT
            C.VacacionEmpleadoId,
            VE.EmpleadoId,
            @FechaFinMes,
            'AJUSTE_CIERRE',
            C.DiasAjuste,
            CONCAT('VAC-CIERRE-', @Anio, '-', RIGHT('00' + CAST(@Mes AS VARCHAR(2)), 2)),
            'Ajuste de cierre mensual de vacaciones',
            1,
            @UsuarioId
        FROM #Cierre C
        INNER JOIN RH.VacacionEmpleado VE
            ON VE.Id = C.VacacionEmpleadoId
        WHERE ABS(C.DiasAjuste) > 0.0000;

        INSERT INTO RH.VacacionCierreMensual
        (
            VacacionEmpleadoId,
            Anio,
            Mes,
            DiasObjetivoMes,
            DiasGanadosMes,
            DiasAjusteCierre,
            FechaCierre,
            CreadoPorId
        )
        SELECT
            C.VacacionEmpleadoId,
            @Anio,
            @Mes,
            C.DiasObjetivoMes,
            C.DiasGanadosMes,
            C.DiasAjuste,
            @FechaFinMes,
            @UsuarioId
        FROM #Cierre C;

        DECLARE @VacacionEmpleadoId INT;
        DECLARE recalc_cursor CURSOR LOCAL FAST_FORWARD FOR
            SELECT VacacionEmpleadoId
            FROM #Cierre;

        OPEN recalc_cursor;
        FETCH NEXT FROM recalc_cursor INTO @VacacionEmpleadoId;

        WHILE @@FETCH_STATUS = 0
        BEGIN
            EXEC RH.sp_RecalcularVacacionEmpleado @VacacionEmpleadoId = @VacacionEmpleadoId;
            FETCH NEXT FROM recalc_cursor INTO @VacacionEmpleadoId;
        END

        CLOSE recalc_cursor;
        DEALLOCATE recalc_cursor;

        COMMIT;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK;
        THROW;
    END CATCH
END
GO

/* ==========================================
   5. MOVIMIENTOS OPERATIVOS
   ========================================== */

CREATE OR ALTER PROCEDURE [RH].[sp_RegistrarMovimientoVacacion]
    @EmpleadoId INT,
    @FechaMovimiento DATE,
    @TipoMovimiento VARCHAR(20),
    @Dias DECIMAL(10,4),
    @Referencia VARCHAR(50) = NULL,
    @Observacion NVARCHAR(500) = NULL,
    @UsuarioId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        IF @TipoMovimiento NOT IN ('SALDO_INICIAL', 'TOMADO', 'PAGADO', 'LIQUIDADO', 'AJUSTE_MANUAL')
            THROW 52522, 'Tipo de movimiento no permitido.', 1;

        IF ISNULL(@Dias, 0) <= 0
            THROW 52523, 'Los dias deben ser mayores a cero.', 1;

        DECLARE @VacacionEmpleadoId INT;
        DECLARE @Anio INT = YEAR(@FechaMovimiento);

        EXEC RH.sp_AsegurarVacacionEmpleado
            @EmpleadoId = @EmpleadoId,
            @Anio = @Anio;

        SELECT
            @VacacionEmpleadoId = Id
        FROM RH.VacacionEmpleado
        WHERE EmpleadoId = @EmpleadoId
          AND Anio = @Anio;

        INSERT INTO RH.VacacionMovimiento
        (
            VacacionEmpleadoId,
            EmpleadoId,
            FechaMovimiento,
            TipoMovimiento,
            Dias,
            Referencia,
            Observacion,
            EsCierreMensual,
            CreadoPorId
        )
        VALUES
        (
            @VacacionEmpleadoId,
            @EmpleadoId,
            @FechaMovimiento,
            @TipoMovimiento,
            @Dias,
            @Referencia,
            @Observacion,
            0,
            @UsuarioId
        );

        EXEC RH.sp_RecalcularVacacionEmpleado @VacacionEmpleadoId = @VacacionEmpleadoId;
    END TRY
    BEGIN CATCH
        THROW;
    END CATCH
END
GO

CREATE OR ALTER PROCEDURE [RH].[sp_CargarSaldoInicialVacacion]
    @EmpleadoId INT,
    @Anio INT,
    @Dias DECIMAL(10,4),
    @UsuarioId UNIQUEIDENTIFIER = NULL,
    @Observacion NVARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        IF NOT EXISTS
        (
            SELECT 1
            FROM RH.Empleados
            WHERE Id = @EmpleadoId
        )
            THROW 52547, 'El empleado no existe.', 1;

        IF ISNULL(@Anio, 0) <= 0
            THROW 52548, 'El anio de vacaciones es requerido.', 1;

        IF ISNULL(@Dias, 0) < 0
            THROW 52549, 'El saldo inicial no puede ser negativo.', 1;

        DECLARE @VacacionEmpleadoId INT;
        DECLARE @Referencia VARCHAR(50) = 'SALDO-INICIAL-' + CONVERT(VARCHAR(4), @Anio);

        EXEC RH.sp_AsegurarVacacionEmpleado
            @EmpleadoId = @EmpleadoId,
            @Anio = @Anio;

        SELECT
            @VacacionEmpleadoId = Id
        FROM RH.VacacionEmpleado
        WHERE EmpleadoId = @EmpleadoId
          AND Anio = @Anio;

        IF EXISTS
        (
            SELECT 1
            FROM RH.VacacionMovimiento
            WHERE VacacionEmpleadoId = @VacacionEmpleadoId
              AND TipoMovimiento = 'SALDO_INICIAL'
              AND Referencia = @Referencia
        )
        BEGIN
            UPDATE RH.VacacionMovimiento
            SET
                EmpleadoId = @EmpleadoId,
                Dias = @Dias,
                FechaMovimiento = DATEFROMPARTS(@Anio, 1, 1),
                Observacion = ISNULL(@Observacion, 'Saldo inicial de vacaciones'),
                CreadoPorId = @UsuarioId
            WHERE VacacionEmpleadoId = @VacacionEmpleadoId
              AND TipoMovimiento = 'SALDO_INICIAL'
              AND Referencia = @Referencia;
        END
        ELSE
        BEGIN
            INSERT INTO RH.VacacionMovimiento
            (
                VacacionEmpleadoId,
                EmpleadoId,
                FechaMovimiento,
                TipoMovimiento,
                Dias,
                Referencia,
                Observacion,
                EsCierreMensual,
                CreadoPorId
            )
            VALUES
            (
                @VacacionEmpleadoId,
                @EmpleadoId,
                DATEFROMPARTS(@Anio, 1, 1),
                'SALDO_INICIAL',
                @Dias,
                @Referencia,
                ISNULL(@Observacion, 'Saldo inicial de vacaciones'),
                0,
                @UsuarioId
            );
        END

        EXEC RH.sp_RecalcularVacacionEmpleado
            @VacacionEmpleadoId = @VacacionEmpleadoId;

        SELECT
            @VacacionEmpleadoId AS VacacionEmpleadoId,
            @EmpleadoId AS EmpleadoId,
            @Anio AS Anio,
            @Dias AS DiasSaldoInicial;
    END TRY
    BEGIN CATCH
        THROW;
    END CATCH
END
GO

/* ==========================================
   6. CONSULTAS
   ========================================== */

CREATE OR ALTER PROCEDURE [RH].[sp_ObtenerSaldoVacacionesEmpleado]
    @EmpleadoId INT,
    @Anio INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        VE.Id,
        VE.EmpleadoId,
        VE.Anio,
        VE.DiasGanados,
        VE.DiasTomados,
        VE.DiasPagados,
        VE.DiasLiquidados,
        VE.SaldoDias,
        VE.CreadoEn,
        VE.ActualizadoEn
    FROM RH.VacacionEmpleado VE
    WHERE VE.EmpleadoId = @EmpleadoId
      AND (@Anio IS NULL OR VE.Anio = @Anio)
    ORDER BY VE.Anio DESC;
END
GO

CREATE OR ALTER PROCEDURE [RH].[sp_ObtenerMovimientosVacacionesEmpleado]
    @EmpleadoId INT,
    @Anio INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        VE.EmpleadoId,
        VE.Anio,
        VM.Id,
        VM.FechaMovimiento,
        VM.TipoMovimiento,
        VM.Dias,
        VM.Referencia,
        VM.Observacion,
        VM.EsCierreMensual,
        VM.CreadoPorId,
        VM.CreadoEn
    FROM RH.VacacionEmpleado VE
    INNER JOIN RH.VacacionMovimiento VM
        ON VM.VacacionEmpleadoId = VE.Id
    WHERE VE.EmpleadoId = @EmpleadoId
      AND (@Anio IS NULL OR VE.Anio = @Anio)
    ORDER BY VM.FechaMovimiento DESC, VM.Id DESC;
END
GO

/* ==========================================
   7. SOLICITUDES DE VACACIONES
   ========================================== */

ALTER   PROCEDURE [RH].[sp_CrearSolicitudVacacion]
    @EmpleadoId INT,
    @FechaInicio DATE,
    @FechaFin DATE,
    @ObservacionEmpleado NVARCHAR(500) = NULL,
    @UsuarioId UNIQUEIDENTIFIER = NULL,
    @DiasSolicitadosManual DECIMAL(10,4) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        IF @FechaInicio IS NULL OR @FechaFin IS NULL
            THROW 52530, 'Las fechas de inicio y fin son requeridas.', 1;

        IF @FechaFin < @FechaInicio
            THROW 52531, 'La fecha fin no puede ser menor que la fecha inicio.', 1;

        DECLARE @EstadoPendienteId INT;
		DECLARE @DiasSolicitados DECIMAL(10,4);
        DECLARE @SaldoDisponible DECIMAL(10,4) = 0;
        DECLARE @SaldoComprometido DECIMAL(10,4) = 0;
        DECLARE @SaldoDisponibleParaSolicitar DECIMAL(10,4) = 0;
        DECLARE @SaldoResultante DECIMAL(10,4) = 0;

        DECLARE @FechaFinEsSabado BIT =
            CASE
                WHEN DATEDIFF(DAY, CONVERT(DATE, '19000106'), @FechaFin) % 7 = 0 THEN 1
                ELSE 0
            END;

        DECLARE @FechaUnicaEsFeriado BIT =
            CASE
                WHEN EXISTS
                (
                    SELECT 1
                    FROM RH.DiasFeriadosNacionales DF
                    WHERE DF.Activo = 1
                      AND DF.Mes = MONTH(@FechaInicio)
                      AND DF.Dia = DAY(@FechaInicio)
                )
                    THEN 1
                ELSE 0
            END;

        IF @FechaInicio = @FechaFin
        BEGIN
            SET @DiasSolicitados =
                CASE
                    WHEN @FechaUnicaEsFeriado = 1 THEN 0.0000
                    WHEN @FechaFinEsSabado = 1 THEN 0.5000
                    ELSE ISNULL(@DiasSolicitadosManual, 1)
                END;

            IF @FechaUnicaEsFeriado = 0
               AND @DiasSolicitados NOT IN (0.5000, 1.0000)
                THROW 52532, 'Para solicitudes de un solo dia debe seleccionar dia completo o medio dia.', 1;
        END
        ELSE
        BEGIN
            IF @DiasSolicitadosManual IS NOT NULL
                THROW 52532, 'El medio dia solo aplica cuando fecha inicio y fecha fin son el mismo dia.', 1;

            ;WITH RangoFechas AS
            (
                SELECT @FechaInicio AS Fecha
                UNION ALL
                SELECT DATEADD(DAY, 1, Fecha)
                FROM RangoFechas
                WHERE Fecha < @FechaFin
            )
            SELECT
                @DiasSolicitados = CAST(SUM(
                    CASE
                        WHEN DF.Id IS NOT NULL THEN 0.0000
                        WHEN Fecha = @FechaFin AND DATEDIFF(DAY, CONVERT(DATE, '19000106'), Fecha) % 7 = 0 THEN 0.5000
                        ELSE 1.0000
                    END
                ) AS DECIMAL(10,4))
            FROM RangoFechas RF
            LEFT JOIN RH.DiasFeriadosNacionales DF
                ON DF.Activo = 1
               AND DF.Mes = MONTH(RF.Fecha)
               AND DF.Dia = DAY(RF.Fecha)
            OPTION (MAXRECURSION 32767);
        END

        IF ISNULL(@DiasSolicitados, 0) <= 0
            THROW 52532, 'El rango seleccionado no genera dias validos para la solicitud.', 1;

        SELECT TOP 1 @EstadoPendienteId = Id
        FROM RH.EstadoProcesoRH
        WHERE Codigo IN ('PENDIENTE', 'GENERADO')
        ORDER BY CASE WHEN Codigo = 'PENDIENTE' THEN 0 ELSE 1 END;

        IF @EstadoPendienteId IS NULL
            THROW 52533, 'No existe un estado pendiente o generado en RH.EstadoProcesoRH.', 1;

        SELECT
            @SaldoDisponible = ISNULL(SUM(VE.SaldoDias), 0)
        FROM RH.VacacionEmpleado VE
        WHERE VE.EmpleadoId = @EmpleadoId;

        SELECT
            @SaldoComprometido = ISNULL(SUM(SV.DiasSolicitados), 0)
        FROM RH.SolicitudVacacion SV
        WHERE SV.EmpleadoId = @EmpleadoId
          AND SV.EstadoProcesoId IN
              (
                  SELECT Id
                  FROM RH.EstadoProcesoRH
                  WHERE Codigo IN ('PENDIENTE', 'GENERADO')
              );

        SET @SaldoDisponibleParaSolicitar = @SaldoDisponible - @SaldoComprometido;
        SET @SaldoResultante = @SaldoDisponibleParaSolicitar - @DiasSolicitados;

        IF @SaldoResultante < 0
            THROW 52534, 'La solicitud deja al empleado con saldo negativo de vacaciones.', 1;

        IF EXISTS
        (
            SELECT 1
            FROM RH.SolicitudVacacion SV
            WHERE SV.EmpleadoId = @EmpleadoId
              AND SV.EstadoProcesoId IN
                  (
                      SELECT Id
                      FROM RH.EstadoProcesoRH
                      WHERE Codigo IN ('PENDIENTE', 'GENERADO', 'APROBADO')
                  )
              AND SV.FechaInicio <= @FechaFin
              AND SV.FechaFin >= @FechaInicio
        )
            THROW 52535, 'Ya existe una solicitud de vacaciones que se cruza con ese rango.', 1;

        INSERT INTO RH.SolicitudVacacion
        (
            EmpleadoId,
            FechaSolicitud,
            FechaInicio,
            FechaFin,
            DiasSolicitados,
            EstadoProcesoId,
            ObservacionEmpleado,
            CreadoPorId
        )
        VALUES
        (
            @EmpleadoId,
            CONVERT(DATE, GETDATE()),
            @FechaInicio,
            @FechaFin,
            @DiasSolicitados,
            @EstadoPendienteId,
            @ObservacionEmpleado,
            @UsuarioId
        );

        SELECT SCOPE_IDENTITY() AS SolicitudVacacionId;
    END TRY
    BEGIN CATCH
        THROW;
    END CATCH
END
go

CREATE OR ALTER PROCEDURE [RH].[sp_AprobarSolicitudVacacion]
    @SolicitudVacacionId INT,
    @UsuarioId UNIQUEIDENTIFIER = NULL,
    @ObservacionRevision NVARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        DECLARE @EmpleadoId INT;
        DECLARE @FechaInicio DATE;
        DECLARE @DiasSolicitados DECIMAL(10,4);
        DECLARE @EstadoActualId INT;
        DECLARE @EstadoAprobadoId INT;
        DECLARE @CodigoEstadoActual VARCHAR(50);
        DECLARE @SaldoDisponible DECIMAL(10,4) = 0;
        DECLARE @SaldoResultante DECIMAL(10,4) = 0;

        SELECT
            @EmpleadoId = SV.EmpleadoId,
            @FechaInicio = SV.FechaInicio,
            @DiasSolicitados = SV.DiasSolicitados,
            @EstadoActualId = SV.EstadoProcesoId
        FROM RH.SolicitudVacacion SV
        WHERE SV.Id = @SolicitudVacacionId;

        IF @EmpleadoId IS NULL
            THROW 52536, 'La solicitud de vacaciones no existe.', 1;

        SELECT TOP 1 @CodigoEstadoActual = Codigo
        FROM RH.EstadoProcesoRH
        WHERE Id = @EstadoActualId;

        IF @CodigoEstadoActual NOT IN ('PENDIENTE', 'GENERADO')
            THROW 52537, 'Solo se pueden aprobar solicitudes pendientes.', 1;

        SELECT TOP 1 @EstadoAprobadoId = Id
        FROM RH.EstadoProcesoRH
        WHERE Codigo = 'APROBADO';

        IF @EstadoAprobadoId IS NULL
            THROW 52538, 'No existe el estado APROBADO.', 1;

        SELECT
            @SaldoDisponible = ISNULL(SUM(VE.SaldoDias), 0)
        FROM RH.VacacionEmpleado VE
        WHERE VE.EmpleadoId = @EmpleadoId;

        SET @SaldoResultante = @SaldoDisponible - @DiasSolicitados;

        IF @SaldoResultante < 0
            THROW 52539, 'Al aprobar esta solicitud el empleado quedaria con saldo negativo de vacaciones.', 1;

        EXEC RH.sp_RegistrarMovimientoVacacion
            @EmpleadoId = @EmpleadoId,
            @FechaMovimiento = @FechaInicio,
            @TipoMovimiento = 'TOMADO',
            @Dias = @DiasSolicitados,
            @Referencia = 'SOL-VAC-' + CONVERT(VARCHAR(20), @SolicitudVacacionId),
            @Observacion = 'Solicitud de vacaciones aprobada',
            @UsuarioId = @UsuarioId;

        UPDATE RH.SolicitudVacacion
        SET
            EstadoProcesoId = @EstadoAprobadoId,
            ObservacionRevision = @ObservacionRevision,
            FechaResolucion = SYSDATETIME(),
            AprobadoPorId = @UsuarioId,
            ModificadoEn = SYSDATETIME()
        WHERE Id = @SolicitudVacacionId;
    END TRY
    BEGIN CATCH
        THROW;
    END CATCH
END
GO

CREATE OR ALTER PROCEDURE [RH].[sp_RechazarSolicitudVacacion]
    @SolicitudVacacionId INT,
    @UsuarioId UNIQUEIDENTIFIER = NULL,
    @ObservacionRevision NVARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        DECLARE @EstadoRechazadoId INT;
        DECLARE @EstadoActualId INT;
        DECLARE @CodigoEstadoActual VARCHAR(50);

        SELECT @EstadoActualId = EstadoProcesoId
        FROM RH.SolicitudVacacion
        WHERE Id = @SolicitudVacacionId;

        IF @EstadoActualId IS NULL
            THROW 52540, 'La solicitud de vacaciones no existe.', 1;

        SELECT TOP 1 @CodigoEstadoActual = Codigo
        FROM RH.EstadoProcesoRH
        WHERE Id = @EstadoActualId;

        IF @CodigoEstadoActual NOT IN ('PENDIENTE', 'GENERADO')
            THROW 52541, 'Solo se pueden rechazar solicitudes pendientes.', 1;

        SELECT TOP 1 @EstadoRechazadoId = Id
        FROM RH.EstadoProcesoRH
        WHERE Codigo IN ('RECHAZADO', 'ANULADO')
        ORDER BY CASE WHEN Codigo = 'RECHAZADO' THEN 0 ELSE 1 END;

        IF @EstadoRechazadoId IS NULL
            THROW 52542, 'No existe un estado RECHAZADO o ANULADO.', 1;

        UPDATE RH.SolicitudVacacion
        SET
            EstadoProcesoId = @EstadoRechazadoId,
            ObservacionRevision = @ObservacionRevision,
            FechaResolucion = SYSDATETIME(),
            RechazadoPorId = @UsuarioId,
            ModificadoEn = SYSDATETIME()
        WHERE Id = @SolicitudVacacionId;
    END TRY
    BEGIN CATCH
        THROW;
    END CATCH
END
GO

CREATE OR ALTER PROCEDURE [RH].[sp_AnularSolicitudVacacion]
    @SolicitudVacacionId INT,
    @UsuarioId UNIQUEIDENTIFIER = NULL,
    @ObservacionRevision NVARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        DECLARE @EstadoAnuladoId INT;
        DECLARE @EstadoActualId INT;
        DECLARE @CodigoEstadoActual VARCHAR(50);
        DECLARE @EmpleadoId INT;
        DECLARE @Referencia VARCHAR(50) = 'SOL-VAC-' + CONVERT(VARCHAR(20), @SolicitudVacacionId);

        DECLARE @VacacionesAfectadas TABLE
        (
            VacacionEmpleadoId INT PRIMARY KEY
        );

        SELECT
            @EmpleadoId = SV.EmpleadoId,
            @EstadoActualId = SV.EstadoProcesoId
        FROM RH.SolicitudVacacion SV
        WHERE SV.Id = @SolicitudVacacionId;

        IF @EmpleadoId IS NULL
            THROW 52544, 'La solicitud de vacaciones no existe.', 1;

        SELECT TOP 1 @CodigoEstadoActual = Codigo
        FROM RH.EstadoProcesoRH
        WHERE Id = @EstadoActualId;

        IF @CodigoEstadoActual IN ('ANULADO', 'RECHAZADO')
            THROW 52545, 'La solicitud de vacaciones ya fue anulada o rechazada.', 1;

        SELECT TOP 1 @EstadoAnuladoId = Id
        FROM RH.EstadoProcesoRH
        WHERE Codigo = 'ANULADO';

        IF @EstadoAnuladoId IS NULL
            THROW 52543, 'No existe el estado ANULADO.', 1;

        BEGIN TRAN;

        INSERT INTO @VacacionesAfectadas (VacacionEmpleadoId)
        SELECT DISTINCT VM.VacacionEmpleadoId
        FROM RH.VacacionMovimiento VM
        WHERE VM.Referencia = @Referencia
          AND VM.TipoMovimiento = 'TOMADO';

        UPDATE VM
        SET
            TipoMovimiento = 'AJUSTE_MANUAL',
            Observacion =
                CASE
                    WHEN ISNULL(VM.Observacion, '') = '' THEN
                        CONCAT('Movimiento de vacaciones anulado por solicitud #', @SolicitudVacacionId)
                    ELSE
                        CONCAT(VM.Observacion, ' | ANULADO POR SOLICITUD #', @SolicitudVacacionId)
                END
        FROM RH.VacacionMovimiento VM
        INNER JOIN @VacacionesAfectadas VA
            ON VA.VacacionEmpleadoId = VM.VacacionEmpleadoId
        WHERE VM.Referencia = @Referencia
          AND VM.TipoMovimiento = 'TOMADO';

        DECLARE @VacacionEmpleadoId INT;

        DECLARE recalc_anulacion_cursor CURSOR LOCAL FAST_FORWARD FOR
            SELECT VacacionEmpleadoId
            FROM @VacacionesAfectadas;

        OPEN recalc_anulacion_cursor;

        FETCH NEXT FROM recalc_anulacion_cursor
        INTO @VacacionEmpleadoId;

        WHILE @@FETCH_STATUS = 0
        BEGIN
            EXEC RH.sp_RecalcularVacacionEmpleado
                @VacacionEmpleadoId = @VacacionEmpleadoId;

            FETCH NEXT FROM recalc_anulacion_cursor
            INTO @VacacionEmpleadoId;
        END

        CLOSE recalc_anulacion_cursor;
        DEALLOCATE recalc_anulacion_cursor;

        UPDATE RH.SolicitudVacacion
        SET
            EstadoProcesoId = @EstadoAnuladoId,
            ObservacionRevision = @ObservacionRevision,
            FechaResolucion = SYSDATETIME(),
            AnuladoPorId = @UsuarioId,
            ModificadoEn = SYSDATETIME()
        WHERE Id = @SolicitudVacacionId;

        COMMIT;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK;

        THROW;
    END CATCH
END
GO

CREATE OR ALTER PROCEDURE [RH].[sp_ObtenerSolicitudesVacacionEmpleado]
    @EmpleadoId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        SV.Id,
        SV.EmpleadoId,
        SV.FechaSolicitud,
        SV.FechaInicio,
        SV.FechaFin,
        SV.DiasSolicitados,
        SV.EstadoProcesoId,
        EPR.Codigo AS EstadoCodigo,
        EPR.Nombre AS EstadoNombre,
        SV.ObservacionEmpleado,
        SV.ObservacionRevision,
        SV.FechaResolucion,
        SV.CreadoPorId,
        SV.AprobadoPorId,
        SV.RechazadoPorId,
        SV.AnuladoPorId,
        SV.CreadoEn,
        SV.ModificadoEn
    FROM RH.SolicitudVacacion SV
    INNER JOIN RH.EstadoProcesoRH EPR
        ON EPR.Id = SV.EstadoProcesoId
    WHERE SV.EmpleadoId = @EmpleadoId
    ORDER BY SV.FechaSolicitud DESC, SV.Id DESC;
END
GO
