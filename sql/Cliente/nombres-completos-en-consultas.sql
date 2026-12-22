-- Aplicar después de agregar-segundos-nombres-y-edad.sql.
-- Las definiciones conservan los alias consumidos por la aplicación y Telerik Reporting.
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER VIEW Cliente.InformacionCliente_V

AS

SELECT c.Id
      ,c.GuidId
      ,c.NombresCompletos AS Nombres
      ,c.ApellidosCompletos AS Apellidos
      ,c.Cedula
      ,c.IdEstadoCivil
	  ,CASE WHEN c.IdEstadoCivil = 1 THEN 'Casado/a'
		  WHEN c.IdEstadoCivil = 2 THEN 'Soltero/a'
		  WHEN c.IdEstadoCivil = 3 THEN 'Unión de hecho estable'
		  ELSE '' END EstadoCivil
	  ,co.Nombres + ' ' + co.Apellidos AS Conyugue
      ,c.TelefonoCasa
      ,c.Celular
      ,c.IdCompaniaCelular
	  ,CASE WHEN c.IdCompaniaCelular = 1 THEN 'CLARO'
		    WHEN c.IdCompaniaCelular = 2 THEN 'TIGO'
		    ELSE '' END CompaniaCelular
      ,c.IdProfesionOficio
	  ,PRO.Nombre as Profesion
      ,c.IdTipoCasa
	  ,CASE WHEN c.IdTipoCasa = 1 THEN 'Propia'
		    WHEN c.IdTipoCasa = 2 THEN 'Alquilada'
		    WHEN c.IdTipoCasa = 3 THEN 'Familiar'
		    ELSE '' END TipoCasa
      ,c.TiempoResidir
	  ,c.IdMunicipio
	  ,mun.Nombre AS Municipio
	  ,c.IdDepartamento --AGREGADO POR EDUARDO
	  ,dep.Nombre as Departamento --AGREGADO POR EDUARDO
	  ,c.IdNacionalidad --AGREGADO POR EDUARDO
	  ,c.IdGenero --AGREGADO POR EDUARDO
	  ,c.BarrioComarca
	  ,c.IdPromotor
	  ,col.Nombres + ' ' + col.Apellidos AS Promotor
	  ,c.IdSucursal
	  ,su.Nombre AS Sucursal
      ,c.RequiereFiador
      ,c.DireccionDomicilio
	  ,n.ActividadEconomica
	  ,n.TipoNegocio
	  ,n.DireccionNegocio
	  ,ISNULL(CAST(x.Contador AS INT), 0) CantidadDeCreditos
      ,c.IdEstado
      ,c.IdCreadoPor
      ,c.CreadoEn
      ,c.IdModificadoPor
      ,c.ModificadoEn
FROM Cliente.DatosGeneralesCliente c
INNER JOIN [Colaborador].[DatosGeneralesColaborador] col ON col.Id = c.IdPromotor
INNER JOIN Catalogo.Sucursal su ON su.Id = c.IdSucursal
LEFT JOIN [Cliente].[DatosConyugue] co ON co.IdCliente = c.Id
LEFT JOIN Catalogo.Municipios mun ON mun.Id = c.IdMunicipio
LEFT JOIN Catalogo.Departamentos dep on  c.IdDepartamento = dep.Id --Agregado por Eduardo
LEFT JOIN (
	--Obtiene la informacion del ultimo negocio registrado por el cliente
	SELECT ne.IdCliente,
		   ROW_NUMBER() OVER(PARTITION BY ne.IdCliente ORDER BY ne.ModificadoEn DESC) AS RowCounter,
		   ne.IdTipoNegocio,
		   ISNULL(tn.Nombre, 'N/A') AS TipoNegocio,
		   ne.IdActividadEconomica,
		   CASE WHEN ne.IdActividadEconomica = 1 THEN 'Comerciante'
				WHEN ne.IdActividadEconomica = 2 THEN 'Asalariado'
				WHEN ne.IdActividadEconomica = 3 THEN 'Servicio'
				ELSE 'N/A' END ActividadEconomica,
		   ne.DireccionNegocio
	FROM [Credito].[DatosDelNegocio] ne
	INNER JOIN [Catalogo].TipoNegocio tn on tn.Id = ne.IdTipoNegocio
	WHERE ne.IdTipoNegocio <> 0
) n ON n.IdCliente = c.Id AND n.RowCounter = 1
LEFT JOIN (
		SELECT COUNT(*) Contador, dt.IdCliente
		FROM Credito.SolicitudCredito dt
		WHERE dt.IdEstado = 4 --Activos
		GROUP BY dt.IdCliente
	) x on x.IdCliente = c.Id
left join Catalogo.Profesiones PRO ON C.IdProfesionOficio = PRO.Id
GO

