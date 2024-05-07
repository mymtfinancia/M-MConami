using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Utils;
using taurus_data.Interfaces;
using taurus_data.Models.Database;

namespace taurus_cm.Areas.Cobranza.Controllers
{
    [SecurityFilter]
    [Area("Cobranza")]
    public class CobranzaController : BaseController
    {
        private readonly  ILogger<CobranzaController> _logger;
        private readonly IUnitOfWork _unitOfWork;
        private readonly credit_managerContext _context;
        public CobranzaController(ILogger<CobranzaController> logger,IUnitOfWork unitOfWork, credit_managerContext context ,IHttpContextAccessor accessor, IConfiguration configuration) : base(accessor, configuration)
        {
            _unitOfWork = unitOfWork;
            _context = context;
            _logger = logger;
        }

        public IActionResult MoraVigente()
        {
            return View("MoraVigente");
        }
        public IActionResult MoraVencida()
        {
            return View("MoraVencida");
        }
        public async Task<IActionResult> ClientesMoraVigente(int diasInicio = 0, int diasFinal = 0) { 
            List<Cartera> carteraList = new List<Cartera>();
            if (diasFinal > 0) {
                carteraList = await _context.Cartera.Where(a => a.CuotasEnMora >= diasInicio && a.CuotasEnMora <= diasFinal && a.Estado == "En Mora").ToListAsync();
            }
            else {
                carteraList = await _context.Cartera.Where(a => a.Estado == "En Mora").Take(50).ToListAsync();
            }
            return PartialView("_ListadoMoraVigente", carteraList);
        }
    }
}
