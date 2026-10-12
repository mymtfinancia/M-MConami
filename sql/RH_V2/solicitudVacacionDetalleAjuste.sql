IF TYPE_ID(N'RH.SolicitudVacacionDetalleType') IS NULL
BEGIN
    EXEC(N'
        CREATE TYPE RH.SolicitudVacacionDetalleType AS TABLE
        (
            Fecha DATE NOT NULL,
            Dias DECIMAL(10,4) NOT NULL,
            Observacion NVARCHAR(250) NULL
        );
    ');
END
GO

IF OBJECT_ID('RH.SolicitudVacacionDetalle', 'U') IS NULL
BEGIN
    CREATE TABLE RH.SolicitudVacacionDetalle
    (
        Id INT IDENTITY(1,1) NOT NULL
            CONSTRAINT PK_SolicitudVacacionDetalle PRIMARY KEY,
        SolicitudVacacionId INT NOT NULL,
        Fecha DATE NOT NULL,
        Dias DECIMAL(10,4) NOT NULL,
        EsFeriado BIT NOT NULL
            CONSTRAINT DF_SolicitudVacacionDetalle_EsFeriado DEFAULT(0),
        Observacion NVARCHAR(250) NULL,
        CreadoEn DATETIME2(0) NOT NULL
            CONSTRAINT DF_SolicitudVacacionDetalle_CreadoEn DEFAULT(SYSDATETIME()),
        ActualizadoEn DATETIME2(0) NULL,
        CONSTRAINT FK_SolicitudVacacionDetalle_SolicitudVacacion
            FOREIGN KEY (SolicitudVacacionId) REFERENCES RH.SolicitudVacacion(Id),
        CONSTRAINT CK_SolicitudVacacionDetalle_Dias
            CHECK (Dias BETWEEN 0.0100 AND 1.0000)
    );
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = 'UX_SolicitudVacacionDetalle_Solicitud_Fecha'
      AND object_id = OBJECT_ID('RH.SolicitudVacacionDetalle')
)
BEGIN
    CREATE UNIQUE INDEX UX_SolicitudVacacionDetalle_Solicitud_Fecha
        ON RH.SolicitudVacacionDetalle(SolicitudVacacionId, Fecha);
END
GO

IF OBJECT_ID('RH.SolicitudVacacionAjusteBitacora', 'U') IS NULL
BEGIN
    CREATE TABLE RH.SolicitudVacacionAjusteBitacora
    (
        Id INT IDENTITY(1,1) NOT NULL
            CONSTRAINT PK_SolicitudVacacionAjusteBitacora PRIMARY KEY,
        SolicitudVacacionId INT NOT NULL,
        Accion VARCHAR(30) NOT NULL,
        FechaInicioAntes DATE NULL,
        FechaFinAntes DATE NULL,
        DiasAntes DECIMAL(10,4) NULL,
        FechaInicioDespues DATE NULL,
        FechaFinDespues DATE NULL,
        DiasDespues DECIMAL(10,4) NULL,
        Motivo NVARCHAR(500) NULL,
        DetalleAnteriorJson NVARCHAR(MAX) NULL,
        DetalleNuevoJson NVARCHAR(MAX) NULL,
        CreadoPor UNIQUEIDENTIFIER NULL,
        CreadoEn DATETIME2(0) NOT NULL
            CONSTRAINT DF_SolicitudVacacionAjusteBitacora_CreadoEn DEFAULT(SYSDATETIME()),
        CONSTRAINT FK_SolicitudVacacionAjusteBitacora_SolicitudVacacion
            FOREIGN KEY (SolicitudVacacionId) REFERENCES RH.SolicitudVacacion(Id)
    );
END
GO