CREATE OR ALTER PROCEDURE Cliente.sp_BuscarClientesMasivo
(
    @IdSucursal INT,
    @IdPromotorNuevo INT,
    @Listado NVARCHAR(MAX)
)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Busqueda TABLE
    (
        Nombres VARCHAR(100),
        Apellidos VARCHAR(100),
        LineaOriginal NVARCHAR(500)
    );

    DECLARE @ClientesEncontrados TABLE
    (
        IdCliente INT,
        Cedula VARCHAR(50),
        Nombres VARCHAR(100),
        Apellidos VARCHAR(100)
    );

    ;WITH Lineas AS
    (
        SELECT LTRIM(RTRIM(value)) AS Linea
        FROM STRING_SPLIT(REPLACE(@Listado, CHAR(13), ''), CHAR(10))
        WHERE LTRIM(RTRIM(value)) <> ''
    )
    INSERT INTO @Busqueda (Nombres, Apellidos, LineaOriginal)
    SELECT
        CASE
            WHEN CHARINDEX(CHAR(9), Linea) > 0
                THEN LTRIM(RTRIM(LEFT(Linea, CHARINDEX(CHAR(9), Linea) - 1)))
            ELSE Linea
        END,
        CASE
            WHEN CHARINDEX(CHAR(9), Linea) > 0
                THEN LTRIM(RTRIM(SUBSTRING(Linea, CHARINDEX(CHAR(9), Linea) + 1, 500)))
            ELSE ''
        END,
        Linea
    FROM Lineas;

    BEGIN TRY
        BEGIN TRANSACTION;

        INSERT INTO @ClientesEncontrados
        (
            IdCliente,
            Cedula,
            Nombres,
            Apellidos
        )
        SELECT DISTINCT
            c.Id,
            c.Cedula,
            c.NombresCompletos AS Nombres,
            c.ApellidosCompletos AS Apellidos
        FROM @Busqueda b
        INNER JOIN Cliente.DatosGeneralesCliente c
            ON UPPER(LTRIM(RTRIM(c.NombresCompletos))) COLLATE Latin1_General_CI_AI =
               UPPER(LTRIM(RTRIM(b.Nombres))) COLLATE Latin1_General_CI_AI
           AND UPPER(LTRIM(RTRIM(c.ApellidosCompletos))) COLLATE Latin1_General_CI_AI =
               UPPER(LTRIM(RTRIM(b.Apellidos))) COLLATE Latin1_General_CI_AI
           AND c.IdSucursal = @IdSucursal;

        UPDATE c
            SET c.IdPromotor = @IdPromotorNuevo,
                c.IdPromotorOriginal = ISNULL(c.IdPromotorOriginal, c.IdPromotor),
                c.ModificadoEn = GETDATE()
        FROM Cliente.DatosGeneralesCliente c
        INNER JOIN @ClientesEncontrados ce
            ON ce.IdCliente = c.Id;

        DECLARE @IdCliente INT;

        DECLARE cursorClientes CURSOR LOCAL FAST_FORWARD FOR
            SELECT IdCliente
            FROM @ClientesEncontrados;

        OPEN cursorClientes;

        FETCH NEXT FROM cursorClientes INTO @IdCliente;

        WHILE @@FETCH_STATUS = 0
        BEGIN
            EXEC Credito.CambiarPromotor @IdCliente = @IdCliente;

            FETCH NEXT FROM cursorClientes INTO @IdCliente;
        END;

        CLOSE cursorClientes;
        DEALLOCATE cursorClientes;

        COMMIT TRANSACTION;

        SELECT
            b.LineaOriginal,
            b.Nombres AS NombreBuscado,
            b.Apellidos AS ApellidoBuscado,
            c.Id AS IdCliente,
            c.Cedula,
            c.NombresCompletos AS Nombres,
            c.ApellidosCompletos AS Apellidos,
            c.IdPromotor,
            CASE
                WHEN c.Id IS NULL THEN 'NO ENCONTRADO'
                ELSE 'ACTUALIZADO'
            END AS Resultado
        FROM @Busqueda b
        LEFT JOIN Cliente.DatosGeneralesCliente c
            ON UPPER(LTRIM(RTRIM(c.NombresCompletos))) COLLATE Latin1_General_CI_AI =
               UPPER(LTRIM(RTRIM(b.Nombres))) COLLATE Latin1_General_CI_AI
           AND UPPER(LTRIM(RTRIM(c.ApellidosCompletos))) COLLATE Latin1_General_CI_AI =
               UPPER(LTRIM(RTRIM(b.Apellidos))) COLLATE Latin1_General_CI_AI
           AND c.IdSucursal = @IdSucursal
        ORDER BY Resultado, b.Nombres, b.Apellidos;

    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;
    END CATCH
END
GO

CREATE OR ALTER PROCEDURE Cliente.sp_BuscarClientesMasivoLectura
(
    @IdSucursal INT,
    @Listado NVARCHAR(MAX)
)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Busqueda TABLE
    (
        Nombres   VARCHAR(100),
        Apellidos VARCHAR(100)
    );

    INSERT INTO @Busqueda (Nombres, Apellidos)
    SELECT
        LEFT(value, CHARINDEX(CHAR(9), value) - 1),
        LTRIM(RTRIM(SUBSTRING(value,
                              CHARINDEX(CHAR(9), value) + 1,
                              500)))
    FROM STRING_SPLIT(REPLACE(@Listado, CHAR(13), ''), CHAR(10))
    WHERE value <> '';

    SELECT
        b.Nombres       AS NombreBuscado,
        b.Apellidos     AS ApellidoBuscado,
        c.Id,
        c.Cedula,
        c.NombresCompletos AS Nombres,
        c.ApellidosCompletos AS Apellidos
    FROM @Busqueda b
    LEFT JOIN Cliente.DatosGeneralesCliente c
        ON UPPER(LTRIM(RTRIM(c.NombresCompletos)))   = UPPER(LTRIM(RTRIM(b.Nombres)))
       AND UPPER(LTRIM(RTRIM(c.ApellidosCompletos))) = UPPER(LTRIM(RTRIM(b.Apellidos)))
       AND c.IdSucursal = @IdSucursal
    ORDER BY b.Nombres, b.Apellidos;
END
GO

