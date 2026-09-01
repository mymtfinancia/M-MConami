/* ============================================================
   RH_V2 - Prestaciones sincronizadas con 3 tipos de nomina
   ------------------------------------------------------------
   Aplica para los calculos de:
   - Aguinaldo
   - Adelanto de aguinaldo
   - Liquidacion

   Tipos incluidos en la base prestacional:
   - EMPLEADO
   - COMISION
   - PERIODO_PRUEBA

   Nota:
   Si una deduccion tiene PrestacionesLey = 1, se resta del mes
   correspondiente porque ese ingreso no debe inflar prestaciones.
   ============================================================ */

/* Cambios a aplicar en los SPs base:

1. RH.sp_CalcularAguinaldoEmpleado
   Cambiar los filtros:
   ISNULL(NP.TipoNomina, 'EMPLEADO') IN ('EMPLEADO','COMISION')
   ISNULL(D.TipoNomina, 'EMPLEADO') IN ('EMPLEADO','COMISION')

   Por:
   ISNULL(NP.TipoNomina, 'EMPLEADO') IN ('EMPLEADO','COMISION','PERIODO_PRUEBA')
   ISNULL(D.TipoNomina, 'EMPLEADO') IN ('EMPLEADO','COMISION','PERIODO_PRUEBA')

2. RH.sp_CalcularAdelantoAguinaldoEmpleado
   Aplicar el mismo cambio en MesesNomina, MesesNominaJson
   y DeduccionesPrestaciones.

3. RH.sp_CalcularLiquidacionEmpleado
   Aplicar el mismo cambio en MesesNomina y DeduccionesPrestaciones.
*/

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
