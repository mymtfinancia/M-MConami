/* ============================================================
   RH V2 - Adelanto de salario: doble validacion y caja
   Aprobacion RH primero, confirmacion caja despues.
   ============================================================ */

IF COL_LENGTH('RH.Deducciones', 'CajaConfirmada') IS NULL
BEGIN
    ALTER TABLE RH.Deducciones
        ADD CajaConfirmada BIT NOT NULL
            CONSTRAINT DF_Deducciones_CajaConfirmada DEFAULT ((0));
END
GO

IF COL_LENGTH('RH.Deducciones', 'CajaConfirmadaPorId') IS NULL
BEGIN
    ALTER TABLE RH.Deducciones
        ADD CajaConfirmadaPorId UNIQUEIDENTIFIER NULL;
END
GO

IF COL_LENGTH('RH.Deducciones', 'CajaConfirmadaEn') IS NULL
BEGIN
    ALTER TABLE RH.Deducciones
        ADD CajaConfirmadaEn DATETIME2(0) NULL;
END
GO

IF COL_LENGTH('RH.Deducciones', 'CajaId') IS NULL
BEGIN
    ALTER TABLE RH.Deducciones
        ADD CajaId INT NULL;
END
GO

IF COL_LENGTH('RH.Deducciones', 'CajaConfirmacionObservacion') IS NULL
BEGIN
    ALTER TABLE RH.Deducciones
        ADD CajaConfirmacionObservacion NVARCHAR(500) NULL;
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    INNER JOIN sys.tables t ON t.object_id = c.object_id
    INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = 'RH'
      AND t.name = 'Deducciones'
      AND c.name = 'CajaConfirmada'
)
BEGIN
    ALTER TABLE RH.Deducciones
        ADD CONSTRAINT DF_Deducciones_CajaConfirmada DEFAULT ((0)) FOR CajaConfirmada;
END
GO
