-- Aplicar después de agregar-segundos-nombres-y-edad.sql y nombres-completos-en-consultas.sql.
-- Requiere OPENJSON (compatibilidad 130+).
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'Cliente.GuardadoFichaSolicitud', N'U') IS NULL
BEGIN
    CREATE TABLE Cliente.GuardadoFichaSolicitud
    (
        UsuarioId uniqueidentifier NOT NULL,
        SolicitudGuardado uniqueidentifier NOT NULL,
        Huella binary(32) NOT NULL,
        IdCliente int NOT NULL,
        IdSolicitud int NOT NULL,
        CreadoEn datetime NOT NULL,
        CONSTRAINT PK_GuardadoFichaSolicitud PRIMARY KEY (UsuarioId, SolicitudGuardado)
    );
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes AS indice
    INNER JOIN sys.index_columns AS clave ON clave.object_id = indice.object_id AND clave.index_id = indice.index_id
    WHERE indice.object_id = OBJECT_ID(N'Cliente.DatosConyugue', N'U')
      AND indice.is_disabled = 0 AND indice.has_filter = 0 AND clave.key_ordinal = 1
      AND COL_NAME(clave.object_id, clave.column_id) = N'IdCliente'
)
    CREATE INDEX IX_DatosConyugue_IdCliente ON Cliente.DatosConyugue (IdCliente);
GO

