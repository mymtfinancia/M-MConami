/* ============================================================
   RH_V2 - LIQUIDACION: SALDO DE CREDITOS POR CEDULA
   ------------------------------------------------------------
   Ajuste:
   - La liquidacion debe buscar creditos activos del colaborador
     por cedula y sumar el saldo actual.
   - En Credito.Cartera los estados reales son:
       1 = Al dia
       2 = En mora
       3 = Cancelado
       4 = Vencido
       5 = Saneado
   - Por eso no se debe filtrar solo IdEstado = 4.
   - Se suma Saldo > 0 excluyendo cancelados y saneados.

   Aplicar este bloque dentro de RH.sp_CalcularLiquidacionEmpleado
   reemplazando la asignacion anterior de @SaldoPrestamos.
   ============================================================ */

CREATE OR ALTER FUNCTION RH.fn_SaldoCreditosActivosPorCedula
(
    @Cedula NVARCHAR(50)
)
RETURNS DECIMAL(18,2)
AS
BEGIN
    DECLARE @Saldo DECIMAL(18,2) = 0;

    IF OBJECT_ID('Credito.Cartera', 'U') IS NOT NULL
       AND ISNULL(@Cedula, '') <> ''
    BEGIN
        SELECT
            @Saldo = ISNULL(SUM(ISNULL(C.Saldo, 0)), 0)
        FROM Credito.Cartera C
        WHERE REPLACE(REPLACE(ISNULL(C.Cedula, ''), '-', ''), ' ', '')
            = REPLACE(REPLACE(ISNULL(@Cedula, ''), '-', ''), ' ', '')
          AND ISNULL(C.Saldo, 0) > 0
          AND ISNULL(C.IdEstado, 0) NOT IN (3, 5)
          AND UPPER(ISNULL(C.Estado, '')) NOT IN ('CANCELADO', 'CANCELADA', 'SANEADO', 'SANEADA');
    END

    RETURN ISNULL(@Saldo, 0);
END
GO

/*
    SET @SaldoPrestamos = 0;

    IF OBJECT_ID('Credito.Cartera', 'U') IS NOT NULL
       AND ISNULL(@CedulaEmpleado, '') <> ''
    BEGIN
        DECLARE @SaldoCreditoColumn SYSNAME;
        DECLARE @SqlSaldoPrestamos NVARCHAR(MAX);

        SET @SaldoCreditoColumn =
            CASE
                WHEN COL_LENGTH('Credito.Cartera', 'Saldo') IS NOT NULL THEN 'Saldo'
                WHEN COL_LENGTH('Credito.Cartera', 'SaldoActual') IS NOT NULL THEN 'SaldoActual'
                ELSE NULL
            END;

        IF @SaldoCreditoColumn IS NOT NULL
        BEGIN
            SET @SqlSaldoPrestamos = N'
                SELECT
                    @SaldoPrestamosOut = ISNULL(SUM(CAST(ISNULL(C.' + QUOTENAME(@SaldoCreditoColumn) + N', 0) AS DECIMAL(18,2))), 0)
                FROM Credito.Cartera C
                WHERE REPLACE(REPLACE(ISNULL(C.Cedula, ''''), ''-'', ''''), '' '', '''')
                    = REPLACE(REPLACE(ISNULL(@CedulaEmpleadoIn, ''''), ''-'', ''''), '' '', '''')
                  AND ISNULL(C.' + QUOTENAME(@SaldoCreditoColumn) + N', 0) > 0';

            IF COL_LENGTH('Credito.Cartera', 'IdEstado') IS NOT NULL
                SET @SqlSaldoPrestamos = @SqlSaldoPrestamos + N'
                  AND ISNULL(C.IdEstado, 0) NOT IN (3, 5)';

            IF COL_LENGTH('Credito.Cartera', 'Estado') IS NOT NULL
                SET @SqlSaldoPrestamos = @SqlSaldoPrestamos + N'
                  AND UPPER(ISNULL(C.Estado, '''')) NOT IN (''CANCELADO'', ''CANCELADA'', ''SANEADO'', ''SANEADA'')';

            EXEC sp_executesql
                @SqlSaldoPrestamos,
                N'@CedulaEmpleadoIn NVARCHAR(50), @SaldoPrestamosOut DECIMAL(18,2) OUTPUT',
                @CedulaEmpleadoIn = @CedulaEmpleado,
                @SaldoPrestamosOut = @SaldoPrestamos OUTPUT;
        END
    END
*/

/* Consulta rapida de prueba por cedula:

DECLARE @Cedula NVARCHAR(50) = '001-000000-0000X';

SELECT
    C.IdCredito,
    C.CodigoCredito,
    C.Cedula,
    C.Saldo,
    C.IdEstado,
    C.Estado
FROM Credito.Cartera C
WHERE REPLACE(REPLACE(ISNULL(C.Cedula, ''), '-', ''), ' ', '')
    = REPLACE(REPLACE(ISNULL(@Cedula, ''), '-', ''), ' ', '')
  AND ISNULL(C.Saldo, 0) > 0
  AND ISNULL(C.IdEstado, 0) NOT IN (3, 5);

*/
