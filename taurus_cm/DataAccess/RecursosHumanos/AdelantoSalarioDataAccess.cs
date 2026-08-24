using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using taurus_cm.Models.RecursosHumanos.ViewModel;
using taurus_data.Constants;
using taurus_data.Interfaces;
using taurus_data.Models.Database;
using taurus_data.Models.Vendor;

namespace taurus_cm.DataAccess.RecursosHumanos
{
    public class AdelantoSalarioDataAccess
    {
        private readonly credit_managerContext _context;
        private readonly IApplicationUser _applicationUser;

        public AdelantoSalarioDataAccess(
            credit_managerContext context,
            IApplicationUser applicationUser)
        {
            _context = context;
            _applicationUser = applicationUser;
        }

        public async Task<DeduccionesAdelantoSalarioViewModel> ObtenerInicioAsync(int? sucursalTrabajoId, DateTime? fechaProceso)
        {
            var empleadoIds = await ObtenerEmpleadoIdsVisiblesAsync();
            var cajaIdsVisibles = await ObtenerCajaIdsVisiblesAsync();
            var usuario = ObtenerUsuarioActual();
            var puedeGestionar = PuedeGestionarAdelantos(usuario.IdPuesto);
            var puedeSolicitar = PuedeSolicitarAdelantos(usuario.IdPuesto);
            var puedeConfirmarCaja = PuedeConfirmarCajaAdelantos(usuario.IdPuesto);
            var fechaConsulta = (fechaProceso ?? DateTime.Today).Date;

            var modelo = new DeduccionesAdelantoSalarioViewModel
            {
                SucursalTrabajoId = sucursalTrabajoId,
                FechaProceso = fechaConsulta,
                PuedeCrearRegistro = puedeSolicitar,
                PuedeAprobarSolicitud = puedeGestionar,
                PuedeRechazarSolicitud = puedeGestionar,
                Sucursales = await _context.Sucursal
                    .AsNoTracking()
                    .OrderBy(x => x.Nombre)
                    .Select(x => new DeduccionSucursalFiltroViewModel
                    {
                        Id = x.Id,
                        Nombre = x.Nombre ?? string.Empty
                    })
                    .ToListAsync(),
                CajasDisponibles = await ObtenerCajasDisponiblesAsync()
            };

            if (empleadoIds.Count == 0)
                return modelo;

            var filas = await _context.SqlQueryAsync<DeduccionAdelantoSalarioRowViewModel>(
                "EXEC RH.SP_ProyectarAdelantoSalario @FechaProceso, @SucursalTrabajoId, @EmpleadoId",
                new object[]
                {
                    new SqlParameter("@FechaProceso", fechaConsulta),
                    new SqlParameter("@SucursalTrabajoId", (object?)sucursalTrabajoId ?? DBNull.Value),
                    new SqlParameter("@EmpleadoId", DBNull.Value)
                });

            modelo.Empleados = filas
                .Where(x => empleadoIds.Contains(x.EmpleadoId))
                .OrderBy(x => x.Sucursal)
                .ThenBy(x => x.Cargo)
                .ThenBy(x => x.NombreEmpleado)
                .ToList();

            var primeraFila = modelo.Empleados.FirstOrDefault();
            modelo.FechaInicio = primeraFila?.FechaInicio;
            modelo.FechaFin = primeraFila?.FechaFin;

            return modelo;
        }

        public async Task<AdelantoSalarioEmpleadoDetalleViewModel> ObtenerDetalleEmpleadoAsync(int empleadoId)
        {
            if (!await PuedeVerEmpleadoAsync(empleadoId))
                throw new UnauthorizedAccessException("No tienes permisos para consultar este colaborador.");

            var usuario = ObtenerUsuarioActual();
            var puedeGestionar = PuedeGestionarAdelantos(usuario.IdPuesto);
            var puedeSolicitar = PuedeSolicitarAdelantos(usuario.IdPuesto);
            var puedeConfirmarCaja = PuedeConfirmarCajaAdelantos(usuario.IdPuesto);

            var empleado = await _context.Empleados
                .Include(x => x.Cargo)
                .AsNoTracking()
                .Where(x => x.Id == empleadoId)
                .Select(x => new
                {
                    x.Id,
                    x.CodigoEmpleado,
                    x.Nombres,
                    x.Apellidos,
                    Cargo = x.Cargo != null ? x.Cargo.Nombre : null,
                    x.SucursalTrabajoId,
                    x.FechaIngreso,
                    x.SalarioBase,
                    x.Bonofijo
                })
                .FirstOrDefaultAsync();

            if (empleado == null)
                throw new InvalidOperationException("El colaborador no existe.");

            var sucursal = empleado.SucursalTrabajoId.HasValue
                ? await _context.Sucursal
                    .AsNoTracking()
                    .Where(x => x.Id == empleado.SucursalTrabajoId.Value)
                    .Select(x => x.Nombre)
                    .FirstOrDefaultAsync()
                : null;

            var registros = await ObtenerRegistrosAsync(
                new HashSet<int> { empleadoId },
                new HashSet<int>(),
                null,
                null,
                null,
                puedeGestionar,
                puedeConfirmarCaja);

            return new AdelantoSalarioEmpleadoDetalleViewModel
            {
                EmpleadoId = empleado.Id,
                CodigoEmpleado = empleado.CodigoEmpleado ?? string.Empty,
                NombreEmpleado = $"{empleado.Nombres} {empleado.Apellidos}".Trim(),
                Cargo = empleado.Cargo ?? "Sin cargo",
                Sucursal = sucursal ?? "Sin sucursal",
                FechaIngreso = empleado.FechaIngreso,
                SalarioBase = empleado.SalarioBase,
                BonoFijo = empleado.Bonofijo ?? 0,
                Sucursales = await _context.Sucursal
                    .AsNoTracking()
                    .OrderBy(x => x.Nombre)
                    .Select(x => new DeduccionSucursalFiltroViewModel
                    {
                        Id = x.Id,
                        Nombre = x.Nombre ?? string.Empty
                    })
                    .ToListAsync(),
                CajasDisponibles = await ObtenerCajasDisponiblesAsync(),
                PuedeCrearRegistro = puedeSolicitar,
                PuedeInactivarRegistro = puedeGestionar,
                PuedeAprobarSolicitud = puedeGestionar,
                PuedeRechazarSolicitud = puedeGestionar,
                Registros = registros
            };
        }

        public async Task<AdelantoSalarioHistorialViewModel> ObtenerHistorialAsync(int? sucursalTrabajoId, string? estadoCodigo, DateTime? fechaInicio, DateTime? fechaFin)
        {
            var empleadoIds = await ObtenerEmpleadoIdsVisiblesAsync();
            var cajaIdsVisibles = await ObtenerCajaIdsVisiblesAsync();
            var usuario = ObtenerUsuarioActual();
            var puedeGestionar = PuedeGestionarAdelantos(usuario.IdPuesto);
            var puedeConfirmarCaja = PuedeConfirmarCajaAdelantos(usuario.IdPuesto);
            var soloConfirmaCaja = puedeConfirmarCaja && !puedeGestionar;
            var estadoNormalizado = string.IsNullOrWhiteSpace(estadoCodigo)
                ? null
                : estadoCodigo.Trim().ToUpperInvariant();
            var fechaInicioConsulta = (fechaInicio ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1)).Date;
            var fechaFinConsulta = (fechaFin ?? DateTime.Today).Date;

            if (fechaFinConsulta < fechaInicioConsulta)
                (fechaInicioConsulta, fechaFinConsulta) = (fechaFinConsulta, fechaInicioConsulta);

