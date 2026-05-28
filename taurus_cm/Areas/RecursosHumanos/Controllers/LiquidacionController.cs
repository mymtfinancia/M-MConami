using Microsoft.AspNetCore.Mvc;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.DataAccess.RecursosHumanos;
using taurus_cm.Models.RecursosHumanos.ViewModel;
using taurus_cm.Utils;
using taurus_data.Models.Database;

namespace taurus_cm.Areas.RecursosHumanos.Controllers
{
    [SecurityFilter(actionName: "")]
    [Area("RecursosHumanos")]
    public class LiquidacionController : BaseController
    {
        private readonly credit_managerContext _context;
        private readonly IConfiguration _configuration;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly LiquidacionDataAccess _liquidacionDataAccess;

        public LiquidacionController(
            credit_managerContext context,
            IConfiguration configuration,
            IHttpContextAccessor httpContextAccessor) : base(httpContextAccessor, configuration)
        {
            _context = context;
            _configuration = configuration;
            _httpContextAccessor = httpContextAccessor;
            _liquidacionDataAccess = new LiquidacionDataAccess(context, httpContextAccessor);
        }

        public async Task<IActionResult> Index()
        {
            var vm = new LiquidacionIndexViewModel
            {
                Lista = await _liquidacionDataAccess.ObtenerListadoAsync(),
                Empleados = await _liquidacionDataAccess.ObtenerEmpleadosAsync(),
                TiposSalida = await _liquidacionDataAccess.ObtenerTiposSalidaAsync()
            };

            ViewBag.Title = "Listado de Liquidaciones";

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Generar(
            int empleadoId,
            DateTime fechaSalida,
            int tipoSalidaId,
            decimal? diasVacacionesPendientes,
            bool? aplicaPreaviso,
            string? observacion)
        {
            try
            {
                await _liquidacionDataAccess.GenerarAsync(
                    empleadoId,
                    fechaSalida,
                    tipoSalidaId,
                    diasVacacionesPendientes,
                    aplicaPreaviso,
                    this._userLoggedId,
                    observacion);

                return Json(new
                {
                    success = true,
                    message = "La liquidación fue generada correctamente."
                });
            }
            catch (Exception ex)
            {
                Response.StatusCode = 500;

                return Json(new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }

        public async Task<IActionResult> Detalle(int id)
        {
            var modelo = await _liquidacionDataAccess.ObtenerDetalleAsync(id);

            if (modelo == null)
            {
                TempData["error"] = "No se encontró la liquidación solicitada.";
                return RedirectToAction("Index");
            }

            return View(modelo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Aprobar(int id)
        {
            try
            {
                await _liquidacionDataAccess.AprobarAsync(id, this._userLoggedId);

                return Json(new
                {
                    success = true,
                    message = "La liquidación fue aprobada correctamente."
                });
            }
            catch (Exception ex)
            {
                Response.StatusCode = 500;

                return Json(new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }
    }
}
