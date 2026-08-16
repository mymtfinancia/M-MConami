using Microsoft.EntityFrameworkCore;
using taurus_cm.Models.RecursosHumanos.ViewModel;
using taurus_data.Models.Database;

namespace taurus_cm.DataAccess.RecursosHumanos
{
    public class ComisionRevisionRhDataAccess
    {
        private readonly credit_managerContext _context;

        public ComisionRevisionRhDataAccess(credit_managerContext context)
        {
            _context = context;
        }

        public async Task<ComisionRevisionRhPageViewModel> ObtenerPaginaAsync(int periodoId, bool puedeEditar)
        {
            var periodo = await ObtenerPeriodoComisionAsync(periodoId);
            var filas = await ObtenerFilasRevisionAsync(periodo);
            var sucursales = ConstruirSucursales(filas);

            return new ComisionRevisionRhPageViewModel
            {
                PeriodoId = periodo.Id,
                NombrePeriodo = periodo.FechaInicio.Value.ToString("MMMM yyyy").ToUpperInvariant(),
                FechaInicio = periodo.FechaInicio!.Value.Date,
                FechaFin = periodo.FechaFin!.Value.Date,
                PuedeEditar = puedeEditar,
                Estado = ConstruirEstado(sucursales, filas),
                Sucursales = sucursales,
                Filas = filas,
                EmpleadosApoyo = await ObtenerEmpleadosApoyoAsync()
            };
        }

        public async Task<ComisionRevisionEstadoViewModel> ObtenerEstadoAsync(int periodoId)
        {
            var periodo = await ObtenerPeriodoComisionAsync(periodoId);
            var filas = await ObtenerFilasRevisionAsync(periodo);
            var sucursales = ConstruirSucursales(filas);

            return ConstruirEstado(sucursales, filas);
        }

        public async Task InicializarRevisionAsync(int periodoId, Guid usuarioId)
        {
            var periodo = await ObtenerPeriodoComisionAsync(periodoId);
            var usuarioRegistroId = await ObtenerUsuarioRegistroIdAsync(usuarioId);
            var filas = await ObtenerComisionesBaseAsync(periodo);
            var comisionesIds = filas.Select(x => x.ComisionMensualId).ToList();
            var idsExistentes = await _context.ComisionesRevisionRh
                .AsNoTracking()
                .Where(x => comisionesIds.Contains(x.ComisionMensualId))
                .Select(x => x.ComisionMensualId)
                .ToListAsync();

            foreach (var fila in filas.Where(x => x.RevisionId == null && !idsExistentes.Contains(x.ComisionMensualId)))
            {
                _context.ComisionesRevisionRh.Add(new ComisionesRevisionRh
                {
                    ComisionMensualId = fila.ComisionMensualId,
                    EmpleadoId = fila.EmpleadoId,
                    EmpleadoApoyoId = null,
                    ComisionCalculada = fila.ComisionCalculada,
                    MontoTitular = fila.ComisionCalculada,
                    MontoApoyo = 0,
                    TieneApoyo = false,
                    SucursalId = fila.SucursalId,
                    FechaComision = fila.FechaGeneracion?.Date ?? periodo.FechaInicio!.Value.Date,
                    UsuarioRegistro = usuarioRegistroId,
                    FechaRegistro = DateTime.Now
                });
            }

            await _context.SaveChangesAsync();
        }