            var modelo = new AdelantoSalarioHistorialViewModel
            {
                SucursalTrabajoId = sucursalTrabajoId,
                EstadoCodigo = estadoNormalizado,
                FechaInicio = fechaInicioConsulta,
                FechaFin = fechaFinConsulta,
                PuedeAprobarSolicitud = puedeGestionar,
                PuedeRechazarSolicitud = puedeGestionar,
                PuedeConfirmarCaja = puedeConfirmarCaja,
                PuedeCrearSolicitud = PuedeSolicitarAdelantos(usuario.IdPuesto),
                Sucursales = await _context.Sucursal
                    .AsNoTracking()
                    .OrderBy(x => x.Nombre)
                    .Select(x => new DeduccionSucursalFiltroViewModel
                    {
                        Id = x.Id,
                        Nombre = x.Nombre ?? string.Empty
                    })
                    .ToListAsync(),
                CajasDisponibles = await ObtenerCajasDisponiblesAsync()
            };

            if (empleadoIds.Count == 0 && cajaIdsVisibles.Count == 0)
                return modelo;

            var registros = await ObtenerRegistrosAsync(
                empleadoIds,
                cajaIdsVisibles,
                sucursalTrabajoId,
                fechaInicioConsulta,
                fechaFinConsulta,
                puedeGestionar,
                puedeConfirmarCaja);

            if (soloConfirmaCaja)
            {
                registros = registros
                    .Where(x => x.EsAprobado)
                    .ToList();
            }

            if (!string.IsNullOrWhiteSpace(estadoNormalizado))
            {
                registros = estadoNormalizado switch
                {
                    "PENDIENTE" => registros.Where(x => x.EsPendiente).ToList(),
                    "APROBADO" => registros.Where(x => x.EsAprobado).ToList(),
                    "INACTIVO" => registros.Where(x => !x.Activa).ToList(),
                    _ => registros.Where(x => x.EstadoCodigo == estadoNormalizado).ToList()
                };
            }

            modelo.Registros = registros
                .OrderByDescending(x => x.EsPendiente)
                .ThenByDescending(x => x.Fecha)
                .ThenByDescending(x => x.Id)
                .ToList();

            return modelo;
        }

        public async Task<DataTableAjaxResult<AdelantoSalarioRegistroViewModel>> ObtenerHistorialDatatableAsync(
            DataTableAjaxRequest dataTableRequest,
            int? sucursalTrabajoId,
            string? estadoCodigo,
            DateTime? fechaInicio,
            DateTime? fechaFin)
        {
            var empleadoIds = await ObtenerEmpleadoIdsVisiblesAsync();
            var cajaIdsVisibles = await ObtenerCajaIdsVisiblesAsync();
            var usuario = ObtenerUsuarioActual();
            var puedeGestionar = PuedeGestionarAdelantos(usuario.IdPuesto);
            var puedeConfirmarCaja = PuedeConfirmarCajaAdelantos(usuario.IdPuesto);
            var soloConfirmaCaja = puedeConfirmarCaja && !puedeGestionar;
            var estadoNormalizado = string.IsNullOrWhiteSpace(estadoCodigo)
                ? null
                : estadoCodigo.Trim().ToUpperInvariant();
            var fechaInicioConsulta = (fechaInicio ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1)).Date;
            var fechaFinConsulta = (fechaFin ?? DateTime.Today).Date;

            if (fechaFinConsulta < fechaInicioConsulta)
                (fechaInicioConsulta, fechaFinConsulta) = (fechaFinConsulta, fechaInicioConsulta);

            var dataTable = dataTableRequest.GetProcessed();

            var registros = empleadoIds.Count == 0 && cajaIdsVisibles.Count == 0
                ? new List<AdelantoSalarioRegistroViewModel>()
                : await ObtenerRegistrosAsync(
                    empleadoIds,
                    cajaIdsVisibles,
                    sucursalTrabajoId,
                    fechaInicioConsulta,
                    fechaFinConsulta,
                    puedeGestionar,
                    puedeConfirmarCaja);

            if (soloConfirmaCaja)
            {
                registros = registros
                    .Where(x => x.EsAprobado)
                    .ToList();
            }

            if (!string.IsNullOrWhiteSpace(estadoNormalizado))
            {
                registros = estadoNormalizado == "INACTIVO"
                    ? registros.Where(x => !x.Activa).ToList()
                    : registros.Where(x => x.EstadoCodigo == estadoNormalizado).ToList();
            }

            var totalGlobal = registros.Count;

