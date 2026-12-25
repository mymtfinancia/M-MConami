-- Aplicar antes de guardar-ficha-y-solicitud.sql actualizado.
-- NULL representa información no capturada y cero un importe declarado.
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'Credito.InformacionFinanciera', N'U') IS NULL
BEGIN
    CREATE TABLE Credito.InformacionFinanciera
    (
        IdSolicitudCredito int NOT NULL,
        EfectivoCaja decimal(18, 2) NULL,
        CuentasAhorro decimal(18, 2) NULL,
        CuentasCobrar decimal(18, 2) NULL,
        Inventarios decimal(18, 2) NULL,
        BienesMuebles decimal(18, 2) NULL,
        EquiposTrabajo decimal(18, 2) NULL,
        VehiculosMaquinaria decimal(18, 2) NULL,
        Terrenos decimal(18, 2) NULL,
        Edificios decimal(18, 2) NULL,
        Ganado decimal(18, 2) NULL,
        OtrosActivos decimal(18, 2) NULL,
        PrestamosBancos decimal(18, 2) NULL,
        PrestamosInstituciones decimal(18, 2) NULL,
        PrestamosFamiliares decimal(18, 2) NULL,
        AdeudosCasasComerciales decimal(18, 2) NULL,
        CuentasPagarProveedores decimal(18, 2) NULL,
        AnticiposClientes decimal(18, 2) NULL,
        PasivoLaboral decimal(18, 2) NULL,
        GastosAcumulados decimal(18, 2) NULL,
        OtrosPasivos decimal(18, 2) NULL,
        AportesConyuge decimal(18, 2) NULL,
        AportesFamiliares decimal(18, 2) NULL,
        RemesasFamiliares decimal(18, 2) NULL,
        PensionJubilacion decimal(18, 2) NULL,
        IngresosOtrosNegocios decimal(18, 2) NULL,
        SueldosSalarios decimal(18, 2) NULL,
        IngresosAlquiler decimal(18, 2) NULL,
        RemesasMesada decimal(18, 2) NULL,
        GastosFamiliares decimal(18, 2) NULL,
        ServiciosBasicos decimal(18, 2) NULL,
        CuotasPrestamosVigentes decimal(18, 2) NULL,
        PagoEmpleados decimal(18, 2) NULL,
        EgresosAlquiler decimal(18, 2) NULL,
        PagoImpuestos decimal(18, 2) NULL,
        PagoInssInatec decimal(18, 2) NULL,
        PagoInssInatecEmpleado decimal(18, 2) NULL,
        OtrosEgresos decimal(18, 2) NULL,
        DescripcionOtrosEgresos nvarchar(300) NULL,
        IdCreadoPor uniqueidentifier NOT NULL,
        CreadoEn datetime NOT NULL,
        IdModificadoPor uniqueidentifier NOT NULL,
        ModificadoEn datetime NOT NULL,
        CONSTRAINT PK_InformacionFinanciera PRIMARY KEY (IdSolicitudCredito),
        CONSTRAINT FK_InformacionFinanciera_SolicitudCredito FOREIGN KEY (IdSolicitudCredito)
            REFERENCES Credito.SolicitudCredito(Id) ON DELETE CASCADE,
        CONSTRAINT CK_InformacionFinanciera_Valores CHECK
        (
            EfectivoCaja >= 0
            AND CuentasAhorro >= 0
            AND CuentasCobrar >= 0
            AND Inventarios >= 0
            AND BienesMuebles >= 0
            AND EquiposTrabajo >= 0
            AND VehiculosMaquinaria >= 0
            AND Terrenos >= 0
            AND Edificios >= 0
            AND Ganado >= 0
            AND OtrosActivos >= 0
            AND PrestamosBancos >= 0
            AND PrestamosInstituciones >= 0
            AND PrestamosFamiliares >= 0
            AND AdeudosCasasComerciales >= 0
            AND CuentasPagarProveedores >= 0
            AND AnticiposClientes >= 0
            AND PasivoLaboral >= 0
            AND GastosAcumulados >= 0
            AND OtrosPasivos >= 0
            AND AportesConyuge >= 0
            AND AportesFamiliares >= 0
            AND RemesasFamiliares >= 0
            AND PensionJubilacion >= 0
            AND IngresosOtrosNegocios >= 0
            AND SueldosSalarios >= 0
            AND IngresosAlquiler >= 0
            AND RemesasMesada >= 0
            AND GastosFamiliares >= 0
            AND ServiciosBasicos >= 0
            AND CuotasPrestamosVigentes >= 0
            AND PagoEmpleados >= 0
            AND EgresosAlquiler >= 0
            AND PagoImpuestos >= 0
            AND PagoInssInatec >= 0
            AND PagoInssInatecEmpleado >= 0
            AND OtrosEgresos >= 0
            AND (OtrosEgresos IS NULL OR OtrosEgresos = 0 OR (DescripcionOtrosEgresos IS NOT NULL AND NULLIF(TRIM(DescripcionOtrosEgresos), N'') IS NOT NULL))
        )
    );