        public async Task GuardarSucursalAsync(ComisionRevisionGuardarSucursalRequest request, Guid usuarioId)
        {
            var periodo = await ObtenerPeriodoComisionAsync(request.PeriodoId);
            var usuarioRegistroId = await ObtenerUsuarioRegistroIdAsync(usuarioId);
            var filasPeriodo = await ObtenerComisionesBaseAsync(periodo);
            var filasSucursal = filasPeriodo
                .Where(x => x.SucursalId == request.SucursalId)
                .ToDictionary(x => x.ComisionMensualId);

            if (filasSucursal.Count == 0)
                throw new InvalidOperationException("No hay comisiones para la sucursal seleccionada.");

            if (request.Filas.Count != filasSucursal.Count)
                throw new InvalidOperationException("Debes revisar todos los registros de la sucursal antes de guardar.");

            foreach (var filaRequest in request.Filas)
            {
                if (!filasSucursal.TryGetValue(filaRequest.ComisionMensualId, out var filaOriginal))
                    throw new InvalidOperationException("La solicitud contiene una comision que no pertenece a la sucursal seleccionada.");

                var montoApoyo = filaRequest.TieneApoyo ? filaRequest.MontoApoyo : 0;
                var montoTitular = filaRequest.TieneApoyo ? filaRequest.MontoTitular : filaOriginal.ComisionCalculada;
                var empleadoApoyoId = filaRequest.TieneApoyo ? filaRequest.EmpleadoApoyoId : null;

                if (filaRequest.TieneApoyo && !empleadoApoyoId.HasValue)
                    throw new InvalidOperationException($"Debes seleccionar colaborador de apoyo para {filaOriginal.Nombre}.");

                if (filaRequest.TieneApoyo && empleadoApoyoId == filaOriginal.EmpleadoId)
                    throw new InvalidOperationException($"El colaborador de apoyo no puede ser el mismo titular en {filaOriginal.Nombre}.");

                if (montoTitular < 0 || montoApoyo < 0)
                    throw new InvalidOperationException("Los montos no pueden ser negativos.");

                if (Math.Round(montoTitular + montoApoyo, 2) != Math.Round(filaOriginal.ComisionCalculada, 2))
                    throw new InvalidOperationException($"La distribucion de {filaOriginal.Nombre} no cuadra con la comision original.");

                var revision = await _context.ComisionesRevisionRh
                    .FirstOrDefaultAsync(x => x.ComisionMensualId == filaOriginal.ComisionMensualId);

                if (revision == null)
                {
                    revision = new ComisionesRevisionRh
                    {
                        ComisionMensualId = filaOriginal.ComisionMensualId,
                        UsuarioRegistro = usuarioRegistroId,
                        FechaRegistro = DateTime.Now,
                        UsuarioModificacion = usuarioRegistroId,
                        FechaModificacion = DateTime.Now
                    };

                    _context.ComisionesRevisionRh.Add(revision);
                }
                else
                {
                    revision.UsuarioModificacion = usuarioRegistroId;
                    revision.FechaModificacion = DateTime.Now;
                }

                revision.EmpleadoId = filaOriginal.EmpleadoId;
                revision.EmpleadoApoyoId = empleadoApoyoId;
                revision.ComisionCalculada = filaOriginal.ComisionCalculada;
                revision.MontoTitular = montoTitular;
                revision.MontoApoyo = montoApoyo;
                revision.TieneApoyo = filaRequest.TieneApoyo;
                revision.SucursalId = filaOriginal.SucursalId;
                revision.FechaComision = filaOriginal.FechaGeneracion?.Date ?? periodo.FechaInicio!.Value.Date;
            }

            await _context.SaveChangesAsync();
        }

        private async Task<NominaPeriodos> ObtenerPeriodoComisionAsync(int periodoId)
        {
            var periodo = await _context.NominaPeriodos
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == periodoId && ((x.TipoNomina ?? "EMPLEADO").Trim().ToUpper()) == "COMISION");

            if (periodo == null)
                throw new InvalidOperationException("El periodo de comision no existe.");

            if (!periodo.FechaInicio.HasValue || !periodo.FechaFin.HasValue)
                throw new InvalidOperationException("El periodo de comision no tiene rango de fechas.");

            return periodo;
        }

        private async Task<List<ComisionRevisionFilaViewModel>> ObtenerFilasRevisionAsync(NominaPeriodos periodo)
        {
            return await ObtenerComisionesBaseAsync(periodo);
        }

        private async Task<List<ComisionRevisionFilaViewModel>> ObtenerComisionesBaseAsync(NominaPeriodos periodo)
        {
            var inicio = periodo.FechaInicio!.Value.Date;
            var fin = periodo.FechaFin!.Value.Date;

            return await _context.ComisionesRevisionRhV
                .AsNoTracking()
                .Where(x => x.FechaGeneracion.HasValue
                    && x.FechaGeneracion.Value.Date >= inicio
                    && x.FechaGeneracion.Value.Date <= fin
                    && (x.ComisionCalculada ?? 0) > 0)
                .Select(x => new ComisionRevisionFilaViewModel
                {
                    ComisionMensualId = x.ComisionMensualId,
                    EmpleadoId = x.EmpleadoId,
                    Nombre = x.Nombre ?? "Sin nombre",
                    TieneEmpleadoVinculado = x.TieneEmpleadoVinculado ?? true,
                    Puesto = x.Puesto ?? "N/A",
                    SucursalId = x.SucursalId ?? 0,
                    Sucursal = x.Sucursal ?? "Sin sucursal",
                    FechaGeneracion = x.FechaGeneracion,
                    ClientesTotales = x.ClientesTotales ?? 0,
                    ClientesVencidos = x.ClientesVencidos ?? 0,
                    ClientesCorrientes = x.ClientesCorrientes ?? 0,
                    RecuperacionMes = x.RecuperacionMes ?? 0,
                    PorMora = x.PorMora ?? 0,
                    ComisionCalculada = x.ComisionCalculada ?? 0,
                    RevisionId = x.RevisionId,
                    TieneApoyo = x.TieneApoyo,
                    EmpleadoApoyoId = x.EmpleadoApoyoId,
                    MontoTitular = x.MontoTitular ?? (x.ComisionCalculada ?? 0),
                    MontoApoyo = x.MontoApoyo,
                    FechaModificacion = x.FechaModificacion
                })
                .OrderBy(x => x.Sucursal)
                .ThenBy(x => x.Nombre)
                .ToListAsync();
        }