CREATE OR ALTER VIEW Credito.ArreglosPago_V
as
SELECT
		ac.IdArreglo,
        ac.idCredito,
        ac.CodigoCredito,
        dc.Id as IdCliente,
		CONCAT_WS(' ', dc.NombresCompletos,dc.ApellidosCompletos) as Cliente,
        ac.Telefono,
		s.Id as IdSucursal,
		s.Nombre as Sucursal,
		ca.IdPromotor,
		ca.Promotor,
		ca.IdEstado,
		ca.Estado,
		sl.TipoCredito,
		ca.FechaCancelacion,
		ca.Saldo,
		ca.FechaDelUltimoPago,
		ca.DiasMora,
        ac.FechaArreglo,
        ac.IdModalidad,
        ac.Activo,
		ac.MotivoAtraso,
		dg.Nombres + ' ' + dg.Apellidos as CreadoPor
    FROM [Credito].[ArregloCobro] ac
	INNER JOIN Credito.Cartera ca on ac.idCredito = ca.idCredito
	INNER JOIN Cliente.DatosGeneralesCliente dc on ca.IdCliente =dc.Id
	INNER JOIN Credito.SolicitudCredito sl on ca.idCredito = sl.Id
	INNER JOIN Catalogo.Sucursal s on sl.IdSucursal = s.Id
	LEFT JOIN Colaborador.DatosGeneralesColaborador dg on ac.CreadoPorId = dg.UserId
    WHERE ac.Activo = 1
GO

CREATE OR ALTER PROCEDURE Credito.CambiarPromotor
	@IdCliente INT
AS

--DECLARE @IdCliente INT = 55;

SET NOCOUNT ON;

DECLARE @IdPromotor INT;
DECLARE @IdSucursal INT;
DECLARE @NombrePromotor VARCHAR(300);
DECLARE @NombreCliente VARCHAR(100);
DECLARE @ApellidoCliente VARCHAR(100);
DECLARE @NuevaCedula VARCHAR(50);

SELECT @IdPromotor = IdPromotor,
	   @IdSucursal = IdSucursal,
	   @NombreCliente = NombresCompletos,
	   @ApellidoCliente = ApellidosCompletos,
	   @NuevaCedula = Cedula
FROM Cliente.DatosGeneralesCliente
WHERE Id = @IdCliente;
--
SELECT @NombrePromotor = (SELECT Nombres + ' ' + Apellidos
							FROM Colaborador.DatosGeneralesColaborador
							WHERE Id = @IdPromotor);

UPDATE Credito.SolicitudCredito SET IdPromotor = @IdPromotor,
									IdSucursal = @IdSucursal
WHERE IdCliente = @IdCliente;

UPDATE Credito.Cartera SET IdPromotor = @IdPromotor,
					       Promotor = @NombrePromotor,
						   Nombres = @NombreCliente,
						   Apellidos = @ApellidoCliente,
						   Cedula = @NuevaCedula
WHERE IdCliente = @IdCliente;

UPDATE Gestiones.Cobros SET IdPromotor = @IdPromotor
WHERE IdCredito IN(SELECT Id FROM Credito.SolicitudCredito WHERE IdCliente = @IdCliente)
AND FechaDeCobro >= CAST(GETDATE() AS DATE);

-------------------------------
SELECT @IdCliente AS IdCliente;
GO

CREATE OR ALTER VIEW Credito.CarteraActivaCumpleanos_V
as
SELECT
    c.IdCredito,
    c.CodigoCredito,
	ROW_NUMBER() OVER(PARTITION BY c.IdCliente ORDER BY c.Id ASC) AS Ciclo,
	(cli.NombresCompletos + ' ' + cli.ApellidosCompletos) AS Nombres,
	cli.Celular,
	sol.IdSucursal,
	s.Nombre as Sucursal,
	c.IdPromotor,
	c.Promotor,
	c.Cedula,
    EsCumpleHoy = CASE
        WHEN
            DAY(GETDATE()) = CAST(SUBSTRING(REPLACE(cli.Cedula, '-', ''), 4, 2) AS INT)
            AND MONTH(GETDATE()) = CAST(SUBSTRING(REPLACE(cli.Cedula, '-', ''), 6, 2) AS INT)
        THEN 1
        ELSE 0
    END,
    FechaNacimiento = TRY_CAST(
        CONCAT(
            CASE
                WHEN CAST(SUBSTRING(REPLACE(cli.Cedula, '-', ''), 8, 2) AS INT) BETWEEN 0 AND 25
                    THEN 2000 + CAST(SUBSTRING(REPLACE(cli.Cedula, '-', ''), 8, 2) AS INT)
                ELSE 1900 + CAST(SUBSTRING(REPLACE(cli.Cedula, '-', ''), 8, 2) AS INT)
            END,
            '-',
            CAST(SUBSTRING(REPLACE(cli.Cedula, '-', ''), 6, 2) AS INT),
            '-',
            CAST(SUBSTRING(REPLACE(cli.Cedula, '-', ''), 4, 2) AS INT)
        ) AS DATE
    ),
	c.MontoTotalDelCredito,
	c.Saldo,
	c.MontoCuota,
	c.Plazo,
	c.Tasa,
	c.Estado,
	c.NumeroDeCuotas,
	c.FormaDePago,
	c.PorcentajePagado,
	sol.FechaSolicitud,
	c.FechaDelUltimoPago,
	c.FechaDesembolso,
	c.FechaCancelacion
FROM Credito.Cartera c
INNER JOIN Credito.SolicitudCredito sol on c.IdCredito = sol.Id
INNER JOIN  Cliente.DatosGeneralesCliente cli ON cli.Id = sol.IdCliente
INNER JOIN Catalogo.Sucursal s on sol.IdSucursal = s.Id
WHERE c.Saldo > 0;
GO

