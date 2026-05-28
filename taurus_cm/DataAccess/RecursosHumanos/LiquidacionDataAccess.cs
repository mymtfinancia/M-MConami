using Microsoft.EntityFrameworkCore;
using taurus_cm.Models.RecursosHumanos.ViewModel;
using taurus_data.Models.Database;

namespace taurus_cm.DataAccess.RecursosHumanos
{
    public class LiquidacionDataAccess
    {
        private readonly credit_managerContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public LiquidacionDataAccess(credit_managerContext context, IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<List<LiquidacionListadoViewModel>> ObtenerListadoAsync()
        {
            return await _context.Liquidaciones
                .Include(x => x.Empleado)
                .Include(x => x.TipoSalida)
                .OrderByDescending(x => x.FechaLiquidacion)
                .ThenByDescending(x => x.Id)
                .Select(x => new LiquidacionListadoViewModel
                {
                    Id = x.Id,
                    EmpleadoId = x.EmpleadoId ?? 0,
                    NombreEmpleado = x.Empleado != null
                        ? ((x.Empleado.Nombres ?? "") + " " + (x.Empleado.Apellidos ?? "")).Trim()
                        : "Sin empleado",
                    CodigoEmpleado = x.Empleado != null ? (x.Empleado.CodigoEmpleado ?? "") : "",
                    FechaLiquidacion = x.FechaLiquidacion,
                    FechaSalida = x.FechaSalida,
                    TipoSalidaNombre = x.TipoSalida != null ? (x.TipoSalida.Nombre ?? "Sin tipo") : "Sin tipo",
                    TotalIngresos = x.TotalIngresos ?? 0,
                    TotalDeducciones = x.TotalDeducciones ?? 0,
                    NetoPagar = x.NetoPagar ?? 0,
                    EstadoProcesoId = x.EstadoProcesoId ?? 0
                })
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<List<LiquidacionEmpleadoSelectorViewModel>> ObtenerEmpleadosAsync()
        {
            return await _context.Empleados
                .Include(x => x.Cargo)
                .Where(x => x.FechaFinalizacion == null)
                .OrderBy(x => x.Nombres)
                .ThenBy(x => x.Apellidos)
                .Select(x => new LiquidacionEmpleadoSelectorViewModel
                {
                    Id = x.Id,
                    NombreCompleto = ((x.Nombres ?? "") + " " + (x.Apellidos ?? "")).Trim(),
                    CodigoEmpleado = x.CodigoEmpleado ?? "",
                    Cargo = x.Cargo != null ? (x.Cargo.Nombre ?? "Sin cargo") : "Sin cargo"
                })
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<List<LiquidacionTipoSalidaSelectorViewModel>> ObtenerTiposSalidaAsync()
        {
            return await _context.TipoSalida
                .Where(x => x.Activo)
                .OrderBy(x => x.Orden)
                .ThenBy(x => x.Nombre)
                .Select(x => new LiquidacionTipoSalidaSelectorViewModel
                {
                    Id = x.Id,
                    Nombre = x.Nombre ?? "",
                    Descripcion = x.Descripcion ?? ""
                })
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task GenerarAsync(
            int empleadoId,
            DateTime fechaSalida,
            int tipoSalidaId,
            decimal? diasVacacionesPendientes,
            bool? aplicaPreaviso,
            Guid usuarioId,
            string? observacion)
        {
            await _context.Database.ExecuteSqlInterpolatedAsync($@"
                EXEC RH.sp_GenerarLiquidacionEmpleado
                    @EmpleadoId = {empleadoId},
                    @FechaSalida = {fechaSalida},
                    @TipoSalidaId = {tipoSalidaId},
                    @DiasVacacionesPendientes = {diasVacacionesPendientes},
                    @AplicaPreaviso = {aplicaPreaviso},
                    @GeneradoPorId = {usuarioId},
                    @Observacion = {observacion}");
        }

        public async Task AprobarAsync(int liquidacionId, Guid usuarioId)
        {
            await _context.Database.ExecuteSqlInterpolatedAsync($@"
                EXEC RH.sp_AprobarLiquidacion
                    @LiquidacionId = {liquidacionId},
                    @UsuarioId = {usuarioId}");
        }

        public async Task<LiquidacionDetalleViewModel?> ObtenerDetalleAsync(int liquidacionId)
        {
            var liquidacion = await _context.Liquidaciones
                .Include(x => x.Empleado)
                    .ThenInclude(x => x.Cargo)
                .Include(x => x.TipoSalida)
                .Include(x => x.LiquidacionDetalle)
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == liquidacionId);

            if (liquidacion == null)
                return null;

            var modelo = new LiquidacionDetalleViewModel
            {
                Id = liquidacion.Id,
                EmpleadoId = liquidacion.EmpleadoId ?? 0,
                NombreEmpleado = liquidacion.Empleado != null
                    ? ((liquidacion.Empleado.Nombres ?? "") + " " + (liquidacion.Empleado.Apellidos ?? "")).Trim()
                    : "Sin empleado",
                CodigoEmpleado = liquidacion.Empleado?.CodigoEmpleado ?? "",
                Cargo = liquidacion.Empleado?.Cargo?.Nombre ?? "Sin cargo",
                TipoSalidaNombre = liquidacion.TipoSalida?.Nombre ?? "Sin tipo de salida",
                Motivo = liquidacion.Motivo ?? "",
                ObservacionCalculo = liquidacion.ObservacionCalculo ?? "",
                FechaLiquidacion = liquidacion.FechaLiquidacion,
                FechaIngreso = liquidacion.FechaIngreso,
                FechaSalida = liquidacion.FechaSalida,
                SalarioPromedio = liquidacion.SalarioPromedio ?? 0,
                DiasVacacionesPendientes = liquidacion.DiasVacacionesPendientes ?? 0,
                DiasAguinaldoPendiente = liquidacion.DiasAguinaldoPendiente ?? 0,
                Preaviso = liquidacion.Preaviso ?? 0,
                DiasPreaviso = liquidacion.DiasPreaviso ?? 0,
                DiasIndemnizacion = liquidacion.DiasIndemnizacion ?? 0,
                AntiguedadAnios = liquidacion.AntiguedadAnios ?? 0,
                DiasSalarioPendiente = liquidacion.DiasSalarioPendiente ?? 0,
                SalarioPendiente = liquidacion.SalarioPendiente ?? 0,
                VacacionesPendientes = liquidacion.VacacionesPendientes ?? 0,
                Aguinaldo = liquidacion.Aguinaldo ?? 0,
                Indemnizacion = liquidacion.Indemnizacion ?? 0,
                TotalIngresos = liquidacion.TotalIngresos ?? 0,
                TotalDeducciones = liquidacion.TotalDeducciones ?? 0,
                NetoPagar = liquidacion.NetoPagar ?? 0,
                EstadoProcesoId = liquidacion.EstadoProcesoId ?? 0
            };

            modelo.Ingresos = liquidacion.LiquidacionDetalle
                .Where(x => x.Tipo == "I")
                .OrderBy(x => x.Id)
                .Select(x => new LiquidacionConceptoViewModel
                {
                    Nombre = string.IsNullOrWhiteSpace(x.Observacion) ? $"Concepto #{x.ConceptoNominaId}" : x.Observacion,
                    Monto = x.Monto,
                    Tipo = x.Tipo
                })
                .ToList();

            modelo.Deducciones = liquidacion.LiquidacionDetalle
                .Where(x => x.Tipo == "D")
                .OrderBy(x => x.Id)
                .Select(x => new LiquidacionConceptoViewModel
                {
                    Nombre = string.IsNullOrWhiteSpace(x.Observacion) ? $"Concepto #{x.ConceptoNominaId}" : x.Observacion,
                    Monto = x.Monto,
                    Tipo = x.Tipo
                })
                .ToList();

            return modelo;
        }
    }
}