        private async Task<List<ComisionRevisionEmpleadoSelectViewModel>> ObtenerEmpleadosApoyoAsync()
        {
            var empleados = await _context.Empleados
                .Include(x => x.Cargo)
                .AsNoTracking()
                .Where(x => x.EstadoId == 2)
                .Select(x => new
                {
                    x.Id,
                    x.CodigoEmpleado,
                    x.Nombres,
                    x.Apellidos,
                    x.SucursalTrabajoId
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

            return empleados
                .OrderBy(x => x.Nombres)
                .ThenBy(x => x.Apellidos)
                .Select(x => new ComisionRevisionEmpleadoSelectViewModel
                {
                    Id = x.Id,
                    Codigo = x.CodigoEmpleado ?? string.Empty,
                    Nombre = $"{x.Nombres} {x.Apellidos}".Trim(),
                    Sucursal = x.SucursalTrabajoId.HasValue && sucursales.TryGetValue(x.SucursalTrabajoId.Value, out var sucursal)
                        ? sucursal
                        : "Sin sucursal"
                })
                .ToList();
        }

        private static List<ComisionRevisionSucursalViewModel> ConstruirSucursales(List<ComisionRevisionFilaViewModel> filas)
        {
            return filas
                .GroupBy(x => new { x.SucursalId, x.Sucursal })
                .OrderBy(x => x.Key.Sucursal)
                .Select(g =>
                {
                    var pendiente = g.Any(x => !x.RevisionId.HasValue || !x.FechaModificacion.HasValue);
                    var inconsistente = g.Any(x => !x.EstaCuadrada || (x.TieneApoyo && !x.EmpleadoApoyoId.HasValue));

                    return new ComisionRevisionSucursalViewModel
                    {
                        SucursalId = g.Key.SucursalId,
                        Sucursal = g.Key.Sucursal,
                        Colaboradores = g.Count(),
                        ConApoyo = g.Count(x => x.TieneApoyo),
                        ComisionOriginal = g.Sum(x => x.ComisionCalculada),
                        Titulares = g.Sum(x => x.MontoTitular),
                        Apoyos = g.Sum(x => x.MontoApoyo),
                        Estado = inconsistente ? "INCONSISTENCIA" : pendiente ? "PENDIENTE" : "REVISADA"
                    };
                })
                .ToList();
        }

        private static ComisionRevisionEstadoViewModel ConstruirEstado(
            List<ComisionRevisionSucursalViewModel> sucursales,
            List<ComisionRevisionFilaViewModel> filas)
        {
            var tieneInconsistencias = sucursales.Any(x => x.TieneInconsistencias);
            var todoRevisado = sucursales.Count > 0 && sucursales.All(x => x.Revisada);

            return new ComisionRevisionEstadoViewModel
            {
                Inicializada = filas.Count > 0 && filas.All(x => x.RevisionId.HasValue),
                TodoRevisado = todoRevisado,
                TieneInconsistencias = tieneInconsistencias,
                TotalSucursales = sucursales.Count,
                SucursalesRevisadas = sucursales.Count(x => x.Revisada),
                TotalColaboradores = filas.Count,
                ColaboradoresConApoyo = filas.Count(x => x.TieneApoyo),
                TotalComisionOriginal = filas.Sum(x => x.ComisionCalculada),
                TotalTitulares = filas.Sum(x => x.MontoTitular),
                TotalApoyos = filas.Sum(x => x.MontoApoyo)
            };
        }

        private async Task<int> ObtenerUsuarioRegistroIdAsync(Guid usuarioId)
        {
            var usuario = await _context.Usuarios
                .AsNoTracking()
                .Where(x => x.UserId == usuarioId)
                .Select(x => x.Id)
                .FirstOrDefaultAsync();

            return usuario > 0 ? usuario : 0;
        }
    }
}