CREATE OR ALTER VIEW Credito.ComiteInactivos_V
AS
SELECT
    ci.Id,
    ci.ClienteId,
    ci.CreditoId,

    -- Cliente
    CONCAT_WS(' ', dc.NombresCompletos, dc.ApellidosCompletos) AS Cliente,
    dc.Cedula,
    dc.Celular,
    dc.DireccionDomicilio,

    -- Crédito
    ciclo.Ciclo,
    c.FechaCancelacion,
    c.CanceladoEn,

    -- Días vencidos
    CASE
        WHEN c.CanceladoEn IS NOT NULL
             AND DATEDIFF(
                 DAY,
                 c.FechaCancelacion,
                 c.CanceladoEn
             ) > 0
        THEN DATEDIFF(
            DAY,
            c.FechaCancelacion,
            c.CanceladoEn
        )
        ELSE 0
    END AS DiasVencidos,

    -- Negocio
    dn.IdTipoNegocio,
    tn.Nombre AS TipoNegocio,

    -- Clasificación
    cl.Clasificacion,

    -- Sucursal
    s.IdSucursal,
    s.Sucursal,

    -- Promotor
    c.IdPromotor,
    CONCAT_WS(' ', dgc.Nombres, dgc.Apellidos) AS Promotor,

    -- Último pago
    x.FechaDePago AS FechaUltimoPago,
    ISNULL(ec.Nombre, 'N/A') AS EstadoCancelacion,

    -- Comité
    ci.FechaComite,
    ci.Descripcion,

    -- Auditoría
    ci.CreadoPorId,
    ci.CreadoEn,
    ci.ModificadoPorId,
    ci.ModificadoEn

FROM Credito.ComiteInactivos ci

INNER JOIN Cliente.DatosGeneralesCliente dc
    ON dc.Id = ci.ClienteId

INNER JOIN Credito.Cartera c
    ON c.IdCredito = ci.CreditoId

INNER JOIN Credito.SolicitudCredito_V s
    ON s.IdSolicitudCredito = c.IdCredito

INNER JOIN Colaborador.DatosGeneralesColaborador dgc
    ON dgc.Id = c.IdPromotor

INNER JOIN Credito.ClasificacionCredito_V cl
    ON cl.IdCredito = c.IdCredito

LEFT JOIN Credito.DatosDelNegocio dn
    ON dn.IdSolicitudCredito = s.IdSolicitudCredito

LEFT JOIN Catalogo.TipoNegocio tn
    ON tn.Id = dn.IdTipoNegocio

-- Ciclo correspondiente al crédito evaluado
OUTER APPLY
(
    SELECT COUNT(*) AS Ciclo
    FROM Credito.Cartera cr
    WHERE cr.IdCliente = ci.ClienteId
      AND (
          cr.FechaDesembolso < c.FechaDesembolso
          OR (
              cr.FechaDesembolso = c.FechaDesembolso
              AND cr.IdCredito <= c.IdCredito
          )
      )
) ciclo

-- Último pago del crédito
OUTER APPLY
(
    SELECT TOP (1)
        p.FechaDePago,
        p.IdEstadoEnRuta
    FROM Credito.Pagos p
    WHERE p.IdCredito = c.IdCredito
    ORDER BY
        p.FechaDePago DESC,
        p.Id DESC
) x

LEFT JOIN Catalogo.EstadoCredito ec
    ON ec.Id = x.IdEstadoEnRuta;
GO

CREATE OR ALTER VIEW Credito.CosechaColocacion_V
as
Select
dt.Id as IdOficialCredito,
(dt.Nombres + ' ' + dt.Apellidos) as OficialCredito,
dt2.Id as IdPromotor,
(dt2.Nombres + ' ' + dt2.Apellidos) as Promotor,
sl.TipoCredito,
(dc.NombresCompletos + ' ' + dc.ApellidosCompletos) as Cliente,
tn.Nombre as ActividadEconomica,
sl.IdSucursal,
s.Nombre as Sucursal,
isnull(sl.MontoSolicitudOriginal,0) as Solicitud,
sl.MontoSolicitado as Aprobacion,
c.FechaDesembolso,
(
    SELECT COUNT(*)
    FROM Credito.PlanDePago pp
    WHERE pp.IdCredito = c.IdCredito
    AND pp.IdEstadoCuota = 2 --cuotas pagadas
) AS CuotasPagadas,
(
    SELECT COUNT(*)
    FROM Credito.PlanDePago pp
    WHERE pp.IdCredito = c.IdCredito
    AND pp.IdEstadoCuota = 1 --cuotas pendientes
) AS CuotasPendientes,
c.CuotasEnMora,
c.DiasMora,
c.MontoCuota,
c.MontoEnMora,
c.Saldo,
c.IdEstado,
c.Estado
from Credito.Cartera c
INNER JOIN Credito.SolicitudCredito sl on c.IdCredito = sl.Id
INNER JOIN Catalogo.Sucursal s on sl.IdSucursal = s.Id
INNER JOIN Colaborador.DatosGeneralesColaborador dt on c.IdPromotor = dt.Id
INNER JOIN Colaborador.DatosGeneralesColaborador dt2 on sl.IdPromotorOriginal = dt2.Id
INNER JOIN Cliente.DatosGeneralesCliente dc on c.IdCliente = dc.Id
LEFT JOIN Credito.DatosDelNegocio dn on sl.Id = dn.IdSolicitudCredito
LEFT JOIN Catalogo.TipoNegocio tn on dn.IdTipoNegocio = tn.Id
GO

CREATE OR ALTER VIEW Credito.InfoClienteClasificacion_V
AS

