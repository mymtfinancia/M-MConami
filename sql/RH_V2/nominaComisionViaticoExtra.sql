/* ============================================================
   RH_V2 - Nomina de comision: revision RH + viatico extra
   Sincroniza bonificaciones automaticas antes de calcular nomina.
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
        @TipoNomina VARCHAR(20);

    SELECT
        @FechaInicio = FechaInicio,
        @FechaFin = FechaFin,
        @TipoNomina = ISNULL(TipoNomina, 'EMPLEADO')
    FROM RH.NominaPeriodos
    WHERE Id = @NominaPeriodoId;

    IF @FechaInicio IS NULL OR @FechaFin IS NULL
        RETURN;

    SET @TipoNomina = UPPER(LTRIM(RTRIM(ISNULL(@TipoNomina, 'EMPLEADO'))));

    IF @TipoNomina <> 'COMISION'
        RETURN;

    /* =========================================================
       LIMPIEZA DE REGISTROS AUTOMATICOS DEL PERIODO
       No toca bonificaciones manuales.
       ========================================================= */
    DELETE B
    FROM RH.Bonificaciones B
    WHERE B.TipoNomina = 'COMISION'
      AND ISNULL(B.TipoBonificacion, 'UNICA') = 'UNICA'
      AND B.Fecha BETWEEN @FechaInicio AND @FechaFin
      AND
      (
          ISNULL(B.Observacion, '') LIKE N'AUTO_COMISION_RH:%'
          OR ISNULL(B.Observacion, '') LIKE N'AUTO_VIATICO_EXTRA_COMISION:%'
      );

    /* =========================================================
       COMISION TITULAR DESDE REVISION RH
       Si EmpleadoId es NULL no crea registro.
       ========================================================= */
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
        R.EmpleadoId,
        CASE
            WHEN R.FechaComision BETWEEN @FechaInicio AND @FechaFin THEN R.FechaComision
            ELSE @FechaFin
        END,
        ISNULL(R.MontoTitular, 0),
        N'Comision',
        0,
        0,
        0,
        1,
        'BONO',
        'COMISION',
        1,
        CONCAT(N'AUTO_COMISION_RH:TITULAR:', R.ComisionMensualId),
        'UNICA',
        NULL,
        NULL,
        1
    FROM Comisiones.ComisionesRevisionRH R
    WHERE R.FechaComision BETWEEN @FechaInicio AND @FechaFin
      AND R.EmpleadoId IS NOT NULL
      AND ISNULL(R.MontoTitular, 0) > 0;

    /* =========================================================
       COMISION DE APOYO DESDE REVISION RH
       Si EmpleadoApoyoId no es NULL crea la linea de apoyo.
       ========================================================= */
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
        R.EmpleadoApoyoId,
        CASE
            WHEN R.FechaComision BETWEEN @FechaInicio AND @FechaFin THEN R.FechaComision
            ELSE @FechaFin
        END,
        ISNULL(R.MontoApoyo, 0),
        N'Comision apoyo',
        0,
        0,
        0,
        1,
        'BONO',
        'COMISION',
        1,
        CONCAT(N'AUTO_COMISION_RH:APOYO:', R.ComisionMensualId),
        'UNICA',
        NULL,
        NULL,
        1
    FROM Comisiones.ComisionesRevisionRH R
    WHERE R.FechaComision BETWEEN @FechaInicio AND @FechaFin
      AND R.EmpleadoApoyoId IS NOT NULL
      AND ISNULL(R.MontoApoyo, 0) > 0;

    /* =========================================================
       VIATICO EXTRA AUTOMATICO
       ========================================================= */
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
        CONCAT(N'AUTO_VIATICO_EXTRA_COMISION:', E.Id),
        'UNICA',
        NULL,
        NULL,
        1
    FROM RH.Empleados E
    WHERE E.EstadoId = 2
      AND ISNULL(E.ViaticoExtra, 0) > 0;
END
GO
