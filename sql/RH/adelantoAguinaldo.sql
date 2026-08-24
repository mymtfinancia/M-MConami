/* ============================================================
   ADELANTO DE AGUINALDO
   Solicitudes independientes del modulo de aguinaldo final.
   Opciones:
   - AL_DIA: calcula hasta la fecha actual/referencia.
   - FECHA_CORTE: calcula hasta el 30 de noviembre del anio.
   ============================================================ */

IF OBJECT_ID('RH.AdelantoAguinaldoSolicitudes', 'U') IS NULL
BEGIN
    CREATE TABLE RH.AdelantoAguinaldoSolicitudes
    (
        Id INT IDENTITY(1,1) NOT NULL,
        EmpleadoId INT NOT NULL,
        Anio INT NOT NULL,
        TipoCalculo VARCHAR(20) NOT NULL,
        FechaSolicitud DATE NOT NULL,
        FechaInicioPeriodo DATE NOT NULL,
        FechaCorteCalculo DATE NOT NULL,
        SalarioBase DECIMAL(18,2) NOT NULL,
        BonoFijo DECIMAL(18,2) NOT NULL,
        SalarioContrato DECIMAL(18,2) NOT NULL,
        SalarioMasAlto6Meses DECIMAL(18,2) NOT NULL,
        SalarioMensualAguinaldo DECIMAL(18,2) NOT NULL,
        DiasLaborados INT NOT NULL,
        MesesLaborados DECIMAL(10,2) NOT NULL,
        MontoSolicitado DECIMAL(18,2) NOT NULL,
        EstadoProcesoId INT NOT NULL,
        Observacion NVARCHAR(500) NULL,
        ObservacionRevision NVARCHAR(500) NULL,
        CreadoPorId UNIQUEIDENTIFIER NULL,
        CreadoEn DATETIME2(0) NOT NULL,
        RevisadoPorId UNIQUEIDENTIFIER NULL,
        RevisadoEn DATETIME2(0) NULL,
        CONSTRAINT PK_AdelantoAguinaldoSolicitudes PRIMARY KEY CLUSTERED (Id ASC),
        CONSTRAINT CK_AdelantoAguinaldo_TipoCalculo CHECK (TipoCalculo IN ('AL_DIA','FECHA_CORTE')),
        CONSTRAINT CK_AdelantoAguinaldo_Monto CHECK (MontoSolicitado >= 0)
    );
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    INNER JOIN sys.tables t ON t.object_id = c.object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = 'RH'
      AND t.name = 'AdelantoAguinaldoSolicitudes'
      AND c.name = 'FechaSolicitud'
)
BEGIN
    ALTER TABLE RH.AdelantoAguinaldoSolicitudes
        ADD CONSTRAINT DF_AdelantoAguinaldo_FechaSolicitud DEFAULT (CONVERT(DATE, GETDATE())) FOR FechaSolicitud;
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    INNER JOIN sys.tables t ON t.object_id = c.object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = 'RH'
      AND t.name = 'AdelantoAguinaldoSolicitudes'
      AND c.name = 'CreadoEn'
)
BEGIN
    ALTER TABLE RH.AdelantoAguinaldoSolicitudes
        ADD CONSTRAINT DF_AdelantoAguinaldo_CreadoEn DEFAULT (SYSDATETIME()) FOR CreadoEn;
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.foreign_keys fk
    INNER JOIN sys.tables t ON t.object_id = fk.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE fk.name = 'FK_AdelantoAguinaldo_Empleado'
      AND s.name = 'RH'
      AND t.name = 'AdelantoAguinaldoSolicitudes'
)
BEGIN
    ALTER TABLE RH.AdelantoAguinaldoSolicitudes WITH CHECK
        ADD CONSTRAINT FK_AdelantoAguinaldo_Empleado
            FOREIGN KEY (EmpleadoId) REFERENCES RH.Empleados(Id);
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.foreign_keys fk
    INNER JOIN sys.tables t ON t.object_id = fk.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE fk.name = 'FK_AdelantoAguinaldo_Estado'
      AND s.name = 'RH'
      AND t.name = 'AdelantoAguinaldoSolicitudes'
)
BEGIN
    ALTER TABLE RH.AdelantoAguinaldoSolicitudes WITH CHECK
        ADD CONSTRAINT FK_AdelantoAguinaldo_Estado
            FOREIGN KEY (EstadoProcesoId) REFERENCES RH.EstadoProcesoRH(Id);
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = 'IX_AdelantoAguinaldo_Empleado_Anio_Estado'
      AND object_id = OBJECT_ID('RH.AdelantoAguinaldoSolicitudes')
)
BEGIN
    CREATE INDEX IX_AdelantoAguinaldo_Empleado_Anio_Estado
        ON RH.AdelantoAguinaldoSolicitudes(EmpleadoId, Anio, EstadoProcesoId);