SELECT
    c.Id AS IdCliente,
    CONCAT_WS(' ', c.NombresCompletos, c.ApellidosCompletos) AS NombreApellido,
    c.Cedula AS Identificacion,

    dn.IdTipoNegocio,
    tn.Nombre AS TipoNegocio,
    dn.DireccionNegocio,

    /* CRÉDITOS */
    ISNULL(cr.CreditosActivos, 0) AS CreditosActivos,
    ISNULL(cr.CreditosCancelados, 0) AS CreditosCancelados,
    ISNULL(cr.TotalCreditos, 0) AS TotalCreditos,
	ins.Acronimo as InstitucionAcronimo,
	ins.Eslogan as InstitucionEslogan,
	ins.Logo as InstitucionLogo
FROM Cliente.DatosGeneralesCliente c
OUTER APPLY
(
    SELECT TOP 1
        sc.Id
    FROM Credito.SolicitudCredito sc
    WHERE sc.IdCliente = c.Id
    ORDER BY sc.Id DESC
) sol
LEFT JOIN Credito.DatosDelNegocio dn ON dn.IdSolicitudCredito = sol.Id
LEFT JOIN Catalogo.TipoNegocio tn ON tn.Id = dn.IdTipoNegocio
OUTER APPLY
(
    SELECT
        COUNT(CASE
            WHEN cv.Saldo > 0
            THEN 1
        END) AS CreditosActivos,

        COUNT(CASE
            WHEN ISNULL(cv.Saldo, 0) <= 0
            THEN 1
        END) AS CreditosCancelados,

        COUNT(*) AS TotalCreditos

    FROM Credito.Cartera_V cv
    WHERE cv.IdCliente = c.Id
) cr
CROSS JOIN Parametros.DatosInstitucion ins;
GO

CREATE OR ALTER VIEW Credito.RetornoCreditBitacora_V
AS
SELECT
    s.IdSolicitudCredito,
    s.IdCliente	,
	CONCAT_WS(' ', dc.NombresCompletos,dc.ApellidosCompletos) as Cliente,
    s.Cedula,
	s.IdSucursal,
    s.Sucursal,
    s.Promotor as Gestor,
    s.MontoSolicitado,

	r.NombreColaborador as RetornadoPor,
	r.FechaHora as RetornadoEn

FROM Credito.RetornoCreditBitacora AS r
INNER JOIN Credito.SolicitudCredito_V AS s ON r.IdCredito = s.IdSolicitudCredito
INNER JOIN Cliente.DatosGeneralesCliente dc on s.IdCliente = dc.Id
GO

CREATE OR ALTER VIEW Credito.SolicitudCredito_V

AS

SELECT c.Id AS IdSolicitudCredito,
	   c.GuidId,
       c.IdCliente, c.IdAnterior, c.CodigoAnterior,
	   CAST(c.IdCliente AS VARCHAR(20)) + '_' + CAST(c.Id AS VARCHAR(20)) CodCredito,
	   cli.NombresCompletos AS Nombres,
	   cli.ApellidosCompletos AS Apellidos,
	   cli.Cedula,
	   c.IdSucursal,
	   su.Nombre AS Sucursal,
	   cli.IdMunicipio,
	   mu.Nombre AS MunicipioCliente,
	   mu.IdDepartamento,
	   dep.Nombre AS DepartamentoCliente,
	   cli.BarrioComarca,
	   c.MontoSolicitado,
	   ca.MontoDesembolsado,
	   ca.MontoTotalDelCredito,
	   c.PlazoMeses,
	   c.TasaMensual,
	   c.MontoDeSeguro,
	   c.IdFormaPago,
	   ISNULL(fp.Nombre, 'N/A') as FormaPago,
	   CAST(ISNULL(c.CuotaCalculada, 0) AS DECIMAL(12, 2)) CuotaCalculada,
	   CAST(ISNULL(c.NumeroCuotas, 0) AS INT) NumeroCuotas,
	   ca.FechaPrimerCuota FecPrimerCuota,
	   c.FecPrimeraCuotaSolicitada,
	   c.FecDesembolsoSolicitada,
	   c.ComentarioAprobador,
	   c.ComentarioFinal,
	   ca.Saldo SaldoActual,
	   ca.CuotasEnMora,
	   ca.PorcentajePagado,
	   c.IdPromotor,
	   co.Nombres + ' ' + co.Apellidos Promotor,
	   c.IdPromotorOriginal,
	   col2.Nombres + ' ' + col2.Apellidos PromotorOriginal,
	   c.FechaSolicitud,
	   CAST(ca.FechaDesembolso AS DATE) AS FechaDesembolso,
	   c.IdEstado,
	   CASE WHEN c.IdEstado = 1 THEN 'Pendiente'
			WHEN c.IdEstado = 2 THEN 'Aprobado'
			WHEN c.IdEstado = 3 THEN 'Desembolsado'
			WHEN c.IdEstado = 4 THEN 'Activo'
			WHEN c.IdEstado = 5 THEN 'Rechazado'
			WHEN c.IdEstado = 6 THEN 'En comite'
			WHEN c.IdEstado = 7 THEN 'Cancelado'
			WHEN c.IdEstado = 8 THEN 'Saneado'
			ELSE 'N/A'
		END Estado,
		CAST(ISNULL(c.Devuelta, 0) AS BIT) AS Devuelta,
		ca.Estado EstadoEnCartera,
		ca.CanceladoEn,
	    c.CreadoEn,
	    CAST(c.ModificadoEn AS DATE) ModificadoEn,
	    ISNULL(x.CreditosPorCliente, 0) CredActivosPorClient,
	    ISNULL(x.SaldoPorCliente, 0) SaldoPorCliente,
	    ISNULL(x2.CreditosTotales, 0) CredTotalesPorClient,
		c.TipoCredito,
		c.DiasCredito,
		c.IdConsultaCdr,
		cli.IdProfesionOficio,
		pro.Nombre as Profesion,
		c.Observaciones,
		c.MontoSolicitudOriginal