END;
GO

IF OBJECT_ID(N'Credito.EstacionalidadVentas', N'U') IS NULL
BEGIN
    CREATE TABLE Credito.EstacionalidadVentas
    (
        IdSolicitudCredito int NOT NULL,
        MontoNormal decimal(18, 2) NULL,
        MontoAlta decimal(18, 2) NULL,
        MontoBaja decimal(18, 2) NULL,
        Lunes tinyint NULL,
        Martes tinyint NULL,
        Miercoles tinyint NULL,
        Jueves tinyint NULL,
        Viernes tinyint NULL,
        Sabado tinyint NULL,
        Domingo tinyint NULL,
        CONSTRAINT PK_EstacionalidadVentas PRIMARY KEY (IdSolicitudCredito),
        CONSTRAINT FK_EstacionalidadVentas_SolicitudCredito FOREIGN KEY (IdSolicitudCredito)
            REFERENCES Credito.SolicitudCredito(Id) ON DELETE CASCADE,
        CONSTRAINT CK_EstacionalidadVentas_Valores CHECK
        (
            MontoNormal >= 0
            AND MontoAlta >= 0
            AND MontoBaja >= 0
            AND Lunes BETWEEN 1 AND 4
            AND Martes BETWEEN 1 AND 4
            AND Miercoles BETWEEN 1 AND 4
            AND Jueves BETWEEN 1 AND 4
            AND Viernes BETWEEN 1 AND 4
            AND Sabado BETWEEN 1 AND 4
            AND Domingo BETWEEN 1 AND 4
        )
    );
END;
GO

IF OBJECT_ID(N'Credito.FrecuenciaCompras', N'U') IS NULL
BEGIN
    CREATE TABLE Credito.FrecuenciaCompras
    (
        IdSolicitudCredito int NOT NULL,
        Contado decimal(18, 2) NULL,
        Credito decimal(18, 2) NULL,
        Consignacion decimal(18, 2) NULL,
        CONSTRAINT PK_FrecuenciaCompras PRIMARY KEY (IdSolicitudCredito),
        CONSTRAINT FK_FrecuenciaCompras_SolicitudCredito FOREIGN KEY (IdSolicitudCredito)
            REFERENCES Credito.SolicitudCredito(Id) ON DELETE CASCADE,
        CONSTRAINT CK_FrecuenciaCompras_Valores CHECK
        (
            Contado >= 0
            AND Credito >= 0
            AND Consignacion >= 0
        )
    );
END;
GO

IF OBJECT_ID(N'Credito.DetalleVentasMensuales', N'U') IS NULL
BEGIN
    CREATE TABLE Credito.DetalleVentasMensuales
    (
        IdSolicitudCredito int NOT NULL,
        Orden int NOT NULL,
        Producto nvarchar(200) NOT NULL,
        CantidadMensual decimal(18, 2) NULL,
        PrecioUnitario decimal(18, 2) NULL,
        CostoUnitario decimal(18, 2) NULL,
        CONSTRAINT PK_DetalleVentasMensuales PRIMARY KEY (IdSolicitudCredito, Orden),
        CONSTRAINT FK_DetalleVentasMensuales_SolicitudCredito FOREIGN KEY (IdSolicitudCredito)
            REFERENCES Credito.SolicitudCredito(Id) ON DELETE CASCADE,
        CONSTRAINT CK_DetalleVentasMensuales_Valores CHECK
        (
            NULLIF(TRIM(Producto), N'') IS NOT NULL
            AND CantidadMensual >= 0
            AND PrecioUnitario >= 0
            AND CostoUnitario >= 0
            AND Orden >= 0
        )
    );
