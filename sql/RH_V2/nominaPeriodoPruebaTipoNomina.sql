/* ============================================================
   RH_V2 - TipoNomina PERIODO_PRUEBA
   Permite crear periodos, deducciones y bonificaciones dirigidas
   a colaboradores en periodo de prueba sin duplicar el motor.
   ============================================================ */

IF EXISTS
(
    SELECT 1
    FROM sys.check_constraints ck
    INNER JOIN sys.tables t ON t.object_id = ck.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE ck.name = 'CK_NominaPeriodos_TipoNomina'
      AND s.name = 'RH'
      AND t.name = 'NominaPeriodos'
)
BEGIN
    ALTER TABLE RH.NominaPeriodos DROP CONSTRAINT CK_NominaPeriodos_TipoNomina;
END
GO

ALTER TABLE RH.NominaPeriodos WITH CHECK
    ADD CONSTRAINT CK_NominaPeriodos_TipoNomina
        CHECK (TipoNomina IN ('EMPLEADO','COMISION','PERIODO_PRUEBA'));
GO

IF EXISTS
(
    SELECT 1
    FROM sys.check_constraints ck
    INNER JOIN sys.tables t ON t.object_id = ck.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE ck.name = 'CK_Bonificaciones_TipoNomina'
      AND s.name = 'RH'
      AND t.name = 'Bonificaciones'
)
BEGIN
    ALTER TABLE RH.Bonificaciones DROP CONSTRAINT CK_Bonificaciones_TipoNomina;
END
GO

ALTER TABLE RH.Bonificaciones WITH CHECK
    ADD CONSTRAINT CK_Bonificaciones_TipoNomina
        CHECK (TipoNomina IN ('EMPLEADO','COMISION','PERIODO_PRUEBA'));
GO

IF EXISTS
(
    SELECT 1
    FROM sys.check_constraints ck
    INNER JOIN sys.tables t ON t.object_id = ck.parent_object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE ck.name = 'CK_Deducciones_TipoNomina'
      AND s.name = 'RH'
      AND t.name = 'Deducciones'
)
BEGIN
    ALTER TABLE RH.Deducciones DROP CONSTRAINT CK_Deducciones_TipoNomina;
END
GO

ALTER TABLE RH.Deducciones WITH CHECK
    ADD CONSTRAINT CK_Deducciones_TipoNomina
        CHECK (TipoNomina IN ('EMPLEADO','COMISION','PERIODO_PRUEBA'));
GO
