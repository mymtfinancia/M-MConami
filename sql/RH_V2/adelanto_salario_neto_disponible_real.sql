/* ============================================================
   RH_V2 - ADELANTO DE SALARIO: NETO DISPONIBLE REAL
   ------------------------------------------------------------
   Regla aplicada:
   - El monto maximo solicitables es el 25% del neto disponible
     proyectado.
   - El neto disponible debe restar:
       * INSS
       * IR si aplica
       * deducciones activas/aprobadas del periodo
       * adelantos de salario ya aprobados
       * prestamos/creditos personales vigentes por cedula usando
         la cuota por defecto de Credito.Cartera.MontoCuota
   - Al aprobar se recalcula nuevamente para evitar aprobar una
     solicitud si entre creacion y aprobacion entraron nuevas
     deducciones.

   Archivos base actualizados:
   - sql/RH/adelantoSalario.sql
   - taurus_cm/DataAccess/RecursosHumanos/AdelantoSalarioDataAccess.cs
   - taurus_cm/Areas/RecursosHumanos/Views/AdelantoSalario/Index.cshtml
   ============================================================ */

/* Consulta de prueba para validar la proyeccion:

EXEC RH.SP_ProyectarAdelantoSalario
    @FechaProceso = '2026-07-14',
    @SucursalTrabajoId = NULL,
    @EmpleadoId = NULL;

*/
