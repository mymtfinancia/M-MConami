CREATE OR ALTER PROCEDURE [RH].[sp_CrearTransaccionCajaAdelantoSalario]
(
    @IdCaja INT,
    @UsuarioId UNIQUEIDENTIFIER,
    @MontoAprobado DECIMAL(12,2),
    @DeduccionId INT,
    @Observacion NVARCHAR(500) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE
        @MovimientoId INT = 2, -- Egreso
        @IdMoneda INT = 2, -- Cordobas
        @TipoTransaccionId INT = 1, -- Adelanto de salario
        @Descripcion VARCHAR(100),
        @Referencia VARCHAR(50),
        @FechaTransaccion DATETIME = GETDATE();

    IF ISNULL(@MontoAprobado, 0) <= 0
        THROW 52720, 'El monto aprobado debe ser mayor a cero.', 1;

    IF EXISTS
    (
        SELECT 1
        FROM Caja.Cajas C
        WHERE C.Id = @IdCaja
          AND C.IdEstado IN (2,3)
    )
        THROW 52722, 'La caja seleccionada esta inactiva o no esta abierta.', 1;

    IF @TipoTransaccionId IS NULL
        THROW 52721, 'No existe un tipo de transaccion de caja para adelanto de salario.', 1;

    SELECT
        @Referencia =
            CASE
                WHEN DAY(D.Fecha) BETWEEN 1 AND 15
                    THEN 'ADELANTO PRIMERA QUINCENA DE '
                ELSE
                    'ADELANTO SEGUNDA QUINCENA DE '
            END
            +
            CASE MONTH(D.Fecha)
                WHEN 1 THEN 'ENERO'
                WHEN 2 THEN 'FEBRERO'
                WHEN 3 THEN 'MARZO'
                WHEN 4 THEN 'ABRIL'
                WHEN 5 THEN 'MAYO'
                WHEN 6 THEN 'JUNIO'
                WHEN 7 THEN 'JULIO'
                WHEN 8 THEN 'AGOSTO'
                WHEN 9 THEN 'SEPTIEMBRE'
                WHEN 10 THEN 'OCTUBRE'
                WHEN 11 THEN 'NOVIEMBRE'
                WHEN 12 THEN 'DICIEMBRE'
            END,
        @Descripcion = LEFT(EV.NombreCompleto, 100)
    FROM RH.Deducciones D
    INNER JOIN RH.Empleados_V EV
        ON D.EmpleadoId = EV.Id
    WHERE D.Id = @DeduccionId;

    IF @Descripcion IS NULL
        THROW 52723, 'No se encontro la solicitud de adelanto para confirmar en caja.', 1;

    BEGIN TRY
        BEGIN TRAN;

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

        UPDATE RH.Deducciones
        SET
            CajaConfirmada = 1,
            CajaConfirmadaPorId = @UsuarioId,
            CajaConfirmadaEn = SYSDATETIME(),
            CajaConfirmacionObservacion = @Observacion
        WHERE Id = @DeduccionId;

        COMMIT;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK;

        THROW;
    END CATCH
END
GO
