using Microsoft.AspNetCore.Mvc;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.DataAccess.RecursosHumanos;
using taurus_cm.Models.RecursosHumanos.ViewModel;
using taurus_cm.Utils;
using taurus_data.Interfaces;
using taurus_data.Models.Database;
using taurus_data.Models.Vendor;

namespace taurus_cm.Areas.RecursosHumanos.Controllers
{
    [SecurityFilter(actionName: "")]
    [Area("RecursosHumanos")]
    public class AdelantoSalarioController : BaseController
    {
        private readonly AdelantoSalarioDataAccess _adelantoSalarioDataAccess;

        public AdelantoSalarioController(
            credit_managerContext context,
            IConfiguration configuration,
            IHttpContextAccessor httpContextAccessor,
            IApplicationUser applicationUser) : base(httpContextAccessor, configuration)
        {
            _adelantoSalarioDataAccess = new AdelantoSalarioDataAccess(context, applicationUser);
        }

        public async Task<IActionResult> Index(int? sucursalTrabajoId = null, DateTime? fechaProceso = null)
        {
            ViewBag.Title = "Adelanto de salario";
            var modelo = await _adelantoSalarioDataAccess.ObtenerInicioAsync(sucursalTrabajoId, fechaProceso);
            modelo.Empleados ??= new List<DeduccionAdelantoSalarioRowViewModel>();
            modelo.Sucursales ??= new List<DeduccionSucursalFiltroViewModel>();
            return View(modelo);
        }

        public async Task<IActionResult> DetalleEmpleado(int id)
        {
            try
            {
                ViewBag.Title = "Detalle de adelantos";
                var modelo = await _adelantoSalarioDataAccess.ObtenerDetalleEmpleadoAsync(id);
                return View(modelo);
            }
            catch (Exception ex)
            {
                TempData["error"] = ex.Message;
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpGet]
        [SecurityFilter("Index")]
        public async Task<IActionResult> Historial(int? sucursalTrabajoId = null, string? estadoCodigo = null, DateTime? fechaInicio = null, DateTime? fechaFin = null)
        {
            ViewBag.Title = "Historial de adelantos";
            var modelo = await _adelantoSalarioDataAccess.ObtenerHistorialAsync(sucursalTrabajoId, estadoCodigo, fechaInicio, fechaFin);
            return View(modelo);
        }

        [HttpPost]
        [SecurityFilter("Index")]
        public async Task<IActionResult> HistorialTabla(
            DataTableAjaxRequest dataTableRequest,
            int? sucursalTrabajoId = null,
            string? estadoCodigo = null,
            DateTime? fechaInicio = null,
            DateTime? fechaFin = null)
        {
            var modelo = await _adelantoSalarioDataAccess.ObtenerHistorialDatatableAsync(
                dataTableRequest,
                sucursalTrabajoId,
                estadoCodigo,
                fechaInicio,
                fechaFin);

            return Json(modelo);
        }

        [HttpGet]
        [SecurityFilter("Index")]
        public async Task<IActionResult> ObtenerDisponible(int empleadoId, DateTime? fechaProceso = null)
        {
            try
            {
                var disponible = await _adelantoSalarioDataAccess.ObtenerDisponibleAsync(empleadoId, fechaProceso);

                return Json(new
                {
                    success = true,
                    data = disponible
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
        public async Task<IActionResult> Crear(CrearAdelantoSalarioViewModel vm)
        {
            try
            {
                if (!PuedeEditarRecurso())
                    return JsonPermisoDenegado("crear adelantos de salario");

                await _adelantoSalarioDataAccess.CrearAsync(vm, _userLoggedId);

                return Json(new
                {
                    success = true,
                    message = "La solicitud de adelanto fue registrada correctamente."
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
        public async Task<IActionResult> Inactivar(InactivarAdelantoSalarioViewModel vm)
        {
            try
            {
                if (!PuedeEliminarRecurso())
                    return JsonPermisoDenegado("inactivar adelantos de salario");

                await _adelantoSalarioDataAccess.InactivarAsync(vm);

                return Json(new
                {
                    success = true,
                    message = "El adelanto fue inactivado correctamente."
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
        public async Task<IActionResult> Aprobar(RevisarAdelantoSalarioViewModel vm)
        {
            try
            {
                if (!PuedeEditarRecurso())
                    return JsonPermisoDenegado("aprobar adelantos de salario");

                await _adelantoSalarioDataAccess.AprobarAsync(vm, _userLoggedId);

                return Json(new
                {
                    success = true,
                    message = "La solicitud de adelanto fue aprobada correctamente."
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
        public async Task<IActionResult> ConfirmarCaja(ConfirmarCajaAdelantoSalarioViewModel vm)
        {
            try
            {
                await _adelantoSalarioDataAccess.ConfirmarCajaAsync(vm, _userLoggedId);

                return Json(new
                {
                    success = true,
                    message = "El adelanto fue confirmado por caja correctamente.",
                    comprobanteUrl = Url.Action(nameof(Comprobante), "AdelantoSalario", new { area = "RecursosHumanos", id = vm.DeduccionId })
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
        public async Task<IActionResult> Comprobante(int id)
        {
            try
            {
                if (id <= 0)
                    return RedirectToAction(nameof(Historial));

                var modelo = await _adelantoSalarioDataAccess.ObtenerComprobanteAsync(id);
                ViewBag.Title = "Comprobante de adelanto";
                return View(modelo);
            }
            catch (Exception ex)
            {
                TempData["error"] = ex.Message;
                return RedirectToAction(nameof(Historial));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [SecurityFilter("Index")]
        public async Task<IActionResult> Rechazar(RevisarAdelantoSalarioViewModel vm)
        {
            try
            {
                if (!PuedeEliminarRecurso())
                    return JsonPermisoDenegado("rechazar adelantos de salario");

                await _adelantoSalarioDataAccess.RechazarAsync(vm, _userLoggedId);

                return Json(new
                {
                    success = true,
                    message = "La solicitud de adelanto fue rechazada correctamente."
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
        public async Task<IActionResult> Anular(RevisarAdelantoSalarioViewModel vm)
        {
            try
            {
                if (!PuedeEliminarRecurso())
                    return JsonPermisoDenegado("anular adelantos de salario");

                await _adelantoSalarioDataAccess.AnularPendienteAsync(vm, _userLoggedId);

                return Json(new
                {
                    success = true,
                    message = "La solicitud de adelanto fue anulada correctamente."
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
