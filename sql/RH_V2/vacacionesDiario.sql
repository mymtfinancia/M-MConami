ALTER PROCEDURE [RH].[sp_GenerarVacacionesDiarias]
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE
        @FechaProceso DATE = CONVERT(DATE, GETDATE()),
        @UsuarioId UNIQUEIDENTIFIER = NULL,
        @Anio INT,
        @Mes INT,
        @FechaInicioMes DATE,
        @FechaFinMes DATE,
        @DiasDelMes INT,
        @DiasVacacionesMes DECIMAL(18, 6) = 2.500000,
        @DiasDiarios DECIMAL(18, 10),
        @BitacoraId INT = NULL,
        @NumeroEjecucion INT = 1,
        @EmpleadosElegibles INT = 0,
        @RegistrosVacacionCreados INT = 0,
        @MovimientosInsertados INT = 0,
        @ResultadoBloqueo INT,
        @RecursoBloqueo NVARCHAR(255);

    SET @Anio = YEAR(@FechaProceso);
    SET @Mes = MONTH(@FechaProceso);
    SET @FechaInicioMes = DATEFROMPARTS(@Anio, @Mes, 1);
    SET @FechaFinMes = EOMONTH(@FechaProceso);
    SET @DiasDelMes = DAY(@FechaFinMes);

    SET @RecursoBloqueo = CONCAT
    (
        N'RH.sp_GenerarVacacionesDiarias.',
        CONVERT(CHAR(8), @FechaProceso, 112)
    );

    BEGIN TRY

        EXEC @ResultadoBloqueo = sys.sp_getapplock
            @Resource = @RecursoBloqueo,
            @LockMode = 'Exclusive',
            @LockOwner = 'Session',
            @LockTimeout = 0;

        IF @ResultadoBloqueo < 0
        BEGIN
            THROW 52521,
                'El proceso de vacaciones diarias ya se encuentra en ejecución.',
                1;
        END;

        SELECT TOP (1)
            @DiasVacacionesMes = ISNULL(ValorDecimal, 2.500000)
        FROM RH.ConfiguracionNomina
        WHERE Codigo = 'DIAS_VACACIONES_MES'
          AND Activo = 1
          AND
          (
              VigenteDesde IS NULL
              OR VigenteDesde <= @FechaProceso
          )
          AND
          (
              VigenteHasta IS NULL
              OR VigenteHasta >= @FechaProceso
          )
        ORDER BY
            ISNULL(VigenteDesde, '19000101') DESC,
            Id DESC;

        SET @DiasDiarios =
            CAST(@DiasVacacionesMes AS DECIMAL(18, 10))
            / NULLIF(@DiasDelMes, 0);

        SELECT
            @NumeroEjecucion = ISNULL(MAX(NumeroEjecucion), 0) + 1
        FROM RH.VacacionProcesoDiarioBitacora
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

        BEGIN TRANSACTION;

        CREATE TABLE #EmpleadosActivos
        (
            EmpleadoId INT NOT NULL PRIMARY KEY,
            FechaIngreso DATE NOT NULL,
            FechaInicioDevengo DATE NOT NULL,
            DiasElegiblesMes INT NOT NULL,
            DiasSubsidioMes INT NOT NULL
        );

        ;WITH DiasCalendario AS
        (
            SELECT
                DATEADD
                (
                    DAY,
                    ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) - 1,
                    @FechaInicioMes
                ) AS Fecha
            FROM sys.all_objects
        )
        INSERT INTO #EmpleadosActivos
        (
            EmpleadoId,
            FechaIngreso,
            FechaInicioDevengo,
            DiasElegiblesMes,
            DiasSubsidioMes
        )
        SELECT
            E.Id,
            F.FechaIngreso,
            D.FechaInicioDevengo,
            CASE
                WHEN
                    DATEDIFF
                    (
                        DAY,
                        D.FechaInicioDevengo,
                        @FechaProceso
                    ) + 1 - ISNULL(S.DiasSubsidioMes, 0) < 0
                    THEN 0
                ELSE
                    DATEDIFF
                    (
                        DAY,
                        D.FechaInicioDevengo,
                        @FechaProceso
                    ) + 1 - ISNULL(S.DiasSubsidioMes, 0)
            END,
            ISNULL(S.DiasSubsidioMes, 0)
        FROM RH.Empleados AS E
        CROSS APPLY
        (
            SELECT
                CONVERT
                (
                    DATE,
                    ISNULL(E.FechaIngreso, E.FechaContratacion)
                ) AS FechaIngreso
        ) AS F
        CROSS APPLY
        (
            SELECT
                CASE
                    WHEN F.FechaIngreso > @FechaInicioMes
                        THEN F.FechaIngreso
                    ELSE @FechaInicioMes
                END AS FechaInicioDevengo
        ) AS D
        OUTER APPLY
        (
            SELECT
                COUNT(DISTINCT DC.Fecha) AS DiasSubsidioMes
            FROM RH.SubsidiosEmpleado AS SE
            INNER JOIN DiasCalendario AS DC
                ON DC.Fecha >= D.FechaInicioDevengo
               AND DC.Fecha <= @FechaProceso
               AND DC.Fecha >= SE.FechaInicio
               AND DC.Fecha <= SE.FechaFin
            WHERE SE.EmpleadoId = E.Id
              AND SE.Activo = 1
              AND SE.FechaInicio <= @FechaProceso
              AND SE.FechaFin >= D.FechaInicioDevengo
        ) AS S
        WHERE F.FechaIngreso <= @FechaProceso
          AND
          (
              E.FechaFinalizacion IS NULL
              OR CONVERT(DATE, E.FechaFinalizacion) >= @FechaProceso
          )
          AND ISNULL(E.EstadoId, 2) = 2;

        SELECT
            @EmpleadosElegibles = COUNT(*)
        FROM #EmpleadosActivos;

        DECLARE @VacacionesCreadas TABLE
        (
            VacacionEmpleadoId INT NOT NULL PRIMARY KEY
        );

        INSERT INTO RH.VacacionEmpleado
        (
            EmpleadoId,
            Anio,
            DiasGanados,
            DiasTomados,
            DiasPagados,
            DiasLiquidados
        )
        OUTPUT
            INSERTED.Id
        INTO @VacacionesCreadas
        (
            VacacionEmpleadoId
        )
        SELECT
            EA.EmpleadoId,
            @Anio,
            0,
            0,
            0,
            0
        FROM #EmpleadosActivos AS EA
        WHERE NOT EXISTS
        (
            SELECT 1
            FROM RH.VacacionEmpleado AS VE WITH (UPDLOCK, HOLDLOCK)
            WHERE VE.EmpleadoId = EA.EmpleadoId
              AND VE.Anio = @Anio
        );

        SET @RegistrosVacacionCreados = @@ROWCOUNT;

        CREATE TABLE #AcumulacionVacaciones
        (
            VacacionEmpleadoId INT NOT NULL PRIMARY KEY,
            EmpleadoId INT NOT NULL,
            DiasEsperados DECIMAL(18, 10) NOT NULL,
            DiasRegistrados DECIMAL(18, 10) NOT NULL,
            DiasPendientes DECIMAL(18, 10) NOT NULL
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

            CAST
            (
                CASE
                    WHEN EA.FechaInicioDevengo = @FechaInicioMes
                         AND @FechaProceso = @FechaFinMes
                         AND EA.DiasElegiblesMes = @DiasDelMes
                        THEN @DiasVacacionesMes
                    ELSE @DiasDiarios * EA.DiasElegiblesMes
                END
                AS DECIMAL(18, 10)
            ) AS DiasEsperados,

            CAST
            (
                ISNULL(M.DiasRegistrados, 0)
                AS DECIMAL(18, 10)
            ) AS DiasRegistrados,

            CAST
            (
                CASE
                    WHEN EA.FechaInicioDevengo = @FechaInicioMes
                         AND @FechaProceso = @FechaFinMes
                         AND EA.DiasElegiblesMes = @DiasDelMes
                        THEN @DiasVacacionesMes
                    ELSE @DiasDiarios * EA.DiasElegiblesMes
                END
                - ISNULL(M.DiasRegistrados, 0)
                AS DECIMAL(18, 10)
            ) AS DiasPendientes

        FROM #EmpleadosActivos AS EA
        INNER JOIN RH.VacacionEmpleado AS VE
            ON VE.EmpleadoId = EA.EmpleadoId
           AND VE.Anio = @Anio
        OUTER APPLY
        (
            SELECT
                SUM(VM.Dias) AS DiasRegistrados
            FROM RH.VacacionMovimiento AS VM
            WHERE VM.VacacionEmpleadoId = VE.Id
              AND VM.TipoMovimiento = 'GANADO_DIARIO'
              AND VM.FechaMovimiento >= @FechaInicioMes
              AND VM.FechaMovimiento <= @FechaProceso
        ) AS M;

        DECLARE @VacacionEmpleadoIds TABLE
        (
            VacacionEmpleadoId INT NOT NULL
        );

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
        OUTPUT
            INSERTED.VacacionEmpleadoId
        INTO @VacacionEmpleadoIds
        (
            VacacionEmpleadoId
        )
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
        FROM @VacacionesCreadas AS VC
        INNER JOIN RH.VacacionEmpleado AS VE
            ON VE.Id = VC.VacacionEmpleadoId
        INNER JOIN RH.VacacionEmpleado AS VEAnterior
            ON VEAnterior.EmpleadoId = VE.EmpleadoId
           AND VEAnterior.Anio = @Anio - 1
        WHERE ISNULL(VEAnterior.SaldoDias, 0) > 0
          AND NOT EXISTS
          (
              SELECT 1
              FROM RH.VacacionMovimiento AS VM WITH (UPDLOCK, HOLDLOCK)
              WHERE VM.VacacionEmpleadoId = VE.Id
                AND VM.TipoMovimiento = 'SALDO_INICIAL'
                AND VM.Referencia = 'TRASLADO-' + CONVERT(VARCHAR(4), @Anio)
          );

        SET @MovimientosInsertados = @MovimientosInsertados + @@ROWCOUNT;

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
        OUTPUT
            INSERTED.VacacionEmpleadoId
        INTO @VacacionEmpleadoIds
        (
            VacacionEmpleadoId
        )
        SELECT
            AV.VacacionEmpleadoId,
            AV.EmpleadoId,
            @FechaProceso,
            'GANADO_DIARIO',
            AV.DiasPendientes,
            CONCAT
            (
                'VAC-D-',
                CONVERT(VARCHAR(8), @FechaProceso, 112)
            ),
            CASE
                WHEN AV.DiasPendientes > @DiasDiarios
                    THEN 'Acumulación diaria y recuperación de días pendientes'
                ELSE 'Acumulación diaria de vacaciones'
            END,
            CASE
                WHEN @FechaProceso = @FechaFinMes
                    THEN 1
                ELSE 0
            END,
            @UsuarioId
        FROM #AcumulacionVacaciones AS AV
        WHERE AV.DiasPendientes > 0.00000001
          AND NOT EXISTS
          (
              SELECT 1
              FROM RH.VacacionMovimiento AS VM WITH (UPDLOCK, HOLDLOCK)
              WHERE VM.VacacionEmpleadoId = AV.VacacionEmpleadoId
                AND VM.FechaMovimiento = @FechaProceso
                AND VM.TipoMovimiento = 'GANADO_DIARIO'
          );

        SET @MovimientosInsertados = @MovimientosInsertados + @@ROWCOUNT;

        DECLARE @VacacionEmpleadoId INT;

        DECLARE RecalcularVacaciones CURSOR LOCAL FAST_FORWARD
        FOR
            SELECT DISTINCT VacacionEmpleadoId
            FROM @VacacionEmpleadoIds;

        OPEN RecalcularVacaciones;

        FETCH NEXT
        FROM RecalcularVacaciones
        INTO @VacacionEmpleadoId;

        WHILE @@FETCH_STATUS = 0
        BEGIN
            EXEC RH.sp_RecalcularVacacionEmpleado
                @VacacionEmpleadoId = @VacacionEmpleadoId;

            FETCH NEXT
            FROM RecalcularVacaciones
            INTO @VacacionEmpleadoId;
        END;

        CLOSE RecalcularVacaciones;
        DEALLOCATE RecalcularVacaciones;

        COMMIT TRANSACTION;

        UPDATE RH.VacacionProcesoDiarioBitacora
        SET
            EmpleadosElegibles = @EmpleadosElegibles,
            RegistrosVacacionCreados = @RegistrosVacacionCreados,
            MovimientosEliminados = 0,
            MovimientosInsertados = @MovimientosInsertados,
            Estado = 'COMPLETADO',
            Mensaje =
                CASE
                    WHEN @MovimientosInsertados = 0
                    THEN N'Proceso completado sin cambios. La fecha ya había sido procesada.'
                    ELSE CONCAT
                    (
                        N'Proceso completado. Acumulación diaria: ',
                        CONVERT
                        (
                            NVARCHAR(30),
                            CAST(@DiasDiarios AS DECIMAL(18, 10))
                        ),
                        N'. Movimientos insertados: ',
                        @MovimientosInsertados,
                        N'.'
                    )
                END,
            FinalizadoEn = SYSDATETIME()
        WHERE Id = @BitacoraId;

        EXEC sys.sp_releaseapplock
            @Resource = @RecursoBloqueo,
            @LockOwner = 'Session';

        SELECT
            CAST(1 AS BIT) AS Success,
            @FechaProceso AS FechaProceso,
            @NumeroEjecucion AS NumeroEjecucion,
            @DiasDelMes AS DiasDelMes,
            @DiasVacacionesMes AS DiasVacacionesMes,
            @DiasDiarios AS DiasDiarios,
            @EmpleadosElegibles AS EmpleadosElegibles,
            @RegistrosVacacionCreados AS RegistrosVacacionCreados,
            @MovimientosInsertados AS MovimientosInsertados,
            CASE
                WHEN @MovimientosInsertados = 0
                    THEN 'La fecha ya estaba procesada. No se duplicaron movimientos.'
                ELSE 'Vacaciones generadas correctamente.'
            END AS Mensaje;

    END TRY
    BEGIN CATCH

        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        IF @BitacoraId IS NOT NULL
        BEGIN
            UPDATE RH.VacacionProcesoDiarioBitacora
            SET
                Estado = 'ERROR',
                Mensaje = ERROR_MESSAGE(),
                FinalizadoEn = SYSDATETIME()
            WHERE Id = @BitacoraId;
        END;

        IF @ResultadoBloqueo >= 0
        BEGIN
            EXEC sys.sp_releaseapplock
                @Resource = @RecursoBloqueo,
                @LockOwner = 'Session';
        END;

        THROW;
    END CATCH;
END;
