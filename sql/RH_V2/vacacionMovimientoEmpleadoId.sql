/* ============================================================
   RH_V2 - VACACIONES
   Agrega EmpleadoId directo a RH.VacacionMovimiento para reportes,
   vistas y consultas futuras sin depender del Id tecnico anual.
   ============================================================ */

IF COL_LENGTH('RH.VacacionMovimiento', 'EmpleadoId') IS NULL
BEGIN
    ALTER TABLE RH.VacacionMovimiento
        ADD EmpleadoId INT NULL;
END
GO

UPDATE VM
SET VM.EmpleadoId = VE.EmpleadoId
FROM RH.VacacionMovimiento VM
INNER JOIN RH.VacacionEmpleado VE
    ON VE.Id = VM.VacacionEmpleadoId
WHERE VM.EmpleadoId IS NULL;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.foreign_keys fk
    INNER JOIN sys.tables t ON t.object_id = fk.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE fk.name = 'FK_VacacionMovimiento_Empleado'
      AND s.name = 'RH'
      AND t.name = 'VacacionMovimiento'
)
BEGIN
    ALTER TABLE RH.VacacionMovimiento WITH CHECK
        ADD CONSTRAINT FK_VacacionMovimiento_Empleado
            FOREIGN KEY(EmpleadoId) REFERENCES RH.Empleados(Id);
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