END;
GO

-- Ampliación idempotente para instalaciones con captura financiera existente.
-- Los importes derivados admiten la suma de múltiples productos de decimal(18, 2).
IF COL_LENGTH(N'Credito.InformacionFinanciera', N'VentasMensualesNegocio') IS NULL
    ALTER TABLE Credito.InformacionFinanciera ADD VentasMensualesNegocio decimal(38, 2) NULL;
IF COL_LENGTH(N'Credito.InformacionFinanciera', N'ComprasMensualesMercaderia') IS NULL
    ALTER TABLE Credito.InformacionFinanciera ADD ComprasMensualesMercaderia decimal(38, 2) NULL;
IF COL_LENGTH(N'Credito.InformacionFinanciera', N'TotalActivos') IS NULL
    ALTER TABLE Credito.InformacionFinanciera ADD TotalActivos decimal(38, 2) NULL;
IF COL_LENGTH(N'Credito.InformacionFinanciera', N'TotalIngresos') IS NULL
    ALTER TABLE Credito.InformacionFinanciera ADD TotalIngresos decimal(38, 2) NULL;
IF COL_LENGTH(N'Credito.InformacionFinanciera', N'TotalPasivos') IS NULL
    ALTER TABLE Credito.InformacionFinanciera ADD TotalPasivos decimal(38, 2) NULL;
IF COL_LENGTH(N'Credito.InformacionFinanciera', N'TotalEgresos') IS NULL
    ALTER TABLE Credito.InformacionFinanciera ADD TotalEgresos decimal(38, 2) NULL;
IF COL_LENGTH(N'Credito.InformacionFinanciera', N'ResultadoIngresosEgresos') IS NULL
    ALTER TABLE Credito.InformacionFinanciera ADD ResultadoIngresosEgresos decimal(38, 2) NULL;
IF COL_LENGTH(N'Credito.InformacionFinanciera', N'CuotaProyectadaMensual') IS NULL
    ALTER TABLE Credito.InformacionFinanciera ADD CuotaProyectadaMensual decimal(38, 2) NULL;
IF COL_LENGTH(N'Credito.InformacionFinanciera', N'DisponibilidadResultadoReal') IS NULL
    ALTER TABLE Credito.InformacionFinanciera ADD DisponibilidadResultadoReal decimal(38, 2) NULL;
IF COL_LENGTH(N'Credito.InformacionFinanciera', N'Capital') IS NULL
    ALTER TABLE Credito.InformacionFinanciera ADD Capital decimal(38, 2) NULL;
IF COL_LENGTH(N'Credito.InformacionFinanciera', N'TotalPasivoCapital') IS NULL
    ALTER TABLE Credito.InformacionFinanciera ADD TotalPasivoCapital decimal(38, 2) NULL;
GO

