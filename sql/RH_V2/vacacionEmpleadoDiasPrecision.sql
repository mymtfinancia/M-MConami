/* ============================================================
   RH_V2 - VACACIONES
   Ajusta los acumulados de RH.VacacionEmpleado a 4 decimales
   para conservar la precision de los movimientos diarios.
   ============================================================ */

IF COL_LENGTH('RH.VacacionEmpleado', 'SaldoDias') IS NOT NULL
BEGIN
    ALTER TABLE RH.VacacionEmpleado
        DROP COLUMN SaldoDias;
END
GO

IF COL_LENGTH('RH.VacacionEmpleado', 'DiasGanados') IS NOT NULL
BEGIN
    ALTER TABLE RH.VacacionEmpleado
        ALTER COLUMN DiasGanados DECIMAL(10,4) NOT NULL;
END
GO

IF COL_LENGTH('RH.VacacionEmpleado', 'DiasTomados') IS NOT NULL
BEGIN
    ALTER TABLE RH.VacacionEmpleado
        ALTER COLUMN DiasTomados DECIMAL(10,4) NOT NULL;
END
GO

IF COL_LENGTH('RH.VacacionEmpleado', 'DiasPagados') IS NOT NULL
BEGIN
    ALTER TABLE RH.VacacionEmpleado
        ALTER COLUMN DiasPagados DECIMAL(10,4) NOT NULL;
END
GO

IF COL_LENGTH('RH.VacacionEmpleado', 'DiasLiquidados') IS NOT NULL
BEGIN
    ALTER TABLE RH.VacacionEmpleado
        ALTER COLUMN DiasLiquidados DECIMAL(10,4) NOT NULL;
END
GO

IF COL_LENGTH('RH.VacacionEmpleado', 'SaldoDias') IS NULL
BEGIN
    ALTER TABLE RH.VacacionEmpleado
        ADD SaldoDias AS
            CAST((DiasGanados - DiasTomados - DiasPagados - DiasLiquidados) AS DECIMAL(13,4));
END
GO
