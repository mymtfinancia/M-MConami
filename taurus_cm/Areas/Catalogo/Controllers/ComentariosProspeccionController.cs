using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Utils;
using taurus_data.Extensions;
using taurus_data.Models.Database;
using taurus_data.Models.Vendor;

namespace taurus_cm.Areas.Catalogo.Controllers
{
    [SecurityFilter]
    [Area("Catalogo")]
    public class ComentariosProspeccionController : BaseController
    {
        private readonly credit_managerContext _context;

        public ComentariosProspeccionController(
            credit_managerContext context,
            IHttpContextAccessor accessor,
            IConfiguration configuration) : base(accessor, configuration)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Tabla(DataTableAjaxRequest request)
        {
            var dataTable = request.GetProcessed();
            var result = await _context.ComentariosProspeccion
                .AsNoTracking()
                .GetPaginatedForDataTable(dataTable,
                    x => x.Descripcion.Contains(dataTable.Search));

            return Json(result);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Guardar([FromBody] ComentariosProspeccion model)
        {
            if (model == null || string.IsNullOrWhiteSpace(model.Descripcion))
                return BadRequest(new { success = false, message = "Ingrese la descripcion del comentario." });

            ComentariosProspeccion registro;
            if (model.Id > 0)
            {
                registro = await _context.ComentariosProspeccion.FirstOrDefaultAsync(x => x.Id == model.Id);
                if (registro == null)
                    return NotFound(new { success = false, message = "No se encontro el comentario." });
            }
            else
            {
                registro = new ComentariosProspeccion { Activo = true };
                _context.ComentariosProspeccion.Add(registro);
            }

            registro.Descripcion = model.Descripcion.Trim();
            registro.Orden = model.Orden;
            registro.Activo = model.Activo;

            await _context.SaveChangesAsync();
            return Json(new { success = true, message = "Comentario guardado correctamente." });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarEstado(int id)
        {
            var registro = await _context.ComentariosProspeccion.FirstOrDefaultAsync(x => x.Id == id);
            if (registro == null)
                return NotFound(new { success = false, message = "No se encontro el comentario." });

            registro.Activo = !registro.Activo;
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Estado actualizado correctamente." });
        }
    }
}
