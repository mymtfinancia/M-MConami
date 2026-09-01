/* ============================================================
   RH_V2 - VACACIONES
   Ajusta RH.VacacionMovimiento.Dias a 4 decimales para que
   la acumulacion diaria cierre correctamente en 2.5 dias al mes.
   ============================================================ */

IF EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = 'IX_VacacionMovimiento_Empleado_Fecha'
      AND object_id = OBJECT_ID('RH.VacacionMovimiento')
)
BEGIN
    DROP INDEX IX_VacacionMovimiento_Empleado_Fecha
        ON RH.VacacionMovimiento;
END
GO

IF COL_LENGTH('RH.VacacionMovimiento', 'Dias') IS NOT NULL
BEGIN
    ALTER TABLE RH.VacacionMovimiento
        ALTER COLUMN Dias DECIMAL(10,4) NOT NULL;
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = 'IX_VacacionMovimiento_Empleado_Fecha'
      AND object_id = OBJECT_ID('RH.VacacionMovimiento')
)
BEGIN
    CREATE INDEX IX_VacacionMovimiento_Empleado_Fecha
        ON RH.VacacionMovimiento(EmpleadoId, FechaMovimiento)
        INCLUDE (TipoMovimiento, Dias, VacacionEmpleadoId);
END
GO
