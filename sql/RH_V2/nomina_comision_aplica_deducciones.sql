/* ============================================================
   RH_V2 - Nomina de comision aplica deducciones manuales
   ------------------------------------------------------------
   Problema:
   - RH.SP_CalcularNominaEmpleado solo llamaba al motor de
     deducciones dentro del bloque EMPLEADO/PERIODO_PRUEBA.
   - Por eso una deduccion TipoNomina = COMISION no se aplicaba,
     aunque el colaborador tuviera ingresos por comision o viatico
     extra.

   Ajuste:
   - Mantener INSS, IR y creditos automaticos solo para
     EMPLEADO/PERIODO_PRUEBA.
   - Ejecutar RH.SP_AplicarDeduccionesNomina despues de ese bloque,
     para que tambien aplique a COMISION.
   - En RH.SP_AplicarDeduccionesNomina, limitar el bloque de
     prestamos por cuotas con:
       AND @TipoNomina IN ('EMPLEADO','PERIODO_PRUEBA')
     para evitar que prestamos internos se descuenten en comision.
   - En RH.SP_CerrarPeriodoNomina, inactivar deducciones unicas por
     TipoNomina sin excluir COMISION.

   SP afectado:
   - RH.SP_CalcularNominaEmpleado
   ============================================================ */

/*
Ubicar dentro de RH.SP_CalcularNominaEmpleado, despues de:

    IF @TipoNomina IN ('EMPLEADO','PERIODO_PRUEBA')
    BEGIN
        ...
    END

Agregar o mover ahi:
*/

EXEC RH.SP_AplicarDeduccionesNomina
    @NominaEmpleadoId = @NominaEmpleadoId,
    @EmpleadoId = @EmpleadoId,
    @FechaInicio = @FechaInicio,
    @FechaFin = @FechaFin,
    @TotalIngresosBase = @TotalIngresosBase,
    @TotalIngresosBono = @TotalIngresosBono,
    @DeduccionesBase = @DeduccionesBase OUTPUT,
    @DeduccionesBono = @DeduccionesBono OUTPUT,
    @TipoNomina = @TipoNomina;
