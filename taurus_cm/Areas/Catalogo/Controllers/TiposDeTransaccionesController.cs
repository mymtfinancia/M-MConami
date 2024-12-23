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

        public record CatalogViewModel(string Name, string? DataTableUrl, string? ModalEditUrl);    
        public IActionResult TiposDeTransacciones()
        {
            CatalogViewModel catalogModel = new CatalogViewModel("CatalogoTransacciones",
                                                                 Url.Action("TiposDeTransacciones", "DataTable", new { area = "Catalogo" }),
                                                                 Url.Action("EditarTipoDeTransacciones", "TiposDeTransacciones"));

            return View("TiposDeTransacciones", catalogModel);

        }

        public async Task<IActionResult> EditarTipoDeTransacciones([FromBody] TipoTransaccion item)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(item.Nombre))
                    return BadRequest();

                if ((await EditarTipoDeTransacciones(item)) is null)
                    NotFound();

                return Json(new { Success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al añadir o editar el catalogo profesión.");
                Response.StatusCode = StatusCodes.Status500InternalServerError;
                return Json(new { Success = false });
            }
        }

    }
}
