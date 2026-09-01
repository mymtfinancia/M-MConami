/* ============================================================
   RH_V2 - VACACIONES
   Traslado automatico de saldo anual.

   Cuando se crea el registro anual de vacaciones, si el empleado
   tiene saldo positivo en el anio anterior, se registra como
   SALDO_INICIAL del nuevo anio con referencia TRASLADO-YYYY.
   ============================================================ */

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
            0,
            0,
            0,
            0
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
