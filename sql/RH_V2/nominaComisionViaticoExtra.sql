/* ============================================================
   RH_V2 - Nomina de comision: viatico extra automatico
   Descontinua la creacion automatica desde comisiones mensuales.
   Las comisiones se registran manualmente como bonificaciones.
   ============================================================ */

CREATE OR ALTER PROCEDURE [RH].[SP_SincronizarBonificacionesComisionNomina]
(
    @NominaPeriodoId INT
)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE
        @FechaInicio DATE,
        @FechaFin DATE,
        @TipoNomina VARCHAR(20),
        @ObservacionAuto NVARCHAR(500);

    SELECT
        @FechaInicio = FechaInicio,
        @FechaFin = FechaFin,
        @TipoNomina = ISNULL(TipoNomina, 'EMPLEADO')
    FROM RH.NominaPeriodos
    WHERE Id = @NominaPeriodoId;

    IF @FechaInicio IS NULL OR @FechaFin IS NULL
        RETURN;

    IF @TipoNomina <> 'COMISION'
        RETURN;

    SET @ObservacionAuto =
        CONCAT(N'AUTO_VIATICO_EXTRA | Periodo ', CONVERT(NVARCHAR(10), @FechaInicio, 120), N' al ', CONVERT(NVARCHAR(10), @FechaFin, 120));

    DELETE B
    FROM RH.Bonificaciones B
    WHERE B.TipoNomina = 'COMISION'
      AND ISNULL(B.TipoBonificacion, 'UNICA') = 'UNICA'
      AND B.Concepto = N'Viatico extra'
      AND B.Observacion = @ObservacionAuto;

    INSERT INTO RH.Bonificaciones
    (
        EmpleadoId,
        Fecha,
        Monto,
        Concepto,
        Habitual,
        AfectaINSS,
        AfectaIR,
        Aprobado,
        TipoAplicacion,
        TipoNomina,
        AfectaPrestaciones,
        Observacion,
        TipoBonificacion,
        FechaInicio,
        FechaFin,
        Activa
    )
    SELECT
        E.Id,
        @FechaInicio,
        ISNULL(E.ViaticoExtra, 0),
        N'Viatico extra',
        0,
        0,
        0,
        1,
        'BONO',
        'COMISION',
        1,
        @ObservacionAuto,
        'UNICA',
        NULL,
        NULL,
        1
    FROM RH.Empleados E
    WHERE E.EstadoId = 2
      AND ISNULL(E.ViaticoExtra, 0) > 0;
END
GO
