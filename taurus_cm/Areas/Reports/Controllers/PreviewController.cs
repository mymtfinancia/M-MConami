using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Utils;
using taurus_data.Models.Database;
using taurus_data.Repositories.Reports;

namespace taurus_cm.Areas.Reports.Controllers
{
    [SecurityFilter(actionName: "")]
    [Area("Reports")]
    public class PreviewController : BaseController
    {
        private readonly credit_managerContext _context;

        public PreviewController(credit_managerContext context, IHttpContextAccessor accessor, IConfiguration configuration) : base(accessor, configuration)
        {
            _context = context;
        }

        public async Task<IActionResult> IndicadoresPorPromotor()
        {
            var data = await _context.Procedures.IndicadoresPromotorAsync();
            return PartialView(data);
        }

        [HttpPost]
        public async Task<IActionResult> Desembolsos(DateTime? start, DateTime? end, int? promotorId, string sucursal, [FromServices] IReportsRepository _reports)
        {
            if (start.HasValue && end.HasValue)
            {
                var data = await _reports.GetDesembolsosAsync(start.Value, end.Value, promotorId, sucursal);
                return PartialView(data);
            }

            return PartialView(new List<Desembolsos>());
        }
        [HttpPost]
        public async Task<IActionResult> ActaComite(DateTime? start, DateTime? end, string sucursal, [FromServices] IReportsRepository _reports)
        {
            if (start.HasValue && end.HasValue)
            {
                var data = await _reports.GetActaComiteAsync(start.Value, end.Value, sucursal);
                return PartialView(data);
            }

            return PartialView(new List<ActaComite>());
        }
    }
}
