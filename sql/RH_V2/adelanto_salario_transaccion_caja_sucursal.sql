/* ============================================================
   RH V2 - Adelanto de salario: transaccion automatica por sucursal
   Crea el egreso de caja usando la sucursal de trabajo del empleado.
   ============================================================ */

CREATE OR ALTER PROCEDURE [RH].[sp_CrearTransaccionCajaSolicitudAdelantoSalario]
(
    @DeduccionId INT,
    @UsuarioId UNIQUEIDENTIFIER
)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE
        @IdCaja INT,
        @EmpleadoId INT,
        @SucursalTrabajoId INT,
        @MontoAprobado DECIMAL(12,2),
        @FechaSolicitud DATE,
        @MovimientoId INT = 2, -- Egreso
        @IdMoneda INT = 2, -- Cordobas
        @TipoTransaccionId INT = 65, -- Adelanto de salario RH
        @Descripcion VARCHAR(100),
        @Referencia VARCHAR(50),
        @FechaTransaccion DATETIME = GETDATE(),
        @EstadoCodigo VARCHAR(30);

    SELECT
        @EmpleadoId = D.EmpleadoId,
        @SucursalTrabajoId = E.SucursalTrabajoId,
        @MontoAprobado = CAST(ISNULL(D.Monto, 0) AS DECIMAL(12,2)),
        @FechaSolicitud = CONVERT(DATE, ISNULL(D.Fecha, GETDATE())),
        @Descripcion = LEFT(ISNULL(EV.NombreCompleto, CONCAT(E.Nombres, ' ', E.Apellidos)), 100),
        @EstadoCodigo = EP.Codigo
    FROM RH.Deducciones D
    INNER JOIN RH.Empleados E
        ON E.Id = D.EmpleadoId
    LEFT JOIN RH.Empleados_V EV
        ON EV.Id = D.EmpleadoId
    LEFT JOIN RH.EstadoProcesoRH EP
        ON EP.Id = D.EstadoProcesoId
    WHERE D.Id = @DeduccionId;

    IF @EmpleadoId IS NULL
        THROW 52730, 'La solicitud de adelanto no existe.', 1;

    IF ISNULL(@MontoAprobado, 0) <= 0
        THROW 52731, 'El monto aprobado debe ser mayor a cero.', 1;

    IF @SucursalTrabajoId IS NULL
        THROW 52732, 'El colaborador no tiene sucursal de trabajo configurada.', 1;

    IF ISNULL(@EstadoCodigo, '') <> 'APROBADO'
        THROW 52733, 'La solicitud debe estar aprobada antes de confirmar caja.', 1;

    IF EXISTS
    (
        SELECT 1
        FROM RH.Deducciones
        WHERE Id = @DeduccionId
          AND ISNULL(CajaConfirmada, 0) = 1
    )
        THROW 52734, 'Esta solicitud ya fue confirmada en caja.', 1;

    SELECT TOP 1
        @IdCaja = C.Id
    FROM Caja.Cajas C
    WHERE C.IdSucursal = @SucursalTrabajoId
      AND C.IdEstado = 3 -- Caja abierta
    ORDER BY
        C.IdTipoCaja,
        ISNULL(C.FechaApertura, C.FechaCreacion) DESC,
        C.Id DESC;

    IF @IdCaja IS NULL
        THROW 52735, 'No existe una caja abierta para la sucursal de trabajo del colaborador.', 1;

    SET @Referencia =
        CASE
            WHEN DAY(@FechaSolicitud) BETWEEN 1 AND 15
                THEN 'ADELANTO PRIMERA QUINCENA DE '
            ELSE 'ADELANTO SEGUNDA QUINCENA DE '
        END
        +
        CASE MONTH(@FechaSolicitud)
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
        END;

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
        @IdRerencia = @DeduccionId;

    UPDATE RH.Deducciones
    SET
        CajaId = @IdCaja,
        CajaConfirmada = 1,
        CajaConfirmadaPorId = @UsuarioId,
        CajaConfirmadaEn = SYSDATETIME(),
        CajaConfirmacionObservacion =
            CASE
                WHEN ISNULL(CajaConfirmacionObservacion, '') = '' THEN 'Adelanto confirmado y transaccion de caja generada.'
                ELSE CONCAT(CajaConfirmacionObservacion, ' | Adelanto confirmado y transaccion de caja generada.')
            END
    WHERE Id = @DeduccionId;

    COMMIT;

    SELECT
        @DeduccionId AS DeduccionId,
        @IdCaja AS IdCaja,
        @SucursalTrabajoId AS SucursalTrabajoId,
        @MontoAprobado AS MontoAprobado,
        @Descripcion AS Descripcion,
        @Referencia AS Referencia,
        @TipoTransaccionId AS TipoTransaccionId;
END
GO