FROM [Credito].[SolicitudCredito] c
INNER JOIN [Cliente].[DatosGeneralesCliente] cli on cli.Id = c.IdCliente
INNER JOIN [Colaborador].DatosGeneralesColaborador co ON co.Id = c.IdPromotor
INNER JOIN CatalogoCore.FormaPago fp on fp.Id = c.IdFormaPago
--
LEFT JOIN [Colaborador].DatosGeneralesColaborador col2 ON col2.Id = c.IdPromotorOriginal
LEFT JOIN Catalogo.Sucursal su on su.Id = c.IdSucursal
LEFT JOIN Catalogo.Municipios mu on mu.Id = cli.IdMunicipio
LEFT JOIN Catalogo.Departamentos dep on dep.Id = mu.IdDepartamento
LEFT JOIN Credito.Cartera ca ON ca.IdCredito = c.Id
LEFT JOIN (
	SELECT COUNT(*) CreditosPorCliente, SUM(car.Saldo) SaldoPorCliente, car.IdCliente
	FROM Credito.Cartera car
	WHERE car.Saldo > 0
	GROUP BY car.IdCliente
) x ON x.IdCliente = c.IdCliente
LEFT JOIN (
	SELECT COUNT(*) CreditosTotales, car2.IdCliente
	FROM Credito.Cartera car2
	GROUP BY car2.IdCliente
) x2 ON x2.IdCliente = c.IdCliente
left join Catalogo.Profesiones PRO ON cli.IdProfesionOficio = PRO.Id
GO

CREATE OR ALTER PROCEDURE Credito.sp_clientesCuotasMora
@NumInicio int,
@NumFinal int
AS
BEGIN
SELECT
c.CodigoCredito,
c.IdCredito,
c.IdCliente,
(dgc.NombresCompletos + ' ' + dgc.ApellidosCompletos) AS Cliente,
dgc1.id AS idOficialCredito,
(dgc1.Nombres + dgc1.Apellidos)AS OficialCredito,
c.MontoTotalDelCredito,
c.NumeroDeCuotas,
c.MontoCuota,
c.CuotasEnMora,
c.MontoEnMora,
c.DiasMora,
c.IdEstado,
c.Estado,
s.Id AS idSucursal,
s.Nombre AS Sucursal,
c.FechaDelUltimoPago,
c.FechaCancelacion
FROM Credito.Cartera c
INNER JOIN Cliente.DatosGeneralesCliente dgc ON dgc.Id = c.IdCliente
INNER JOIN Colaborador.DatosGeneralesColaborador dgc1 ON dgc1.Id = c.IdPromotor
INNER JOIN Credito.SolicitudCredito sc on sc.Id = c.IdCredito
INNER JOIN Catalogo.Sucursal s on s.Id = sc.IdSucursal
WHERE c.Saldo > 0 AND (c.CuotasEnMora BETWEEN @NumInicio AND @NumFinal)

END
GO

CREATE OR ALTER PROCEDURE dbo.SP_INFORMACION_CONTRATO @CodigoCredito NVARCHAR(255)
AS
	DECLARE @Fecha_Cedula VARCHAR(255) = (
    SELECT value
    FROM (
        SELECT value, ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS rn
        FROM STRING_SPLIT(
            (SELECT Cedula FROM Credito.Cartera WHERE CodigoCredito = @CodigoCredito),
            '-'
        )
    ) AS split_values
    WHERE rn = 2
);

DECLARE @Fecha_nacimiento DATE = CAST(RIGHT(@Fecha_Cedula, 2) + SUBSTRING(@Fecha_Cedula, 3, 2) + LEFT(@Fecha_Cedula, 2) AS DATE);

DECLARE @Fecha_Actual DATE = GETDATE();
DECLARE @Fecha_Formato VARCHAR(255) = FORMAT(@Fecha_Actual, 'dddd dd \de MMMM \de yyyy', 'es-ES');

SELECT
    DATEDIFF(YEAR, @Fecha_nacimiento, @Fecha_Actual) AS EDAD,
    CONCAT_WS(' ', COALESCE(P.NombresCompletos, C.Nombres), COALESCE(P.ApellidosCompletos, C.Apellidos)) AS Nombres,
    C.Cedula,
    ISNULL(I.MunicipioCliente, '') AS Municipio,
    ISNULL(I.DepartamentoCliente, '') AS Departamento,
    C.MontoDesembolsado,
    C.Plazo * 4 AS NumeroSemanas,
    C.NumeroDeCuotas,
    C.MontoCuota,
    P.Profesion,
    @Fecha_Formato AS Fecha_Actual
FROM
    Credito.Cartera C
LEFT JOIN
    Credito.SolicitudCredito_V I ON C.CodigoCredito = I.CodCredito
LEFT JOIN
    (
        SELECT
            P.Nombre AS Profesion,
            D.NombresCompletos,
            D.ApellidosCompletos,
            D.Id AS IdCliente
        FROM
            Cliente.DatosGeneralesCliente D
        LEFT JOIN
            Catalogo.Profesiones P ON D.IdProfesionOficio = P.Id
    ) P ON I.IdCliente = P.IdCliente
WHERE
    C.CodigoCredito = @CodigoCredito;
GO

CREATE OR ALTER VIEW Reporte.CarteraHistorica_V
AS

