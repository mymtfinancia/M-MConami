using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SixLabors.ImageSharp;
using System.ServiceModel.Channels;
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
            var movimientos = await _context.Movimiento.OrderBy(x => x.Id).ToListAsync();
            ViewBag.Movimiento = movimientos; 

            var tiposTransacciones = await _context.TipoTransaccion.OrderBy(x => x.Nombre).ToListAsync();
            return View(tiposTransacciones);

        }
        public async Task<IActionResult> Guardartipotransaccion(string nombre, string descripcion,int movimientoid)
        {
            List<TipoTransaccion> tipotransacciones = new();
            if (movimientoid <= 0)
            {
                ModelState.AddModelError("movimientoid", "Debe seleccionar un movimiento válido.");
                return BadRequest("Movimiento inválido.");
            }
            try
            {
                int ultimoId = (from data in _context.TipoTransaccion
                                orderby data.Id descending
                                select data.Id).FirstOrDefault();
                
                var model = new TipoTransaccion
                {
                    Id = ultimoId + 1,
                    Nombre = nombre,
                    Descripcion = descripcion,
                    MovimientoId = movimientoid
                };

                _context.TipoTransaccion.Add(model);
                await _context.SaveChangesAsync();

                tipotransacciones = await _context.TipoTransaccion
                    .OrderBy(x => x.Nombre)
                    .ToListAsync();
               return View("_ListaTiposdetransacciones", tipotransacciones);
                   
            }
            catch (Exception ex)
            {

                _logger.LogError(ex, "Error al guardar el tipo de transacción");
                return StatusCode(500, "Se produjo un error al guardar el tipo de transacción.");
            }
        }

        [HttpPost]
        public async Task<IActionResult> EditarTipoTransaccion(int id, string nombre, string descripcion,int movimientoid)
        {
            List<TipoTransaccion> tipotransac = new();
            try
            {
                TipoTransaccion tipot = await _context.TipoTransaccion.Where(x => x.Id == id).FirstOrDefaultAsync();

                if (tipot == null)
                    return NotFound();

                tipot.Nombre = nombre;
                tipot.Descripcion =  descripcion;
                tipot.MovimientoId= movimientoid;
                await _context.SaveChangesAsync();
                tipotransac = await _context.TipoTransaccion.OrderBy(x => x.Nombre).ToListAsync();
                await _context.DisposeAsync();               
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al guardar la info del departamento");              
            }
            return PartialView("_ListaTiposdetransacciones", tipotransac);   
        }

    }
}
