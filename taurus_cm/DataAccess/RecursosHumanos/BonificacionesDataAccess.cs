using Microsoft.EntityFrameworkCore;
using taurus_cm.Models.RecursosHumanos.ViewModel;
using taurus_data.Constants;
using taurus_data.Interfaces;
using taurus_data.Models.Database;

namespace taurus_cm.DataAccess.RecursosHumanos
{
    public class BonificacionesDataAccess
    {
        private readonly credit_managerContext _context;
        private readonly IApplicationUser _applicationUser;

        public BonificacionesDataAccess(
            credit_managerContext context,
            IApplicationUser applicationUser)
        {
            _context = context;
            _applicationUser = applicationUser;
        }

        public async Task<BonificacionesIndexViewModel> ObtenerInicioAsync()
        {
            var usuario = ObtenerUsuarioActual();
            var empleadoActual = await ObtenerEmpleadoActualAsync();
            var empleadoIds = await ObtenerEmpleadoIdsVisiblesAsync();

            var modelo = new BonificacionesIndexViewModel
            {
                PuedeCrearRegistro = empleadoActual != null || PuedeGestionarBonificaciones(usuario.IdPuesto),
                PuedeSeleccionarEmpleado = PuedeGestionarBonificaciones(usuario.IdPuesto),
                EmpleadoActualId = empleadoActual?.Id,
                Conceptos = await ObtenerConceptosMovimientoAsync()
            };

            if (empleadoIds.Count == 0)
                return modelo;

            var empleados = await _context.Empleados
                .Include(x => x.Cargo)
                .AsNoTracking()
                .Where(x => empleadoIds.Contains(x.Id))
                .Select(x => new
                {
                    x.Id,
                    x.CodigoEmpleado,
                    x.Nombres,
                    x.Apellidos,
                    Cargo = x.Cargo != null ? x.Cargo.Nombre : null,
                    x.SucursalTrabajoId,
                    x.FechaIngreso,
                    x.Bonofijo,
                    x.ViaticoExtra
                })
                .ToListAsync();

            var sucursalIds = empleados
                .Where(x => x.SucursalTrabajoId.HasValue)
                .Select(x => x.SucursalTrabajoId!.Value)
                .Distinct()
                .ToList();

            var sucursales = await _context.Sucursal
                .AsNoTracking()
                .Where(x => sucursalIds.Contains(x.Id))
                .ToDictionaryAsync(x => x.Id, x => x.Nombre);

            var bonificaciones = (await ObtenerBonificacionesRawAsync())
                .Where(x => empleadoIds.Contains(x.EmpleadoId))
                .GroupBy(x => x.EmpleadoId)
                .ToDictionary(
                    x => x.Key,
                    x => new
                    {
                        TotalActivas = x.Count(y => y.Activa),
                        MontoActivo = x.Where(y => y.Activa).Sum(y => y.Monto),
                        UltimaFecha = x.Max(y => (DateTime?)y.Fecha)
                    });

            modelo.Empleados = empleados
                .OrderByDescending(x => x.Id == empleadoActual?.Id)
                .ThenBy(x => x.Nombres)
                .ThenBy(x => x.Apellidos)
                .Select(x =>
                {
                    bonificaciones.TryGetValue(x.Id, out var resumen);

                    return new BonificacionEmpleadoListadoViewModel
                    {
                        EmpleadoId = x.Id,
                        NombreEmpleado = $"{x.Nombres} {x.Apellidos}".Trim(),
                        CodigoEmpleado = x.CodigoEmpleado ?? string.Empty,
                        Cargo = x.Cargo ?? "Sin cargo",
                        Sucursal = x.SucursalTrabajoId.HasValue && sucursales.TryGetValue(x.SucursalTrabajoId.Value, out var sucursal)
                            ? sucursal
                            : "Sin sucursal",
                        FechaIngreso = x.FechaIngreso,
                        BonoFijo = x.Bonofijo ?? 0,
                        ViaticoExtra = x.ViaticoExtra,
                        TotalBonificacionesActivas = resumen?.TotalActivas ?? 0,
                        MontoBonificacionesActivas = resumen?.MontoActivo ?? 0,
                        UltimoMovimiento = resumen?.UltimaFecha,
                        EsEmpleadoActual = x.Id == empleadoActual?.Id
                    };
                })
                .ToList();

            return modelo;
        }

