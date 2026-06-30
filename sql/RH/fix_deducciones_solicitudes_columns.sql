/* ============================================================
   FIX RH.Deducciones - columnas para solicitudes / revision
   Ejecutar si aparece:
   Invalid column name 'CreadoEn', 'CreadoPorId',
   'EstadoProcesoId', 'ObservacionRevision',
   'RevisadoEn', 'RevisadoPorId'
   ============================================================ */

IF COL_LENGTH('RH.Deducciones', 'EstadoProcesoId') IS NULL
BEGIN
    ALTER TABLE RH.Deducciones ADD EstadoProcesoId INT NULL;
END
GO

IF COL_LENGTH('RH.Deducciones', 'CreadoPorId') IS NULL
BEGIN
    ALTER TABLE RH.Deducciones ADD CreadoPorId UNIQUEIDENTIFIER NULL;
END
GO

IF COL_LENGTH('RH.Deducciones', 'CreadoEn') IS NULL
BEGIN
    ALTER TABLE RH.Deducciones ADD CreadoEn DATETIME2(0) NULL;
END
GO

IF COL_LENGTH('RH.Deducciones', 'RevisadoPorId') IS NULL
BEGIN
    ALTER TABLE RH.Deducciones ADD RevisadoPorId UNIQUEIDENTIFIER NULL;
END
GO

IF COL_LENGTH('RH.Deducciones', 'RevisadoEn') IS NULL
BEGIN
    ALTER TABLE RH.Deducciones ADD RevisadoEn DATETIME2(0) NULL;
END
GO

IF COL_LENGTH('RH.Deducciones', 'ObservacionRevision') IS NULL
BEGIN
    ALTER TABLE RH.Deducciones ADD ObservacionRevision NVARCHAR(500) NULL;
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints DC
    INNER JOIN sys.columns C
        ON C.default_object_id = DC.object_id
    INNER JOIN sys.tables T
        ON T.object_id = C.object_id
    INNER JOIN sys.schemas S
        ON S.schema_id = T.schema_id
    WHERE S.name = 'RH'
      AND T.name = 'Deducciones'
      AND C.name = 'CreadoEn'
)
BEGIN
    ALTER TABLE RH.Deducciones
        ADD CONSTRAINT DF_Deducciones_CreadoEn
            DEFAULT (SYSDATETIME()) FOR CreadoEn;
END
GO

UPDATE RH.Deducciones
SET CreadoEn = ISNULL(CreadoEn, SYSDATETIME())
WHERE CreadoEn IS NULL;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.foreign_keys FK
    INNER JOIN sys.tables T
        ON T.object_id = FK.parent_object_id
    INNER JOIN sys.schemas S
        ON S.schema_id = T.schema_id
    WHERE FK.name = 'FK_Deducciones_EstadoProcesoRH'
      AND S.name = 'RH'
      AND T.name = 'Deducciones'
)
AND OBJECT_ID('RH.EstadoProcesoRH', 'U') IS NOT NULL
BEGIN
    ALTER TABLE RH.Deducciones WITH CHECK
        ADD CONSTRAINT FK_Deducciones_EstadoProcesoRH
            FOREIGN KEY(EstadoProcesoId) REFERENCES RH.EstadoProcesoRH(Id);
END
GO
