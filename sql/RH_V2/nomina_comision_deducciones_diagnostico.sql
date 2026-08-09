/* ============================================================
   RH_V2 - DIAGNOSTICO DEDUCCIONES EN NOMINA DE COMISION
   Objetivo:
   - Validar que la deduccion manual exista en el periodo correcto.
   - Validar que este dirigida a COMISION y BONO/VIATICO.
   - Validar que RH.NominaEmpleados reciba TotalDeduccionesBono.

   IMPORTANTE:
   La correccion del SP esta en:
   - sql/RH/nominasps.sql
   - sql/RH/prestamoDeduccionessp.sql
   Ejecutar esos ALTER antes de recalcular la nomina.
   ============================================================ */

DECLARE @NominaPeriodoId INT = NULL; -- colocar periodo de comision
DECLARE @EmpleadoId INT = NULL;      -- colocar empleado

SELECT
    NP.Id AS NominaPeriodoId,
    NP.TipoNomina,
    NP.FechaInicio,
    NP.FechaFin,
    D.Id AS DeduccionId,
    D.Fecha,
    D.FechaInicio AS DeduccionFechaInicio,
    D.FechaFin AS DeduccionFechaFin,
    D.TipoDeduccion,
    D.TipoAplicacion,
    D.TipoNomina AS DeduccionTipoNomina,
    D.Monto,
    D.MontoAplicadoBase,
    D.MontoAplicadoBono,
    D.Activa,
    D.Aprobado
FROM RH.NominaPeriodos NP
INNER JOIN RH.Deducciones D
    ON D.EmpleadoId = @EmpleadoId
WHERE NP.Id = @NominaPeriodoId
  AND D.EmpleadoId = @EmpleadoId
  AND D.Aprobado = 1
  AND D.Activa = 1
ORDER BY D.Fecha DESC, D.Id DESC;

SELECT
    NE.Id AS NominaEmpleadoId,
    NE.NominaPeriodoId,
    NE.EmpleadoId,
    NE.TotalIngresosBase,
    NE.TotalIngresosBono,
    NE.TotalIngresos,
    NE.TotalDeduccionesBase,
    NE.TotalDeduccionesBono,
    NE.TotalDeducciones,
    NE.NetoBase,
    NE.NetoBono,
    NE.NetoPagar
FROM RH.NominaEmpleados NE
WHERE NE.NominaPeriodoId = @NominaPeriodoId
  AND NE.EmpleadoId = @EmpleadoId;

/* Resultado esperado para viatico extra en nomina de comision:
   - RH.Deducciones.TipoNomina = COMISION
   - RH.Deducciones.TipoAplicacion = BONO
   - RH.NominaEmpleados.TotalDeduccionesBono > 0
   - RH.NominaEmpleados.NetoBono = TotalIngresosBono - TotalDeduccionesBono
*/
