using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SinRiesgoServices;
using System.Linq;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Utils;
using taurus_data.Models.Database;
using taurus_data.Models.prueba;

namespace taurus_cm.Areas.Galeria.Controllers
{
    [SecurityFilter]
    [Area("Galeria")]
    public class GaleriaController : BaseController
    {
        private readonly ILogger<GaleriaController> _logger;
        private readonly credit_managerContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public GaleriaController(credit_managerContext context, UserManager<IdentityUser> userManager, ILogger<GaleriaController> logger,
            IHttpContextAccessor accessor, IConfiguration configuration)
            : base(accessor, configuration)
        {
            _logger = logger;
            _context = context;
            _userManager = userManager;
        }
        public IActionResult Index()
        {
            return View();
        }

        [HttpGet]
        public IActionResult GetGalleryImages(int IdCredito)
        {
            if (IdCredito == 0)
            {
                return BadRequest("Debe proporcionar un IdCredito válido.");
            }

            try
            {
                var cartera = _context.EstadoCuentaCartera.FirstOrDefault(a => a.IdCredito == IdCredito);
                var imagenes = _context.Procedures.sp_obtenerImagenAsync(IdCredito).Result;

                // Almacenar información en ViewBag
                ViewBag.Cartera = cartera;
                ViewBag.Imagenes = imagenes ?? new List<sp_obtenerImagenResult>();

                return View("Index"); 
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener datos para el crédito {IdCredito}", IdCredito);
                return StatusCode(500, "Ocurrió un error al procesar tu solicitud.");
            }
        }



    }
}
