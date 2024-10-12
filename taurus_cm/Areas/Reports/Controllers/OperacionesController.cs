using Microsoft.AspNetCore.Mvc;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Areas.Reports.Models;
using taurus_cm.Utils;

namespace taurus_cm.Areas.Reports.Controllers
{
    [SecurityFilter(actionName: "")]
    [Area("Reports")]
    public class OperacionesController : BaseController
    {
        public OperacionesController(IHttpContextAccessor accessor, IConfiguration configuration) : base(accessor, configuration)
        {
            
        }

        public IActionResult Arqueo(string id) => View("Template", new ReportRecord("Operaciones/Arqueo", new { promotor = id }));
    }
}
