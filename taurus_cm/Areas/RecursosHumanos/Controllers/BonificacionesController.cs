using Microsoft.AspNetCore.Mvc;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.DataAccess.RecursosHumanos;
using taurus_cm.Models.RecursosHumanos.ViewModel;
using taurus_cm.Utils;
using taurus_data.Interfaces;
using taurus_data.Models.Database;

namespace taurus_cm.Areas.RecursosHumanos.Controllers
{
    [SecurityFilter(actionName: "")]
    [Area("RecursosHumanos")]
    public class BonificacionesController : BaseController
    {
        private readonly BonificacionesDataAccess _bonificacionesDataAccess;

        public BonificacionesController(
            credit_managerContext context,
            IConfiguration configuration,
            IHttpContextAccessor httpContextAccessor,
            IApplicationUser applicationUser) : base(httpContextAccessor, configuration)
        {
            _bonificacionesDataAccess = new BonificacionesDataAccess(context, applicationUser);
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.Title = "Gestion de bonificaciones";
            var modelo = await _bonificacionesDataAccess.ObtenerInicioAsync();
            return View(modelo);
        }
        [SecurityFilter("Index")]
        public async Task<IActionResult> DetalleEmpleado(int id)
        {
            try
            {
                var modelo = await _bonificacionesDataAccess.ObtenerDetalleEmpleadoAsync(id);

                if (modelo == null)
                {
                    TempData["error"] = "No se encontro el colaborador solicitado.";
                    return RedirectToAction(nameof(Index));
                }

                ViewBag.Title = $"Detalle de bonificaciones - {modelo.NombreEmpleado}";
                return View(modelo);
            }
            catch (UnauthorizedAccessException ex)
            {
                TempData["error"] = ex.Message;
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [SecurityFilter("Index")]
        public async Task<IActionResult> Crear(BonificacionCreateViewModel vm)
        {
            try
            {
                if (!PuedeEditarRecurso())
                    return JsonPermisoDenegado("crear bonificaciones");

                await _bonificacionesDataAccess.CrearRegistroAsync(vm);

                return Json(new
                {
                    success = true,
                    message = "La bonificacion fue registrada correctamente."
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
        public async Task<IActionResult> Descartar(int bonificacionId, string? motivo)
        {
            try
            {
                if (!PuedeEditarRecurso() && !PuedeEliminarRecurso())
                    return JsonPermisoDenegado("anular bonificaciones");

                await _bonificacionesDataAccess.DescartarRegistroAsync(bonificacionId, motivo);

                return Json(new
                {
                    success = true,
                    message = "La bonificacion fue anulada y ya no se tomara en cuenta."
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
