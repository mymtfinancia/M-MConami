SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF COL_LENGTH(N'Cliente.DatosGeneralesCliente', N'SegundoNombre') IS NULL
    ALTER TABLE Cliente.DatosGeneralesCliente ADD SegundoNombre varchar(100) NULL;

IF COL_LENGTH(N'Cliente.DatosGeneralesCliente', N'SegundoApellido') IS NULL
    ALTER TABLE Cliente.DatosGeneralesCliente ADD SegundoApellido varchar(100) NULL;

IF COL_LENGTH(N'Cliente.DatosGeneralesCliente', N'Edad') IS NULL
    ALTER TABLE Cliente.DatosGeneralesCliente ADD Edad int NULL;
GO

-- Las columnas de lectura conservan el ancho de los nombres en cartera y en los listados.
IF COL_LENGTH(N'Cliente.DatosGeneralesCliente', N'NombresCompletos') IS NULL
    ALTER TABLE Cliente.DatosGeneralesCliente ADD NombresCompletos AS
        CONVERT(varchar(100), Nombres + ISNULL(' ' + NULLIF(TRIM(SegundoNombre), ''), ''));

IF COL_LENGTH(N'Cliente.DatosGeneralesCliente', N'ApellidosCompletos') IS NULL
    ALTER TABLE Cliente.DatosGeneralesCliente ADD ApellidosCompletos AS
        CONVERT(varchar(100), Apellidos + ISNULL(' ' + NULLIF(TRIM(SegundoApellido), ''), ''));

IF OBJECT_ID(N'Cliente.CK_DatosGeneralesCliente_LongitudNombreCompleto', N'C') IS NULL
    ALTER TABLE Cliente.DatosGeneralesCliente WITH CHECK ADD
        CONSTRAINT CK_DatosGeneralesCliente_LongitudNombreCompleto CHECK
        (
            DATALENGTH(Nombres + ISNULL(' ' + NULLIF(TRIM(SegundoNombre), ''), '')) <= 100
            AND DATALENGTH(Apellidos + ISNULL(' ' + NULLIF(TRIM(SegundoApellido), ''), '')) <= 100
        );
GO
