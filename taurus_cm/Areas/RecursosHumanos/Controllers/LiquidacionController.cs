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
                TiposSalida = await _liquidacionDataAccess.ObtenerTiposSalidaAsync(),
                ConceptosAjuste = await _liquidacionDataAccess.ObtenerConceptosAjusteAsync()
            };

            ViewBag.Title = "Listado de Liquidaciones";

            return View(vm);
        }

        [SecurityFilter("Index")]
        public async Task<IActionResult> GenerarLiquidacion()
        {
            if (!PuedeEditarRecurso())
            {
                TempData["error"] = "No tienes permiso para generar liquidaciones.";
                return RedirectToAction("Index");
            }

            var vm = new LiquidacionIndexViewModel
            {
                Empleados = await _liquidacionDataAccess.ObtenerEmpleadosAsync(),
                TiposSalida = await _liquidacionDataAccess.ObtenerTiposSalidaAsync(),
                ConceptosAjuste = await _liquidacionDataAccess.ObtenerConceptosAjusteAsync()
            };

            ViewBag.Title = "Generar liquidacion";

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [SecurityFilter("Index")]
        public async Task<IActionResult> Generar(
            int empleadoId,
            DateTime fechaSalida,
            int tipoSalidaId,
            DateTime? fechaInicioSalarioPendiente,
            DateTime? fechaFinSalarioPendiente,
            bool aplicaSalarioProporcional,
            bool usarSalarioBase,
            string? observacion,
            string? ajustesJson)
        {
            try
            {
                if (!PuedeEditarRecurso())
                    return JsonPermisoDenegado("generar liquidaciones");

                if (aplicaSalarioProporcional &&
                    (!fechaInicioSalarioPendiente.HasValue || !fechaFinSalarioPendiente.HasValue))
                    return Json(new { success = false, message = "Debe indicar el rango del salario pendiente." });

                if (aplicaSalarioProporcional && fechaFinSalarioPendiente < fechaInicioSalarioPendiente)
                    return Json(new { success = false, message = "La fecha fin del salario pendiente no puede ser menor que la fecha inicio." });

                await _liquidacionDataAccess.GenerarAsync(
                    empleadoId,
                    fechaSalida,
                    tipoSalidaId,
                    fechaInicioSalarioPendiente,
                    fechaFinSalarioPendiente,
                    null,
                    aplicaSalarioProporcional,
                    usarSalarioBase,
                    this._userLoggedId,
                    observacion,
                    ajustesJson);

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

        [HttpPost]
        [ValidateAntiForgeryToken]
        [SecurityFilter("Index")]
        public async Task<IActionResult> Calcular(
            int empleadoId,
            DateTime fechaSalida,
            int tipoSalidaId,
            DateTime? fechaInicioSalarioPendiente,
            DateTime? fechaFinSalarioPendiente,
            bool aplicaSalarioProporcional,
            bool usarSalarioBase,
            string? ajustesJson)
        {
            try
            {
                if (aplicaSalarioProporcional &&
                    (!fechaInicioSalarioPendiente.HasValue || !fechaFinSalarioPendiente.HasValue))
                {
                    Response.StatusCode = 400;
                    return Json(new { success = false, message = "Debe indicar el rango del salario pendiente." });
                }

                if (aplicaSalarioProporcional && fechaFinSalarioPendiente < fechaInicioSalarioPendiente)
                {
                    Response.StatusCode = 400;
                    return Json(new { success = false, message = "La fecha fin del salario pendiente no puede ser menor que la fecha inicio." });
                }

                var preview = await _liquidacionDataAccess.CalcularAsync(
                    empleadoId,
                    fechaSalida,
                    tipoSalidaId,
                    fechaInicioSalarioPendiente,
                    fechaFinSalarioPendiente,
                    null,
                    aplicaSalarioProporcional,
                    usarSalarioBase,
                    ajustesJson);

                if (preview == null)
                {
                    Response.StatusCode = 404;
                    return Json(new { success = false, message = "No fue posible calcular la liquidacion." });
                }

                return Json(new { success = true, data = preview });
            }
            catch (Exception ex)
            {
                Response.StatusCode = 500;
                return Json(new { success = false, message = ex.Message });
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

        [SecurityFilter("Index")]
        public async Task<IActionResult> Comprobante(int id)
        {
            if (!PuedeDescargarRecurso())
            {
                TempData["error"] = "No tienes permiso para descargar comprobantes en este modulo.";
                return RedirectToAction("Index");
            }

            var modelo = await _liquidacionDataAccess.ObtenerDetalleAsync(id);

            if (modelo == null)
            {
                TempData["error"] = "No se encontro la liquidacion solicitada.";
                return RedirectToAction("Index");
            }

            ViewBag.Title = $"Comprobante de liquidacion #{modelo.Id}";

            return View(modelo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [SecurityFilter("Index")]
        public async Task<IActionResult> Aprobar(int id)
        {
            try
            {
                if (!PuedeEditarRecurso())
                    return JsonPermisoDenegado("aprobar liquidaciones");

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

        [HttpPost]
        [ValidateAntiForgeryToken]
        [SecurityFilter("Index")]
        public async Task<IActionResult> Rechazar(int id, string? observacion)
        {
            try
            {
                if (!PuedeEliminarRecurso())
                    return JsonPermisoDenegado("rechazar liquidaciones");

                await _liquidacionDataAccess.RechazarAsync(id, this._userLoggedId, observacion);

                return Json(new
                {
                    success = true,
                    message = "La liquidacion fue rechazada correctamente."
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
