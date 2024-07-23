using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Utils;
using taurus_data.Models.Database;

namespace taurus_cm.Areas.Catalogo.Controllers
{
    [SecurityFilter]
    [Area("Catalogo")]
    public class ExcusaController : BaseController
    {
        private readonly credit_managerContext _context;
        private readonly ILogger _logger;
        public ExcusaController(credit_managerContext context,ILogger<ExcusaController> logger, IHttpContextAccessor accessor, IConfiguration configuration) : base(accessor, configuration)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            return View();
        }
        public async Task<IActionResult> ObtenerExcusas() {
            var response = await _context.Excusas.ToListAsync();
            return Json(response);
        }
    }
}