            if (!string.IsNullOrWhiteSpace(dataTable.Search))
            {
                var search = dataTable.Search.Trim();
                registros = registros
                    .Where(x =>
                        (x.NombreEmpleado ?? string.Empty).Contains(search, StringComparison.OrdinalIgnoreCase)
                        || (x.CodigoEmpleado ?? string.Empty).Contains(search, StringComparison.OrdinalIgnoreCase)
                        || (x.Sucursal ?? string.Empty).Contains(search, StringComparison.OrdinalIgnoreCase)
                        || (x.Cargo ?? string.Empty).Contains(search, StringComparison.OrdinalIgnoreCase)
                        || (x.EstadoNombre ?? string.Empty).Contains(search, StringComparison.OrdinalIgnoreCase)
                        || (x.Observacion ?? string.Empty).Contains(search, StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            var totalFiltered = registros.Count;
            var totalMonto = registros.Sum(x => x.Monto);

            registros = OrdenarHistorialAdelantos(registros, dataTable.SortColumnName, dataTable.SortAscending);

            var data = registros
                .Skip(dataTable.Start)
                .Take(dataTable.Length)
                .ToList();

            return new DataTableAjaxResult<AdelantoSalarioRegistroViewModel>
            {
                Draw = dataTable.Draw,
                RecordsTotal = totalGlobal,
                RecordsFiltered = totalFiltered,
                TotalSum = totalMonto,
                Data = data
            };
        }

        public async Task CrearAsync(CrearAdelantoSalarioViewModel vm, Guid usuarioId)
        {
            if (!PuedeSolicitarAdelantos(ObtenerUsuarioActual().IdPuesto))
                throw new UnauthorizedAccessException("No tienes permisos para solicitar adelantos de salario.");

            if (vm.Monto <= 0)
                throw new InvalidOperationException("El monto debe ser mayor a cero.");

            if (!await PuedeVerEmpleadoAsync(vm.EmpleadoId))
                throw new UnauthorizedAccessException("No tienes permisos para registrar adelantos para este colaborador.");

            var fechaProceso = (vm.FechaProceso ?? DateTime.Today).Date;
            await ValidarFechaSolicitudAdelantoAsync(fechaProceso);

            var proyeccion = await ObtenerProyeccionEmpleadoAsync(vm.EmpleadoId, fechaProceso);

            if (proyeccion == null)
                throw new InvalidOperationException("No se pudo proyectar el disponible del colaborador.");

            if (vm.Monto >= proyeccion.NetoDisponible)
                throw new InvalidOperationException("El monto solicitado no puede consumir todo el neto disponible proyectado del colaborador.");

            var maximoSugerido = CalcularMaximoSugeridoAdelanto(proyeccion);
            var observacionSolicitud = string.IsNullOrWhiteSpace(vm.Observacion)
                ? null
                : vm.Observacion.Trim();

            if (vm.Monto > maximoSugerido)
                throw new InvalidOperationException($"El monto solicitado supera el 25% del neto disponible proyectado. Maximo permitido: C$ {maximoSugerido:N2}.");

            var estadoPendienteId = await ObtenerEstadoProcesoIdAsync("PENDIENTE", "GENERADO");

            var resultado = await _context.Database
            .SqlQuery<int>($@"
                EXEC [RH].[sp_CrearSolicitudAdelantoSalarial]
                    @EmpleadoId = {vm.EmpleadoId},
                    @Fecha = {fechaProceso},
                    @Monto = {vm.Monto},
                    @Observacion = {observacionSolicitud},
                    @EstadoProcesoId = {estadoPendienteId},
                    @UsuarioId = {usuarioId}
            ")
            .ToListAsync();

                var deduccionId = resultado.FirstOrDefault();

                if (deduccionId <= 0)
                    throw new InvalidOperationException(
                        "No se pudo confirmar el registro del adelanto.");

                var tipoNominaAplicable = await ObtenerTipoNominaAplicableAdelantoAsync(vm.EmpleadoId);

                await _context.Database.ExecuteSqlInterpolatedAsync($@"
                    UPDATE RH.Deducciones
                    SET TipoNomina = {tipoNominaAplicable}
                    WHERE Id = {deduccionId}");
        }

        private async Task<string> ObtenerTipoNominaAplicableAdelantoAsync(int empleadoId)
        {
            var empleado = await _context.Empleados
                .AsNoTracking()
                .Where(x => x.Id == empleadoId)
                .Select(x => new
                {
                    x.Id,
                    x.PeriodoPrueba
                })
                .FirstOrDefaultAsync();

            if (empleado == null)
                throw new InvalidOperationException("El colaborador no existe.");

            var tienePeriodoPruebaAbierto = empleado.PeriodoPrueba
                && await _context.NominaPeriodos
                    .AsNoTracking()
                    .AnyAsync(x => x.EstadoId == 1 && (x.TipoNomina ?? "EMPLEADO") == "PERIODO_PRUEBA");

            return tienePeriodoPruebaAbierto ? "PERIODO_PRUEBA" : "EMPLEADO";
        }

        private async Task ValidarFechaSolicitudAdelantoAsync(DateTime fechaProceso)
        {
            var perfilEmpresa = await _context.DatosInstitucion
                .AsNoTracking()
                .Select(x => new
                {
                    x.Id,
                    x.RestringirFechaSoliAdelanto
                })
                .FirstOrDefaultAsync();

            if (perfilEmpresa == null || !perfilEmpresa.RestringirFechaSoliAdelanto)
                return;

            var dia = fechaProceso.Day;
            var permitido = await _context.RangoFechaSoliAdelanto
                .AsNoTracking()
                .AnyAsync(x =>
                    x.PerfilEmpresaId == perfilEmpresa.Id
                    && x.Estado
                    && dia >= x.DiaInicio
                    && dia <= x.DiaFin);

            if (!permitido)
                throw new InvalidOperationException("La fecha seleccionada no esta dentro de los rangos permitidos para solicitar adelanto de salario.");
        }

        public async Task<DeduccionAdelantoSalarioRowViewModel> ObtenerDisponibleAsync(int empleadoId, DateTime? fechaProceso)
        {
            if (!await PuedeVerEmpleadoAsync(empleadoId))
                throw new UnauthorizedAccessException("No tienes permisos para consultar este colaborador.");

            var proyeccion = await ObtenerProyeccionEmpleadoAsync(empleadoId, (fechaProceso ?? DateTime.Today).Date);

            if (proyeccion == null)
                throw new InvalidOperationException("No se pudo proyectar el disponible del colaborador.");

            return proyeccion;
        }

        public async Task InactivarAsync(InactivarAdelantoSalarioViewModel vm)
        {
            if (!PuedeGestionarAdelantos(ObtenerUsuarioActual().IdPuesto))
                throw new UnauthorizedAccessException("No tienes permisos para inactivar adelantos de salario.");

            var registro = await _context.Deducciones
                .AsNoTracking()
                .Where(x => x.Id == vm.DeduccionId)
                .Select(x => new
                {
                    x.Id,
                    x.EmpleadoId,
                    x.Activa,
                    x.Referencia,
                    x.Concepto
                })
                .FirstOrDefaultAsync();

            if (registro == null)
                throw new InvalidOperationException("El adelanto no existe.");

            if (!await PuedeVerEmpleadoAsync(registro.EmpleadoId))
                throw new UnauthorizedAccessException("No tienes permisos para inactivar este adelanto.");

            if (!registro.Activa)
                throw new InvalidOperationException("El adelanto ya esta inactivo.");

            if (!($"{registro.Referencia} {registro.Concepto}".ToUpper()).Contains("ADELANTO"))
                throw new InvalidOperationException("Solo puedes inactivar adelantos desde esta pantalla.");

            await _context.Database.ExecuteSqlInterpolatedAsync($@"
                EXEC RH.SP_DescartarDeduccion
                    @DeduccionId={vm.DeduccionId},
                    @Motivo={vm.Motivo}");
        }

        public async Task AprobarAsync(RevisarAdelantoSalarioViewModel vm, Guid usuarioId)
        {
            if (!PuedeGestionarAdelantos(ObtenerUsuarioActual().IdPuesto))
                throw new UnauthorizedAccessException("No tienes permisos para aprobar adelantos de salario.");

            if (!vm.IdCaja.HasValue || vm.IdCaja.Value <= 0)
                throw new InvalidOperationException("Debes seleccionar la caja desde donde saldra el adelanto.");

            if (vm.TipoAplicacion is not ("BASE" or "BONO" or "MIXTO"))
                throw new InvalidOperationException("Debes indicar si la deduccion se aplicara a salario base, viatico o mixto.");

            var registro = await ObtenerRegistroAdelantoParaRevisionAsync(vm.DeduccionId);
            if (!await PuedeVerEmpleadoAsync(registro.EmpleadoId))
                throw new UnauthorizedAccessException("No tienes permisos para aprobar este adelanto.");

            if (!registro.EsPendiente)
                throw new InvalidOperationException("Solo se pueden aprobar solicitudes pendientes.");

            var proyeccion = await ObtenerProyeccionEmpleadoAsync(registro.EmpleadoId, registro.Fecha);

            if (proyeccion == null)
                throw new InvalidOperationException("No se pudo proyectar el disponible actual del colaborador.");

            var maximoPermitido = CalcularMaximoSugeridoAdelanto(proyeccion);
            if (registro.Monto > maximoPermitido)
                throw new InvalidOperationException($"El monto solicitado supera el 25% del neto disponible actual del colaborador. Maximo permitido actual: C$ {maximoPermitido:N2}.");

            var cajaPermitida = await ObtenerCajasDisponiblesAsync();
            var cajaSeleccionada = cajaPermitida.FirstOrDefault(x => x.IdCaja == vm.IdCaja.Value)
                ?? throw new UnauthorizedAccessException("La caja seleccionada no esta disponible para tu sucursal.");

            ValidarQueNoConsumaComponentesCompletos(proyeccion, vm.TipoAplicacion, registro.Monto);
            var (montoBase, montoBono) = DistribuirAdelanto(proyeccion, vm.TipoAplicacion, registro.Monto);
            var estadoAprobadoId = await ObtenerEstadoProcesoIdAsync("APROBADO");
            var observacionRevision = ConstruirObservacionRevisionAdelanto(
                vm.Observacion,
                vm.TipoAplicacion,
                proyeccion,
                montoBase,
                montoBono);

            await _context.Database.ExecuteSqlInterpolatedAsync($@"
                UPDATE RH.Deducciones
                SET
                    Aprobado = 1,
                    Activa = 1,
                    TipoAplicacion = {vm.TipoAplicacion},
                    MontoAplicadoBase = {montoBase},
                    MontoAplicadoBono = {montoBono},
                    EstadoProcesoId = {estadoAprobadoId},
                    RevisadoPorId = {usuarioId},
                    RevisadoEn = SYSDATETIME(),
                    ObservacionRevision = {observacionRevision},
                    CajaConfirmada = 0,
                    CajaConfirmadaPorId = NULL,
                    CajaConfirmadaEn = NULL,
                    CajaId = {vm.IdCaja.Value},
                    CajaConfirmacionObservacion = NULL
                WHERE Id = {vm.DeduccionId}");
        }

        public async Task ConfirmarCajaAsync(ConfirmarCajaAdelantoSalarioViewModel vm, Guid usuarioId)
        {
            if (!PuedeConfirmarCajaAdelantos(ObtenerUsuarioActual().IdPuesto))
                throw new UnauthorizedAccessException("No tienes permisos para confirmar adelantos desde caja.");

            var registro = await ObtenerRegistroAdelantoParaRevisionAsync(vm.DeduccionId);
            if (!registro.EsAprobado)
                throw new InvalidOperationException("Solo se pueden confirmar adelantos aprobados.");

            if (registro.CajaConfirmada)
                throw new InvalidOperationException("Este adelanto ya fue confirmado por caja.");

            await _context.Database.ExecuteSqlInterpolatedAsync($@"
                EXEC RH.sp_CrearTransaccionCajaSolicitudAdelantoSalario
                    @DeduccionId = {vm.DeduccionId},
                    @UsuarioId = {usuarioId}");

            if (!string.IsNullOrWhiteSpace(vm.Observacion))
            {
                await _context.Database.ExecuteSqlInterpolatedAsync($@"
                    UPDATE RH.Deducciones
                    SET CajaConfirmacionObservacion =
                        CASE
                            WHEN ISNULL(CajaConfirmacionObservacion, '') = '' THEN {vm.Observacion}
                            ELSE CONCAT(CajaConfirmacionObservacion, ' | ', {vm.Observacion})
                        END
                    WHERE Id = {vm.DeduccionId}");
            }
        }

        public async Task<AdelantoSalarioComprobanteViewModel> ObtenerComprobanteAsync(int deduccionId)
        {
            var registro = await _context.Deducciones
                .Include(x => x.Empleado)
                    .ThenInclude(x => x.Cargo)
                .AsNoTracking()
                .Where(x => x.Id == deduccionId)
                .Where(x => x.TipoDeduccion == "UNICA")
                .Where(x => (((x.Referencia ?? "") + " " + (x.Concepto ?? "")).ToUpper().Contains("ADELANTO")))
                .Select(x => new
                {
                    x.Id,
                    x.EmpleadoId,
                    x.Fecha,
                    x.Monto,
                    x.MontoAplicadoBase,
                    x.MontoAplicadoBono,
                    x.TipoAplicacion,
                    x.Observacion,
                    x.ObservacionRevision,
                    x.RevisadoPorId,
                    x.RevisadoEn,
                    x.CajaConfirmada,
                    x.CajaConfirmadaPorId,
                    x.CajaConfirmadaEn,
                    x.CajaId,
                    x.CajaConfirmacionObservacion,
                    CodigoEmpleado = x.Empleado.CodigoEmpleado,
                    EmpleadoNombre = ((x.Empleado.Nombres ?? "") + " " + (x.Empleado.Apellidos ?? "")).Trim(),
                    x.Empleado.Cedula,
                    Cargo = x.Empleado.Cargo != null ? x.Empleado.Cargo.Nombre : null,
                    x.Empleado.SucursalTrabajoId
                })
                .FirstOrDefaultAsync();

            if (registro == null)
                throw new InvalidOperationException("No se encontro el adelanto solicitado.");

            if (!registro.CajaConfirmada)
                throw new InvalidOperationException("El comprobante solo esta disponible luego de confirmar caja.");

            var puedeVerEmpleado = await PuedeVerEmpleadoAsync(registro.EmpleadoId);
            var cajaIdsVisibles = await ObtenerCajaIdsVisiblesAsync();
            var puedeVerCaja = registro.CajaId.HasValue && cajaIdsVisibles.Contains(registro.CajaId.Value);

            if (!puedeVerEmpleado && !puedeVerCaja)
                throw new UnauthorizedAccessException("No tienes permisos para ver este comprobante.");

            var institucion = await _context.DatosInstitucion
                .AsNoTracking()
                .Select(x => new
                {
                    x.Nombre,
                    x.Acronimo,
                    x.Eslogan,
                    x.TelefonoSucursal,
                    x.Celular,
                    x.Logo
                })
                .FirstOrDefaultAsync();

            var sucursalTrabajo = registro.SucursalTrabajoId.HasValue
                ? await _context.Sucursal
                    .AsNoTracking()
                    .Where(x => x.Id == registro.SucursalTrabajoId.Value)
                    .Select(x => x.Nombre)
                    .FirstOrDefaultAsync()
                : null;

            var caja = registro.CajaId.HasValue
                ? await _context.Cajas
                    .Include(x => x.IdSucursalNavigation)
                    .Include(x => x.IdCajeroNavigation)
                    .AsNoTracking()
                    .Where(x => x.Id == registro.CajaId.Value)
                    .Select(x => new
                    {
                        x.Id,
                        x.IdSucursal,
                        Sucursal = x.IdSucursalNavigation.Nombre,
                        Cajero = ((x.IdCajeroNavigation.Nombres ?? "") + " " + (x.IdCajeroNavigation.Apellidos ?? "")).Trim()
                    })
                    .FirstOrDefaultAsync()
                : null;

            var aprobador = await ObtenerColaboradorPorUserIdAsync(registro.RevisadoPorId);
            var confirmadoPor = await ObtenerColaboradorPorUserIdAsync(registro.CajaConfirmadaPorId);
            var gerenteSucursal = caja != null
                ? await ObtenerGerenteSucursalAsync(caja.IdSucursal)
                : null;

            return new AdelantoSalarioComprobanteViewModel
            {
                DeduccionId = registro.Id,
                EmpresaNombre = institucion?.Nombre ?? "M&M T-Financia",
                EmpresaAcronimo = institucion?.Acronimo ?? string.Empty,
                EmpresaEslogan = institucion?.Eslogan ?? string.Empty,
                EmpresaTelefono = institucion?.TelefonoSucursal ?? institucion?.Celular ?? string.Empty,
                EmpresaLogoDataUri = institucion?.Logo != null && institucion.Logo.Length > 0
                    ? $"data:image/png;base64,{Convert.ToBase64String(institucion.Logo)}"
                    : string.Empty,
                CodigoEmpleado = registro.CodigoEmpleado ?? string.Empty,
                NombreEmpleado = registro.EmpleadoNombre,
                CedulaEmpleado = registro.Cedula ?? string.Empty,
                CargoEmpleado = registro.Cargo ?? "Sin cargo",
                SucursalTrabajo = sucursalTrabajo ?? "Sin sucursal",
                FechaSolicitud = registro.Fecha,
                FechaAprobacion = registro.RevisadoEn,
                FechaConfirmacionCaja = registro.CajaConfirmadaEn,
                Monto = registro.Monto ?? 0,
                MontoBase = registro.MontoAplicadoBase ?? 0,
                MontoViatico = registro.MontoAplicadoBono ?? 0,
                TipoAplicacion = registro.TipoAplicacion ?? string.Empty,
                ObservacionSolicitud = registro.Observacion ?? string.Empty,
                ObservacionRevision = registro.ObservacionRevision ?? string.Empty,
                ObservacionCaja = registro.CajaConfirmacionObservacion ?? string.Empty,
                CajaId = registro.CajaId,
                CajaSucursal = caja?.Sucursal ?? "Sin caja asignada",
                CajaCajero = caja?.Cajero ?? "Sin cajero asignado",
                AprobadorNombre = aprobador?.Nombre ?? "Pendiente identificar",
                AprobadorCargo = aprobador?.Cargo ?? "Aprobador",
                ConfirmadoPorNombre = confirmadoPor?.Nombre ?? "Pendiente identificar",
                ConfirmadoPorCargo = confirmadoPor?.Cargo ?? "Caja",
                GerenteSucursalNombre = gerenteSucursal?.Nombre ?? "Pendiente asignar",
                GerenteSucursalCargo = gerenteSucursal?.Cargo ?? "Gerente de sucursal"
            };
        }

        public async Task RechazarAsync(RevisarAdelantoSalarioViewModel vm, Guid usuarioId)
        {
            if (!PuedeGestionarAdelantos(ObtenerUsuarioActual().IdPuesto))
                throw new UnauthorizedAccessException("No tienes permisos para rechazar adelantos de salario.");

            var registro = await ObtenerRegistroAdelantoParaRevisionAsync(vm.DeduccionId);
            if (!await PuedeVerEmpleadoAsync(registro.EmpleadoId))
                throw new UnauthorizedAccessException("No tienes permisos para rechazar este adelanto.");

            if (!registro.EsPendiente)
                throw new InvalidOperationException("Solo se pueden rechazar solicitudes pendientes.");

            var estadoRechazadoId = await ObtenerEstadoProcesoIdAsync("RECHAZADO", "ANULADO");

            await _context.Database.ExecuteSqlInterpolatedAsync($@"
                UPDATE RH.Deducciones
                SET
                    Aprobado = 0,
                    Activa = 0,
                    EstadoProcesoId = {estadoRechazadoId},
                    RevisadoPorId = {usuarioId},
                    RevisadoEn = SYSDATETIME(),
                    ObservacionRevision = {vm.Observacion}
                WHERE Id = {vm.DeduccionId}");
        }

        public async Task AnularPendienteAsync(RevisarAdelantoSalarioViewModel vm, Guid usuarioId)
        {
            if (!PuedeGestionarAdelantos(ObtenerUsuarioActual().IdPuesto))
                throw new UnauthorizedAccessException("No tienes permisos para anular adelantos de salario.");

            var registro = await ObtenerRegistroAdelantoParaRevisionAsync(vm.DeduccionId);
            if (!await PuedeVerEmpleadoAsync(registro.EmpleadoId))
                throw new UnauthorizedAccessException("No tienes permisos para anular este adelanto.");

            if (!registro.EsPendiente)
                throw new InvalidOperationException("Solo se pueden anular solicitudes pendientes sin aprobacion.");

            var estadoAnuladoId = await ObtenerEstadoProcesoIdAsync("ANULADO", "RECHAZADO");
            var observacion = string.IsNullOrWhiteSpace(vm.Observacion)
                ? "Solicitud anulada antes de aprobacion."
                : $"Solicitud anulada antes de aprobacion. Motivo: {vm.Observacion.Trim()}";

            if (observacion.Length > 500)
                observacion = observacion[..500];

            await _context.Database.ExecuteSqlInterpolatedAsync($@"
                UPDATE RH.Deducciones
                SET
                    Aprobado = 0,
                    Activa = 0,
                    EstadoProcesoId = {estadoAnuladoId},
                    RevisadoPorId = {usuarioId},
                    RevisadoEn = SYSDATETIME(),
                    ObservacionRevision = {observacion},
                    CajaConfirmada = 0,
                    CajaConfirmadaPorId = NULL,
                    CajaConfirmadaEn = NULL,
                    CajaId = NULL,
                    CajaConfirmacionObservacion = NULL
                WHERE Id = {vm.DeduccionId}");
        }

        private async Task<DeduccionAdelantoSalarioRowViewModel?> ObtenerProyeccionEmpleadoAsync(int empleadoId, DateTime fechaProceso)
        {
            var filas = await _context.SqlQueryAsync<DeduccionAdelantoSalarioRowViewModel>(
                "EXEC RH.SP_ProyectarAdelantoSalario @FechaProceso, @SucursalTrabajoId, @EmpleadoId",
                new object[]
                {
                    new SqlParameter("@FechaProceso", fechaProceso),
                    new SqlParameter("@SucursalTrabajoId", DBNull.Value),
                    new SqlParameter("@EmpleadoId", empleadoId)
                });

            return filas.FirstOrDefault();
        }

        private async Task<int> ObtenerEstadoProcesoIdAsync(params string[] codigos)
        {
            var parametros = string.Join(",", codigos.Select((_, i) => $"@p{i}"));
            var filas = await _context.SqlQueryAsync<EstadoProcesoIdRow>(
                $"SELECT TOP 1 Id FROM RH.EstadoProcesoRH WHERE Codigo IN ({parametros}) ORDER BY CASE Codigo {string.Join(" ", codigos.Select((c, i) => $"WHEN @p{i} THEN {i}"))} ELSE 99 END",
                codigos.Cast<object>().ToArray());

            var estadoId = filas.FirstOrDefault()?.Id ?? 0;
            if (estadoId <= 0)
                throw new InvalidOperationException($"No existe estado de proceso RH para: {string.Join(", ", codigos)}.");

            return estadoId;
        }

        private async Task<AdelantoRevisionRow> ObtenerRegistroAdelantoParaRevisionAsync(int deduccionId)
        {
            var filas = await _context.SqlQueryAsync<AdelantoRevisionRow>(
                @"SELECT
                      D.Id,
                      D.EmpleadoId,
                      D.Fecha,
                      ISNULL(D.Monto, 0) AS Monto,
                      ISNULL(D.Activa, 0) AS Activa,
                      ISNULL(D.Aprobado, 0) AS Aprobado,
                      ISNULL(D.CajaConfirmada, 0) AS CajaConfirmada,
                      D.CajaId,
                      ISNULL(E.Codigo, '') AS EstadoCodigo,
                      CASE WHEN ISNULL(E.Codigo, '') IN ('PENDIENTE','GENERADO') THEN CAST(1 AS bit) ELSE CAST(0 AS bit) END AS EsPendiente,
                      CASE WHEN ISNULL(E.Codigo, '') = 'APROBADO' OR (ISNULL(D.Aprobado, 0) = 1 AND ISNULL(D.Activa, 0) = 1) THEN CAST(1 AS bit) ELSE CAST(0 AS bit) END AS EsAprobado
                  FROM RH.Deducciones D
                  LEFT JOIN RH.EstadoProcesoRH E
                    ON E.Id = D.EstadoProcesoId
                  WHERE D.Id = @DeduccionId
                    AND UPPER(CONCAT(ISNULL(D.Referencia,''), ' ', ISNULL(D.Concepto,''))) LIKE '%ADELANTO%'",
                new object[] { new SqlParameter("@DeduccionId", deduccionId) });

            return filas.FirstOrDefault()
                ?? throw new InvalidOperationException("La solicitud de adelanto no existe.");
        }

        private static string ConstruirObservacionRevisionAdelanto(
            string? observacion,
            string tipoAplicacion,
            DeduccionAdelantoSalarioRowViewModel proyeccion,
            decimal montoBase,
            decimal montoBono)
        {
            var saldoBase = proyeccion.NetoBase - montoBase;
            var saldoBono = proyeccion.NetoBono - montoBono;
            var textoBase =
                $"Aprobado {tipoAplicacion}. Base: C$ {montoBase:N2} (queda C$ {saldoBase:N2}). Viatico: C$ {montoBono:N2} (queda C$ {saldoBono:N2}).";

            if (string.IsNullOrWhiteSpace(observacion))
                return textoBase.Length <= 500 ? textoBase : textoBase[..500];

            var texto = $"{textoBase} Nota: {observacion.Trim()}";
            return texto.Length <= 500 ? texto : texto[..500];
        }

        private static decimal CalcularMaximoSugeridoAdelanto(DeduccionAdelantoSalarioRowViewModel proyeccion)
        {
            return Math.Round(Math.Max(proyeccion.NetoDisponible, 0) * 0.25m, 2);
        }

        private async Task ValidarProteccionMinimaNominaAsync(
            DeduccionAdelantoSalarioRowViewModel proyeccion,
            string tipoAplicacion,
            decimal monto)
        {
            var configuracion = await _context.DatosInstitucion
                .AsNoTracking()
                .Select(x => new
                {
                    x.PorcentageActivo,
                    x.PorcentageMinimoNomina
                })
                .FirstOrDefaultAsync();

            var porcentajeActivo = configuracion?.PorcentageActivo ?? false;
            var porcentajeMinimo = configuracion?.PorcentageMinimoNomina ?? 100;

            var disponiblePorAplicacion = tipoAplicacion switch
            {
                "BASE" => proyeccion.NetoBase,
                "BONO" => proyeccion.NetoBono,
                "MIXTO" => proyeccion.NetoDisponible,
                _ => 0
            };

            if (monto > disponiblePorAplicacion)
                throw new InvalidOperationException("El monto supera el disponible del tipo de aplicacion seleccionado.");

            if (!porcentajeActivo)
                return;

            porcentajeMinimo = Math.Clamp(porcentajeMinimo, 0, 100);

            var ingresosPeriodo = proyeccion.IngresosBase + proyeccion.IngresosBono;
            var minimoRetenido = Math.Round(ingresosPeriodo * porcentajeMinimo / 100m, 2);
            var disponibleGlobal = proyeccion.NetoDisponible - minimoRetenido;

            if (disponibleGlobal < 0)
                disponibleGlobal = 0;

            if (monto > disponibleGlobal)
            {
                throw new InvalidOperationException(
                    $"El monto supera el disponible permitido. La configuracion exige dejar al colaborador al menos el {porcentajeMinimo}% de su nomina proyectada (C$ {minimoRetenido:N2}). Disponible maximo: C$ {disponibleGlobal:N2}.");
            }
        }

        private static void ValidarQueNoConsumaComponentesCompletos(
            DeduccionAdelantoSalarioRowViewModel proyeccion,
            string tipoAplicacion,
            decimal monto)
        {
            const decimal minimoRemanente = 0.01m;

            if (proyeccion.NetoDisponible <= minimoRemanente)
                throw new InvalidOperationException("El colaborador no tiene saldo disponible suficiente para aplicar adelantos.");

            if (tipoAplicacion == "BASE" && proyeccion.NetoBase <= minimoRemanente)
                throw new InvalidOperationException("El colaborador no tiene saldo disponible suficiente en salario base para aplicar este adelanto.");

            if (tipoAplicacion == "BONO" && (proyeccion.BonoFijo <= 0 || proyeccion.NetoBono <= minimoRemanente))
                throw new InvalidOperationException("El colaborador no tiene viatico disponible para aplicar adelantos a viatico.");

            if (tipoAplicacion == "MIXTO" && (proyeccion.BonoFijo <= 0 || proyeccion.NetoBono <= minimoRemanente))
                throw new InvalidOperationException("El adelanto mixto solo aplica cuando el colaborador tiene viatico.");

            var (montoBase, montoBono) = DistribuirAdelanto(proyeccion, tipoAplicacion, monto);

            if (montoBase > 0 && proyeccion.SalarioBase > 0 && proyeccion.NetoBase - montoBase <= 0)
            {
                throw new InvalidOperationException(
                    $"El adelanto no puede consumir todo el salario base disponible. Maximo permitido en base: C$ {Math.Max(proyeccion.NetoBase - minimoRemanente, 0):N2}.");
            }

            if (montoBono > 0 && proyeccion.BonoFijo > 0 && proyeccion.NetoBono - montoBono <= 0)
            {
                throw new InvalidOperationException(
                    $"El adelanto no puede consumir todo el viatico disponible. Maximo permitido en viatico: C$ {Math.Max(proyeccion.NetoBono - minimoRemanente, 0):N2}.");
            }
        }

        private static (decimal MontoBase, decimal MontoBono) DistribuirAdelanto(
            DeduccionAdelantoSalarioRowViewModel proyeccion,
            string tipoAplicacion,
            decimal monto)
        {
            if (tipoAplicacion == "BASE")
                return (monto, 0);

            if (tipoAplicacion == "BONO")
                return (0, monto);

            var netoBase = Math.Max(proyeccion.NetoBase, 0);
            var netoBono = Math.Max(proyeccion.NetoBono, 0);
            var total = netoBase + netoBono;

            if (total <= 0)
                return (0, 0);

            var montoBase = Math.Round((netoBase / total) * monto, 2);
            return (montoBase, monto - montoBase);
        }

        private async Task<List<AdelantoSalarioRegistroViewModel>> ObtenerRegistrosAsync(
            HashSet<int> empleadoIds,
            HashSet<int> cajaIdsVisibles,
            int? sucursalTrabajoId,
            DateTime? fechaInicio,
            DateTime? fechaFin,
            bool puedeGestionar,
            bool puedeConfirmarCaja)
        {
            var cajaIdsFiltroSucursal = sucursalTrabajoId.HasValue
                ? await _context.Cajas
                    .AsNoTracking()
                    .Where(x => x.IdSucursal == sucursalTrabajoId.Value)
                    .Select(x => x.Id)
                    .ToHashSetAsync()
                : new HashSet<int>();

            var filas = await _context.Deducciones
                .Include(x => x.Empleado)
                    .ThenInclude(x => x.Cargo)
                .AsNoTracking()
                .Where(x =>
                    empleadoIds.Contains(x.EmpleadoId)
                    || (x.CajaId.HasValue && cajaIdsVisibles.Contains(x.CajaId.Value)))
                .Where(x =>
                    !sucursalTrabajoId.HasValue
                    || x.Empleado.SucursalTrabajoId == sucursalTrabajoId.Value
                    || (x.CajaId.HasValue && cajaIdsFiltroSucursal.Contains(x.CajaId.Value)))
                .Where(x => x.TipoDeduccion == "UNICA")
                .Where(x => !fechaInicio.HasValue || x.Fecha >= fechaInicio.Value.Date)
                .Where(x => !fechaFin.HasValue || x.Fecha <= fechaFin.Value.Date)
                .Where(x => (((x.Referencia ?? "") + " " + (x.Concepto ?? "")).ToUpper().Contains("ADELANTO")))
                .OrderByDescending(x => x.Activa)
                .ThenByDescending(x => x.Fecha)
                .ThenByDescending(x => x.Id)
                .Select(x => new
                {
                    x.Id,
                    x.EmpleadoId,
                    x.Empleado.CodigoEmpleado,
                    x.Empleado.Nombres,
                    x.Empleado.Apellidos,
                    Cargo = x.Empleado.Cargo != null ? x.Empleado.Cargo.Nombre : null,
                    x.Empleado.SucursalTrabajoId,
                    x.Fecha,
                    x.Monto,
                    x.MontoAplicadoBase,
                    x.MontoAplicadoBono,
                    x.TipoAplicacion,
                    x.Aprobado,
                    x.Activa,
                    x.EstadoProcesoId,
                    x.Observacion,
                    x.ObservacionRevision,
                    x.CajaConfirmada,
                    x.CajaId,
                    x.CajaConfirmadaEn,
                    x.CajaConfirmacionObservacion
                })
                .ToListAsync();

            var sucursalIds = filas
                .Where(x => x.SucursalTrabajoId.HasValue)
                .Select(x => x.SucursalTrabajoId!.Value)
                .Distinct()
                .ToList();

            var sucursales = await _context.Sucursal
                .AsNoTracking()
                .Where(x => sucursalIds.Contains(x.Id))
                .ToDictionaryAsync(x => x.Id, x => x.Nombre);

            var cajaIds = filas
                .Where(x => x.CajaId.HasValue)
                .Select(x => x.CajaId!.Value)
                .Distinct()
                .ToList();

            var cajas = cajaIds.Count == 0
                ? new Dictionary<int, AdelantoCajaDisponibleViewModel>()
                : await _context.Cajas
                    .AsNoTracking()
                    .Where(x => cajaIds.Contains(x.Id))
                    .Select(x => new AdelantoCajaDisponibleViewModel
                    {
                        IdCaja = x.Id,
                        IdSucursal = x.IdSucursal,
                        Sucursal = x.IdSucursalNavigation.Nombre ?? $"Sucursal {x.IdSucursal}"
                    })
                    .ToDictionaryAsync(x => x.IdCaja);

            var estadoIds = filas
                .Where(x => x.EstadoProcesoId.HasValue)
                .Select(x => x.EstadoProcesoId!.Value)
                .Distinct()
                .ToList();

            var estados = estadoIds.Count == 0
                ? new Dictionary<int, EstadoProcesoRow>()
                : (await _context.SqlQueryAsync<EstadoProcesoRow>(
                    $"SELECT Id, Codigo, Nombre FROM RH.EstadoProcesoRH WHERE Id IN ({string.Join(",", estadoIds.Select((_, i) => $"@p{i}"))})",
                    estadoIds.Cast<object>().ToArray()))
                    .ToDictionary(x => x.Id);

            return filas
                .Select(x => new AdelantoSalarioRegistroViewModel
                {
                    Id = x.Id,
                    EmpleadoId = x.EmpleadoId,
                    SucursalTrabajoId = x.SucursalTrabajoId,
                    CodigoEmpleado = x.CodigoEmpleado ?? string.Empty,
                    NombreEmpleado = $"{x.Nombres} {x.Apellidos}".Trim(),
                    Cargo = x.Cargo ?? "Sin cargo",
                    Sucursal = x.SucursalTrabajoId.HasValue && sucursales.TryGetValue(x.SucursalTrabajoId.Value, out var sucursal)
                        ? sucursal
                        : "Sin sucursal",
                    Fecha = x.Fecha,
                    Monto = x.Monto ?? 0,
                    MontoAplicadoBase = x.MontoAplicadoBase ?? 0,
                    MontoAplicadoBono = x.MontoAplicadoBono ?? 0,
                    TipoAplicacion = x.TipoAplicacion ?? string.Empty,
                    Aprobado = x.Aprobado ?? false,
                    Activa = x.Activa,
                    EstadoProcesoId = x.EstadoProcesoId,
                    EstadoCodigo = x.EstadoProcesoId.HasValue && estados.TryGetValue(x.EstadoProcesoId.Value, out var estado)
                        ? estado.Codigo
                        : ((x.Aprobado ?? false) && x.Activa ? "APROBADO" : (!x.Activa ? "ANULADO" : "PENDIENTE")),
                    EstadoNombre = x.EstadoProcesoId.HasValue && estados.TryGetValue(x.EstadoProcesoId.Value, out var estadoNombre)
                        ? estadoNombre.Nombre
                        : ((x.Aprobado ?? false) && x.Activa ? "Aprobado" : (!x.Activa ? "Anulado" : "Pendiente")),
                    Observacion = x.Observacion ?? string.Empty,
                    ObservacionRevision = x.ObservacionRevision ?? string.Empty,
                    CajaConfirmada = x.CajaConfirmada,
                    CajaId = x.CajaId,
                    CajaSucursal = x.CajaId.HasValue && cajas.TryGetValue(x.CajaId.Value, out var caja)
                        ? caja.Sucursal
                        : string.Empty,
                    CajaConfirmadaEn = x.CajaConfirmadaEn,
                    CajaConfirmacionObservacion = x.CajaConfirmacionObservacion ?? string.Empty,
                    PuedeInactivar = puedeGestionar && x.Activa && (x.Aprobado ?? false),
                    PuedeAprobar = puedeGestionar && x.Activa && !(x.Aprobado ?? false),
                    PuedeRechazar = puedeGestionar && x.Activa && !(x.Aprobado ?? false),
                    PuedeAnular = puedeGestionar && x.Activa && !(x.Aprobado ?? false),
                    PuedeConfirmarCaja = puedeConfirmarCaja
                        && x.Activa
                        && (x.Aprobado ?? false)
                        && !x.CajaConfirmada
                        && (
                            x.EstadoProcesoId.HasValue && estados.TryGetValue(x.EstadoProcesoId.Value, out var estadoConfirmacion)
                                ? estadoConfirmacion.Codigo == "APROBADO"
                                : true
                        )
                })
                .ToList();
        }

        private static List<AdelantoSalarioRegistroViewModel> OrdenarHistorialAdelantos(
            List<AdelantoSalarioRegistroViewModel> registros,
            string sortColumn,
            bool ascending)
        {
            IOrderedEnumerable<AdelantoSalarioRegistroViewModel> ordenado = (sortColumn ?? string.Empty) switch
            {
                "fecha" => ascending ? registros.OrderBy(x => x.Fecha) : registros.OrderByDescending(x => x.Fecha),
                "nombreEmpleado" => ascending ? registros.OrderBy(x => x.NombreEmpleado) : registros.OrderByDescending(x => x.NombreEmpleado),
                "sucursal" => ascending ? registros.OrderBy(x => x.Sucursal) : registros.OrderByDescending(x => x.Sucursal),
                "cargo" => ascending ? registros.OrderBy(x => x.Cargo) : registros.OrderByDescending(x => x.Cargo),
                "tipoAplicacion" => ascending ? registros.OrderBy(x => x.TipoAplicacion) : registros.OrderByDescending(x => x.TipoAplicacion),
                "monto" => ascending ? registros.OrderBy(x => x.Monto) : registros.OrderByDescending(x => x.Monto),
                "montoAplicadoBase" => ascending ? registros.OrderBy(x => x.MontoAplicadoBase) : registros.OrderByDescending(x => x.MontoAplicadoBase),
                "montoAplicadoBono" => ascending ? registros.OrderBy(x => x.MontoAplicadoBono) : registros.OrderByDescending(x => x.MontoAplicadoBono),
                "estadoNombre" => ascending ? registros.OrderBy(x => x.EstadoNombre) : registros.OrderByDescending(x => x.EstadoNombre),
                _ => ascending ? registros.OrderBy(x => x.Id) : registros.OrderByDescending(x => x.Id)
            };

            return ordenado
                .ThenByDescending(x => x.Id)
                .ToList();
        }

        private async Task<PersonaComprobanteAdelanto?> ObtenerColaboradorPorUserIdAsync(Guid? userId)
        {
            if (!userId.HasValue || userId.Value == Guid.Empty)
                return null;

            var userIdTexto = userId.Value.ToString();

            return await _context.DatosGeneralesColaborador
                .Include(x => x.PuestoNavigation)
                .AsNoTracking()
                .Where(x => x.UserId == userIdTexto)
                .Select(x => new PersonaComprobanteAdelanto
                {
                    Nombre = ((x.Nombres ?? "") + " " + (x.Apellidos ?? "")).Trim(),
                    Cargo = x.PuestoNavigation != null ? x.PuestoNavigation.Nombre : string.Empty
                })
                .FirstOrDefaultAsync();
        }

        private async Task<PersonaComprobanteAdelanto?> ObtenerGerenteSucursalAsync(int sucursalId)
        {
            return await _context.DatosGeneralesColaborador
                .Include(x => x.PuestoNavigation)
                .AsNoTracking()
                .Where(x => x.Sucursal == sucursalId)
                .Where(x => x.Puesto == (int)EnumPuestos.GerenteOperativa)
                .Where(x => x.Estado == true)
                .OrderBy(x => x.Nombres)
                .ThenBy(x => x.Apellidos)
                .Select(x => new PersonaComprobanteAdelanto
                {
                    Nombre = ((x.Nombres ?? "") + " " + (x.Apellidos ?? "")).Trim(),
                    Cargo = x.PuestoNavigation != null ? x.PuestoNavigation.Nombre : "Gerente de sucursal"
                })
                .FirstOrDefaultAsync();
        }

        private Usuarios ObtenerUsuarioActual()
        {
            return _applicationUser.UsuarioLogeado
                ?? throw new InvalidOperationException("No se pudo determinar el usuario autenticado.");
        }

        private async Task<Empleados?> ObtenerEmpleadoActualAsync()
        {
            var userId = _applicationUser.SystemUserId;

            return await _context.Empleados
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.UsuarioVinculadoId == userId.ToString());
        }

        private async Task<HashSet<int>> ObtenerEmpleadoIdsVisiblesAsync()
        {
            var usuario = ObtenerUsuarioActual();
            var query = _context.Empleados.AsNoTracking().AsQueryable();

            if (usuario.IdPuesto == (int)EnumPuestos.GerenteGeneral
                || usuario.IdPuesto == (int)EnumPuestos.SuperAdministrador)
            {
                return await query.Select(x => x.Id).ToHashSetAsync();
            }

            if (usuario.IdPuesto == (int)EnumPuestos.GerenteRegional)
            {
                var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
                var idsSucursal = sucursalesAsignadas.Select(x => x.IdSucursal).ToList();

                return await query
                    .Where(x => x.SucursalTrabajoId.HasValue && idsSucursal.Contains(x.SucursalTrabajoId.Value))
                    .Select(x => x.Id)
                    .ToHashSetAsync();
            }

            if (usuario.IdPuesto == (int)EnumPuestos.SupervisorDeCreditos
                || usuario.IdPuesto == (int)EnumPuestos.GerenteOperativa
                || usuario.IdPuesto == (int)EnumPuestos.Cajero)
            {
                return await query
                    .Where(x => x.SucursalTrabajoId == usuario.IdSucursal)
                    .Select(x => x.Id)
                    .ToHashSetAsync();
            }

            var empleadoActual = await ObtenerEmpleadoActualAsync();
            return empleadoActual != null ? new HashSet<int> { empleadoActual.Id } : new HashSet<int>();
        }

        private async Task<List<AdelantoCajaDisponibleViewModel>> ObtenerCajasDisponiblesAsync()
        {
            var usuario = ObtenerUsuarioActual();
            var query = _context.Cajas
                .AsNoTracking()
                .Where(x => x.IdTipoCaja == 1 && x.IdEstado == 1);//estado activo y caja sucursal

            if (usuario.IdPuesto == (int)EnumPuestos.GerenteRegional)
            {
                var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
                var idsSucursal = sucursalesAsignadas.Select(x => x.IdSucursal).ToList();
                query = query.Where(x => idsSucursal.Contains(x.IdSucursal));
            }
            else if (usuario.IdPuesto != (int)EnumPuestos.GerenteGeneral
                && usuario.IdPuesto != (int)EnumPuestos.SuperAdministrador)
            {
                query = query.Where(x => x.IdSucursal == usuario.IdSucursal);
            }

            return await query
                .OrderBy(x => x.IdSucursalNavigation.Nombre)
                .Select(x => new AdelantoCajaDisponibleViewModel
                {
                    IdCaja = x.Id,
                    IdSucursal = x.IdSucursal,
                    Sucursal = x.IdSucursalNavigation.Nombre ?? $"Sucursal {x.IdSucursal}"
                })
                .ToListAsync();
        }

        private async Task<HashSet<int>> ObtenerCajaIdsVisiblesAsync()
        {
            var cajas = await ObtenerCajasDisponiblesAsync();
            return cajas.Select(x => x.IdCaja).ToHashSet();
        }

        private bool PuedeGestionarAdelantos(int idPuesto)
        {
            return idPuesto == (int)EnumPuestos.SuperAdministrador
                || idPuesto == (int)EnumPuestos.GerenteGeneral
                || idPuesto == (int)EnumPuestos.GerenteRegional
                || idPuesto == (int)EnumPuestos.SupervisorDeCreditos
                || idPuesto == (int)EnumPuestos.GerenteOperativa;
        }

        private bool PuedeSolicitarAdelantos(int idPuesto)
        {
            return idPuesto != (int)EnumPuestos.Cajero
                && (PuedeGestionarAdelantos(idPuesto) || idPuesto > 0);
        }

        private bool PuedeConfirmarCajaAdelantos(int idPuesto)
        {
            return idPuesto == (int)EnumPuestos.SuperAdministrador
                || idPuesto == (int)EnumPuestos.GerenteGeneral
                || idPuesto == (int)EnumPuestos.GerenteRegional
                || idPuesto == (int)EnumPuestos.GerenteOperativa
                || idPuesto == (int)EnumPuestos.Cajero;
        }

        private async Task<bool> PuedeVerEmpleadoAsync(int empleadoId)
        {
            var visibles = await ObtenerEmpleadoIdsVisiblesAsync();
            return visibles.Contains(empleadoId);
        }

        public sealed class EstadoProcesoIdRow
        {
            public int Id { get; set; }
        }

        public sealed class EstadoProcesoRow
        {
            public int Id { get; set; }
            public string Codigo { get; set; } = string.Empty;
            public string Nombre { get; set; } = string.Empty;
        }

        public sealed class AdelantoRevisionRow
        {
            public int Id { get; set; }
            public int EmpleadoId { get; set; }
            public DateTime Fecha { get; set; }
            public decimal Monto { get; set; }
            public bool Activa { get; set; }
            public bool Aprobado { get; set; }
            public bool CajaConfirmada { get; set; }
            public int? CajaId { get; set; }
            public string EstadoCodigo { get; set; } = string.Empty;
            public bool EsPendiente { get; set; }
            public bool EsAprobado { get; set; }
        }

        private sealed class PersonaComprobanteAdelanto
        {
            public string Nombre { get; set; } = string.Empty;
            public string Cargo { get; set; } = string.Empty;
        }
    }
}
