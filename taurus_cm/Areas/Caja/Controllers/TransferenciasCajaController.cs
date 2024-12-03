using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Utils;
using taurus_data.Models.Database;

namespace taurus_cm.Areas.Caja.Controllers
{
    [SecurityFilter]
    [Area("Caja")]
    public class TransferenciasCajaController : BaseController
    {
        private readonly ILogger<TransferenciasCajaController> _logger;
        private readonly credit_managerContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public TransferenciasCajaController(credit_managerContext context, UserManager<IdentityUser> userManager, ILogger<TransferenciasCajaController> logger,
            IHttpContextAccessor accessor, IConfiguration configuration)
            : base(accessor, configuration)
        {
            _logger = logger;
            _context = context;
            _userManager = userManager;
        }
        public IActionResult TransferenciaCaja()
        {
            return View();
        }
        [HttpGet]
        public IActionResult ListadodeTransferencias()
        {
            return View();
        }
    }
}