SELECT
    dc.Id AS IdCliente,
    CONCAT_WS(' ', dc.NombresCompletos, dc.ApellidosCompletos) AS Cliente,
    dc.Cedula,

    h.IdCredito,

    h.IdPromotor,
    h.Promotor AS Oficial,

    s.Id AS IdSucursal,
    s.Nombre AS Sucursal,

    h.IdEstado AS IdEstadoCartera,
    h.Estado AS EstadoCartera,

    dc.DireccionDomicilio,
    dc.DireccionNegocio,

    c.MontoDesembolsado,
    c.FechaDesembolso,

    h.SaldoCapital AS SaldoCapitalCierre,
    h.SaldoIntCorriente AS SaldoInteresCierre,
    h.Saldo AS SaldoCierre,

    c.Tasa,

    cl.Clasificacion,

    /* Fecha real en que se generó el histórico */
    CAST(h.FechaGeneracion AS DATE) AS FechaGeneracion,

    /* El histórico generado hoy corresponde al cierre de ayer */
    DATEADD(
        DAY,
        -1,
        CAST(h.FechaGeneracion AS DATE)
    ) AS FechaCierre,

    /* Pagos acumulados hasta ese cierre */
    ISNULL(pg.CapitalHastaCierre, 0) AS CapitalPagadoHastaCierre,
    ISNULL(pg.InteresHastaCierre, 0) AS InteresPagadoHastaCierre,
    ISNULL(pg.TotalPagadoCierre, 0) AS TotalPagadoCierre

FROM Credito.HistorialCartera h
INNER JOIN Cliente.DatosGeneralesCliente dc ON h.IdCliente = dc.Id
INNER JOIN Credito.Cartera_V c ON h.IdCredito = c.IdCredito
INNER JOIN Catalogo.Sucursal s ON dc.IdSucursal = s.Id
LEFT JOIN Credito.ClasificacionCredito_V cl ON cl.IdCredito = h.IdCredito
OUTER APPLY
(
    SELECT
        SUM(ISNULL(p.DistPrincipal, 0)) AS CapitalHastaCierre,

        SUM(ISNULL(p.DistInteres, 0)) AS InteresHastaCierre,

        SUM(ISNULL(p.MontoRecibido, 0)) AS TotalPagadoCierre

    FROM Credito.Pagos p

    WHERE p.IdCredito = h.IdCredito
      AND p.FechaDePago <
          CAST(h.FechaGeneracion AS DATE)

      AND ISNULL(p.Anulado, 0) = 0

) pg
WHERE ISNULL(h.Promotor, '') NOT LIKE '%Credito%';
GO

CREATE OR ALTER VIEW Reporte.Clientes2_V

AS

SELECT c.NombresCompletos AS Nombres,
       c.ApellidosCompletos AS Apellidos,
	   c.Cedula,
	   col.Nombres + ' ' + col.Apellidos AS Promotor,
	   c.Celular,
	   c.DireccionDomicilio,
	   m.Nombre AS Municipio,
	   x.TotalCreditos AS CiclosDeCredito,
	   x.SaldoTotal AS SaldoTotalActual,
	   CASE WHEN x.SaldoTotal > 0 THEN 'Activo' ELSE 'Inactivo' END AS Estado
FROM Cliente.DatosGeneralesCliente c
INNER JOIN (
	SELECT IdCliente
		   ,SUM(Saldo) AS SaldoTotal
		   ,COUNT(*) AS TotalCreditos
		   --,SUM(MontoDesembolsado) AS CapitalTotal
		   --,SUM(InteresDelCredito) AS InteresTotal
	FROM Credito.Cartera
	GROUP BY IdCliente
) x ON x.IdCliente = c.Id
INNER JOIN Colaborador.DatosGeneralesColaborador col ON col.Id = c.IdPromotor
LEFT JOIN Catalogo.Municipios m ON m.Id = c.IdMunicipio;
GO

CREATE OR ALTER VIEW Reporte.ClientesInactivos

AS
SELECT
      c.Id,
      c.NombresCompletos AS Nombres,
      c.ApellidosCompletos AS Apellidos,
      c.Cedula,
      ISNULL(x.CreditosCancelados, 0) AS CreditosCancelados,
      c.Celular,
      c.IdSucursal,
      c.DireccionDomicilio,
      c.BarrioComarca,
      m.Nombre AS Municipio,
      dep.Nombre AS Departamento,
      c.IdPromotor,
      col.Nombres + ' ' + col.Apellidos AS Promotor,
      CAST(c.CreadoEn AS DATE) AS FechaDeIngreso
FROM Cliente.DatosGeneralesCliente c
INNER JOIN Catalogo.Municipios m ON m.Id = c.IdMunicipio
INNER JOIN Catalogo.Departamentos dep ON dep.Id = m.IdDepartamento
INNER JOIN Colaborador.DatosGeneralesColaborador col ON col.Id = c.IdPromotor
LEFT JOIN (
    SELECT
        IdCliente,
        COUNT(*) AS CreditosCancelados
    FROM Credito.Cartera
    WHERE Saldo <= 0
    GROUP BY IdCliente
) x ON x.IdCliente = c.Id
WHERE NOT EXISTS (
      SELECT 1
      FROM Credito.Cartera car
      WHERE car.IdCliente = c.Id
        AND car.Saldo > 0
  );
GO

CREATE OR ALTER VIEW Reporte.DatosCliente
as
SELECT
	sol.Id as IdSolicitudCredito,
    (c1.NombresCompletos + ' ' + c1.ApellidosCompletos) AS Cliente,
    c1.Celular,
    c1.Cedula,
    c1.DireccionDomicilio,
    c1.DireccionNegocio,
    c1.IdDepartamento,
    dp.Nombre AS NombreDepartamento,
    c1.IdMunicipio,
    mp.Nombre AS NombreMunicipio,
    c1.BarrioComarca,
    c1.IdProfesionOficio,
    pf.Nombre AS Profesion,
    c1.IdEstadoCivil,
    CASE
        WHEN c1.IdEstadoCivil = 1 THEN 'Casado/a'
        WHEN c1.IdEstadoCivil = 2 THEN 'Soltero/a'
        WHEN c1.IdEstadoCivil = 3 THEN 'Unión de hecho estable'
    END AS EstadoCivilDescripcion,
	ca.CodigoCredito,
	ca.MontoTotalDelCredito,
	sol.PlazoMeses,
	sol.TasaMensual,
	sol.CuotaCalculada,
	sol.NumeroCuotas,
	ca.FormaDePago,
	ca.FechaDesembolso,
	ISNULL(fp.Nombre, 'N/A') as FormaPago,
	c1.RequiereFiador,
	ca.FechaCancelacion