CREATE OR ALTER PROCEDURE Cliente.GuardarFichaYSolicitud
    @Datos nvarchar(max),
    @UsuarioId uniqueidentifier,
    @Edad int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Ahora datetime = GETDATE();
    DECLARE @Operacion int, @SolicitudGuardado uniqueidentifier, @Accion varchar(20);
    DECLARE @ClienteJson nvarchar(max), @CreditoJson nvarchar(max), @GeoJson nvarchar(max);
    DECLARE @ConyugueJson nvarchar(max), @FiadorJson nvarchar(max), @NegocioJson nvarchar(max);
    DECLARE @GarantiasJson nvarchar(max), @ConsultasJson nvarchar(max), @ReferenciasJson nvarchar(max);
    DECLARE @IdCliente int, @IdSolicitud int, @IdPromotor int, @Cedula varchar(50);
    DECLARE @ColaboradorId int, @Puesto int, @SucursalUsuario int, @SucursalPromotor int;
    DECLARE @PromotorCliente int, @SucursalCliente int, @CedulaActual varchar(50);
    DECLARE @PromotorSolicitud int, @SucursalSolicitud int, @EstadoSolicitud int, @Devuelta bit;
    DECLARE @IdConyugue int, @IdFiador int, @IdNegocio int;
    DECLARE @Huella binary(32), @HuellaGuardada binary(32), @IdClienteGuardado int, @IdSolicitudGuardada int;
    DECLARE @RecursoBloqueo nvarchar(255), @ResultadoBloqueo int;
    DECLARE @Recursos TABLE (Area varchar(50), Controlador varchar(50), Accion varchar(50));
    DECLARE @Sucursales TABLE (Id int PRIMARY KEY);
    DECLARE @Cliente TABLE
    (
        Id int,
        Nombres varchar(100),
        Apellidos varchar(100),
        SegundoNombre varchar(100),
        SegundoApellido varchar(100),
        Cedula varchar(50),
        IdEstadoCivil int,
        TelefonoCasa varchar(16),
        Celular varchar(16),
        IdCompaniaCelular int,
        IdProfesionOficio int,
        IdTipoCasa int,
        TiempoResidir varchar(50),
        RequiereFiador bit,
        DireccionDomicilio varchar(500),
        IdMunicipio int,
        IdPromotor int,
        BarrioComarca varchar(300),
        IdNacionalidad int,
        IdDepartamento int,
        ExperienciaCredito varchar(200),
        IdGenero int,
        NumeroDependientes int,
        UrlUbicacion varchar(450)
    );
    DECLARE @Credito TABLE
    (
        Id int,
        FechaSolicitud datetime,
        MontoSolicitado decimal(12, 2),
        PlazoMeses decimal(6, 2),
        TasaMensual decimal(12, 4),
        MontoDeSeguro decimal(12, 2),
        IdFormaPago int,
        CuotaCalculada decimal(12, 2),
        Observaciones varchar(500),
        NumeroCuotas int,
        FecPrimeraCuotaSolicitada datetime,
        DiasCredito int,
        IdConsultaCdr int
    );

    BEGIN TRY
        IF ISNULL(ISJSON(@Datos), 0) <> 1
            THROW 51000, N'Los datos del formulario no son válidos.', 1;

        SELECT @Operacion = Operacion, @SolicitudGuardado = SolicitudGuardado, @Accion = Accion,
               @ClienteJson = Cliente, @CreditoJson = Credito, @GeoJson = GeoData
        FROM OPENJSON(@Datos)
        WITH
        (
            Operacion int,
            SolicitudGuardado uniqueidentifier,
            Accion varchar(20),
            Cliente nvarchar(max) AS JSON,
            Credito nvarchar(max) AS JSON,
            GeoData nvarchar(max) AS JSON
        );

        IF @Operacion IS NULL OR @Operacion NOT IN (1, 2, 3) OR @SolicitudGuardado IS NULL
           OR @SolicitudGuardado = '00000000-0000-0000-0000-000000000000'
           OR @Accion IS NULL OR @Accion NOT IN ('', 'u_ficha', 'prospeccion', 'represtamo', 'reestructuracion')
           OR @ClienteJson IS NULL
            THROW 51000, N'La operación de guardado no es válida.', 1;

        INSERT INTO @Cliente
        SELECT
            Id, TRIM(Nombres), TRIM(Apellidos), NULLIF(TRIM(SegundoNombre), ''), NULLIF(TRIM(SegundoApellido), ''),
            Cedula, IdEstadoCivil, TelefonoCasa, Celular, IdCompaniaCelular,
            IdProfesionOficio, IdTipoCasa, TiempoResidir, RequiereFiador, DireccionDomicilio,
            IdMunicipio, IdPromotor, BarrioComarca, IdNacionalidad, IdDepartamento, ExperienciaCredito,
            IdGenero, NumeroDependientes, UrlUbicacion
        FROM OPENJSON(@ClienteJson)
        WITH
        (
            Id int,
            Nombres varchar(100),
            Apellidos varchar(100),
            SegundoNombre varchar(100),
            SegundoApellido varchar(100),
            Cedula varchar(50),
            IdEstadoCivil int,
            TelefonoCasa varchar(16),
            Celular varchar(16),
            IdCompaniaCelular int,
            IdProfesionOficio int,
            IdTipoCasa int,
            TiempoResidir varchar(50),
            RequiereFiador bit,
            DireccionDomicilio varchar(500),
            IdMunicipio int,
            IdPromotor int,
            BarrioComarca varchar(300),
            IdNacionalidad int,
            IdDepartamento int,
            ExperienciaCredito varchar(200),
            IdGenero int,
            NumeroDependientes int,
            UrlUbicacion varchar(450)
        );

        IF EXISTS (SELECT 1 FROM @Cliente WHERE NULLIF(Nombres, '') IS NULL OR NULLIF(Apellidos, '') IS NULL)
            THROW 51000, N'El primer nombre y el primer apellido son obligatorios.', 1;

        IF EXISTS
        (
            SELECT 1 FROM @Cliente
            WHERE DATALENGTH(Nombres + ISNULL(' ' + SegundoNombre, '')) > 100
               OR DATALENGTH(Apellidos + ISNULL(' ' + SegundoApellido, '')) > 100
        )
            THROW 51000, N'Los nombres juntos y los apellidos juntos admiten hasta 100 caracteres cada uno.', 1;

        SELECT @IdCliente = Id, @IdPromotor = IdPromotor, @Cedula = Cedula FROM @Cliente;
        SELECT @ConyugueJson = JSON_QUERY(@ClienteJson, '$.Conyugue');
        IF @CreditoJson IS NOT NULL
        BEGIN
            INSERT INTO @Credito
            SELECT
                Id, FechaSolicitud, MontoSolicitado, PlazoMeses, TasaMensual, MontoDeSeguro, IdFormaPago,
                CuotaCalculada, Observaciones, NumeroCuotas, FecPrimeraCuotaSolicitada, DiasCredito,
                IdConsultaCdr
            FROM OPENJSON(@CreditoJson)
            WITH
            (
                Id int,
                FechaSolicitud datetime,
                MontoSolicitado decimal(12, 2),
                PlazoMeses decimal(6, 2),
                TasaMensual decimal(12, 4),
                MontoDeSeguro decimal(12, 2),
                IdFormaPago int,
                CuotaCalculada decimal(12, 2),
                Observaciones varchar(500),
                NumeroCuotas int,
                FecPrimeraCuotaSolicitada datetime,
                DiasCredito int,
                IdConsultaCdr int
            );

            SELECT @IdSolicitud = Id FROM @Credito;
            SELECT @FiadorJson = Fiador, @NegocioJson = Negocio, @GarantiasJson = Garantias,
                   @ConsultasJson = ConsultaCrediticia, @ReferenciasJson = ReferenciasPersonales
            FROM OPENJSON(@CreditoJson)
            WITH
            (
                Fiador nvarchar(max) AS JSON,
                Negocio nvarchar(max) AS JSON,
                Garantias nvarchar(max) AS JSON,
                ConsultaCrediticia nvarchar(max) AS JSON,
                ReferenciasPersonales nvarchar(max) AS JSON
            );
        END;

        IF @IdCliente IS NULL OR @IdPromotor IS NULL OR @IdPromotor <= 0 OR NULLIF(TRIM(@Cedula), '') IS NULL
           OR (@Operacion = 1 AND (@IdCliente <> 0 OR ISNULL(@IdSolicitud, -1) <> 0 OR @Accion NOT IN ('', 'prospeccion')))
           OR (@Operacion = 2 AND (@IdCliente <= 0 OR ISNULL(@IdSolicitud, -1) <> 0 OR @Accion NOT IN ('', 'represtamo', 'reestructuracion')))
           OR (@Operacion = 3 AND (@IdCliente <= 0 OR (@Accion = 'u_ficha' AND @CreditoJson IS NOT NULL)
               OR (@Accion <> 'u_ficha' AND ISNULL(@IdSolicitud, 0) <= 0)))
            THROW 51000, N'El cliente y la solicitud no corresponden a la operación seleccionada.', 1;

        IF @CreditoJson IS NOT NULL AND NOT EXISTS
        (
            SELECT 1 FROM @Credito
            WHERE MontoSolicitado IS NOT NULL AND PlazoMeses IS NOT NULL AND TasaMensual IS NOT NULL
              AND MontoDeSeguro IS NOT NULL AND CuotaCalculada IS NOT NULL AND IdFormaPago > 0
        )
            THROW 51000, N'Complete las condiciones de crédito.', 1;

        SELECT @ColaboradorId = Id, @Puesto = Puesto, @SucursalUsuario = Sucursal
        FROM Colaborador.DatosGeneralesColaborador_V
        WHERE UserId = @UsuarioId AND Estado = 1;

        IF @ColaboradorId IS NULL OR @Puesto IS NULL OR @Puesto NOT BETWEEN 1 AND 9
            THROW 51001, N'No tiene acceso para guardar el formulario de cliente.', 1;

        -- Alcance del listado de clientes: regional por sucursales asignadas y puestos de sucursal por su sede.
        IF @Puesto = 9
            INSERT INTO @Sucursales (Id)
            SELECT DISTINCT IdSucursal
            FROM Colaborador.SucursalesAsignadasGerenteRegional
            WHERE IdGerente = @ColaboradorId AND Activo = 1;
        ELSE IF @Puesto IN (3, 5, 6, 8) AND @SucursalUsuario IS NOT NULL
            INSERT INTO @Sucursales (Id) VALUES (@SucursalUsuario);

        SELECT @SucursalPromotor = Sucursal
        FROM Colaborador.DatosGeneralesColaborador_V
        WHERE Id = @IdPromotor AND Estado = 1 AND (Puesto IN (1, 6, 7) OR GestionaCreditos = 1);

        IF @SucursalPromotor IS NULL
           OR (@Puesto IN (3, 5, 8, 9) AND NOT EXISTS (SELECT 1 FROM @Sucursales WHERE Id = @SucursalPromotor))
           OR (@Puesto IN (1, 6, 7) AND @IdPromotor <> @ColaboradorId)
            THROW 51001, N'El promotor seleccionado está fuera de su alcance.', 1;

        IF @Accion = 'u_ficha'
            INSERT INTO @Recursos VALUES ('Cliente', 'Home', 'Index');
        ELSE IF @Accion = 'prospeccion'
            INSERT INTO @Recursos VALUES ('Cliente', 'Prospecciones', 'Index'), ('Cliente', 'Prospecciones', 'Seguimiento');
        ELSE IF @Accion = 'represtamo'
            INSERT INTO @Recursos VALUES ('Credit', 'Bandejas', 'Represtamo'), ('Credit', 'Bandejas', 'ReprestamoInactivo'),
                                         ('Reports', 'Credito', 'ClientesParaReprestamo');
        ELSE IF @Accion = 'reestructuracion'
            INSERT INTO @Recursos VALUES ('Credit', 'Bandejas', 'Reestructuracion');
        ELSE
            INSERT INTO @Recursos VALUES ('Cliente', 'Home', 'Edit');

        SET @Huella = HASHBYTES('SHA2_256', @Datos);

        BEGIN TRANSACTION;

        -- Serializa los reintentos de un mismo formulario sin bloquear rangos del índice de guardados.
        SET @RecursoBloqueo = CONCAT(N'Cliente.GuardarFichaYSolicitud:', @UsuarioId, N':', @SolicitudGuardado);
        EXEC @ResultadoBloqueo = sys.sp_getapplock
            @Resource = @RecursoBloqueo, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;

        IF @ResultadoBloqueo < 0
            THROW 51003, N'Ya se está procesando este guardado. Vuelva a intentar desde la misma pantalla.', 1;

        SELECT @HuellaGuardada = Huella, @IdClienteGuardado = IdCliente, @IdSolicitudGuardada = IdSolicitud
        FROM Cliente.GuardadoFichaSolicitud
        WHERE UsuarioId = @UsuarioId AND SolicitudGuardado = @SolicitudGuardado;

        IF @IdCliente > 0 OR @IdClienteGuardado IS NOT NULL
        BEGIN
            SELECT @PromotorCliente = IdPromotor, @SucursalCliente = IdSucursal, @CedulaActual = Cedula
            FROM Cliente.DatosGeneralesCliente WITH (UPDLOCK)
            WHERE Id = COALESCE(@IdClienteGuardado, @IdCliente);

            IF @PromotorCliente IS NULL
               OR (@Puesto IN (3, 5, 6, 8, 9) AND NOT EXISTS (SELECT 1 FROM @Sucursales WHERE Id = @SucursalCliente))
               OR (@Puesto IN (1, 7) AND @PromotorCliente <> @ColaboradorId)
                THROW 51001, N'El cliente no existe o está fuera de su alcance.', 1;
        END;

        IF COALESCE(NULLIF(@IdSolicitud, 0), @IdSolicitudGuardada, 0) > 0
        BEGIN
            SELECT @PromotorSolicitud = IdPromotor, @SucursalSolicitud = COALESCE(IdSucursal, @SucursalCliente),
                   @EstadoSolicitud = IdEstado, @Devuelta = Devuelta
            FROM Credito.SolicitudCredito WITH (UPDLOCK)
            WHERE Id = COALESCE(NULLIF(@IdSolicitud, 0), @IdSolicitudGuardada)
              AND IdCliente = COALESCE(@IdClienteGuardado, @IdCliente);

            IF @PromotorSolicitud IS NULL
               OR (@Puesto IN (3, 5, 6, 8, 9) AND NOT EXISTS (SELECT 1 FROM @Sucursales WHERE Id = @SucursalSolicitud))
               OR (@Puesto IN (1, 7) AND @PromotorSolicitud <> @ColaboradorId)
                THROW 51001, N'La solicitud no pertenece al cliente o está fuera de su alcance.', 1;

            IF @Operacion = 3 AND @Accion = '' AND @EstadoSolicitud = 1
            BEGIN
                INSERT INTO @Recursos VALUES
                    ('Credit', 'Bandejas', CASE WHEN @Devuelta = 1 THEN 'Devueltos' ELSE 'Pendientes' END);
                -- Guardar una solicitud devuelta desmarca Devuelta.
                IF @HuellaGuardada = @Huella AND ISNULL(@Devuelta, 0) = 0
                    INSERT INTO @Recursos VALUES ('Credit', 'Bandejas', 'Devueltos');
            END;
        END;

        IF NOT EXISTS
        (
            SELECT 1
            FROM Core.PermisosUsuario_V AS permiso
            INNER JOIN @Recursos AS recurso ON recurso.Area = permiso.Area
                AND recurso.Controlador = permiso.Controlador AND recurso.Accion = permiso.Accion
            WHERE permiso.GuidUserId = @UsuarioId AND permiso.IdEstadoProceso = 1
        )
            THROW 51001, N'No tiene acceso al recurso para guardar esta operación.', 1;

        IF @HuellaGuardada IS NOT NULL
        BEGIN
            IF @HuellaGuardada <> @Huella
                THROW 51002, N'Esta solicitud de guardado ya se procesó con otros datos. Recargue la pantalla antes de seguir.', 1;

            COMMIT TRANSACTION;
            SELECT 200 AS Codigo, N'Registro guardado correctamente.' AS Message, @IdClienteGuardado AS Id,
                   @IdSolicitudGuardada AS IdSolicitud, CAST(1 AS bit) AS Reintento;
            RETURN;
        END;

        IF (@Operacion = 1 OR @Cedula <> @CedulaActual) AND EXISTS
        (
            SELECT 1
            FROM Cliente.DatosGeneralesCliente WITH (UPDLOCK, HOLDLOCK)
            WHERE Cedula = @Cedula AND Id <> @IdCliente
        )
            THROW 51002, N'La cédula ya está registrada para otro cliente.', 1;

        IF @Operacion = 1
        BEGIN
            INSERT INTO Cliente.DatosGeneralesCliente
            (
                GuidId, Nombres, Apellidos, SegundoNombre, SegundoApellido, Edad, Cedula, IdEstadoCivil, TelefonoCasa, Celular,
                IdCompaniaCelular, IdProfesionOficio, IdTipoCasa, TiempoResidir, RequiereFiador,
                DireccionDomicilio, IdMunicipio, BarrioComarca, IdNacionalidad, IdDepartamento,
                ExperienciaCredito, IdGenero, NumeroDependientes, UrlUbicacion, IdPromotor, IdSucursal,
                IdEstado, IdCreadoPor, CreadoEn, IdModificadoPor, ModificadoEn
            )
            SELECT
                NEWID(), datos.Nombres, datos.Apellidos, datos.SegundoNombre, datos.SegundoApellido, @Edad,
                datos.Cedula, datos.IdEstadoCivil,
                NULLIF(datos.TelefonoCasa, ''), datos.Celular, datos.IdCompaniaCelular, datos.IdProfesionOficio,
                datos.IdTipoCasa, NULLIF(datos.TiempoResidir, ''), datos.RequiereFiador, datos.DireccionDomicilio,
                datos.IdMunicipio, NULLIF(datos.BarrioComarca, ''), datos.IdNacionalidad, datos.IdDepartamento,
                NULLIF(datos.ExperienciaCredito, ''), datos.IdGenero, datos.NumeroDependientes, NULLIF(datos.UrlUbicacion, ''),
                @IdPromotor, @SucursalPromotor, 1, @UsuarioId, @Ahora, @UsuarioId, @Ahora
            FROM @Cliente AS datos;
            SET @IdCliente = CONVERT(int, SCOPE_IDENTITY());
        END
        ELSE
        BEGIN
            UPDATE destino
            SET Nombres = datos.Nombres,
                Apellidos = datos.Apellidos,
                SegundoNombre = CASE WHEN @Edad IS NULL THEN destino.SegundoNombre ELSE datos.SegundoNombre END,
                SegundoApellido = CASE WHEN @Edad IS NULL THEN destino.SegundoApellido ELSE datos.SegundoApellido END,
                Edad = CASE WHEN @Edad IS NULL AND datos.Cedula = destino.Cedula THEN destino.Edad ELSE @Edad END,
                Cedula = datos.Cedula,
                IdEstadoCivil = datos.IdEstadoCivil,
                TelefonoCasa = NULLIF(datos.TelefonoCasa, ''),
                Celular = datos.Celular,
                IdCompaniaCelular = datos.IdCompaniaCelular,
                IdProfesionOficio = datos.IdProfesionOficio,
                IdTipoCasa = datos.IdTipoCasa,
                TiempoResidir = NULLIF(datos.TiempoResidir, ''),
                RequiereFiador = datos.RequiereFiador,
                DireccionDomicilio = datos.DireccionDomicilio,
                IdMunicipio = datos.IdMunicipio,
                BarrioComarca = NULLIF(datos.BarrioComarca, ''),
                IdNacionalidad = datos.IdNacionalidad,
                IdDepartamento = datos.IdDepartamento,
                ExperienciaCredito = NULLIF(datos.ExperienciaCredito, ''),
                IdGenero = datos.IdGenero,
                NumeroDependientes = datos.NumeroDependientes,
                UrlUbicacion = NULLIF(datos.UrlUbicacion, ''),
                IdPromotor = @IdPromotor,
                IdSucursal = @SucursalPromotor,
                IdModificadoPor = @UsuarioId,
                ModificadoEn = @Ahora
            FROM Cliente.DatosGeneralesCliente AS destino
            CROSS JOIN @Cliente AS datos
            WHERE destino.Id = @IdCliente;
        END;

        -- Los datos opcionales del cónyuge se guardan con el ID obtenido del cliente.
        SELECT TOP (1) @IdConyugue = Id FROM Cliente.DatosConyugue WHERE IdCliente = @IdCliente ORDER BY Id;

        IF @IdConyugue IS NULL
        BEGIN
            INSERT INTO Cliente.DatosConyugue
            (
                IdCliente, Nombres, Apellidos, Cedula, LugarTrabajo, IngresosMensuales, Puesto, Celular,
                IdCreadoPor, CreadoEn, IdModificadoPor, ModificadoEn
            )
            SELECT
                @IdCliente, NULLIF(TRIM(datos.Nombres), ''), NULLIF(TRIM(datos.Apellidos), ''),
                NULLIF(TRIM(datos.Cedula), ''), NULLIF(TRIM(datos.LugarTrabajo), ''),
                datos.IngresosMensuales, NULLIF(TRIM(datos.Puesto), ''), NULLIF(TRIM(datos.Celular), ''),
                @UsuarioId, @Ahora, @UsuarioId, @Ahora
            FROM OPENJSON(COALESCE(@ConyugueJson, N'{}'))
            WITH
            (
                Nombres varchar(100),
                Apellidos varchar(100),
                Cedula varchar(20),
                LugarTrabajo varchar(200),
                IngresosMensuales decimal(12, 2),
                Puesto varchar(100),
                Celular varchar(16)
            ) AS datos;
        END
        ELSE
        BEGIN
            UPDATE destino
            SET Nombres = NULLIF(TRIM(datos.Nombres), ''),
                Apellidos = NULLIF(TRIM(datos.Apellidos), ''),
                Cedula = NULLIF(TRIM(datos.Cedula), ''),
                LugarTrabajo = NULLIF(TRIM(datos.LugarTrabajo), ''),
                IngresosMensuales = datos.IngresosMensuales,
                Puesto = NULLIF(TRIM(datos.Puesto), ''),
                Celular = NULLIF(TRIM(datos.Celular), ''),
                IdModificadoPor = @UsuarioId,
                ModificadoEn = @Ahora
            FROM Cliente.DatosConyugue AS destino
            CROSS JOIN OPENJSON(COALESCE(@ConyugueJson, N'{}'))
            WITH
            (
                Nombres varchar(100),
                Apellidos varchar(100),
                Cedula varchar(20),
                LugarTrabajo varchar(200),
                IngresosMensuales decimal(12, 2),
                Puesto varchar(100),
                Celular varchar(16)
            ) AS datos
            WHERE destino.Id = @IdConyugue;
        END;

        IF @Operacion IN (1, 2)
        BEGIN
            INSERT INTO Credito.SolicitudCredito
            (
                GuidId, IdCliente, IdPromotor, IdSucursal, IdEstado, FechaSolicitud, MontoSolicitado,
                PlazoMeses, TasaMensual, MontoDeSeguro, IdFormaPago, CuotaCalculada, Observaciones,
                NumeroCuotas, FecPrimeraCuotaSolicitada, DiasCredito, IdConsultaCdr,
                MontoSolicitudOriginal, TipoCredito, IdCreadoPor, CreadoEn, IdModificadoPor, ModificadoEn
            )
            SELECT
                NEWID(), @IdCliente, @IdPromotor, @SucursalPromotor, 1, datos.FechaSolicitud,
                datos.MontoSolicitado, datos.PlazoMeses, datos.TasaMensual, datos.MontoDeSeguro,
                datos.IdFormaPago, datos.CuotaCalculada, NULLIF(datos.Observaciones, ''), datos.NumeroCuotas,
                datos.FecPrimeraCuotaSolicitada, ISNULL(datos.DiasCredito, 0), datos.IdConsultaCdr,
                datos.MontoSolicitado,
                CASE WHEN @Accion IN ('represtamo', 'reestructuracion') THEN UPPER(@Accion) ELSE 'N/A' END,
                @UsuarioId, @Ahora, @UsuarioId, @Ahora
            FROM @Credito AS datos;
            SET @IdSolicitud = CONVERT(int, SCOPE_IDENTITY());
        END
        ELSE IF @IdSolicitud > 0
        BEGIN
            UPDATE destino
            SET FechaSolicitud = datos.FechaSolicitud,
                MontoSolicitado = datos.MontoSolicitado,
                PlazoMeses = datos.PlazoMeses,
                TasaMensual = datos.TasaMensual,
                MontoDeSeguro = datos.MontoDeSeguro,
                IdFormaPago = datos.IdFormaPago,
                CuotaCalculada = datos.CuotaCalculada,
                Observaciones = datos.Observaciones,
                NumeroCuotas = datos.NumeroCuotas,
                FecPrimeraCuotaSolicitada = datos.FecPrimeraCuotaSolicitada,
                DiasCredito = ISNULL(datos.DiasCredito, 0),
                IdConsultaCdr = datos.IdConsultaCdr,
                IdPromotor = @IdPromotor,
                IdSucursal = @SucursalPromotor,
                Devuelta = 0,
                IdModificadoPor = @UsuarioId,
                ModificadoEn = @Ahora
            FROM Credito.SolicitudCredito AS destino
            CROSS JOIN @Credito AS datos
            WHERE destino.Id = @IdSolicitud;
        END;

        IF @IdSolicitud > 0
        BEGIN
            IF @Operacion = 3
            BEGIN
                SELECT TOP (1) @IdFiador = Id FROM Credito.DatosDelFiador
                WHERE IdSolicitudCredito = @IdSolicitud AND IdCliente = @IdCliente ORDER BY Id;

                SELECT TOP (1) @IdNegocio = Id FROM Credito.DatosDelNegocio
                WHERE IdSolicitudCredito = @IdSolicitud AND IdCliente = @IdCliente ORDER BY Id;
            END;

            IF @Operacion IN (1, 2)
            BEGIN
                INSERT INTO Credito.DatosDelFiador
                (
                    IdSolicitudCredito, IdCliente, Nombres, Apellidos, Cedula, LugarTrabajo,
                    IngresosMensuales, Puesto, DireccionDomiciliar, IdEstadoCivil, IdMunicipio,
                    IdDepartamento, Celular, IdCreadoPor, CreadoEn, IdModificadoPor, ModificadoEn
                )
                SELECT
                    @IdSolicitud, @IdCliente, NULLIF(datos.Nombres, ''), NULLIF(datos.Apellidos, ''), NULLIF(datos.Cedula, ''),
                    NULLIF(datos.LugarTrabajo, ''), datos.IngresosMensuales, NULLIF(datos.Puesto, ''), NULLIF(datos.DireccionDomiciliar, ''),
                    datos.IdEstadoCivil, datos.IdMunicipio, datos.IdDepartamento, NULLIF(datos.Celular, ''),
                    @UsuarioId, @Ahora, @UsuarioId, @Ahora
                FROM OPENJSON(@FiadorJson)
                WITH
                (
                    Nombres varchar(100),
                    Apellidos varchar(100),
                    Cedula varchar(50),
                    LugarTrabajo varchar(100),
                    IngresosMensuales decimal(12, 2),
                    Puesto varchar(100),
                    DireccionDomiciliar varchar(500),
                    IdEstadoCivil int,
                    IdMunicipio int,
                    IdDepartamento int,
                    Celular varchar(16)
                ) AS datos;

                INSERT INTO Credito.DatosDelNegocio
                (
                    IdSolicitudCredito, IdCliente, IdTipoNegocio, Antiguedad, IdActividadEconomica,
                    DireccionNegocio, IdCreadoPor, CreadoEn, IdModificadoPor, ModificadoEn
                )
                SELECT
                    @IdSolicitud, @IdCliente, datos.IdTipoNegocio, NULLIF(datos.Antiguedad, ''),
                    datos.IdActividadEconomica, NULLIF(datos.DireccionNegocio, ''), @UsuarioId, @Ahora, @UsuarioId,
                    @Ahora
                FROM OPENJSON(@NegocioJson)
                WITH
                (
                    IdTipoNegocio int,
                    Antiguedad varchar(50),
                    IdActividadEconomica int,
                    DireccionNegocio varchar(500)
                ) AS datos;
            END
            ELSE
            BEGIN
                UPDATE destino
                SET Nombres = NULLIF(datos.Nombres, ''),
                    Apellidos = NULLIF(datos.Apellidos, ''),
                    Cedula = NULLIF(datos.Cedula, ''),
                    LugarTrabajo = NULLIF(datos.LugarTrabajo, ''),
                    IngresosMensuales = datos.IngresosMensuales,
                    Puesto = NULLIF(datos.Puesto, ''),
                    DireccionDomiciliar = NULLIF(datos.DireccionDomiciliar, ''),
                    IdEstadoCivil = datos.IdEstadoCivil,
                    IdMunicipio = datos.IdMunicipio,
                    IdDepartamento = datos.IdDepartamento,
                    Celular = NULLIF(datos.Celular, ''),
                    IdModificadoPor = @UsuarioId,
                    ModificadoEn = @Ahora
                FROM Credito.DatosDelFiador AS destino
                CROSS JOIN OPENJSON(@FiadorJson)
                WITH
                (
                    Nombres varchar(100),
                    Apellidos varchar(100),
                    Cedula varchar(50),
                    LugarTrabajo varchar(100),
                    IngresosMensuales decimal(12, 2),
                    Puesto varchar(100),
                    DireccionDomiciliar varchar(500),
                    IdEstadoCivil int,
                    IdMunicipio int,
                    IdDepartamento int,
                    Celular varchar(16)
                ) AS datos
                WHERE destino.Id = @IdFiador;

                UPDATE destino
                SET IdTipoNegocio = datos.IdTipoNegocio,
                    Antiguedad = NULLIF(datos.Antiguedad, ''),
                    IdActividadEconomica = datos.IdActividadEconomica,
                    DireccionNegocio = NULLIF(datos.DireccionNegocio, ''),
                    IdModificadoPor = @UsuarioId,
                    ModificadoEn = @Ahora
                FROM Credito.DatosDelNegocio AS destino
                CROSS JOIN OPENJSON(@NegocioJson)
                WITH
                (
                    IdTipoNegocio int,
                    Antiguedad varchar(50),
                    IdActividadEconomica int,
                    DireccionNegocio varchar(500)
                ) AS datos
                WHERE destino.Id = @IdNegocio;
            END;

            -- En edición, una lista de garantías o CDR vacía conserva la lista guardada.
            IF EXISTS (SELECT 1 FROM OPENJSON(@GarantiasJson))
            BEGIN
                IF @Operacion = 3
                    DELETE FROM Credito.Garantias WHERE IdCredito = @IdSolicitud;

                INSERT INTO Credito.Garantias
                (
                    IdCredito, Descripcion, Marca, Modelo, Serie, Color, ValorCliente, ValorInstitucion,
                    CreadoEn
                )
                SELECT
                    @IdSolicitud, datos.Descripcion, datos.Marca, datos.Modelo, datos.Serie, datos.Color,
                    ISNULL(datos.ValorCliente, 0), ISNULL(datos.ValorInstitucion, 0), @Ahora
                FROM OPENJSON(@GarantiasJson)
                WITH
                (
                    Descripcion varchar(300),
                    Marca varchar(300),
                    Modelo varchar(100),
                    Serie varchar(100),
                    Color varchar(50),
                    ValorCliente decimal(12, 2),
                    ValorInstitucion decimal(12, 2)
                ) AS datos;
            END;

            IF EXISTS (SELECT 1 FROM OPENJSON(@ConsultasJson))
            BEGIN
                IF @Operacion = 3
                    DELETE FROM Credito.ConsultaCrediticia WHERE IdCredito = @IdSolicitud;

                INSERT INTO Credito.ConsultaCrediticia
                (
                    IdCredito, Entidad, Departamento, TipoDeCredito, FechaDesembolso, MontoAprobado,
                    PlazoEnMeses, FormaDePago, SaldoActual, EstadoDelCredito, TipoDeObligacion,
                    MontoVencido, DiasMora, CreadoEn
                )
                SELECT
                    @IdSolicitud, NULLIF(datos.Entidad, ''), NULLIF(datos.Departamento, ''), NULLIF(datos.TipoDeCredito, ''),
                    datos.FechaDesembolso, datos.MontoAprobado, datos.PlazoEnMeses, NULLIF(datos.FormaDePago, ''),
                    datos.SaldoActual, NULLIF(datos.EstadoDelCredito, ''), NULLIF(datos.TipoDeObligacion, ''),
                    datos.MontoVencido, datos.DiasMora, @Ahora
                FROM OPENJSON(@ConsultasJson)
                WITH
                (
                    Entidad varchar(300),
                    Departamento varchar(50),
                    TipoDeCredito varchar(50),
                    FechaDesembolso date,
                    MontoAprobado decimal(12, 2),
                    PlazoEnMeses int,
                    FormaDePago varchar(50),
                    SaldoActual decimal(12, 2),
                    EstadoDelCredito varchar(50),
                    TipoDeObligacion varchar(50),
                    MontoVencido decimal(12, 2),
                    DiasMora int
                ) AS datos;
            END;

            -- Una lista vacía de referencias limpia las referencias de esa solicitud.
            IF @Operacion = 3
                DELETE FROM Credito.ReferenciasPersonales WHERE IdSolicitudCredito = @IdSolicitud;

            INSERT INTO Credito.ReferenciasPersonales
            (
                IdSolicitudCredito, Nombres, Apellidos, Celular, Direccion, IdCreadoPor, CreadoEn,
                IdModificadoPor, ModificadoEn
            )
            SELECT
                @IdSolicitud, datos.Nombres, NULLIF(datos.Apellidos, ''), NULLIF(datos.Celular, ''), NULLIF(datos.Direccion, ''), @UsuarioId,
                @Ahora, @UsuarioId, @Ahora
            FROM OPENJSON(@ReferenciasJson)
            WITH
            (
                Nombres nvarchar(200),
                Apellidos nvarchar(200),
                Celular nvarchar(20),
                Direccion nvarchar(310)
            ) AS datos
            WHERE NULLIF(TRIM(datos.Nombres), N'') IS NOT NULL;
        END;

        IF @Operacion IN (1, 2)
            EXEC Credito.PostCreateCredito @IdCredito = @IdSolicitud;
        ELSE
        BEGIN
            -- El procedimiento devuelve un result set que no forma parte de la respuesta del formulario.
            DECLARE @CambioPromotor TABLE (IdCliente int);
            INSERT INTO @CambioPromotor (IdCliente)
            EXEC Credito.CambiarPromotor @IdCliente = @IdCliente;

            EXEC Credito.SincronizarDesembolsosDelDia;
            IF XACT_STATE() <> 1
                THROW 51003, N'No se pudo completar la sincronización de desembolsos.', 1;
        END;

        IF @Operacion = 1 AND @GeoJson IS NOT NULL
        BEGIN
            INSERT INTO Core.GeoData (Latitud, Longitud, IdProcesoSistema, IdReferencia, CreadoEn, IdCreadoPor)
            SELECT Latitud, Longitud, 2, @IdCliente, @Ahora, @UsuarioId
            FROM OPENJSON(@GeoJson) WITH (Latitud varchar(50), Longitud varchar(50));
        END;

        -- La pantalla redirige y notifica una solicitud nueva solo si recibe su ID.
        SET @IdSolicitud = CASE WHEN @Operacion IN (1, 2) THEN @IdSolicitud ELSE 0 END;

        INSERT INTO Cliente.GuardadoFichaSolicitud (UsuarioId, SolicitudGuardado, Huella, IdCliente, IdSolicitud, CreadoEn)
        VALUES (@UsuarioId, @SolicitudGuardado, @Huella, @IdCliente, @IdSolicitud, @Ahora);

        COMMIT TRANSACTION;

        SELECT 200 AS Codigo, N'Registro guardado correctamente.' AS Message, @IdCliente AS Id,
               @IdSolicitud AS IdSolicitud, CAST(0 AS bit) AS Reintento;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0
            ROLLBACK TRANSACTION;

        IF ERROR_NUMBER() NOT IN (51000, 51001, 51002)
            THROW;

        SELECT CASE ERROR_NUMBER() WHEN 51001 THEN 403 WHEN 51002 THEN 409 ELSE 400 END AS Codigo,
               ERROR_MESSAGE() AS Message, 0 AS Id, 0 AS IdSolicitud, CAST(0 AS bit) AS Reintento;
    END CATCH;
END;
GO