END
GO

CREATE OR ALTER PROCEDURE RH.sp_CalcularAdelantoAguinaldoEmpleado
(
    @EmpleadoId INT,
    @Anio INT,
    @TipoCalculo VARCHAR(20),
    @FechaReferencia DATE = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    IF @TipoCalculo NOT IN ('AL_DIA','FECHA_CORTE')
        THROW 52800, 'Tipo de calculo de adelanto de aguinaldo invalido.', 1;

    SET @FechaReferencia = ISNULL(@FechaReferencia, CONVERT(DATE, GETDATE()));

    DECLARE
        @FechaInicioPeriodo DATE = DATEFROMPARTS(@Anio - 1, 12, 1),
        @FechaCortePeriodo DATE = DATEFROMPARTS(@Anio, 11, 30),
        @FechaReferenciaSolicitud DATE,
        @FechaMinimaSolicitud DATE = DATEFROMPARTS(@Anio, 7, 1),
        @FechaInicioEvidencia DATE = DATEFROMPARTS(@Anio, 6, 1),
        @FechaCorteCalculo DATE,
        @FechaIngresoOriginal DATE,
        @FechaIngresoPeriodo DATE,
        @FechaInicioPromedio DATE,
        @MesFinPromedio DATE,
        @DiasLaborados INT = 0,
        @MesesCompletosPeriodo INT = 0,
        @DiasResidualesPeriodo INT = 0,
        @FechaDespuesMeses DATE,
        @MesesLaborados DECIMAL(10,2) = 0,
        @SalarioBase DECIMAL(18,2) = 0,
        @BonoFijo DECIMAL(18,2) = 0,
        @SalarioContrato DECIMAL(18,2) = 0,
        @SalarioMasAlto6Meses DECIMAL(18,2) = 0,
        @SalarioMensualAguinaldo DECIMAL(18,2) = 0,
        @SalarioDiarioAguinaldo DECIMAL(18,2) = 0,
        @MontoAguinaldo DECIMAL(18,2) = 0,
        @MontoAdelantadoPeriodo DECIMAL(18,2) = 0,
        @MontoDisponibleAdelanto DECIMAL(18,2) = 0,
        @NominasCalculoJson NVARCHAR(MAX) = N'[]';

    SET @FechaReferenciaSolicitud = @FechaReferencia;

    IF @FechaReferenciaSolicitud < @FechaMinimaSolicitud
        THROW 52804, 'No se puede solicitar adelanto de aguinaldo en junio o antes. La evidencia inicia con las nominas de junio.', 1;

    IF @TipoCalculo = 'FECHA_CORTE'
        SET @FechaCorteCalculo = @FechaCortePeriodo;
    ELSE
        SET @FechaCorteCalculo =
            CASE
                WHEN @FechaReferencia > @FechaCortePeriodo THEN @FechaCortePeriodo
                WHEN @FechaReferencia < @FechaInicioPeriodo THEN @FechaInicioPeriodo
                ELSE @FechaReferencia
            END;

    SELECT
        @FechaIngresoOriginal = ISNULL(E.FechaIngreso, E.FechaContratacion),
        @SalarioBase = ISNULL(E.SalarioBase, 0),
        @BonoFijo = ISNULL(E.BonoFijo, 0)
    FROM RH.Empleados E
    WHERE E.Id = @EmpleadoId
      AND E.EstadoId = 2;

    IF @FechaIngresoOriginal IS NULL
        THROW 52801, 'El empleado no existe, no esta activo o no tiene fecha de ingreso.', 1;

    SET @FechaIngresoPeriodo =
        CASE
            WHEN @FechaIngresoOriginal < @FechaInicioPeriodo THEN @FechaInicioPeriodo
            ELSE @FechaIngresoOriginal
        END;

    IF @FechaIngresoPeriodo > @FechaCorteCalculo
    BEGIN
        SET @DiasLaborados = 0;
        SET @MesesLaborados = 0;
    END
    ELSE
    BEGIN
        SET @DiasLaborados = DATEDIFF(DAY, @FechaIngresoPeriodo, @FechaCorteCalculo) + 1;

        SET @MesesCompletosPeriodo = DATEDIFF(MONTH, @FechaIngresoPeriodo, @FechaCorteCalculo);

        IF DATEADD(MONTH, @MesesCompletosPeriodo, @FechaIngresoPeriodo) > @FechaCorteCalculo
            SET @MesesCompletosPeriodo = @MesesCompletosPeriodo - 1;

        IF @MesesCompletosPeriodo < 0
            SET @MesesCompletosPeriodo = 0;

        SET @FechaDespuesMeses = DATEADD(MONTH, @MesesCompletosPeriodo, @FechaIngresoPeriodo);
        SET @DiasResidualesPeriodo = DATEDIFF(DAY, @FechaDespuesMeses, @FechaCorteCalculo);

        IF @FechaDespuesMeses < @FechaCorteCalculo
            SET @DiasResidualesPeriodo = @DiasResidualesPeriodo + 1;

        IF @DiasResidualesPeriodo < 0
            SET @DiasResidualesPeriodo = 0;

        SET @MesesLaborados = ROUND(@MesesCompletosPeriodo + (@DiasResidualesPeriodo / 30.00), 2);
    END

    IF @MesesLaborados > 12
        SET @MesesLaborados = 12;

    SET @SalarioContrato = @SalarioBase + @BonoFijo;

    SET @FechaInicioPromedio = @FechaInicioEvidencia;

    SET @MesFinPromedio =
        CASE
            WHEN @FechaReferenciaSolicitud > @FechaCortePeriodo THEN DATEFROMPARTS(@Anio, 11, 1)
            ELSE DATEFROMPARTS(YEAR(@FechaReferenciaSolicitud), MONTH(@FechaReferenciaSolicitud), 1)
        END;

    IF @MesFinPromedio < @FechaInicioPromedio
        THROW 52805, 'No existen meses cerrados desde junio para calcular el adelanto de aguinaldo.', 1;

    ;WITH MesesNomina AS
    (
        SELECT
            M.MesReferencia,
            COUNT(*) AS CantidadNominas,
            SUM(ISNULL(NE.TotalIngresosBase, 0) + ISNULL(NE.TotalIngresosBono, 0)) AS TotalMes
        FROM RH.NominaEmpleados NE
        INNER JOIN RH.NominaPeriodos NP
            ON NP.Id = NE.NominaPeriodoId
        CROSS APPLY
        (
            SELECT DATEFROMPARTS
            (
                YEAR(DATEADD(DAY, DATEDIFF(DAY, NP.FechaInicio, NP.FechaFin) / 2, NP.FechaInicio)),
                MONTH(DATEADD(DAY, DATEDIFF(DAY, NP.FechaInicio, NP.FechaFin) / 2, NP.FechaInicio)),
                1
            ) AS MesReferencia
        ) M
        WHERE NE.EmpleadoId = @EmpleadoId
          AND NP.FechaInicio <= @FechaCorteCalculo
          AND NP.FechaFin >= @FechaInicioPromedio
          AND ISNULL(NP.TipoNomina, 'EMPLEADO') IN ('EMPLEADO','COMISION','PERIODO_PRUEBA')
          AND M.MesReferencia BETWEEN DATEFROMPARTS(YEAR(@FechaInicioPromedio), MONTH(@FechaInicioPromedio), 1)
                                  AND @MesFinPromedio
        GROUP BY M.MesReferencia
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
          AND ISNULL(D.Fecha, D.FechaInicio) BETWEEN @FechaInicioPromedio AND EOMONTH(@MesFinPromedio)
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
    )
    SELECT
        @SalarioMasAlto6Meses = ISNULL(MAX(TotalMes), 0)
    FROM MesesCompletos;

    ;WITH MesesNominaJson AS
    (
        SELECT
            YEAR(M.MesReferencia) AS Anio,
            MONTH(M.MesReferencia) AS Mes,
            M.MesReferencia,
            M.MesReferencia AS FechaInicio,
            EOMONTH(M.MesReferencia) AS FechaFin,
            SUM(ISNULL(NE.TotalIngresosBase, 0)) AS TotalIngresosBase,
            SUM(ISNULL(NE.TotalIngresosBono, 0)) AS TotalIngresosBono,
            SUM(ISNULL(NE.TotalIngresosBase, 0) + ISNULL(NE.TotalIngresosBono, 0)) AS TotalNomina,
            COUNT(*) AS CantidadNominas
        FROM RH.NominaEmpleados NE
        INNER JOIN RH.NominaPeriodos NP
            ON NP.Id = NE.NominaPeriodoId
        CROSS APPLY
        (
            SELECT DATEFROMPARTS
            (
                YEAR(DATEADD(DAY, DATEDIFF(DAY, NP.FechaInicio, NP.FechaFin) / 2, NP.FechaInicio)),
                MONTH(DATEADD(DAY, DATEDIFF(DAY, NP.FechaInicio, NP.FechaFin) / 2, NP.FechaInicio)),
                1
            ) AS MesReferencia
        ) M
        WHERE NE.EmpleadoId = @EmpleadoId
          AND NP.FechaInicio <= @FechaCorteCalculo
          AND NP.FechaFin >= @FechaInicioPromedio
          AND ISNULL(NP.TipoNomina, 'EMPLEADO') IN ('EMPLEADO','COMISION','PERIODO_PRUEBA')
          AND M.MesReferencia BETWEEN DATEFROMPARTS(YEAR(@FechaInicioPromedio), MONTH(@FechaInicioPromedio), 1)
                                  AND @MesFinPromedio
        GROUP BY M.MesReferencia
    ),
    DeduccionesPrestacionesJson AS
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
          AND ISNULL(D.Fecha, D.FechaInicio) BETWEEN @FechaInicioPromedio AND EOMONTH(@MesFinPromedio)
        GROUP BY YEAR(ISNULL(D.Fecha, D.FechaInicio)), MONTH(ISNULL(D.Fecha, D.FechaInicio))
    )
    SELECT @NominasCalculoJson =
        ISNULL(
        (
            SELECT
                YEAR(M.MesReferencia) AS Anio,
                MONTH(M.MesReferencia) AS Mes,
                M.MesReferencia,
                M.MesReferencia AS FechaInicio,
                EOMONTH(M.MesReferencia) AS FechaFin,
                M.TotalIngresosBase,
                M.TotalIngresosBono,
                ISNULL(DP.TotalDeduccionPrestaciones, 0) AS DeduccionesPrestacionesLey,
                CASE
                    WHEN M.TotalNomina - ISNULL(DP.TotalDeduccionPrestaciones, 0) < 0 THEN 0
                    ELSE M.TotalNomina - ISNULL(DP.TotalDeduccionPrestaciones, 0)
                END AS TotalNomina,
                M.CantidadNominas
            FROM MesesNominaJson M
            LEFT JOIN DeduccionesPrestacionesJson DP
                ON DP.MesReferencia = M.MesReferencia
            WHERE M.CantidadNominas >= 2
            ORDER BY M.MesReferencia
            FOR JSON PATH
        ), N'[]');

    SET @SalarioMensualAguinaldo =
        CASE
            WHEN ISNULL(@SalarioMasAlto6Meses, 0) < @SalarioContrato THEN @SalarioContrato
            ELSE @SalarioMasAlto6Meses
        END;

    SET @MontoAguinaldo = ROUND((@SalarioMensualAguinaldo / 12.00) * @MesesLaborados, 2);
    SET @SalarioDiarioAguinaldo = ROUND(@SalarioMensualAguinaldo / 30.00, 2);

    SELECT
        @MontoAdelantadoPeriodo = ISNULL(SUM(S.MontoSolicitado), 0)
    FROM RH.AdelantoAguinaldoSolicitudes S
    INNER JOIN RH.EstadoProcesoRH EP
        ON EP.Id = S.EstadoProcesoId
    WHERE S.EmpleadoId = @EmpleadoId
      AND S.Anio = @Anio
      AND EP.Codigo NOT IN ('RECHAZADO','ANULADO');

    SET @MontoDisponibleAdelanto =
        CASE
            WHEN @MontoAguinaldo - @MontoAdelantadoPeriodo < 0 THEN 0
            ELSE @MontoAguinaldo - @MontoAdelantadoPeriodo
        END;

    SELECT
        @EmpleadoId AS EmpleadoId,
        @Anio AS Anio,
        ISNULL(@TipoCalculo, '') AS TipoCalculo,
        ISNULL(@FechaInicioPeriodo, DATEFROMPARTS(@Anio - 1, 12, 1)) AS FechaInicioPeriodo,
        ISNULL(@FechaCorteCalculo, DATEFROMPARTS(@Anio, 11, 30)) AS FechaCorteCalculo,
        @FechaIngresoOriginal AS FechaIngresoOriginal,
        @FechaIngresoPeriodo AS FechaIngresoPeriodo,
        ISNULL(@SalarioBase, 0) AS SalarioBase,
        ISNULL(@BonoFijo, 0) AS BonoFijo,
        ISNULL(@SalarioContrato, 0) AS SalarioContrato,
        ISNULL(@SalarioMasAlto6Meses, 0) AS SalarioMasAlto6Meses,
        ISNULL(@SalarioMensualAguinaldo, 0) AS SalarioMensualAguinaldo,
        ISNULL(@SalarioDiarioAguinaldo, 0) AS SalarioDiarioAguinaldo,
        ISNULL(@DiasLaborados, 0) AS DiasLaborados,
        ISNULL(@MesesLaborados, 0) AS MesesLaborados,
        ISNULL(@MontoAguinaldo, 0) AS MontoAguinaldo,
        ISNULL(@MontoAguinaldo, 0) AS MontoAguinaldoAcumulado,
        ISNULL(@MontoAdelantadoPeriodo, 0) AS MontoAdelantadoPeriodo,
        ISNULL(@MontoDisponibleAdelanto, 0) AS MontoDisponibleAdelanto,
        ISNULL(@NominasCalculoJson, N'[]') AS NominasCalculoJson;
