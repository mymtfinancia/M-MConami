using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.EntityFrameworkCore;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Helpers;
using taurus_cm.Utils;
using taurus_data.Constants;
using taurus_data.Interfaces;
using taurus_data.Models.Database;
using taurus_data.Models.ModelDTO;

namespace taurus_cm.Areas.Usuario.Controllers
{
    [SecurityFilter(actionName: "")]
    [Area("Usuario")]
    public class GrupoSupervisoresController : BaseController
    {
        private readonly credit_managerContext _context;
        private readonly IConfiguration _configuration;
        private readonly ILogger<GrupoSupervisoresController> _logger;
        private readonly ICompositeViewEngine _viewEngine;
        private readonly IApplicationUser _applicationUser;

        public GrupoSupervisoresController(credit_managerContext context, ICompositeViewEngine viewEngine, IHttpContextAccessor accessor, IConfiguration configuration,
            ILogger<GrupoSupervisoresController> logger, IApplicationUser applicationUser)
            : base(accessor, configuration)
        {
            _context = context;
            _configuration = configuration;
            _logger = logger;
            _viewEngine = viewEngine;
            _applicationUser = applicationUser;
        }

        public async Task<IActionResult> AsignarGestor()
        {
            var supervisores = await _context.DatosGeneralesColaboradorV
                    .Where(s => s.Puesto == (int)EnumPuestos.SupervisorDeCreditos && s.Estado == true)
                    .OrderBy(c => c.NombreSucursal)         
                    .ThenBy(c => c.Nombres)
                    .ToListAsync();

            var gestores = await _context.DatosGeneralesColaboradorV
                    .Where(s => s.Puesto == (int)EnumPuestos.OficialDeCredito && s.Estado == true)
                    .OrderBy(c => c.NombreSucursal)
                    .ThenBy(c => c.Nombres)
                    .ToListAsync();

            ViewBag.supervisores = supervisores;
            ViewBag.gestores = gestores;
            return View();
        }
        [HttpPost]
        public IActionResult GuardarAsignaciones([FromBody] Dictionary<string, string> asignaciones)
        {
            Console.WriteLine(asignaciones.ToList());
            return Ok();
        }

    }
}