        public async Task<BonificacionEmpleadoDetalleViewModel?> ObtenerDetalleEmpleadoAsync(int empleadoId)
        {
            if (!await PuedeVerEmpleadoAsync(empleadoId))
                throw new UnauthorizedAccessException("No tienes permisos para ver este colaborador.");

            var empleado = await _context.Empleados
                .Include(x => x.Cargo)
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == empleadoId);

            if (empleado == null)
                return null;

            var sucursal = empleado.SucursalTrabajoId.HasValue
                ? await _context.Sucursal
                    .AsNoTracking()
                    .Where(x => x.Id == empleado.SucursalTrabajoId.Value)
                    .Select(x => x.Nombre)
                    .FirstOrDefaultAsync()
                : null;

            var bonificaciones = (await ObtenerBonificacionesRawAsync())
                .Where(x => x.EmpleadoId == empleadoId)
                .OrderByDescending(x => x.Fecha)
                .ThenByDescending(x => x.Id)
                .Select(x => new BonificacionRegistroListadoViewModel
                {
                    Id = x.Id,
                    Fecha = x.Fecha,
                    FechaInicio = x.FechaInicio,
                    FechaFin = x.FechaFin,
                    Monto = x.Monto,
                    Concepto = x.Concepto ?? string.Empty,
                    TipoAplicacion = x.TipoAplicacion ?? string.Empty,
                    TipoBonificacion = x.TipoBonificacion ?? string.Empty,
                    TipoNomina = x.TipoNomina ?? "EMPLEADO",
                    AfectaInss = x.AfectaInss,
                    AfectaIr = x.AfectaIr,
                    AfectaPrestaciones = x.AfectaPrestaciones,
                    Aprobado = x.Aprobado,
                    Activa = x.Activa,
                    PuedeDescartar = x.Activa
                })
                .ToList();

            return new BonificacionEmpleadoDetalleViewModel
            {
                EmpleadoId = empleado.Id,
                NombreEmpleado = $"{empleado.Nombres} {empleado.Apellidos}".Trim(),
                CodigoEmpleado = empleado.CodigoEmpleado ?? string.Empty,
                Cargo = empleado.Cargo?.Nombre ?? "Sin cargo",
                Sucursal = sucursal ?? "Sin sucursal",
                FechaIngreso = empleado.FechaIngreso,
                SalarioBase = empleado.SalarioBase,
                BonoFijo = empleado.Bonofijo ?? 0,
                ViaticoExtra = empleado.ViaticoExtra,
                PuedeCrearRegistro = await PuedeCrearRegistroParaEmpleadoAsync(empleado.Id),
                PuedeDescartarRegistro = await PuedeCrearRegistroParaEmpleadoAsync(empleado.Id),
                Conceptos = await ObtenerConceptosMovimientoAsync(),
                Bonificaciones = bonificaciones
            };
        }

