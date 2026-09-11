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
          OR ISNULL(B.Observacion, '') LIKE N'AUTO_VIATICO_EXTRA |%'
      );

    ;WITH ViaticosDuplicados AS
    (
        SELECT
            B.Id,
            ROW_NUMBER() OVER
            (
                PARTITION BY B.EmpleadoId, B.Fecha, B.Monto, B.Concepto, B.TipoAplicacion, B.TipoNomina
                ORDER BY B.Id DESC
            ) AS Fila
        FROM RH.Bonificaciones B
        WHERE B.TipoNomina = 'COMISION'
          AND ISNULL(B.TipoBonificacion, 'UNICA') = 'UNICA'
          AND B.Fecha BETWEEN @FechaInicio AND @FechaFin
          AND ISNULL(B.Activa, 1) = 1
          AND UPPER(LTRIM(RTRIM(ISNULL(B.Concepto, '')))) = N'VIATICO EXTRA'
          AND UPPER(LTRIM(RTRIM(ISNULL(B.TipoAplicacion, '')))) = N'BONO'
    )
    DELETE B
    FROM RH.Bonificaciones B
    INNER JOIN ViaticosDuplicados D
        ON D.Id = B.Id
    WHERE D.Fila > 1;

    UPDATE B
    SET
        B.Monto = ISNULL(E.ViaticoExtra, 0),
        B.Habitual = 0,
        B.AfectaINSS = 0,
        B.AfectaIR = 0,
        B.Aprobado = 1,
        B.AfectaPrestaciones = 1,
        B.Observacion = CONCAT(N'AUTO_VIATICO_EXTRA_COMISION:', E.Id),
        B.FechaInicio = NULL,
        B.FechaFin = NULL,
        B.Activa = 1
    FROM RH.Bonificaciones B
    INNER JOIN RH.Empleados E
        ON E.Id = B.EmpleadoId
    WHERE B.TipoNomina = 'COMISION'
      AND ISNULL(B.TipoBonificacion, 'UNICA') = 'UNICA'
      AND B.Fecha = @FechaInicio
      AND UPPER(LTRIM(RTRIM(ISNULL(B.Concepto, '')))) = N'VIATICO EXTRA'
      AND UPPER(LTRIM(RTRIM(ISNULL(B.TipoAplicacion, '')))) = N'BONO'
      AND E.EstadoId = 2
      AND ISNULL(E.ViaticoExtra, 0) > 0;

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
      AND ISNULL(E.ViaticoExtra, 0) > 0
      AND NOT EXISTS
      (
          SELECT 1
          FROM RH.Bonificaciones B
          WHERE B.EmpleadoId = E.Id
            AND B.TipoNomina = 'COMISION'
            AND ISNULL(B.TipoBonificacion, 'UNICA') = 'UNICA'
            AND B.Fecha = @FechaInicio
            AND ISNULL(B.Activa, 1) = 1
            AND UPPER(LTRIM(RTRIM(ISNULL(B.Concepto, '')))) = N'VIATICO EXTRA'
            AND UPPER(LTRIM(RTRIM(ISNULL(B.TipoAplicacion, '')))) = N'BONO'
      );
END
GO