CREATE OR ALTER VIEW Credito.TotalesInformacionFinancieraV
AS
    SELECT f.IdSolicitudCredito,
           ventas.VentasMensualesNegocio, compras.ComprasMensualesMercaderia,
           activos.TotalActivos, ingresos.TotalIngresos, pasivos.TotalPasivos, egresos.TotalEgresos,
           resultado.ResultadoIngresosEgresos, proyectada.CuotaProyectadaMensual,
           CASE WHEN proyectada.CuotaProyectadaMensual IS NOT NULL
                THEN disponible.DisponibilidadResultadoReal END AS DisponibilidadResultadoReal,
           patrimonio.Capital, balance.TotalPasivoCapital
    FROM Credito.InformacionFinanciera AS f
    INNER JOIN Credito.SolicitudCredito AS s ON s.Id = f.IdSolicitudCredito
    LEFT JOIN Credito.FrecuenciaCompras AS c ON c.IdSolicitudCredito = f.IdSolicitudCredito
    CROSS APPLY
    (
        SELECT COALESCE(SUM(CONVERT(decimal(38, 2), ROUND(d.CantidadMensual * d.PrecioUnitario, 2))), 0)
            AS VentasMensualesNegocio
        FROM Credito.DetalleVentasMensuales AS d
        WHERE d.IdSolicitudCredito = f.IdSolicitudCredito
    ) AS ventas
    CROSS APPLY
    (
        SELECT SUM(Valor) AS ComprasMensualesMercaderia
        FROM (VALUES (ISNULL(c.Contado, 0)), (ISNULL(c.Credito, 0)), (ISNULL(c.Consignacion, 0))) AS montos(Valor)
    ) AS compras
    CROSS APPLY
    (
        SELECT SUM(Valor) AS TotalActivos
        FROM (VALUES (ISNULL(f.EfectivoCaja, 0)), (ISNULL(f.CuentasAhorro, 0)), (ISNULL(f.CuentasCobrar, 0)), (ISNULL(f.Inventarios, 0)), (ISNULL(f.BienesMuebles, 0)), (ISNULL(f.EquiposTrabajo, 0)), (ISNULL(f.VehiculosMaquinaria, 0)), (ISNULL(f.Terrenos, 0)), (ISNULL(f.Edificios, 0)), (ISNULL(f.Ganado, 0)), (ISNULL(f.OtrosActivos, 0))) AS montos(Valor)
    ) AS activos
    CROSS APPLY
    (
        SELECT SUM(Valor) AS TotalPasivos
        FROM (VALUES (ISNULL(f.PrestamosBancos, 0)), (ISNULL(f.PrestamosInstituciones, 0)), (ISNULL(f.PrestamosFamiliares, 0)), (ISNULL(f.AdeudosCasasComerciales, 0)), (ISNULL(f.CuentasPagarProveedores, 0)), (ISNULL(f.AnticiposClientes, 0)), (ISNULL(f.PasivoLaboral, 0)), (ISNULL(f.GastosAcumulados, 0)), (ISNULL(f.OtrosPasivos, 0))) AS montos(Valor)
    ) AS pasivos
    CROSS APPLY
    (
        SELECT SUM(Valor) AS TotalIngresos
        FROM (VALUES (ventas.VentasMensualesNegocio), (ISNULL(f.AportesConyuge, 0)), (ISNULL(f.AportesFamiliares, 0)), (ISNULL(f.RemesasFamiliares, 0)), (ISNULL(f.PensionJubilacion, 0)), (ISNULL(f.IngresosOtrosNegocios, 0)), (ISNULL(f.SueldosSalarios, 0)), (ISNULL(f.IngresosAlquiler, 0)), (ISNULL(f.RemesasMesada, 0))) AS montos(Valor)
    ) AS ingresos
    CROSS APPLY
    (
        SELECT SUM(Valor) AS TotalEgresos
        FROM (VALUES (compras.ComprasMensualesMercaderia), (ISNULL(f.GastosFamiliares, 0)), (ISNULL(f.ServiciosBasicos, 0)), (ISNULL(f.CuotasPrestamosVigentes, 0)), (ISNULL(f.PagoEmpleados, 0)), (ISNULL(f.EgresosAlquiler, 0)), (ISNULL(f.PagoImpuestos, 0)), (ISNULL(f.PagoInssInatec, 0)), (ISNULL(f.PagoInssInatecEmpleado, 0)), (ISNULL(f.OtrosEgresos, 0))) AS montos(Valor)
    ) AS egresos
    CROSS APPLY
    (
        SELECT SUM(Valor) AS ResultadoIngresosEgresos
        FROM (VALUES (ingresos.TotalIngresos), (-egresos.TotalEgresos)) AS montos(Valor)
    ) AS resultado
    CROSS APPLY
    (
        SELECT CONVERT(decimal(38, 2), s.CuotaCalculada *
            CASE s.IdFormaPago
                WHEN 1 THEN CASE WHEN s.DiasCredito > 0 THEN s.DiasCredito END
                WHEN 2 THEN 4
                WHEN 3 THEN 2
                WHEN 7 THEN 2
                WHEN 4 THEN 1
            END) AS CuotaProyectadaMensual
    ) AS proyectada
    CROSS APPLY
    (
        SELECT SUM(Valor) AS DisponibilidadResultadoReal
        FROM (VALUES (resultado.ResultadoIngresosEgresos), (-proyectada.CuotaProyectadaMensual)) AS montos(Valor)
    ) AS disponible
    CROSS APPLY
    (
        SELECT SUM(Valor) AS Capital
        FROM (VALUES (activos.TotalActivos), (-pasivos.TotalPasivos)) AS montos(Valor)
    ) AS patrimonio
    CROSS APPLY
    (
        SELECT SUM(Valor) AS TotalPasivoCapital
        FROM (VALUES (pasivos.TotalPasivos), (patrimonio.Capital)) AS montos(Valor)
    ) AS balance;