        public async Task CrearRegistroAsync(BonificacionCreateViewModel vm)
        {
            var empleadoId = await ResolverEmpleadoIdAsync(vm.EmpleadoId);

            ValidarModelo(vm);
            await ValidarTipoAplicacionPermitidaAsync(empleadoId, vm.TipoAplicacion, vm.TipoNomina);

            switch (vm.TipoBonificacion)
            {
                case "UNICA":
                    await _context.Database.ExecuteSqlInterpolatedAsync($@"
                        EXEC RH.SP_CrearBonificacionUnica
                            @EmpleadoId={empleadoId},
                            @Fecha={vm.FechaInicio.Date},
                            @Monto={vm.Monto},
                            @Concepto={vm.Concepto},
                            @Habitual={vm.Habitual},
                            @AfectaINSS={vm.AfectaINSS},
                            @AfectaIR={vm.AfectaIR},
                            @TipoAplicacion={vm.TipoAplicacion},
                            @TipoNomina={vm.TipoNomina},
                            @AfectaPrestaciones={vm.AfectaPrestaciones},
                            @Observacion={vm.Observacion}");
                    break;

                case "CICLICA":
                    await _context.Database.ExecuteSqlInterpolatedAsync($@"
                        EXEC RH.SP_CrearBonificacionCiclica
                            @EmpleadoId={empleadoId},
                            @FechaInicio={vm.FechaInicio.Date},
                            @FechaFin={vm.FechaFin},
                            @Monto={vm.Monto},
                            @Concepto={vm.Concepto},
                            @Habitual={vm.Habitual},
                            @AfectaINSS={vm.AfectaINSS},
                            @AfectaIR={vm.AfectaIR},
                            @TipoAplicacion={vm.TipoAplicacion},
                            @TipoNomina={vm.TipoNomina},
                            @AfectaPrestaciones={vm.AfectaPrestaciones},
                            @Observacion={vm.Observacion}");
                    break;

                default:
                    throw new InvalidOperationException("Tipo de bonificacion invalido.");
            }
        }

        public async Task DescartarRegistroAsync(int bonificacionId, string? motivo)
        {
            var registro = (await ObtenerBonificacionesRawAsync())
                .FirstOrDefault(x => x.Id == bonificacionId);

            if (registro == null)
                throw new InvalidOperationException("La bonificacion no existe.");

            if (!await PuedeCrearRegistroParaEmpleadoAsync(registro.EmpleadoId))
                throw new UnauthorizedAccessException("No tienes permisos para descartar esta bonificacion.");

            if (!registro.Activa)
                throw new InvalidOperationException("La bonificacion ya esta descartada.");

            await _context.Database.ExecuteSqlInterpolatedAsync($@"
                EXEC RH.SP_DescartarBonificacion
                    @BonificacionId={bonificacionId},
                    @Motivo={motivo}");
        }

        private async Task<int> ResolverEmpleadoIdAsync(int empleadoId)
        {
            var usuario = ObtenerUsuarioActual();
            var empleadoActual = await ObtenerEmpleadoActualAsync();

            if (!PuedeGestionarBonificaciones(usuario.IdPuesto))
            {
                if (empleadoActual == null)
                    throw new InvalidOperationException("Tu usuario no tiene un colaborador vinculado.");

                return empleadoActual.Id;
            }

            if (empleadoId <= 0)
                throw new InvalidOperationException("Debes seleccionar un colaborador.");

            if (!await PuedeVerEmpleadoAsync(empleadoId))
                throw new UnauthorizedAccessException("No tienes permisos para registrar bonificaciones para este colaborador.");

            return empleadoId;
        }

        private static void ValidarModelo(BonificacionCreateViewModel vm)
        {
            vm.TipoBonificacion = (vm.TipoBonificacion ?? string.Empty).Trim().ToUpperInvariant();
            vm.TipoAplicacion = (vm.TipoAplicacion ?? string.Empty).Trim().ToUpperInvariant();
            vm.TipoNomina = string.IsNullOrWhiteSpace(vm.TipoNomina)
                ? "EMPLEADO"
                : vm.TipoNomina.Trim().ToUpperInvariant();

            if (string.IsNullOrWhiteSpace(vm.TipoBonificacion))
                throw new InvalidOperationException("Debes indicar el tipo de bonificacion.");

            if (string.IsNullOrWhiteSpace(vm.Concepto))
                throw new InvalidOperationException("Debes indicar el concepto.");

            if (vm.Monto <= 0)
                throw new InvalidOperationException("El monto debe ser mayor a cero.");

            if (vm.FechaInicio == default)
                throw new InvalidOperationException("Debes indicar la fecha de inicio.");

            if (vm.TipoAplicacion is not ("BASE" or "BONO" or "MIXTO"))
                throw new InvalidOperationException("Tipo de aplicacion invalido.");

            if (vm.TipoNomina is not ("EMPLEADO" or "COMISION" or "PERIODO_PRUEBA"))
                throw new InvalidOperationException("Tipo de nomina invalido.");

            if (vm.TipoNomina == "COMISION" && vm.TipoAplicacion != "BONO")
                throw new InvalidOperationException("Las bonificaciones de nomina comision solo pueden aplicarse al viatico.");

            if (vm.TipoBonificacion == "CICLICA")
            {
                if (!vm.FechaFin.HasValue)
                    throw new InvalidOperationException("Debes indicar la fecha final para la bonificacion ciclica.");

                if (vm.FechaFin.Value.Date < vm.FechaInicio.Date)
                    throw new InvalidOperationException("La fecha final no puede ser menor a la inicial.");
            }

            vm.Habitual = false;
        }

        private async Task ValidarTipoAplicacionPermitidaAsync(int empleadoId, string tipoAplicacion, string tipoNomina)
        {
            if (tipoNomina == "COMISION")
                return;

            if (tipoAplicacion == "BASE")
                return;

            var viatico = await _context.Empleados
                .AsNoTracking()
                .Where(x => x.Id == empleadoId)
                .Select(x => (x.Bonofijo ?? 0) + x.ViaticoExtra)
                .FirstOrDefaultAsync();

            if (viatico <= 0)
                throw new InvalidOperationException("Este colaborador no tiene viatico. La bonificacion solo puede aplicarse al salario base.");
        }

        private async Task<List<ConceptoMovimientoRhViewModel>> ObtenerConceptosMovimientoAsync()
        {
            const string sql = @"
                IF OBJECT_ID('RH.ConceptosMovimientoRH', 'U') IS NULL
                BEGIN
                    SELECT
                        CAST(0 AS INT) AS Id,
                        CAST('BONIFICACION' AS VARCHAR(20)) AS TipoMovimiento,
                        CAST('' AS VARCHAR(50)) AS Codigo,
                        CAST('' AS NVARCHAR(150)) AS Nombre,
                        CAST(0 AS INT) AS Orden
                    WHERE 1 = 0;
                END
                ELSE
                BEGIN
                    SELECT
                        Id,
                        TipoMovimiento,
                        Codigo,
                        Nombre,
                        Orden
                    FROM RH.ConceptosMovimientoRH
                    WHERE TipoMovimiento = 'BONIFICACION'
                      AND Activo = 1
                      AND Codigo <> 'DEPRECIACION'
                    ORDER BY Orden, Nombre;
                END";

            var conceptos = await _context.SqlQueryAsync<ConceptoMovimientoRhViewModel>(sql);

            if (conceptos.Count > 0)
                return conceptos;

            return new List<ConceptoMovimientoRhViewModel>
            {
                new() { TipoMovimiento = "BONIFICACION", Codigo = "BONO", Nombre = "Bono", Orden = 1 },
                new() { TipoMovimiento = "BONIFICACION", Codigo = "COMISION", Nombre = "Comision", Orden = 2 }
            };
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

        private bool PuedeGestionarBonificaciones(int idPuesto)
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

        private async Task<bool> PuedeCrearRegistroParaEmpleadoAsync(int empleadoId)
        {
            var usuario = ObtenerUsuarioActual();

            if (PuedeGestionarBonificaciones(usuario.IdPuesto))
                return await PuedeVerEmpleadoAsync(empleadoId);

            var empleadoActual = await ObtenerEmpleadoActualAsync();
            return empleadoActual != null && empleadoActual.Id == empleadoId;
        }

        private async Task<List<BonificacionQueryRow>> ObtenerBonificacionesRawAsync()
        {
            const string sql = @"
                SELECT
                    B.Id,
                    B.EmpleadoId,
                    B.Fecha,
                    ISNULL(B.Monto, 0) AS Monto,
                    B.Concepto,
                    ISNULL(B.Habitual, 0) AS Habitual,
                    ISNULL(B.AfectaINSS, 0) AS AfectaINSS,
                    ISNULL(B.AfectaIR, 0) AS AfectaIR,
                    ISNULL(B.Aprobado, 0) AS Aprobado,
                    B.TipoAplicacion,
                    ISNULL(B.TipoNomina, 'EMPLEADO') AS TipoNomina,
                    ISNULL(B.AfectaPrestaciones, 0) AS AfectaPrestaciones,
                    B.Observacion,
                    ISNULL(B.TipoBonificacion, 'UNICA') AS TipoBonificacion,
                    B.FechaInicio,
                    B.FechaFin,
                    ISNULL(B.Activa, 1) AS Activa
                FROM RH.Bonificaciones B";

            return await _context.SqlQueryAsync<BonificacionQueryRow>(sql);
        }

        private sealed class BonificacionQueryRow
        {
            public int Id { get; set; }
            public int EmpleadoId { get; set; }
            public DateTime Fecha { get; set; }
            public decimal Monto { get; set; }
            public string? Concepto { get; set; }
            public bool Habitual { get; set; }
            public bool AfectaInss { get; set; }
            public bool AfectaIr { get; set; }
            public bool Aprobado { get; set; }
            public string? TipoAplicacion { get; set; }
            public string? TipoNomina { get; set; }
            public bool AfectaPrestaciones { get; set; }
            public string? Observacion { get; set; }
            public string? TipoBonificacion { get; set; }
            public DateTime? FechaInicio { get; set; }
            public DateTime? FechaFin { get; set; }
            public bool Activa { get; set; }
        }
    }
}
