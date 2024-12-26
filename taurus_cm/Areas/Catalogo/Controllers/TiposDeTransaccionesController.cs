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
    public class TiposDeTransaccionesController : BaseController
    {
        private readonly credit_managerContext _context;
        private readonly ILogger _logger;
        public TiposDeTransaccionesController(credit_managerContext context, ILogger<CatalogController> logger,
            IHttpContextAccessor accessor, IConfiguration configuration) : base(accessor, configuration)
        {
            _context = context;
            _logger = logger;
        }   
        public async Task<IActionResult> TiposDeTransacciones()
        {
            List<TipoTransaccion> tipo = await _context.TipoTransaccion.OrderBy(x => x.Nombre).ToListAsync();
            ViewBag.TipoTransaccion = tipo;
            TipoTransaccion model = new TipoTransaccion();

            return View(tipo);

        }
        public async Task<IActionResult> Guardartipotransaccion(string nombre, string descripcion, int movimiento)
        {
            List<TipoTransaccion> tipotransacciones = new();
            try
            {
                TipoTransaccion model = new();

                model.Nombre = nombre;
                model.Descripcion = descripcion;
                model.MovimientoId = movimiento;
                await _context.TipoTransaccion.AddAsync(model);
                await _context.SaveChangesAsync();
                tipotransacciones = await _context.TipoTransaccion.OrderBy(x => x.Nombre).ToListAsync();
                await _context.DisposeAsync();              
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al guardar el departamento");
                //return Json(new { Success = false, ex.Message });
            }
            return PartialView("_ListaTiposdetransaccion", tipotransacciones);
        }

        public async Task<IActionResult> EditarTipoTransaccion(int id, string nombre, string descripcion,int movimiento)
        {
            List<TipoTransaccion> tipotransac = new();
            try
            {
                TipoTransaccion tipot = await _context.TipoTransaccion.Where(x => x.Id == id).FirstOrDefaultAsync();

                if (tipot == null)
                    return NotFound();

                tipot.Nombre = nombre;
                tipot.Descripcion =  descripcion;
                tipot.MovimientoId= movimiento;
                await _context.SaveChangesAsync();
                tipotransac = await _context.TipoTransaccion.OrderBy(x => x.Nombre).ToListAsync();
                await _context.DisposeAsync();               
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al guardar la info del departamento");              
            }
            return PartialView("_ListaTipodetransaccion", tipotransac);   
        }

    }
}
