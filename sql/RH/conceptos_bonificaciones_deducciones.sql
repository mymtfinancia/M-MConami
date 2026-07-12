/* ============================================================
   CATALOGO DE CONCEPTOS PARA BONIFICACIONES Y DEDUCCIONES
   Se usa para evitar conceptos libres en pantalla sin romper los
   SPs actuales, que siguen recibiendo el texto del concepto.
   ============================================================ */

IF OBJECT_ID('RH.ConceptosMovimientoRH', 'U') IS NULL
BEGIN
    CREATE TABLE RH.ConceptosMovimientoRH
    (
        Id INT IDENTITY(1,1) NOT NULL,
        TipoMovimiento VARCHAR(20) NOT NULL,
        Codigo VARCHAR(50) NOT NULL,
        Nombre NVARCHAR(150) NOT NULL,
        Descripcion NVARCHAR(300) NULL,
        Orden INT NOT NULL,
        Activo BIT NOT NULL,
        CreadoEn DATETIME2(0) NOT NULL,
        CONSTRAINT PK_ConceptosMovimientoRH PRIMARY KEY CLUSTERED (Id ASC),
        CONSTRAINT UQ_ConceptosMovimientoRH_Tipo_Codigo UNIQUE (TipoMovimiento, Codigo),
        CONSTRAINT CK_ConceptosMovimientoRH_Tipo CHECK (TipoMovimiento IN ('BONIFICACION','DEDUCCION'))
    );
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
      AND t.name = 'ConceptosMovimientoRH'
      AND c.name = 'Orden'
)
BEGIN
    ALTER TABLE RH.ConceptosMovimientoRH
        ADD CONSTRAINT DF_ConceptosMovimientoRH_Orden DEFAULT ((0)) FOR Orden;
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
      AND t.name = 'ConceptosMovimientoRH'
      AND c.name = 'Activo'
)
BEGIN
    ALTER TABLE RH.ConceptosMovimientoRH
        ADD CONSTRAINT DF_ConceptosMovimientoRH_Activo DEFAULT ((1)) FOR Activo;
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
      AND t.name = 'ConceptosMovimientoRH'
      AND c.name = 'CreadoEn'
)
BEGIN
    ALTER TABLE RH.ConceptosMovimientoRH
        ADD CONSTRAINT DF_ConceptosMovimientoRH_CreadoEn DEFAULT (sysdatetime()) FOR CreadoEn;
END
GO

MERGE RH.ConceptosMovimientoRH AS T
USING
(
    SELECT 'BONIFICACION' AS TipoMovimiento, 'BONO' AS Codigo, N'Bono' AS Nombre, 1 AS Orden
    UNION ALL SELECT 'BONIFICACION', 'COMISION', N'Comision', 2
    UNION ALL SELECT 'DEDUCCION', 'ADELANTO', N'Adelanto salarial', 1
    UNION ALL SELECT 'DEDUCCION', 'DEDUCCION_INTERNA', N'Deduccion interna', 2
    UNION ALL SELECT 'DEDUCCION', 'EMBARGO', N'Embargo', 3
    UNION ALL SELECT 'DEDUCCION', 'PRESTAMO', N'Pago de prestamo', 4
    UNION ALL SELECT 'DEDUCCION', 'OTROS', N'Otros', 99
) AS S
ON T.TipoMovimiento = S.TipoMovimiento
AND T.Codigo = S.Codigo
WHEN MATCHED THEN
    UPDATE SET
        T.Nombre = S.Nombre,
        T.Orden = S.Orden,
        T.Activo = 1
WHEN NOT MATCHED BY TARGET THEN
    INSERT (TipoMovimiento, Codigo, Nombre, Orden, Activo)
    VALUES (S.TipoMovimiento, S.Codigo, S.Nombre, S.Orden, 1);
GO

UPDATE RH.ConceptosMovimientoRH
SET Activo = 0
WHERE TipoMovimiento = 'DEDUCCION'
  AND Codigo = 'CREDITO_EMPLEADO';
GO

UPDATE RH.ConceptosMovimientoRH
SET Activo = 0
WHERE TipoMovimiento = 'BONIFICACION'
  AND Codigo = 'DEPRECIACION';
GO