END
GO

CREATE OR ALTER PROCEDURE RH.sp_CrearSolicitudAdelantoAguinaldo
(
    @EmpleadoId INT,
    @Anio INT,
    @TipoCalculo VARCHAR(20),
    @FechaReferencia DATE = NULL,
    @MontoSolicitado DECIMAL(18,2) = NULL,
    @Observacion NVARCHAR(500) = NULL,
    @UsuarioId UNIQUEIDENTIFIER = NULL
)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @EstadoPendienteId INT;

    SELECT TOP 1 @EstadoPendienteId = Id
    FROM RH.EstadoProcesoRH
    WHERE Codigo IN ('PENDIENTE','GENERADO')
    ORDER BY CASE WHEN Codigo = 'PENDIENTE' THEN 1 ELSE 2 END;

    IF @EstadoPendienteId IS NULL
        THROW 52802, 'No existe estado PENDIENTE/GENERADO para registrar la solicitud.', 1;

    DECLARE @Calc TABLE
    (
        EmpleadoId INT,
        Anio INT,
        TipoCalculo VARCHAR(20),
        FechaInicioPeriodo DATE,
        FechaCorteCalculo DATE,
        FechaIngresoOriginal DATE,
        FechaIngresoPeriodo DATE,
        SalarioBase DECIMAL(18,2),
        BonoFijo DECIMAL(18,2),
        SalarioContrato DECIMAL(18,2),
        SalarioMasAlto6Meses DECIMAL(18,2),
        SalarioMensualAguinaldo DECIMAL(18,2),
        SalarioDiarioAguinaldo DECIMAL(18,2),
        DiasLaborados INT,
        MesesLaborados DECIMAL(10,2),
        MontoAguinaldo DECIMAL(18,2),
        MontoAguinaldoAcumulado DECIMAL(18,2),
        MontoAdelantadoPeriodo DECIMAL(18,2),
        MontoDisponibleAdelanto DECIMAL(18,2),
        NominasCalculoJson NVARCHAR(MAX)
    );

    INSERT INTO @Calc
    EXEC RH.sp_CalcularAdelantoAguinaldoEmpleado
        @EmpleadoId = @EmpleadoId,
        @Anio = @Anio,
        @TipoCalculo = @TipoCalculo,
        @FechaReferencia = @FechaReferencia;

    SET @MontoSolicitado = ISNULL(@MontoSolicitado, 0);

    IF @MontoSolicitado <= 0
        THROW 52803, 'El monto solicitado debe ser mayor a cero.', 1;

    IF @MontoSolicitado >
       (
           SELECT TOP 1 MontoDisponibleAdelanto
           FROM @Calc
       )
        THROW 52806, 'El monto solicitado supera el disponible para adelanto de aguinaldo.', 1;

    INSERT INTO RH.AdelantoAguinaldoSolicitudes
    (
        EmpleadoId,
        Anio,
        TipoCalculo,
        FechaSolicitud,
        FechaInicioPeriodo,
        FechaCorteCalculo,
        SalarioBase,
        BonoFijo,
        SalarioContrato,
        SalarioMasAlto6Meses,
        SalarioMensualAguinaldo,
        DiasLaborados,
        MesesLaborados,
        MontoSolicitado,
        EstadoProcesoId,
        Observacion,
        CreadoPorId
    )
    SELECT
        EmpleadoId,
        Anio,
        TipoCalculo,
        CONVERT(DATE, GETDATE()),
        FechaInicioPeriodo,
        FechaCorteCalculo,
        SalarioBase,
        BonoFijo,
        SalarioContrato,
        SalarioMasAlto6Meses,
        SalarioMensualAguinaldo,
        DiasLaborados,
        MesesLaborados,
        @MontoSolicitado,
        @EstadoPendienteId,
        @Observacion,
        @UsuarioId
    FROM @Calc;

    SELECT SCOPE_IDENTITY() AS SolicitudId;