GO

CREATE OR ALTER PROCEDURE Credito.RecalcularTotalesInformacionFinanciera
    @IdSolicitudCredito int = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE destino
    SET VentasMensualesNegocio = totales.VentasMensualesNegocio,
        ComprasMensualesMercaderia = totales.ComprasMensualesMercaderia,
        TotalActivos = totales.TotalActivos,
        TotalIngresos = totales.TotalIngresos,
        TotalPasivos = totales.TotalPasivos,
        TotalEgresos = totales.TotalEgresos,
        ResultadoIngresosEgresos = totales.ResultadoIngresosEgresos,
        CuotaProyectadaMensual = totales.CuotaProyectadaMensual,
        DisponibilidadResultadoReal = totales.DisponibilidadResultadoReal,
        Capital = totales.Capital,
        TotalPasivoCapital = totales.TotalPasivoCapital
    FROM Credito.InformacionFinanciera AS destino
    INNER JOIN Credito.TotalesInformacionFinancieraV AS totales
        ON totales.IdSolicitudCredito = destino.IdSolicitudCredito
    WHERE @IdSolicitudCredito IS NULL OR destino.IdSolicitudCredito = @IdSolicitudCredito;
END;
GO

-- Calcular las fichas registradas antes de esta ampliación.
EXEC Credito.RecalcularTotalesInformacionFinanciera;
GO

