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
                  AND M.TipoMovimiento IN ('GANADO_DIARIO', 'AJUSTE_CIERRE')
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

        SELECT TOP 1 @DiasVacacionesMes = ISNULL(ValorDecimal, 2.5)
        FROM RH.ConfiguracionNomina
        WHERE Codigo = 'DIAS_VACACIONES_MES'
          AND Activo = 1;

        SET @DiasDiarios = @DiasVacacionesMes / NULLIF(@DiasDelMes, 0);

        BEGIN TRAN;

        CREATE TABLE #EmpleadosActivos
        (
            EmpleadoId INT NOT NULL PRIMARY KEY,
            FechaIngreso DATE NOT NULL
        );

        INSERT INTO #EmpleadosActivos
        (
            EmpleadoId,
            FechaIngreso
        )
        SELECT
            E.Id,
            CONVERT(DATE, ISNULL(E.FechaIngreso, E.FechaContratacion))
        FROM RH.Empleados E
        WHERE CONVERT(DATE, ISNULL(E.FechaIngreso, E.FechaContratacion)) <= @FechaProceso
          AND (E.FechaFinalizacion IS NULL OR CONVERT(DATE, E.FechaFinalizacion) >= @FechaProceso)
          AND ISNULL(E.EstadoId, 2) = 2;

        DECLARE @VacacionEmpleadoIds TABLE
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
            );

        INSERT INTO RH.VacacionMovimiento
        (
            VacacionEmpleadoId,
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
            VE.Id,
            @FechaProceso,
            'GANADO_DIARIO',
            @DiasDiarios,
            CONCAT('VAC-D-', CONVERT(VARCHAR(8), @FechaProceso, 112)),
            'Acumulacion diaria de vacaciones',
            0,
            @UsuarioId
        FROM RH.VacacionEmpleado VE
        INNER JOIN #EmpleadosActivos EA
            ON EA.EmpleadoId = VE.EmpleadoId
        WHERE VE.Anio = @Anio
          AND NOT EXISTS
          (
              SELECT 1
              FROM RH.VacacionMovimiento VM
              WHERE VM.VacacionEmpleadoId = VE.Id
                AND VM.TipoMovimiento = 'GANADO_DIARIO'
                AND VM.FechaMovimiento = @FechaProceso
          );

        DECLARE @VacacionEmpleadoId INT;
        DECLARE recalc_cursor CURSOR LOCAL FAST_FORWARD FOR
            SELECT VacacionEmpleadoId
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
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK;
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
            @FechaFinMes,
            'AJUSTE_CIERRE',
            C.DiasAjuste,
            CONCAT('VAC-CIERRE-', @Anio, '-', RIGHT('00' + CAST(@Mes AS VARCHAR(2)), 2)),
            'Ajuste de cierre mensual de vacaciones',
            1,
            @UsuarioId
        FROM #Cierre C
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
        IF @TipoMovimiento NOT IN ('TOMADO', 'PAGADO', 'LIQUIDADO', 'AJUSTE_MANUAL')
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

CREATE OR ALTER PROCEDURE [RH].[sp_CrearSolicitudVacacion]
    @EmpleadoId INT,
    @FechaInicio DATE,
    @FechaFin DATE,
    @DiasSolicitados DECIMAL(10,4),
    @ObservacionEmpleado NVARCHAR(500) = NULL,
    @UsuarioId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        IF @FechaInicio IS NULL OR @FechaFin IS NULL
            THROW 52530, 'Las fechas de inicio y fin son requeridas.', 1;

        IF @FechaFin < @FechaInicio
            THROW 52531, 'La fecha fin no puede ser menor que la fecha inicio.', 1;

        IF ISNULL(@DiasSolicitados, 0) <= 0
            THROW 52532, 'Los dias solicitados deben ser mayores a cero.', 1;

        DECLARE @EstadoPendienteId INT;
        DECLARE @SaldoDisponible DECIMAL(10,4) = 0;
        DECLARE @SaldoComprometido DECIMAL(10,4) = 0;
        DECLARE @SaldoDisponibleParaSolicitar DECIMAL(10,4) = 0;
        DECLARE @SaldoResultante DECIMAL(10,4) = 0;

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
GO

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

        SELECT TOP 1 @EstadoAnuladoId = Id
        FROM RH.EstadoProcesoRH
        WHERE Codigo = 'ANULADO';

        IF @EstadoAnuladoId IS NULL
            THROW 52543, 'No existe el estado ANULADO.', 1;

        UPDATE RH.SolicitudVacacion
        SET
            EstadoProcesoId = @EstadoAnuladoId,
            ObservacionRevision = @ObservacionRevision,
            FechaResolucion = SYSDATETIME(),
            AnuladoPorId = @UsuarioId,
            ModificadoEn = SYSDATETIME()
        WHERE Id = @SolicitudVacacionId;
    END TRY
    BEGIN CATCH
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
