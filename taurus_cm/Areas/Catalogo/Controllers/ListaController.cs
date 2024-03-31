using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Utils;
using taurus_data.Models.Database;
using taurus_data.Models.Database.Partials;

namespace taurus_cm.Areas.Catalogo.Controllers
{
    [SecurityFilter]
    [Area("Catalogo")]
    public class ListaController : BaseController
    {
        private readonly credit_managerContext _context;
        private readonly ILogger _logger;

        public ListaController(credit_managerContext context, ILogger<ListaController> logger, IHttpContextAccessor accessor, IConfiguration configuration) : base(accessor, configuration)
        {
            _context = context;
            _logger = logger;
        }

        public record CatalogViewModel(string Name, string? DataTableUrl, string? ModalEditUrl);

        public IActionResult Profesiones()
        {
            return View("Lista", new CatalogViewModel("Profesiones",
                Url.Action("Profesiones", "DataTable", new { area = "Catalogo" }),
                Url.Action("EditarProfesion")
            ));
        }

        public IActionResult TipoNegocio()
        {
            return View("Lista", new CatalogViewModel("Tipos de negocios",
                           Url.Action("TipoNegocio", "DataTable", new { area = "Catalogo" }),
                           Url.Action("EditarTipoNegocio")
                       ));
        }

        public IActionResult TasaDeCambio()
        {
            return View(new CatalogViewModel("Tasa de Cambio",
                           Url.Action("TasaCambio", "DataTable", new { area = "Catalogo" }),
                           Url.Action("EditarTasaCambio")
                       ));
        }

        public IActionResult DiasFeriados()
        {
            return View(new CatalogViewModel("Días Feriados",
                           Url.Action("DiasFeriados", "DataTable", new { area = "Catalogo" }),
                           Url.Action("EditarDiasFeriados")
                       ));
        }

        public async Task<IActionResult> EditarProfesion([FromBody] Profesiones item)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(item.Nombre))
                    return BadRequest();

                if ((await EditarCatalogo(item)) is null)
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

        public async Task<IActionResult> EditarTipoNegocio([FromBody] TipoNegocio item)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(item.Nombre))
                    return BadRequest();

                if ((await EditarCatalogo(item)) is null)
                    NotFound();

                return Json(new { Success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al añadir o editar el catalogo de tipos de negocios.");
                Response.StatusCode = StatusCodes.Status500InternalServerError;
                return Json(new { Success = false });
            }
        }

        public async Task<IActionResult> EditarTasaCambio([FromBody] TasaDeCambio item)
        {
            try
            {
                if (item.Valor <= 0)
                    return BadRequest();

                //Añadir tasa.
                await _context.TasaDeCambio.AddAsync(new TasaDeCambio()
                {
                    FechaAdicionado = DateTime.Now.Date,
                    Valor = item.Valor,
                    CreadoPorId = _userLoggedId
                });
                await _context.SaveChangesAsync();

                return Json(new { Success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al añadir el catalogo de tasa de cambio.");
                Response.StatusCode = StatusCodes.Status500InternalServerError;
                return Json(new { Success = false });
            }
        }

        public async Task<IActionResult> EditarDiasFeriados([FromBody] Feriados item)
        {
            try
            {
                if (item.FechaFeriado.Date < DateTime.Now.Date)
                    return BadRequest(new { Message = "La fecha debe ser mayor o igual al dia actual." });

                //Comprobando que no exista la misma fecha y sucursal.
                if (await _context.Feriados.AnyAsync(x => x.FechaFeriado.Date == item.FechaFeriado.Date && x.IdSucursal == item.IdSucursal))
                    return BadRequest(new { Message = "La fecha especificada ya existe en esta sucursal."});

                //Añadir dia feriado.
                await _context.Feriados.AddAsync(new Feriados()
                {
                    IdSucursal = item.IdSucursal,
                    FechaFeriado = item.FechaFeriado,
                    Comentario = item.Comentario,
                    IdCreadoPor = _userLoggedId,
                    CreadoEn = DateTime.Now
                });
                await _context.SaveChangesAsync();

                return Json(new { Success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al añadir el catalogo de dias feriados.");
                Response.StatusCode = StatusCodes.Status500InternalServerError;
                return Json(new { Success = false });
            }
        }

        private async Task<T?> EditarCatalogo<T>(T item) where T : class, IDbCatalogItem
        {
            //Params
            var table = _context.Set<T>();
            T entry = item;

            //Si es actualización.
            if (item.Id != 0)
            {
                entry = (await table.FindAsync(item.Id));

                if (entry is null)
                    return default;
            }

            //Editando valores.
            entry.Nombre = item.Nombre.Trim();
            entry.Descripcion = (item.Descripcion + "").Trim();

            //Si es creación.
            if (item.Id == 0)
                await table.AddAsync(entry);

            //Guardando cambios.
            await _context.SaveChangesAsync();
            await _context.DisposeAsync();

            return entry;
        }
    }
}