END
GO

CREATE OR ALTER PROCEDURE RH.sp_AprobarSolicitudAdelantoAguinaldo
(
    @SolicitudId INT,
    @UsuarioId UNIQUEIDENTIFIER = NULL,
    @ObservacionRevision NVARCHAR(500) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @EstadoAprobadoId INT;

    SELECT TOP 1 @EstadoAprobadoId = Id
    FROM RH.EstadoProcesoRH
    WHERE Codigo = 'APROBADO';

    IF @EstadoAprobadoId IS NULL
        THROW 52804, 'No existe estado APROBADO.', 1;

    UPDATE RH.AdelantoAguinaldoSolicitudes
    SET
        EstadoProcesoId = @EstadoAprobadoId,
        RevisadoPorId = @UsuarioId,
        RevisadoEn = SYSDATETIME(),
        ObservacionRevision = @ObservacionRevision
    WHERE Id = @SolicitudId;
END
GO

CREATE OR ALTER PROCEDURE RH.sp_RechazarSolicitudAdelantoAguinaldo
(
    @SolicitudId INT,
    @UsuarioId UNIQUEIDENTIFIER = NULL,
    @ObservacionRevision NVARCHAR(500) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @EstadoRechazadoId INT;

    SELECT TOP 1 @EstadoRechazadoId = Id
    FROM RH.EstadoProcesoRH
    WHERE Codigo IN ('RECHAZADO','ANULADO')
    ORDER BY CASE WHEN Codigo = 'RECHAZADO' THEN 1 ELSE 2 END;

    IF @EstadoRechazadoId IS NULL
        THROW 52805, 'No existe estado RECHAZADO/ANULADO.', 1;

    UPDATE RH.AdelantoAguinaldoSolicitudes
    SET
        EstadoProcesoId = @EstadoRechazadoId,
        RevisadoPorId = @UsuarioId,
        RevisadoEn = SYSDATETIME(),
        ObservacionRevision = @ObservacionRevision
    WHERE Id = @SolicitudId;
END
GO
