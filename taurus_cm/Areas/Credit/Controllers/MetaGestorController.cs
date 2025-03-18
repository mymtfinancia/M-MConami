using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Utils;
using taurus_data.Interfaces;
using taurus_data.Models.Database;

namespace taurus_cm.Areas.Credit.Controllers
{
    [SecurityFilter]
    [Area("Credit")]
    public class MetaGestorController : BaseController
    {
        private readonly ILogger<MetaGestorController> _logger;
        private readonly IUnitOfWork _unitOfWork;
        private readonly credit_managerContext _context;
        private readonly IApplicationUser _aplication;

        public MetaGestorController(ILogger<MetaGestorController> logger, IUnitOfWork unitOfWork, IHttpContextAccessor accessor,
            IConfiguration configuration, credit_managerContext context, IApplicationUser applicationUser) : base(accessor, configuration)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
            _context = context;
            _aplication = applicationUser;
        }
        public async Task<IActionResult> MetaGestor(int? IdPromotor)
        {
            int idFiltro = IdPromotor ?? _aplication.UsuarioLogeado.Id;

            MetasGestorV metaGestor = await _context.MetasGestorV
                .Where(m => m.FechaCreacion.Date == DateTime.Now.Date && m.Idpromotor == idFiltro)
                .FirstOrDefaultAsync();

            return View(metaGestor);
        }
    }
}
