using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Utils;
using taurus_data.Models.Database;

namespace taurus_cm.Areas.Reports.Controllers
{
    [SecurityFilter(actionName: "")]
    [Area("Reports")]
    public class UIController : BaseController
    {
        private readonly credit_managerContext _context;

        public UIController(credit_managerContext context, IHttpContextAccessor accessor, IConfiguration configuration) : base(accessor, configuration)
        {
            _context = context;
        }

        public IActionResult Gerente()
        {
            return View();
        }

        public IActionResult CreditosPorVencer()
        {
            return View();
        }

        public IActionResult RepClientes()
        {
            List<Clientes2V> model = _context.Clientes2V.OrderBy(a => a.Nombres).ToList();
            return View(model);
        }

        public IActionResult RepHistorialPagos()
        {
            List<HistorialPagos> model = _context.HistorialPagos
                .Where(a => a.Fecha.Date == DateTime.Now.Date)
                .OrderBy(a => a.Id)
                .ToList();

            return View(model);
        }

        public IActionResult DetHistPagos(DateTime fecInicio, DateTime fecFinal)
        {
            List<HistorialPagos> model = _context.HistorialPagos
                .Where(a => a.Fecha.Date >= fecInicio.Date && a.Fecha.Date <= fecFinal.Date)
                .OrderBy(a => a.Id)
                .ToList();

            return PartialView("_HistorialPagosTabla", model);
        }

        public IActionResult Desembolsos()
        {
            return View();
        }

        public IActionResult DetCreditosPorVencer(DateTime fecInicio, DateTime fecFinal)
        {
            List<CreditosProximosVencer> model = _context.CreditosProximosVencer
                .Where(a => a.FechaCancelacion >= fecInicio && a.FechaCancelacion <= fecFinal)
                .OrderBy(a => a.FechaCancelacion)
                .ToList();
            _context.Dispose();

            return PartialView("_CredPorVencerTabla", model);
        }

        public async Task<IActionResult> RecuperacionPorEstado()
        {
            List<RecuperacionPorEstadoResult> model = await _context.Procedures.RecuperacionPorEstadoAsync(null, null, null, null);
            List<DatosGeneralesColaborador> promotores = await _context.DatosGeneralesColaborador
                .Where(a => a.Puesto == 1 && a.Estado.Value).OrderBy(a => a.Nombres).ToListAsync();

            await _context.DisposeAsync();

            this.ViewBag.Promotores = promotores;
            return View(model);
        }
        public async Task<IActionResult> FiltroRecPorEstado(DateTime fecInicio, DateTime fecFinal, int idAnalista = 0, int idSucursal = 0)
        {
            List<RecuperacionPorEstadoResult> model = await _context.Procedures.RecuperacionPorEstadoAsync(fecInicio, fecFinal, idAnalista, idSucursal);
            await _context.DisposeAsync();

            return PartialView("_RecPorEstadoTabla", model);
        }

        public async Task<IActionResult> InformeDelMes()
        {
            int currentYear = DateTime.Now.Year;
            int currentMonth = DateTime.Now.Month;
            int lastDay = DateTime.DaysInMonth(currentYear, currentMonth);
            List<DatosGeneralesColaborador> promotores = _context.DatosGeneralesColaborador.Where(a => a.Estado.Value && a.Puesto == 1).ToList();

            var sqlParameters = new[]
            {
                new Microsoft.Data.SqlClient.SqlParameter
                {
                    ParameterName = "Start",
                    Value = (new DateTime(currentYear, currentMonth, 1)),
                    SqlDbType = System.Data.SqlDbType.Date
                },
                new Microsoft.Data.SqlClient.SqlParameter
                {
                    ParameterName = "End",
                    Value = (new DateTime(currentYear, currentMonth, lastDay)),
                    SqlDbType = System.Data.SqlDbType.Date
                }
            };

            var result = await _context.SqlQueryAsync<InformeDelMesResult>("EXEC Reporte.InformeDelMes @Start, @End", sqlParameters);

            this.ViewBag.Promotores = promotores;
            return View(result);
        }
        public async Task<IActionResult> InformeDelMesFiltro(DateTime fecInicio, DateTime fecFinal, int idOficialCredito)
        {
            var sqlParameters = new[]
            {
                new Microsoft.Data.SqlClient.SqlParameter
                {
                    ParameterName = "Start",
                    Value = fecInicio,
                    SqlDbType = System.Data.SqlDbType.Date
                },
                new Microsoft.Data.SqlClient.SqlParameter
                {
                    ParameterName = "End",
                    Value = fecFinal,
                    SqlDbType = System.Data.SqlDbType.Date
                }
            };

            var result = await _context.SqlQueryAsync<InformeDelMesResult>("EXEC Reporte.InformeDelMes @Start, @End", sqlParameters);

            if (idOficialCredito > 0)
                result = result.Where(a => a.IdPromotor == idOficialCredito).ToList();

            return PartialView("_InformeDelMesTabla", result);
        }

        public IActionResult ReportePagosAnulados()
        {
            List<HistAnulacionPagoV> model = _context.HistAnulacionPagoV.
                Where(a => a.CreadoEn == DateTime.Now.Date).
                OrderBy(a => a.Id).ToList();
            return View(model);
        }
        public IActionResult ObtenerPagosAnulados(DateTime fechaInicio, DateTime fechaFinal)
        {
            List<HistAnulacionPagoV> model = _context.HistAnulacionPagoV.
                Where(a => a.FechaAnulacion.Date >= fechaInicio.Date && a.FechaAnulacion.Date <= fechaFinal.Date)
                .OrderBy(a => a.Id)
                .ToList();
            return PartialView("_TablaHistorialPagosAnulados", model);
        }
    }
}
