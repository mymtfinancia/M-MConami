/* ============================================================
   RH_V2 - Empleados: periodo de prueba y viatico extra
   ============================================================ */

IF COL_LENGTH('RH.Empleados', 'PeriodoPrueba') IS NULL
BEGIN
    ALTER TABLE RH.Empleados
        ADD PeriodoPrueba BIT NOT NULL
            CONSTRAINT DF_Empleados_PeriodoPrueba DEFAULT ((0));
END
GO

IF COL_LENGTH('RH.Empleados', 'ViaticoExtra') IS NULL
BEGIN
    ALTER TABLE RH.Empleados
        ADD ViaticoExtra DECIMAL(12,2) NOT NULL
            CONSTRAINT DF_Empleados_ViaticoExtra DEFAULT ((0));
END
GO
