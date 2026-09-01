/* ============================================================
   RH_V2 - BASE PRESTACIONAL CON DEDUCCIONES DE LEY
   ------------------------------------------------------------
   Regla:
   - Las deducciones RH.Deducciones.PrestacionesLey = 1 no son
     una deduccion comun para prestaciones.
   - Se restan de los ingresos del mes para calcular aguinaldo,
     adelanto de aguinaldo y liquidacion.
   - Ejemplo: comision mensual C$10,000 y deduccion de ley C$5,000
     => para prestaciones cuenta C$5,000.

   Nota operativa:
   - No se filtra por Activa, porque una deduccion unica aplicada
     puede quedar inactiva al cerrar nomina y aun asi debe contar
     historicamente.
   ============================================================ */

CREATE OR ALTER FUNCTION RH.fn_IngresosPrestacionesLeyMensual
(
    @EmpleadoId INT,
    @FechaInicio DATE,
    @FechaFin DATE
)
RETURNS TABLE
AS
RETURN
(
    WITH MesesNomina AS
    (
        SELECT
            DATEFROMPARTS(YEAR(NP.FechaFin), MONTH(NP.FechaFin), 1) AS MesReferencia,
            COUNT(*) AS CantidadNominas,
            SUM(ISNULL(NE.TotalIngresosBase, 0)) AS TotalIngresosBase,
            SUM(ISNULL(NE.TotalIngresosBono, 0)) AS TotalIngresosBono,
            SUM(ISNULL(NE.TotalIngresosBase, 0) + ISNULL(NE.TotalIngresosBono, 0)) AS TotalIngresos
        FROM RH.NominaEmpleados NE
        INNER JOIN RH.NominaPeriodos NP
            ON NP.Id = NE.NominaPeriodoId
        WHERE NE.EmpleadoId = @EmpleadoId
          AND NP.FechaFin BETWEEN @FechaInicio AND @FechaFin
          AND ISNULL(NP.TipoNomina, 'EMPLEADO') IN ('EMPLEADO','COMISION','PERIODO_PRUEBA')
        GROUP BY YEAR(NP.FechaFin), MONTH(NP.FechaFin)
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
            ) AS TotalDeduccionesPrestacionesLey
        FROM RH.Deducciones D
        WHERE D.EmpleadoId = @EmpleadoId
          AND ISNULL(D.Aprobado, 0) = 1
          AND ISNULL(D.PrestacionesLey, 0) = 1
          AND ISNULL(D.TipoNomina, 'EMPLEADO') IN ('EMPLEADO','COMISION','PERIODO_PRUEBA')
          AND ISNULL(D.Monto, 0) > 0
          AND ISNULL(D.Fecha, D.FechaInicio) BETWEEN @FechaInicio AND @FechaFin
        GROUP BY YEAR(ISNULL(D.Fecha, D.FechaInicio)), MONTH(ISNULL(D.Fecha, D.FechaInicio))
    )
    SELECT
        M.MesReferencia,
        M.CantidadNominas,
        M.TotalIngresosBase,
        M.TotalIngresosBono,
        M.TotalIngresos,
        ISNULL(DP.TotalDeduccionesPrestacionesLey, 0) AS TotalDeduccionesPrestacionesLey,
        CASE
            WHEN M.TotalIngresos - ISNULL(DP.TotalDeduccionesPrestacionesLey, 0) < 0 THEN 0
            ELSE M.TotalIngresos - ISNULL(DP.TotalDeduccionesPrestacionesLey, 0)
        END AS TotalIngresosPrestaciones
    FROM MesesNomina M
    LEFT JOIN DeduccionesPrestaciones DP
        ON DP.MesReferencia = M.MesReferencia
);
GO

/* ============================================================
   SPs que deben usar esta regla en esta version:
   - RH.sp_CalcularAguinaldoEmpleado
   - RH.sp_CalcularAdelantoAguinaldoEmpleado
   - RH.sp_CalcularLiquidacionEmpleado

   Los scripts base del repositorio ya fueron ajustados con esta
   misma regla para que los calculos no inflen prestaciones con
   ingresos que el colaborador realmente no recibio.
   ============================================================ */
