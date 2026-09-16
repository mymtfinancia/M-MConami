/* ============================================================
   RH - Dias feriados nacionales para solicitudes de vacaciones
   Los feriados se guardan por mes/dia para reutilizarlos cada anio.
   ============================================================ */

IF OBJECT_ID('RH.DiasFeriadosNacionales', 'U') IS NULL
BEGIN
    CREATE TABLE [RH].[DiasFeriadosNacionales]
    (
        [Id] [int] IDENTITY(1,1) NOT NULL,
        [Mes] [tinyint] NOT NULL,
        [Dia] [tinyint] NOT NULL,
        [Nombre] [nvarchar](100) NOT NULL,
        [Activo] [bit] NOT NULL,
        [CreadoEn] [datetime2](0) NOT NULL,
        [ActualizadoEn] [datetime2](0) NULL,
        CONSTRAINT [PK_DiasFeriadosNacionales] PRIMARY KEY CLUSTERED ([Id] ASC)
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
      AND t.name = 'DiasFeriadosNacionales'
      AND c.name = 'Activo'
)
BEGIN
    ALTER TABLE [RH].[DiasFeriadosNacionales]
        ADD CONSTRAINT [DF_DiasFeriadosNacionales_Activo]
            DEFAULT ((1)) FOR [Activo];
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
      AND t.name = 'DiasFeriadosNacionales'
      AND c.name = 'CreadoEn'
)
BEGIN
    ALTER TABLE [RH].[DiasFeriadosNacionales]
        ADD CONSTRAINT [DF_DiasFeriadosNacionales_CreadoEn]
            DEFAULT (sysdatetime()) FOR [CreadoEn];
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.check_constraints ck
    INNER JOIN sys.tables t ON t.object_id = ck.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE ck.name = 'CK_DiasFeriadosNacionales_Mes'
      AND s.name = 'RH'
      AND t.name = 'DiasFeriadosNacionales'
)
BEGIN
    ALTER TABLE [RH].[DiasFeriadosNacionales] WITH CHECK
        ADD CONSTRAINT [CK_DiasFeriadosNacionales_Mes]
            CHECK ([Mes] BETWEEN 1 AND 12);
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.check_constraints ck
    INNER JOIN sys.tables t ON t.object_id = ck.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE ck.name = 'CK_DiasFeriadosNacionales_Dia'
      AND s.name = 'RH'
      AND t.name = 'DiasFeriadosNacionales'
)
BEGIN
    ALTER TABLE [RH].[DiasFeriadosNacionales] WITH CHECK
        ADD CONSTRAINT [CK_DiasFeriadosNacionales_Dia]
            CHECK ([Dia] BETWEEN 1 AND 31);
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = 'UX_DiasFeriadosNacionales_Mes_Dia'
      AND object_id = OBJECT_ID('RH.DiasFeriadosNacionales')
)
BEGIN
    CREATE UNIQUE INDEX [UX_DiasFeriadosNacionales_Mes_Dia]
        ON [RH].[DiasFeriadosNacionales]([Mes], [Dia]);
END
GO

IF NOT EXISTS (SELECT 1 FROM RH.DiasFeriadosNacionales WHERE Mes = 9 AND Dia = 14)
BEGIN
    INSERT INTO RH.DiasFeriadosNacionales (Mes, Dia, Nombre, Activo)
    VALUES (9, 14, N'Batalla de San Jacinto', 1);
END
GO

IF NOT EXISTS (SELECT 1 FROM RH.DiasFeriadosNacionales WHERE Mes = 9 AND Dia = 15)
BEGIN
    INSERT INTO RH.DiasFeriadosNacionales (Mes, Dia, Nombre, Activo)
    VALUES (9, 15, N'Independencia de Nicaragua', 1);
END
GO

CREATE OR ALTER PROCEDURE [RH].[sp_CrearSolicitudVacacion]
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
GO
