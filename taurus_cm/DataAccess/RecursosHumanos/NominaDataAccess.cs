using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System;
using System.Data;

using taurus_cm.Models.RecursosHumanos.ViewModel;
using taurus_data.Models.Database;

namespace taurus_cm.DataAccess.RecursosHumanos
{
    public class NominaDataAccess
    {
        private readonly credit_managerContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;
        public NominaDataAccess(credit_managerContext context, IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
        }

        public List<NominaPeriodos> ObtenerTodos()
        {
            return _context.NominaPeriodos
                .Include(x => x.CicloSalarial)
                .OrderByDescending(x => x.FechaInicio)
                .AsNoTracking()
                .ToList();
        }

        public List<NominaViewModels.PeriodoNominaViewModel> ObtenerPeriodosConTotales()
        {
            var query = from p in _context.NominaPeriodos
                        let ingresos = _context.Set<NominaEmpleados>()
                            .Where(ne => ne.NominaPeriodoId == p.Id)
                            .Sum(ne => ne.TotalIngresos) ?? 0
                        let deducciones = _context.Set<NominaEmpleados>()
                            .Where(ne => ne.NominaPeriodoId == p.Id)
                            .Sum(ne => ne.TotalDeducciones) ?? 0
                        orderby p.FechaInicio descending
                        select new NominaViewModels.PeriodoNominaViewModel
                        {
                            Id = p.Id,
                            FechaInicio = p.FechaInicio.HasValue ? DateOnly.FromDateTime(p.FechaInicio.Value) : DateOnly.MinValue,
                            FechaFin = p.FechaFin.HasValue ? DateOnly.FromDateTime(p.FechaFin.Value) : DateOnly.MinValue,
                            EstadoId = p.EstadoId ?? 0,
                            TotalIngresos = ingresos,
                            TotalDeducciones = deducciones
                        };

            return query.AsNoTracking().ToList();
        }

        public NominaPeriodos? ObtenerPeriodoPorId(int id)
        {
            return _context.NominaPeriodos
                .AsNoTracking()
                .FirstOrDefault(x => x.Id == id);
        }

        public NominaPeriodos? ObtenerUltimoPeriodo()
        {
            return _context.NominaPeriodos
                .OrderByDescending(x => x.FechaFin)
                .FirstOrDefault();
        }

        public List<CiclosSalariales> ObtenerCiclosActivos()
        {
            return _context.CiclosSalariales
                .Where(x => x.Activo == true)
                .AsNoTracking()
                .ToList();
        }

        public bool ExistePeriodoEnFechas(DateOnly inicio, DateOnly fin)
        {
            return _context.NominaPeriodos.Any(x =>
                (inicio >= DateOnly.FromDateTime(x.FechaInicio.Value) && inicio <= DateOnly.FromDateTime(x.FechaFin.Value)) ||
                (fin >= DateOnly.FromDateTime(x.FechaInicio.Value) && fin <= DateOnly.FromDateTime(x.FechaFin.Value)));
        }

        public bool ExisteNominaAbierta(int estadoAbiertoId)
        {
            return _context.NominaPeriodos.Any(x => x.EstadoId == estadoAbiertoId);
        }

        public void CrearPeriodoNomina(DateOnly fechaInicio, DateOnly fechaFin, int cicloId, string usuarioId)
        {
            var pFechaInicio = fechaInicio.ToDateTime(TimeOnly.MinValue);
            var pFechaFin = fechaFin.ToDateTime(TimeOnly.MinValue);

            _context.Database.ExecuteSqlRaw(
                "EXEC RH.SP_CrearPeriodoNomina @FechaInicio = {0}, @FechaFin = {1}, @CicloId = {2}, @UsuarioId = {3}",
                pFechaInicio, pFechaFin, cicloId, usuarioId);
        }

