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

        public async Task<List<AguinaldoDetalleViewModel>> ObtenerDetalleAsync(int aguinaldoId)
        {
            return await _context.AguinaldoDetalle
                .Include(x => x.Empleado)
                .Where(x => x.AguinaldoId == aguinaldoId)
                .Select(x => new AguinaldoDetalleViewModel
                {
                    AguinaldoId = x.AguinaldoId,
                    EmpleadoId = x.EmpleadoId,

                    NombreEmpleado = x.Empleado.Nombres + " " + x.Empleado.Apellidos,
                    CodigoEmpleado = x.Empleado.CodigoEmpleado,

                    FechaIngreso = x.FechaIngreso,

                    SalarioBase = x.SalarioBase,
                    SalarioPromedio = x.SalarioPromedio,

                    DiasLaborados = x.DiasLaborados,
                    MesesLaborados = x.MesesLaborados,

                    MontoAguinaldo = x.MontoAguinaldo,

                    INSS = 0m,
                    IR = 0m,

                    NetoPagar = x.NetoPagar
                })
                .ToListAsync();
        }
    }
}