CREATE OR ALTER PROCEDURE RH.sp_GuardarSolicitudVacacion
(
    @SolicitudVacacionId INT = NULL,
    @EmpleadoId INT,
    @FechaInicio DATE,
    @FechaFin DATE,
    @ObservacionEmpleado NVARCHAR(500) = NULL,
    @UsuarioId UNIQUEIDENTIFIER = NULL,
    @MotivoAjuste NVARCHAR(500) = NULL,
    @Detalle RH.SolicitudVacacionDetalleType READONLY
)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        IF @FechaInicio IS NULL OR @FechaFin IS NULL
            THROW 52530, 'Las fechas de inicio y fin son requeridas.', 1;

        IF @FechaFin < @FechaInicio
            THROW 52531, 'La fecha fin no puede ser menor que la fecha inicio.', 1;

        DECLARE @EsEdicion BIT = CASE WHEN ISNULL(@SolicitudVacacionId, 0) > 0 THEN 1 ELSE 0 END;
        DECLARE @EstadoPendienteId INT;
        DECLARE @EstadoActualId INT;
        DECLARE @CodigoEstadoActual VARCHAR(50);
        DECLARE @DiasSolicitados DECIMAL(10,4);
        DECLARE @SaldoDisponible DECIMAL(10,4) = 0;
        DECLARE @SaldoComprometido DECIMAL(10,4) = 0;
        DECLARE @SaldoDisponibleParaSolicitar DECIMAL(10,4) = 0;
        DECLARE @SaldoResultante DECIMAL(10,4) = 0;
        DECLARE @FechaInicioAntes DATE = NULL;
        DECLARE @FechaFinAntes DATE = NULL;
        DECLARE @DiasAntes DECIMAL(10,4) = NULL;
        DECLARE @DetalleAnteriorJson NVARCHAR(MAX) = NULL;
        DECLARE @DetalleNuevoJson NVARCHAR(MAX) = NULL;

        DECLARE @DetalleNormalizado TABLE
        (
            Fecha DATE NOT NULL PRIMARY KEY,
            Dias DECIMAL(10,4) NOT NULL,
            Observacion NVARCHAR(250) NULL,
            EsFeriado BIT NOT NULL
        );

        IF EXISTS (SELECT 1 FROM @Detalle)
        BEGIN
            INSERT INTO @DetalleNormalizado (Fecha, Dias, Observacion, EsFeriado)
            SELECT
                D.Fecha,
                CAST(SUM(D.Dias) AS DECIMAL(10,4)) AS Dias,
                MAX(NULLIF(LTRIM(RTRIM(D.Observacion)), '')) AS Observacion,
                CASE WHEN MAX(DF.Id) IS NULL THEN 0 ELSE 1 END AS EsFeriado
            FROM @Detalle D
            LEFT JOIN RH.DiasFeriadosNacionales DF
                ON DF.Activo = 1
               AND DF.Mes = MONTH(D.Fecha)
               AND DF.Dia = DAY(D.Fecha)
            GROUP BY D.Fecha;
        END
        ELSE
        BEGIN
            ;WITH RangoFechas AS
            (
                SELECT @FechaInicio AS Fecha
                UNION ALL
                SELECT DATEADD(DAY, 1, Fecha)
                FROM RangoFechas
                WHERE Fecha < @FechaFin
            )
            INSERT INTO @DetalleNormalizado (Fecha, Dias, Observacion, EsFeriado)
            SELECT
                RF.Fecha,
                CAST(
                    CASE
                        WHEN RF.Fecha = @FechaFin
                             AND DATEDIFF(DAY, CONVERT(DATE, '19000106'), RF.Fecha) % 7 = 0
                            THEN 0.5000
                        ELSE 1.0000
                    END AS DECIMAL(10,4)
                ) AS Dias,
                NULL,
                0
            FROM RangoFechas RF
            LEFT JOIN RH.DiasFeriadosNacionales DF
                ON DF.Activo = 1
               AND DF.Mes = MONTH(RF.Fecha)
               AND DF.Dia = DAY(RF.Fecha)
            WHERE DF.Id IS NULL
            OPTION (MAXRECURSION 32767);
        END

        IF EXISTS
        (
            SELECT 1
            FROM @DetalleNormalizado
            WHERE Fecha < @FechaInicio
               OR Fecha > @FechaFin
        )
            THROW 52546, 'El detalle contiene fechas fuera del rango de la solicitud.', 1;

        IF EXISTS
        (
            SELECT 1
            FROM @DetalleNormalizado
            WHERE Dias < 0.0100
               OR Dias > 1.0000
        )
            THROW 52547, 'Cada dia del detalle debe estar entre 0.01 y 1.', 1;

        IF EXISTS
        (
            SELECT 1
            FROM @DetalleNormalizado
            WHERE EsFeriado = 1
        )
            THROW 52548, 'El detalle no puede descontar dias feriados nacionales activos.', 1;

        SELECT @DiasSolicitados = CAST(ISNULL(SUM(Dias), 0) AS DECIMAL(10,4))
        FROM @DetalleNormalizado;

        IF ISNULL(@DiasSolicitados, 0) <= 0
            THROW 52532, 'El rango seleccionado no genera dias validos para la solicitud.', 1;

        SELECT TOP 1 @EstadoPendienteId = Id
        FROM RH.EstadoProcesoRH
        WHERE Codigo IN ('PENDIENTE', 'GENERADO')
        ORDER BY CASE WHEN Codigo = 'PENDIENTE' THEN 0 ELSE 1 END;

        IF @EstadoPendienteId IS NULL
            THROW 52533, 'No existe un estado pendiente o generado en RH.EstadoProcesoRH.', 1;

        IF @EsEdicion = 1
        BEGIN
            SELECT
                @EmpleadoId = SV.EmpleadoId,
                @EstadoActualId = SV.EstadoProcesoId,
                @FechaInicioAntes = SV.FechaInicio,
                @FechaFinAntes = SV.FechaFin,
                @DiasAntes = SV.DiasSolicitados
            FROM RH.SolicitudVacacion SV
            WHERE SV.Id = @SolicitudVacacionId;

            IF @EstadoActualId IS NULL
                THROW 52536, 'La solicitud de vacaciones no existe.', 1;

            SELECT TOP 1 @CodigoEstadoActual = Codigo
            FROM RH.EstadoProcesoRH
            WHERE Id = @EstadoActualId;

            IF @CodigoEstadoActual NOT IN ('PENDIENTE', 'GENERADO')
                THROW 52549, 'Solo se pueden ajustar solicitudes pendientes.', 1;

            SET @DetalleAnteriorJson =
            (
                SELECT Fecha, Dias, Observacion
                FROM RH.SolicitudVacacionDetalle
                WHERE SolicitudVacacionId = @SolicitudVacacionId
                ORDER BY Fecha
                FOR JSON PATH
            );
        END

        SELECT @SaldoDisponible = ISNULL(SUM(VE.SaldoDias), 0)
        FROM RH.VacacionEmpleado VE
        WHERE VE.EmpleadoId = @EmpleadoId;

        SELECT @SaldoComprometido = ISNULL(SUM(SV.DiasSolicitados), 0)
        FROM RH.SolicitudVacacion SV
        WHERE SV.EmpleadoId = @EmpleadoId
          AND (@EsEdicion = 0 OR SV.Id <> @SolicitudVacacionId)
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
              AND (@EsEdicion = 0 OR SV.Id <> @SolicitudVacacionId)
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

        BEGIN TRAN;

        IF @EsEdicion = 0
        BEGIN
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

            SET @SolicitudVacacionId = SCOPE_IDENTITY();
        END
        ELSE
        BEGIN
            UPDATE RH.SolicitudVacacion
            SET
                FechaInicio = @FechaInicio,
                FechaFin = @FechaFin,
                DiasSolicitados = @DiasSolicitados,
                ObservacionEmpleado = @ObservacionEmpleado,
                ModificadoEn = SYSDATETIME()
            WHERE Id = @SolicitudVacacionId;

            DELETE FROM RH.SolicitudVacacionDetalle
            WHERE SolicitudVacacionId = @SolicitudVacacionId;
        END

        INSERT INTO RH.SolicitudVacacionDetalle
        (
            SolicitudVacacionId,
            Fecha,
            Dias,
            EsFeriado,
            Observacion
        )
        SELECT
            @SolicitudVacacionId,
            Fecha,
            Dias,
            EsFeriado,
            Observacion
        FROM @DetalleNormalizado
        ORDER BY Fecha;

        SET @DetalleNuevoJson =
        (
            SELECT Fecha, Dias, Observacion
            FROM @DetalleNormalizado
            ORDER BY Fecha
            FOR JSON PATH
        );

        INSERT INTO RH.SolicitudVacacionAjusteBitacora
        (
            SolicitudVacacionId,
            Accion,
            FechaInicioAntes,
            FechaFinAntes,
            DiasAntes,
            FechaInicioDespues,
            FechaFinDespues,
            DiasDespues,
            Motivo,
            DetalleAnteriorJson,
            DetalleNuevoJson,
            CreadoPor
        )
        VALUES
        (
            @SolicitudVacacionId,
            CASE WHEN @EsEdicion = 1 THEN 'AJUSTE' ELSE 'CREACION' END,
            @FechaInicioAntes,
            @FechaFinAntes,
            @DiasAntes,
            @FechaInicio,
            @FechaFin,
            @DiasSolicitados,
            @MotivoAjuste,
            @DetalleAnteriorJson,
            @DetalleNuevoJson,
            @UsuarioId
        );

        COMMIT;

        SELECT
            @SolicitudVacacionId AS SolicitudVacacionId,
            @DiasSolicitados AS DiasSolicitados;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK;

        THROW;
    END CATCH
END
GO