        public List<NominaViewModels.DetalleEmpleadoNominaViewModel> ObtenerDetallesNomina(int periodoId)
        {
            var fiscales = _context.Set<NominaEmpleados>()
                .Where(ne => ne.NominaPeriodoId == periodoId)
                .Select(ne => new
                {
                    ne.Id,
                    BaseInss = ne.InssMovimientos.Select(x => x.BaseCalculo).FirstOrDefault() ?? 0,
                    InssLaboral = ne.InssMovimientos.Select(x => x.AporteEmpleado).FirstOrDefault() ?? 0,
                    InssPatronal = ne.InssMovimientos.Select(x => x.AportePatronal).FirstOrDefault() ?? 0,
                    Ir = ne.IrMovimientos.Select(x => x.MontoRetenido).FirstOrDefault() ?? 0
                })
                .ToDictionary(x => x.Id, x => x);

            var query = _context.Set<NominaEmpleados>()
                .Include(ne => ne.Empleado)
                .ThenInclude(e => e.Cargo)
                .Include(ne => ne.NominaDetalle)
                .Where(ne => ne.NominaPeriodoId == periodoId)
                .Select(ne => new
                {
                    NominaEmpleadoId = ne.Id,
                    ne.EmpleadoId,
                    Nombre = ne.Empleado.Nombres,
                    Apellido = ne.Empleado.Apellidos,
                    ne.Empleado.CodigoEmpleado,
                    Cargo = ne.Empleado.Cargo.Nombre,
                    SalarioBase = ne.SalarioBase ?? 0,
                    BonoFijo = ne.Bonofijo ?? 0,
                    Ingresos = ne.TotalIngresos ?? 0,
                    Deducciones = ne.TotalDeducciones ?? 0,
                    IngresosBase = ne.TotalIngresosBase ?? 0,
                    IngresosBono = ne.TotalIngresosBono ?? 0,
                    DeduccionesBase = ne.TotalDeduccionesBase ?? 0,
                    DeduccionesBono = ne.TotalDeduccionesBono ?? 0,
                    NetoBase = ne.NetoBase ?? 0,
                    NetoBono = ne.NetoBono ?? 0
                })
                .AsNoTracking();

            var datos = query.ToList();

            return datos.Select(x =>
            {
                fiscales.TryGetValue(x.NominaEmpleadoId, out var fiscal);

                return new NominaViewModels.DetalleEmpleadoNominaViewModel
                {
                    NominaEmpleadoId = x.NominaEmpleadoId,
                    EmpleadoId = x.EmpleadoId,
                    NombreCompleto = $"{x.Nombre} {x.Apellido}".Trim(),
                    CodigoEmpleado = x.CodigoEmpleado,
                    Cargo = x.Cargo ?? "Sin Cargo",
                    SalarioBase = x.SalarioBase,
                    BonoFijo = x.BonoFijo,
                    Ingresos = x.Ingresos,
                    Deducciones = x.Deducciones,
                    IngresosBase = x.IngresosBase,
                    IngresosBono = x.IngresosBono,
                    DeduccionesBase = x.DeduccionesBase,
                    DeduccionesBono = x.DeduccionesBono,
                    NetoBase = x.NetoBase,
                    NetoBono = x.NetoBono,
                    BaseInss = fiscal?.BaseInss ?? 0,
                    InssLaboral = fiscal?.InssLaboral ?? 0,
                    InssPatronal = fiscal?.InssPatronal ?? 0,
                    Ir = fiscal?.Ir ?? 0
                };
            }).OrderBy(x => x.NombreCompleto).ToList();
        }

        public async Task<string?> CalcularNominaPeriodoAsync(int nominaPeriodoId, Guid usuarioId)
        {
            try
            {
                var parameterreturnValue = new SqlParameter
                {
                    ParameterName = "returnValue",
                    Direction = ParameterDirection.Output,
                    SqlDbType = SqlDbType.Int
                };

                var sqlParameters = new[]
                {
                new SqlParameter
                {
                    ParameterName = "NominaPeriodoId",
                    Value = nominaPeriodoId,
                    SqlDbType = SqlDbType.Int
                },
                new SqlParameter
                {
                    ParameterName = "UsuarioId",
                    Value = usuarioId,
                    SqlDbType = SqlDbType.UniqueIdentifier
                },
                parameterreturnValue
            };

                await _context.Database.ExecuteSqlRawAsync(
                    "EXEC @returnValue = [RH].[SP_CalcularNominaPeriodo] @NominaPeriodoId = @NominaPeriodoId, @UsuarioId = @UsuarioId",
                    sqlParameters);

                if ((int)parameterreturnValue.Value != 0)
                    return $"El proceso retornó el código de error: {parameterreturnValue.Value}";

                return null;
            }
            catch (SqlException ex)
            {
                return ex.Message;
            }
            catch (Exception ex)
            {
                return $"Error inesperado al calcular nómina: {ex.Message}";
            }
        }

        public async Task CerrarPeriodoNominaAsync(int nominaPeriodoId, Guid usuarioId)
        {
            await _context.Database.ExecuteSqlRawAsync(
                "EXEC RH.SP_CerrarPeriodoNomina @NominaPeriodoId = {0}, @UsuarioId = {1}",
                nominaPeriodoId, usuarioId);
        }