FROM
    Credito.SolicitudCredito sol
inner Join
	Cliente.DatosGeneralesCliente c1 on c1.Id = sol.IdCliente
INNER JOIN
	CatalogoCore.FormaPago fp on fp.Id = sol.IdFormaPago
LEFT JOIN
	Credito.Cartera ca ON ca.IdCredito = sol.Id
LEFT JOIN
    Catalogo.TipoNegocio tn ON tn.Id = c1.IdProfesionOficio
LEFT JOIN
    Catalogo.Municipios mp ON mp.Id = c1.IdMunicipio
LEFT JOIN
    Catalogo.Departamentos dp ON dp.Id = c1.IdDepartamento
LEFT JOIN
    Catalogo.Profesiones pf ON pf.Id = c1.IdProfesionOficio
GO

CREATE OR ALTER VIEW Reporte.GeoDataPorCliente

As

SELECT  c.Id AS IdCliente,
		c.Cedula,
		c.NombresCompletos AS Nombres,
		c.ApellidosCompletos AS Apellidos,
		c.IdPromotor,
		col.Nombres + ' ' + col.Apellidos AS Promotor,
		c.DireccionDomicilio,
		c.DireccionNegocio,
		d.Latitud,
		d.Longitud,
		CAST(c.CreadoEn AS DATE) AS FechaDeAlta,
		ISNULl(x.SaldoTotal, 0) AS SaldoTotalCliente
FROM Cliente.DatosGeneralesCliente c
INNER JOIN Core.GeoData d ON d.IdReferencia = c.Id
INNER JOIN Colaborador.DatosGeneralesColaborador col ON col.Id = c.IdPromotor
LEFT JOIN (
	SELECT	IdCliente,
			SUM(Saldo) AS SaldoTotal
	FROM Credito.Cartera
	GROUP BY IdCliente
) x ON x.IdCliente = c.Id;
GO

CREATE OR ALTER VIEW Reporte.PIC

AS

SELECT
	c.Id
   ,c.NombresCompletos AS Nombres
   ,c.ApellidosCompletos AS Apellidos
   ,c.Cedula
   ,(col.Nombres + ' ' + col.Apellidos) AS OficialDeCredito
   ,c.IdSucursal
   ,su.Nombre AS Sucursal
   ,CASE WHEN c.IdGenero = 1 THEN 'Masculino'
		WHEN c.IdGenero = 2 THEN 'Femenino'
	ELSE 'N/A' END Genero
   ,RIGHT(SUBSTRING(REPLACE(REPLACE(c.Cedula, '-', ''), ' ', ''), 4, 2), 2) + '-' + RIGHT(SUBSTRING(REPLACE(REPLACE(c.Cedula, '-', ''), ' ', ''), 6, 2), 2) + '-' +
	CASE
        WHEN RIGHT(SUBSTRING(REPLACE(REPLACE(c.Cedula, '-', ''), ' ', ''), 8, 2), 2) BETWEEN '00' AND '35'
        THEN '20' + RIGHT(SUBSTRING(REPLACE(REPLACE(c.Cedula, '-', ''), ' ', ''), 8, 2), 2)  -- Siglo XXI (2000-2035)
        ELSE '19' + RIGHT(SUBSTRING(REPLACE(REPLACE(c.Cedula, '-', ''), ' ', ''), 8, 2), 2)  -- Siglo XX (1925-1999)
    END AS FechaNacimiento,
	CASE WHEN c.IdEstadoCivil = 1 THEN 'Casado/a'
		  WHEN c.IdEstadoCivil = 2 THEN 'Soltero/a'
		  WHEN c.IdEstadoCivil = 3 THEN 'Unión de hecho estable'
		  ELSE '' END EstadoCivil
	,ISNULL((dc.Nombres + ' ' + dc.Apellidos), 'N/A') AS NombreConyugue
	,c.Celular
	,m.Nombre AS Municipio
	,de.Nombre AS Departamento
	,CASE WHEN c.IdTipoCasa = 1 THEN 'Propia'
		    WHEN c.IdTipoCasa = 2 THEN 'Alquilada'
		    WHEN c.IdTipoCasa = 3 THEN 'Familiar'
		    ELSE 'N/A' END TipoCasa
	,c.TiempoResidir AS MesesDeResidir
	,c.NumeroDependientes
	,p.Nombre AS Profesion
	,c.DireccionDomicilio
	,c.BarrioComarca
	,c.DireccionNegocio
FROM Cliente.DatosGeneralesCliente c
INNER JOIN Colaborador.DatosGeneralesColaborador col ON col.Id = c.IdPromotor
INNER JOIN Catalogo.Sucursal su ON su.Id = c.IdSucursal
LEFt JOIN Catalogo.Profesiones p ON p.Id = c.IdProfesionOficio
LEFT JOIN Catalogo.Municipios m ON m.Id = c.IdMunicipio
LEFT JOIN Catalogo.Departamentos de ON de.Id = m.IdDepartamento
LEFT JOIN Cliente.DatosConyugue dc ON dc.IdCliente = c.Id;
GO
