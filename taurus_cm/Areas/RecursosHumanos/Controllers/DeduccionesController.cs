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
    public class DeduccionesController : BaseController
    {
        private readonly DeduccionesDataAccess _deduccionesDataAccess;

        public DeduccionesController(
            credit_managerContext context,
            IConfiguration configuration,
            IHttpContextAccessor httpContextAccessor,
            IApplicationUser applicationUser) : base(httpContextAccessor, configuration)
        {
            _deduccionesDataAccess = new DeduccionesDataAccess(context, applicationUser);
        }
        [SecurityFilter("")]
        public async Task<IActionResult> Index()
        {
            ViewBag.Title = "Gestion de deducciones";
            var modelo = await _deduccionesDataAccess.ObtenerInicioAsync();
            modelo.Empleados ??= new List<DeduccionEmpleadoListadoViewModel>();
            return View(modelo);
        }

        [SecurityFilter("Index")]
        public async Task<IActionResult> DetalleEmpleado(int id)
        {
            try
            {
                var modelo = await _deduccionesDataAccess.ObtenerDetalleEmpleadoAsync(id);

                if (modelo == null)
                {
                    TempData["error"] = "No se encontro el colaborador solicitado.";
                    return RedirectToAction(nameof(Index));
                }

                ViewBag.Title = $"Detalle de deducciones - {modelo.NombreEmpleado}";
                return View(modelo);
            }
            catch (UnauthorizedAccessException ex)
            {
                TempData["error"] = ex.Message;
                return RedirectToAction(nameof(Index));
            }
        }

        public async Task<IActionResult> CreditosActivos()
        {
            TempData["warning"] = "Las deducciones de creditos personales ahora se generan automaticamente al calcular la nomina.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        [SecurityFilter("Index")]
        public async Task<IActionResult> TiposNominaDisponibles(int empleadoId)
        {
            try
            {
                var tipos = await _deduccionesDataAccess.ObtenerTiposNominaDisponiblesAsync(empleadoId);

                return Json(new
                {
                    success = true,
                    data = tipos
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

        [HttpGet]
        [SecurityFilter("Index")]
        public IActionResult Crear(int? empleadoId = null)
        {
            if (empleadoId.HasValue && empleadoId.Value > 0)
                return RedirectToAction(nameof(DetalleEmpleado), new { id = empleadoId.Value });

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [SecurityFilter("Index")]
        public async Task<IActionResult> Crear(DeduccionCreateViewModel vm)
        {
            try
            {
                if (!PuedeEditarRecurso())
                    return JsonPermisoDenegado("crear deducciones");

                await _deduccionesDataAccess.CrearRegistroAsync(vm, _userLoggedId);

                return Json(new
                {
                    success = true,
                    message = "El registro fue guardado correctamente."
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
        public async Task<IActionResult> Descartar(int deduccionId, string? motivo)
        {
            try
            {
                if (!PuedeEditarRecurso() && !PuedeEliminarRecurso())
                    return JsonPermisoDenegado("descartar deducciones");

                await _deduccionesDataAccess.DescartarRegistroAsync(deduccionId, motivo);

                return Json(new
                {
                    success = true,
                    message = "La deduccion fue descartada y ya no se tomara en cuenta."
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