        public async Task<(NominaEmpleados Nomina, NominaPeriodos Periodo)?> ObtenerNominaEmpleadoCompleta(
            int nominaEmpleadoId)
        {
            var nomina = await _context.Set<NominaEmpleados>()
                .Include(ne => ne.Empleado)
                .ThenInclude(e => e.Cargo)
                .Include(ne => ne.NominaDetalle)
                .AsNoTracking()
                .FirstOrDefaultAsync(ne => ne.Id == nominaEmpleadoId);

            if (nomina == null) return null;

            var periodo = await _context.NominaPeriodos
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == nomina.NominaPeriodoId);

            return (nomina, periodo);
        }

        public async Task<List<HorasExtras>> ObtenerHorasExtrasPorPeriodo(int empleadoId, DateOnly inicio, DateOnly fin)
        {
            return await _context.HorasExtras
                .Where(x => x.EmpleadoId == empleadoId && x.Aprobado == true && DateOnly.FromDateTime(x.Fecha) >= inicio && DateOnly.FromDateTime(x.Fecha) <= fin)
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<List<Bonificaciones>> ObtenerBonificacionesPorPeriodo(int empleadoId, DateOnly inicio,
            DateOnly fin)
        {
            return await _context.Bonificaciones
                .Where(x => x.EmpleadoId == empleadoId && x.Aprobado == true && DateOnly.FromDateTime(x.Fecha) >= inicio && DateOnly.FromDateTime(x.Fecha) <= fin)
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<List<Deducciones>> ObtenerDeduccionesPorPeriodo(
        int empleadoId,
        DateOnly inicio,
        DateOnly fin)
        {
            return await _context.Deducciones
                .Where(x =>
                    x.EmpleadoId == empleadoId
                    && x.Aprobado == true
                    && x.Activa == true

                    &&

                    (
                        /* =========================================
                           DEDUCCIONES CON RANGO
                           ========================================= */
                        (
                            x.FechaInicio != null
                            && x.FechaFin != null

                            && DateOnly.FromDateTime(x.FechaInicio.Value) <= fin
                            && DateOnly.FromDateTime(x.FechaFin.Value) >= inicio
                        )

                        ||

                        /* =========================================
                           DEDUCCION UNICA
                           ========================================= */
                        (
                            x.FechaInicio == null
                            && x.FechaFin == null

                            && DateOnly.FromDateTime(x.Fecha) >= inicio
                            && DateOnly.FromDateTime(x.Fecha) <= fin
                        )
                    )
                )
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<InssMovimientos?> ObtenerINSSMovimiento(int nominaEmpleadoId)
        {
            return await _context.InssMovimientos
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.NominaEmpleadoId == nominaEmpleadoId);
        }

        public async Task<IrMovimientos?> ObtenerIRMovimiento(int nominaEmpleadoId)
        {
            return await _context.IrMovimientos
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.NominaEmpleadoId == nominaEmpleadoId);
        }

        public (decimal InssLab, decimal InssPat, decimal Ir,decimal Ina) ObtenerTotalesFiscales(int periodoId)
        {
            var inss = _context.InssMovimientos
                .Where(x => x.NominaEmpleado.NominaPeriodoId == periodoId)
                .GroupBy(x => 1)
                .Select(g => new
                {
                    Laboral = g.Sum(x => x.AporteEmpleado),
                    Patronal = g.Sum(x => x.AportePatronal),
                    INATEC = g.Sum(x => (x.BaseCalculo ?? 0) * 0.02m)
                }).FirstOrDefault();

            var ir = _context.IrMovimientos
                .Where(x => x.NominaEmpleado.NominaPeriodoId == periodoId)
                .Sum(x => x.MontoRetenido);

            return (inss?.Laboral ?? 0, inss?.Patronal ?? 0, ir ?? 0, inss?.INATEC ?? 0);
        }

        public async Task<List<NominaEmpleados>> ObtenerNominasPorPeriodoAsync(int periodoId)
        {
            return await _context.Set<NominaEmpleados>()
                .Include(ne => ne.Empleado)
                .ThenInclude(e => e.Cargo)
                .Include(ne => ne.NominaDetalle)
                .Include(ne => ne.InssMovimientos)
                .Include(ne => ne.IrMovimientos)
                .Where(ne => ne.NominaPeriodoId == periodoId)
                .AsNoTracking()
                .OrderBy(ne => ne.Empleado.Nombres)
                .ThenBy(ne => ne.Empleado.Apellidos)
                .ToListAsync();
        }
    }
}
