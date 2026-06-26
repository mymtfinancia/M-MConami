using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using taurus_cm.Models.RecursosHumanos.ViewModel;
using taurus_data.Constants;
using taurus_data.Interfaces;
using taurus_data.Models.Database;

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
            var usuario = ObtenerUsuarioActual();
            var puedeGestionar = PuedeGestionarAdelantos(usuario.IdPuesto);
            var fechaConsulta = (fechaProceso ?? DateTime.Today).Date;

            var modelo = new DeduccionesAdelantoSalarioViewModel
            {
                SucursalTrabajoId = sucursalTrabajoId,
                FechaProceso = fechaConsulta,
                PuedeCrearRegistro = puedeGestionar,
                Sucursales = await _context.Sucursal
                    .AsNoTracking()
                    .OrderBy(x => x.Nombre)
                    .Select(x => new DeduccionSucursalFiltroViewModel
                    {
                        Id = x.Id,
                        Nombre = x.Nombre ?? string.Empty
                    })
                    .ToListAsync()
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
                null,
                null,
                null,
                puedeGestionar);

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
                PuedeCrearRegistro = puedeGestionar,
                PuedeInactivarRegistro = puedeGestionar,
                Registros = registros
            };
        }

        public async Task CrearAsync(CrearAdelantoSalarioViewModel vm, Guid usuarioId)
        {
            if (!PuedeGestionarAdelantos(ObtenerUsuarioActual().IdPuesto))
                throw new UnauthorizedAccessException("No tienes permisos para registrar adelantos de salario.");

            if (vm.Monto <= 0)
                throw new InvalidOperationException("El monto debe ser mayor a cero.");

            if (vm.TipoAplicacion is not ("BASE" or "BONO" or "MIXTO"))
                throw new InvalidOperationException("Tipo de aplicacion invalido.");

            if (!await PuedeVerEmpleadoAsync(vm.EmpleadoId))
                throw new UnauthorizedAccessException("No tienes permisos para registrar adelantos para este colaborador.");

            var fechaProceso = (vm.FechaProceso ?? DateTime.Today).Date;
            var proyeccion = await ObtenerProyeccionEmpleadoAsync(vm.EmpleadoId, fechaProceso);

            if (proyeccion == null)
                throw new InvalidOperationException("No se pudo proyectar el disponible del colaborador.");

            var disponible = vm.TipoAplicacion switch
            {
                "BASE" => proyeccion.NetoBase,
                "BONO" => proyeccion.NetoBono,
                "MIXTO" => proyeccion.NetoDisponible,
                _ => 0
            };

            if (vm.Monto > disponible)
                throw new InvalidOperationException("El monto del adelanto no puede superar el neto disponible segun el tipo de aplicacion seleccionado.");

            ValidarQueNoConsumaComponentesCompletos(proyeccion, vm.TipoAplicacion, vm.Monto);
            await ValidarProteccionMinimaNominaAsync(proyeccion, vm.TipoAplicacion, vm.Monto);

            await _context.Database.ExecuteSqlInterpolatedAsync($@"
                INSERT INTO RH.Deducciones
                (
                    EmpleadoId,
                    Fecha,
                    Monto,
                    Concepto,
                    AfectaIR,
                    Aprobado,
                    TipoAplicacion,
                    MontoAplicadoBase,
                    MontoAplicadoBono,
                    TipoDeduccion,
                    Referencia,
                    Observacion,
                    Activa
                )
                VALUES
                (
                    {vm.EmpleadoId},
                    {fechaProceso},
                    {vm.Monto},
                    {"Adelanto salarial"},
                    {false},
                    {true},
                    {vm.TipoAplicacion},
                    0,
                    0,
                    {"UNICA"},
                    {"ADELANTO_SALARIO"},
                    {($"Adelanto aplicado desde proyeccion quincenal {proyeccion.FechaInicio:dd/MM/yyyy}-{proyeccion.FechaFin:dd/MM/yyyy}. Usuario: {usuarioId}")},
                    {true}
                )");

            var deduccionId = await _context.Deducciones
                .Where(x =>
                    x.EmpleadoId == vm.EmpleadoId
                    && x.Fecha == fechaProceso
                    && x.Monto == vm.Monto
                    && x.Concepto == "Adelanto salarial"
                    && x.TipoAplicacion == vm.TipoAplicacion
                    && x.Activa)
                .OrderByDescending(x => x.Id)
                .Select(x => x.Id)
                .FirstOrDefaultAsync();

            if (deduccionId <= 0)
                throw new InvalidOperationException("No se pudo confirmar el registro del adelanto.");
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

            if (proyeccion.SalarioBase > 0 && proyeccion.NetoBase <= minimoRemanente)
                throw new InvalidOperationException("El colaborador no tiene saldo disponible suficiente en salario base para aplicar adelantos.");

            if (tipoAplicacion == "BONO" && proyeccion.BonoFijo <= 0)
                throw new InvalidOperationException("El colaborador no tiene bono fijo disponible para aplicar adelantos a bono.");

            if (tipoAplicacion == "MIXTO" && proyeccion.BonoFijo <= 0)
                throw new InvalidOperationException("El adelanto mixto solo aplica cuando el colaborador tiene bono fijo.");

            var (montoBase, montoBono) = DistribuirAdelanto(proyeccion, tipoAplicacion, monto);

            if (montoBase > 0 && proyeccion.SalarioBase > 0 && proyeccion.NetoBase - montoBase <= 0)
            {
                throw new InvalidOperationException(
                    $"El adelanto no puede consumir todo el salario base disponible. Maximo permitido en base: C$ {Math.Max(proyeccion.NetoBase - minimoRemanente, 0):N2}.");
            }

            if (montoBono > 0 && proyeccion.BonoFijo > 0 && proyeccion.NetoBono - montoBono <= 0)
            {
                throw new InvalidOperationException(
                    $"El adelanto no puede consumir todo el bono fijo disponible. Maximo permitido en bono: C$ {Math.Max(proyeccion.NetoBono - minimoRemanente, 0):N2}.");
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
            int? sucursalTrabajoId,
            DateTime? fechaInicio,
            DateTime? fechaFin,
            bool puedeInactivar)
        {
            var filas = await _context.Deducciones
                .Include(x => x.Empleado)
                    .ThenInclude(x => x.Cargo)
                .AsNoTracking()
                .Where(x => empleadoIds.Contains(x.EmpleadoId))
                .Where(x => !sucursalTrabajoId.HasValue || x.Empleado.SucursalTrabajoId == sucursalTrabajoId.Value)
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
                    x.TipoAplicacion,
                    x.Aprobado,
                    x.Activa,
                    x.Observacion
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

            return filas
                .Select(x => new AdelantoSalarioRegistroViewModel
                {
                    Id = x.Id,
                    EmpleadoId = x.EmpleadoId,
                    CodigoEmpleado = x.CodigoEmpleado ?? string.Empty,
                    NombreEmpleado = $"{x.Nombres} {x.Apellidos}".Trim(),
                    Cargo = x.Cargo ?? "Sin cargo",
                    Sucursal = x.SucursalTrabajoId.HasValue && sucursales.TryGetValue(x.SucursalTrabajoId.Value, out var sucursal)
                        ? sucursal
                        : "Sin sucursal",
                    Fecha = x.Fecha,
                    Monto = x.Monto ?? 0,
                    TipoAplicacion = x.TipoAplicacion ?? string.Empty,
                    Aprobado = x.Aprobado ?? false,
                    Activa = x.Activa,
                    Observacion = x.Observacion ?? string.Empty,
                    PuedeInactivar = puedeInactivar && x.Activa
                })
                .ToList();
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
                || usuario.IdPuesto == (int)EnumPuestos.GerenteOperativa)
            {
                return await query
                    .Where(x => x.SucursalTrabajoId == usuario.IdSucursal)
                    .Select(x => x.Id)
                    .ToHashSetAsync();
            }

            var empleadoActual = await ObtenerEmpleadoActualAsync();
            return empleadoActual != null ? new HashSet<int> { empleadoActual.Id } : new HashSet<int>();
        }

        private bool PuedeGestionarAdelantos(int idPuesto)
        {
            return idPuesto == (int)EnumPuestos.SuperAdministrador
                || idPuesto == (int)EnumPuestos.GerenteGeneral
                || idPuesto == (int)EnumPuestos.GerenteRegional
                || idPuesto == (int)EnumPuestos.SupervisorDeCreditos
                || idPuesto == (int)EnumPuestos.GerenteOperativa;
        }

        private async Task<bool> PuedeVerEmpleadoAsync(int empleadoId)
        {
            var visibles = await ObtenerEmpleadoIdsVisiblesAsync();
            return visibles.Contains(empleadoId);
        }
    }
}
