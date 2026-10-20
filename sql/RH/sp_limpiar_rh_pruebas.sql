CREATE OR ALTER PROCEDURE [RH].[sp_LimpiarDatosRHPruebas]
(
    @Confirmar BIT = 0,
    @ReiniciarIdentidades BIT = 0
)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF ISNULL(@Confirmar, 0) <> 1
    BEGIN
        THROW 52990, 'Operacion cancelada. Ejecuta con @Confirmar = 1 para limpiar datos operativos de RH.', 1;
    END;

    BEGIN TRY
        BEGIN TRAN;

        /* =========================================================
           NOMINA / COLILLAS / MOVIMIENTOS FISCALES
           ========================================================= */
        IF OBJECT_ID('RH.ColillaWhatsappQueue', 'U') IS NOT NULL
            DELETE FROM RH.ColillaWhatsappQueue;

        IF OBJECT_ID('RH.IR_Movimientos', 'U') IS NOT NULL
            DELETE FROM RH.IR_Movimientos;

        IF OBJECT_ID('RH.INSS_Movimientos', 'U') IS NOT NULL
            DELETE FROM RH.INSS_Movimientos;

        IF OBJECT_ID('RH.NominaDetalle', 'U') IS NOT NULL
            DELETE FROM RH.NominaDetalle;

        IF OBJECT_ID('RH.PrestamosDetalle', 'U') IS NOT NULL
            UPDATE RH.PrestamosDetalle
            SET NominaEmpleadoId = NULL;

        IF OBJECT_ID('RH.NominaEmpleados', 'U') IS NOT NULL
            DELETE FROM RH.NominaEmpleados;

        IF OBJECT_ID('RH.NominaPeriodos', 'U') IS NOT NULL
            DELETE FROM RH.NominaPeriodos;

        /* =========================================================
           INGRESOS / DEDUCCIONES / PRESTAMOS
           ========================================================= */
        IF OBJECT_ID('RH.Bonificaciones', 'U') IS NOT NULL
            DELETE FROM RH.Bonificaciones;

        IF OBJECT_ID('RH.Deducciones', 'U') IS NOT NULL
            DELETE FROM RH.Deducciones;

        IF OBJECT_ID('RH.PrestamosDetalle', 'U') IS NOT NULL
            DELETE FROM RH.PrestamosDetalle;

        IF OBJECT_ID('RH.PrestamosEmpleados', 'U') IS NOT NULL
            DELETE FROM RH.PrestamosEmpleados;

        IF OBJECT_ID('RH.HorasExtras', 'U') IS NOT NULL
            DELETE FROM RH.HorasExtras;

        /* =========================================================
           AGUINALDO / LIQUIDACION
           ========================================================= */
        IF OBJECT_ID('RH.AguinaldoDetalle', 'U') IS NOT NULL
            DELETE FROM RH.AguinaldoDetalle;

        IF OBJECT_ID('RH.AdelantoAguinaldoSolicitudes', 'U') IS NOT NULL
            DELETE FROM RH.AdelantoAguinaldoSolicitudes;

        IF OBJECT_ID('RH.Aguinaldos', 'U') IS NOT NULL
            DELETE FROM RH.Aguinaldos;

        IF OBJECT_ID('RH.LiquidacionDetalle', 'U') IS NOT NULL
            DELETE FROM RH.LiquidacionDetalle;

        IF OBJECT_ID('RH.Liquidaciones', 'U') IS NOT NULL
            DELETE FROM RH.Liquidaciones;

        /* =========================================================
           VACACIONES
           ========================================================= */
        IF OBJECT_ID('RH.VacacionProcesoDiarioBitacora', 'U') IS NOT NULL
            DELETE FROM RH.VacacionProcesoDiarioBitacora;

        IF OBJECT_ID('RH.VacacionMovimiento', 'U') IS NOT NULL
            DELETE FROM RH.VacacionMovimiento;

        IF OBJECT_ID('RH.VacacionCierreMensual', 'U') IS NOT NULL
            DELETE FROM RH.VacacionCierreMensual;

        IF OBJECT_ID('RH.SolicitudVacacionAjusteBitacora', 'U') IS NOT NULL
            DELETE FROM RH.SolicitudVacacionAjusteBitacora;

        IF OBJECT_ID('RH.SolicitudVacacionDetalle', 'U') IS NOT NULL
            DELETE FROM RH.SolicitudVacacionDetalle;

        IF OBJECT_ID('RH.SolicitudVacacion', 'U') IS NOT NULL
            DELETE FROM RH.SolicitudVacacion;

        IF OBJECT_ID('RH.VacacionEmpleado', 'U') IS NOT NULL
            DELETE FROM RH.VacacionEmpleado;

        /* =========================================================
           RESTAURAR EMPLEADOS A ACTIVO SI ESTABAN INACTIVOS POR PRUEBAS
           No se borran empleados ni catalogos.
           ========================================================= */
        IF OBJECT_ID('RH.Empleados', 'U') IS NOT NULL
            UPDATE RH.Empleados
            SET EstadoId = 2
            WHERE EstadoId = 3;

        IF ISNULL(@ReiniciarIdentidades, 0) = 1
        BEGIN
            IF OBJECT_ID('RH.ColillaWhatsappQueue', 'U') IS NOT NULL DBCC CHECKIDENT ('RH.ColillaWhatsappQueue', RESEED, 0) WITH NO_INFOMSGS;
            IF OBJECT_ID('RH.IR_Movimientos', 'U') IS NOT NULL DBCC CHECKIDENT ('RH.IR_Movimientos', RESEED, 0) WITH NO_INFOMSGS;
            IF OBJECT_ID('RH.INSS_Movimientos', 'U') IS NOT NULL DBCC CHECKIDENT ('RH.INSS_Movimientos', RESEED, 0) WITH NO_INFOMSGS;
            IF OBJECT_ID('RH.NominaDetalle', 'U') IS NOT NULL DBCC CHECKIDENT ('RH.NominaDetalle', RESEED, 0) WITH NO_INFOMSGS;
            IF OBJECT_ID('RH.NominaEmpleados', 'U') IS NOT NULL DBCC CHECKIDENT ('RH.NominaEmpleados', RESEED, 0) WITH NO_INFOMSGS;
            IF OBJECT_ID('RH.NominaPeriodos', 'U') IS NOT NULL DBCC CHECKIDENT ('RH.NominaPeriodos', RESEED, 0) WITH NO_INFOMSGS;
            IF OBJECT_ID('RH.Bonificaciones', 'U') IS NOT NULL DBCC CHECKIDENT ('RH.Bonificaciones', RESEED, 0) WITH NO_INFOMSGS;
            IF OBJECT_ID('RH.Deducciones', 'U') IS NOT NULL DBCC CHECKIDENT ('RH.Deducciones', RESEED, 0) WITH NO_INFOMSGS;
            IF OBJECT_ID('RH.PrestamosDetalle', 'U') IS NOT NULL DBCC CHECKIDENT ('RH.PrestamosDetalle', RESEED, 0) WITH NO_INFOMSGS;
            IF OBJECT_ID('RH.PrestamosEmpleados', 'U') IS NOT NULL DBCC CHECKIDENT ('RH.PrestamosEmpleados', RESEED, 0) WITH NO_INFOMSGS;
            IF OBJECT_ID('RH.HorasExtras', 'U') IS NOT NULL DBCC CHECKIDENT ('RH.HorasExtras', RESEED, 0) WITH NO_INFOMSGS;
            IF OBJECT_ID('RH.AguinaldoDetalle', 'U') IS NOT NULL DBCC CHECKIDENT ('RH.AguinaldoDetalle', RESEED, 0) WITH NO_INFOMSGS;
            IF OBJECT_ID('RH.AdelantoAguinaldoSolicitudes', 'U') IS NOT NULL DBCC CHECKIDENT ('RH.AdelantoAguinaldoSolicitudes', RESEED, 0) WITH NO_INFOMSGS;
            IF OBJECT_ID('RH.Aguinaldos', 'U') IS NOT NULL DBCC CHECKIDENT ('RH.Aguinaldos', RESEED, 0) WITH NO_INFOMSGS;
            IF OBJECT_ID('RH.LiquidacionDetalle', 'U') IS NOT NULL DBCC CHECKIDENT ('RH.LiquidacionDetalle', RESEED, 0) WITH NO_INFOMSGS;
            IF OBJECT_ID('RH.Liquidaciones', 'U') IS NOT NULL DBCC CHECKIDENT ('RH.Liquidaciones', RESEED, 0) WITH NO_INFOMSGS;
            IF OBJECT_ID('RH.VacacionProcesoDiarioBitacora', 'U') IS NOT NULL DBCC CHECKIDENT ('RH.VacacionProcesoDiarioBitacora', RESEED, 0) WITH NO_INFOMSGS;
            IF OBJECT_ID('RH.VacacionMovimiento', 'U') IS NOT NULL DBCC CHECKIDENT ('RH.VacacionMovimiento', RESEED, 0) WITH NO_INFOMSGS;
            IF OBJECT_ID('RH.VacacionCierreMensual', 'U') IS NOT NULL DBCC CHECKIDENT ('RH.VacacionCierreMensual', RESEED, 0) WITH NO_INFOMSGS;
            IF OBJECT_ID('RH.SolicitudVacacion', 'U') IS NOT NULL DBCC CHECKIDENT ('RH.SolicitudVacacion', RESEED, 0) WITH NO_INFOMSGS;
            IF OBJECT_ID('RH.VacacionEmpleado', 'U') IS NOT NULL DBCC CHECKIDENT ('RH.VacacionEmpleado', RESEED, 0) WITH NO_INFOMSGS;
        END;

        COMMIT;

        SELECT
            Mensaje = 'Datos operativos de RH limpiados correctamente. Catalogos, empleados y configuraciones base se conservaron.';
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK;

        THROW;
    END CATCH
END
GO

/*
Uso:

EXEC RH.sp_LimpiarDatosRHPruebas
    @Confirmar = 1,
    @ReiniciarIdentidades = 1;
*/