CREATE OR ALTER PROCEDURE Credito.ObtenerInformacionFinanciera
    @IdCliente int,
    @IdSolicitud int,
    @UsuarioId uniqueidentifier,
    @Accion varchar(20),
    @IncluirTotales bit = 0
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @SolicitudAutorizada int;
    SELECT @SolicitudAutorizada = s.Id
    FROM Credito.SolicitudCredito AS s
    INNER JOIN Cliente.DatosGeneralesCliente AS c ON c.Id = s.IdCliente
    CROSS JOIN Colaborador.DatosGeneralesColaborador_V AS u
    WHERE s.Id = @IdSolicitud AND c.Id = @IdCliente
      AND u.UserId = @UsuarioId AND u.Estado = 1
      AND
      (
          u.Puesto IN (2, 4)
          OR (u.Puesto IN (1, 7) AND c.IdPromotor = u.Id AND s.IdPromotor = u.Id)
          OR (u.Puesto IN (3, 5, 6, 8) AND c.IdSucursal = u.Sucursal
              AND COALESCE(s.IdSucursal, c.IdSucursal) = u.Sucursal)
          OR (u.Puesto = 9 AND EXISTS
              (SELECT 1 FROM Colaborador.SucursalesAsignadasGerenteRegional
               WHERE IdGerente = u.Id AND Activo = 1 AND IdSucursal = c.IdSucursal)
              AND EXISTS
              (SELECT 1 FROM Colaborador.SucursalesAsignadasGerenteRegional
               WHERE IdGerente = u.Id AND Activo = 1 AND IdSucursal = COALESCE(s.IdSucursal, c.IdSucursal)))
      )
      AND EXISTS
      (
          SELECT 1 FROM Core.PermisosUsuario_V AS p
          WHERE p.GuidUserId = @UsuarioId AND p.IdEstadoProceso = 1
            AND
            (
                (@Accion = '' AND p.Area = 'Cliente' AND p.Controlador = 'Home' AND p.Accion = 'Edit')
                OR (p.Area = 'Credit' AND p.Controlador = 'Bandejas' AND
                    ((@Accion = 'represtamo' AND p.Accion IN ('Represtamo', 'ReprestamoInactivo'))
                     OR (@Accion = 'reestructuracion' AND p.Accion = 'Reestructuracion')
                     OR (s.IdEstado = 1 AND @Accion = '' AND
                         p.Accion = CASE WHEN s.Devuelta = 1 THEN 'Devueltos' ELSE 'Pendientes' END)))
                OR (@Accion = 'represtamo' AND p.Area = 'Reports' AND p.Controlador = 'Credito'
                    AND p.Accion = 'ClientesParaReprestamo')
                OR (@Accion = 'prospeccion' AND p.Area = 'Cliente' AND p.Controlador = 'Prospecciones'
                    AND p.Accion IN ('Index', 'Seguimiento'))
            )
      );

    SELECT @SolicitudAutorizada;
    SELECT EfectivoCaja, CuentasAhorro, CuentasCobrar, Inventarios, BienesMuebles, EquiposTrabajo, VehiculosMaquinaria,
           Terrenos, Edificios, Ganado, OtrosActivos, PrestamosBancos, PrestamosInstituciones, PrestamosFamiliares,
           AdeudosCasasComerciales, CuentasPagarProveedores, AnticiposClientes, PasivoLaboral, GastosAcumulados,
           OtrosPasivos, AportesConyuge, AportesFamiliares, RemesasFamiliares, PensionJubilacion, IngresosOtrosNegocios,
           SueldosSalarios, IngresosAlquiler, RemesasMesada, GastosFamiliares, ServiciosBasicos,
           CuotasPrestamosVigentes, PagoEmpleados, EgresosAlquiler, PagoImpuestos, PagoInssInatec,
           PagoInssInatecEmpleado, OtrosEgresos, DescripcionOtrosEgresos
    FROM Credito.InformacionFinanciera WHERE IdSolicitudCredito = @SolicitudAutorizada;
    SELECT MontoNormal, MontoAlta, MontoBaja, Lunes, Martes, Miercoles, Jueves, Viernes, Sabado, Domingo
    FROM Credito.EstacionalidadVentas WHERE IdSolicitudCredito = @SolicitudAutorizada;
    SELECT Contado, Credito, Consignacion
    FROM Credito.FrecuenciaCompras WHERE IdSolicitudCredito = @SolicitudAutorizada;
    SELECT Producto, CantidadMensual, PrecioUnitario, CostoUnitario
    FROM Credito.DetalleVentasMensuales WHERE IdSolicitudCredito = @SolicitudAutorizada ORDER BY Orden;
    -- Los clientes anteriores conservan los cinco resultados originales.
    IF @IncluirTotales = 1
    BEGIN
        -- SQL admite más precisión que System.Decimal. Devolver decimales exactos en texto.
        SELECT CONVERT(varchar(42), VentasMensualesNegocio) AS VentasMensualesNegocio,
               CONVERT(varchar(42), ComprasMensualesMercaderia) AS ComprasMensualesMercaderia,
               CONVERT(varchar(42), TotalActivos) AS TotalActivos,
               CONVERT(varchar(42), TotalIngresos) AS TotalIngresos,
               CONVERT(varchar(42), TotalPasivos) AS TotalPasivos,
               CONVERT(varchar(42), TotalEgresos) AS TotalEgresos,
               CONVERT(varchar(42), ResultadoIngresosEgresos) AS ResultadoIngresosEgresos,
               CONVERT(varchar(42), CuotaProyectadaMensual) AS CuotaProyectadaMensual,
               CONVERT(varchar(42), DisponibilidadResultadoReal) AS DisponibilidadResultadoReal,
               CONVERT(varchar(42), Capital) AS Capital,
               CONVERT(varchar(42), TotalPasivoCapital) AS TotalPasivoCapital
        FROM Credito.InformacionFinanciera WHERE IdSolicitudCredito = @SolicitudAutorizada;
    END;
END;
GO
