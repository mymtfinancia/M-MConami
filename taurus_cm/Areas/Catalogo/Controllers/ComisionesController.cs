using Microsoft.AspNetCore.Mvc;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Utils;
using taurus_data.Models.Database;

namespace taurus_cm.Areas.Catalogo.Controllers
{
    [SecurityFilter]
    [Area("Catalogo")]
    public class ComisionesController : BaseController
    {
        private readonly credit_managerContext _context;
        private readonly ILogger _logger;

        public ComisionesController(credit_managerContext context, ILogger<ComisionesController> logger, IHttpContextAccessor accessor, IConfiguration configuration) : base(accessor, configuration)
        {
            _context = context;
            _logger = logger;
        }
        public IActionResult ReglasComisiones()
        {
            return View();
        }
    }
}
