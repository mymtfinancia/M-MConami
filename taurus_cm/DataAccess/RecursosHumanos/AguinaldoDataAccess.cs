using Microsoft.EntityFrameworkCore;
using taurus_cm.Models.RecursosHumanos.ViewModel;
using taurus_data.Models.Database;

namespace taurus_cm.DataAccess.RecursosHumanos
{
    public class AguinaldoDataAccess
    {
        private readonly credit_managerContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;
        public AguinaldoDataAccess(credit_managerContext context, IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<List<AguinaldoListadoViewModel>> ObtenerListadoAsync()
        {
            return await _context.Aguinaldos
                .OrderByDescending(x => x.Anio)
                .ThenByDescending(x => x.Id)
                .Select(x => new AguinaldoListadoViewModel
                {
                    Id = x.Id,
                    Anio = x.Anio,
                    TotalBruto = x.TotalBruto,
                    TotalDeducciones = x.TotalDeducciones,
                    TotalNeto = x.TotalNeto,
                    FechaGeneracion = x.FechaGeneracion,

                    TotalEmpleados = x.AguinaldoDetalle.Count(),

                    Estado = x.EstadoProcesoId,

                    ClaseEstado = x.EstadoProcesoId == 3 ? "warning" : x.EstadoProcesoId == 3
                                ? "danger"
                                : "success"
                })
                .ToListAsync();
        }
        public async Task GenerarAsync(int anio, Guid usuarioId, string? observacion)
        {
            await _context.Database.ExecuteSqlRawAsync(
                "EXEC RH.sp_GenerarAguinaldo @p0,@p1,@p2",
                anio,
                usuarioId,
                observacion ?? ""
            );
        }

        public async Task AprobarAsync(int aguinaldoId, Guid usuarioId)
        {
            await _context.Database.ExecuteSqlRawAsync(
                "EXEC RH.sp_AprobarAguinaldo @p0,@p1",
                aguinaldoId,
                usuarioId
            );
        }

        public async Task AnularAsync(int aguinaldoId, Guid usuarioId)
        {
            await _context.Database.ExecuteSqlRawAsync(
                "EXEC RH.sp_AnularAguinaldo @p0,@p1",
                aguinaldoId,
                usuarioId
            );
        }

        public async Task<List<AguinaldoDetalleViewModel>> ObtenerDetalleAsync(int aguinaldoId, int? sucursalId = null)
        {
            var registros = await _context.AguinaldoDetalle
                .Include(x => x.Empleado)
                .Where(x => x.AguinaldoId == aguinaldoId)
                .Where(x => !sucursalId.HasValue || x.Empleado.SucursalTrabajoId == sucursalId.Value)
                .Select(x => new AguinaldoDetalleViewModel
                {
                    AguinaldoId = x.AguinaldoId,
                    EmpleadoId = x.EmpleadoId,

                    NombreEmpleado = x.Empleado.Nombres + " " + x.Empleado.Apellidos,
                    CodigoEmpleado = x.Empleado.CodigoEmpleado,
                    CodigoInss = x.Empleado.Inss ?? string.Empty,
                    Cargo = x.Empleado.Cargo != null ? x.Empleado.Cargo.Nombre : "Sin cargo",
                    SucursalTrabajoId = x.Empleado.SucursalTrabajoId,

                    FechaIngreso = x.FechaIngreso,
                    FechaCorte = x.FechaCorte,

                    SalarioBase = x.SalarioBase,
                    SalarioPromedio = x.SalarioPromedio,
                    Viatico = x.Viatico,
                    ComisionMasAlta = x.ComisionMasAlta,

                    DiasLaborados = x.DiasLaborados,
                    MesesLaborados = x.MesesLaborados,

                    MontoAguinaldo = x.MontoAguinaldo,
                    AdelantoAguinaldo = x.AdelantoAguinaldo,

                    INSS = x.Inss,
                    IR = x.Ir,

                    NetoPagar = x.NetoPagar
                })
                .ToListAsync();

            var sucursalIds = registros
                .Where(x => x.SucursalTrabajoId.HasValue)
                .Select(x => x.SucursalTrabajoId!.Value)
                .Distinct()
                .ToList();

            var sucursales = sucursalIds.Count == 0
                ? new Dictionary<int, string>()
                : await _context.Sucursal
                    .AsNoTracking()
                    .Where(x => sucursalIds.Contains(x.Id))
                    .ToDictionaryAsync(x => x.Id, x => x.Nombre ?? "Sin sucursal");

            foreach (var registro in registros)
            {
                registro.Sucursal = registro.SucursalTrabajoId.HasValue
                    && sucursales.TryGetValue(registro.SucursalTrabajoId.Value, out var sucursal)
                        ? sucursal
                        : "Sin sucursal";
            }

            return registros
                .OrderBy(x => x.Sucursal)
                .ThenBy(x => x.NombreEmpleado)
                .ToList();
        }
    }
}
