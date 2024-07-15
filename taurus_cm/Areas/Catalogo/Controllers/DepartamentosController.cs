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

       
        public async Task<IActionResult> Index()
        {
            List<Departamentos> departamentos = await _context.Departamentos.OrderBy(x => x.Nombre).ToListAsync();

            ViewBag.Departamentos = departamentos;
            Departamentos  model = new Departamentos();

            return View(departamentos);
        }

    
        public async Task<IActionResult> GuardarDepartamento(string nombre)
        {
            List<Departamentos> listaDepartamentos = new();
            try
            {
                Departamentos model = new();
                
                model.Nombre = nombre;
                model.IdEstado = "1";
                model.CodSinRiesgo = "00";
                await _context.Departamentos.AddAsync(model);
                await _context.SaveChangesAsync();
                listaDepartamentos = await _context.Departamentos.OrderBy(x => x.Nombre).ToListAsync();
                await _context.DisposeAsync();
                //return Json(new { Success = true, Message = "OK" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al guardar el departamento");
                //return Json(new { Success = false, ex.Message });
            }
            return PartialView("_ListaDepartamentos", listaDepartamentos);
        }

        public async Task<IActionResult> EditarDepartamento(int idDepartamento, string nombre)
        {
            List<Departamentos> listaDepartamentos = new();
            try
            {
                Departamentos departam = await _context.Departamentos.Where(x => x.Id == idDepartamento).FirstOrDefaultAsync();

                if (departam == null)
                    return NotFound();

                departam.Nombre = nombre;
                await _context.SaveChangesAsync();
                listaDepartamentos = await _context.Departamentos.OrderBy(x => x.Nombre).ToListAsync();
                await _context.DisposeAsync();
                //return Json(new { Success = true, Message = "OK" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al guardar la info del departamento");
                //return Json(new { Success = false, ex.Message });
            }
            return PartialView("_ListaDepartamentos", listaDepartamentos);
            //return Json(new { Success = true, Message = "OK" });
        }
    }
}


