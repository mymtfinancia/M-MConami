using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SixLabors.ImageSharp;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Utils;
using taurus_data.Models.Database;
using taurus_data.Models.Database.Partials;

namespace taurus_cm.Areas.Catalogo.Controllers
{
    [SecurityFilter]
    [Area("Catalogo")]
    public class DepartamentosController : BaseController
    {
        private readonly credit_managerContext _context;
        private readonly ILogger _logger;
        public DepartamentosController(credit_managerContext context, ILogger<DepartamentosController> logger, IHttpContextAccessor accessor, IConfiguration configuration) : base(accessor, configuration)
        {
            _context = context;
            _logger = logger;
        }

       
        public IActionResult Index()
        {
            return View ();
        }

    
        public async Task<IActionResult> GuardarDepartamento(string nombre)
        {
            try
            {
                Departamentos model = new();
                
                model.Nombre = nombre;
                model.IdEstado = "1";
                model.CodSinRiesgo = "00";
                await _context.Departamentos.AddAsync(model);
                await _context.SaveChangesAsync();
                await _context.DisposeAsync();
                return Json(new { Success = true, Message = "OK" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al guardar el departamento");
                return Json(new { Success = false, ex.Message });
            }
        }

       
    }
}


