using Microsoft.AspNetCore.Mvc;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.DataAccess.RecursosHumanos;
using taurus_cm.Utils;
using taurus_data.Interfaces;
using taurus_data.Models.Database;

namespace taurus_cm.Areas.RecursosHumanos.Controllers
{
    [SecurityFilter(actionName: "")]
    [Area("RecursosHumanos")]
    public class VacacionesController : BaseController
    {
        private readonly credit_managerContext _context;
        private readonly IConfiguration _configuration;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IApplicationUser _applicationUser;
        private readonly VacacionesDataAccess _vacacionesDataAccess;

        public VacacionesController(
            credit_managerContext context,
            IConfiguration configuration,
            IHttpContextAccessor httpContextAccessor,
            IApplicationUser applicationUser) : base(httpContextAccessor, configuration)
        {
            _context = context;
            _configuration = configuration;
            _httpContextAccessor = httpContextAccessor;
            _applicationUser = applicationUser;
            _vacacionesDataAccess = new VacacionesDataAccess(context, httpContextAccessor, applicationUser);
        }
        #region Listado de empleados activos
        public async Task<IActionResult> Index()
        {
            ViewBag.Title = "Mis vacaciones";
            var modelo = await _vacacionesDataAccess.ObtenerInicioAsync();
            return View(modelo);
        }
        #endregion
        [SecurityFilter("Index")]
        public async Task<IActionResult> Bandeja(int? empleadoId = null)
        {
            try
            {
                ViewBag.Title = "Historial y gestión de solicitudes";
                var modelo = await _vacacionesDataAccess.ObtenerBandejaAsync(empleadoId);
                return View(modelo);
            }
            catch (UnauthorizedAccessException ex)
            {
                TempData["error"] = ex.Message;
                return RedirectToAction("Index");
            }
        }

        public async Task<IActionResult> ControlMensual(int? anio = null, int? mes = null, int? sucursalId = null)
        {
            try
            {
                ViewBag.Title = "Control mensual de vacaciones";
                var modelo = await _vacacionesDataAccess.ObtenerControlMensualAsync(anio, mes, sucursalId);
                return View(modelo);
            }
            catch (UnauthorizedAccessException ex)
            {
                TempData["error"] = ex.Message;
                return RedirectToAction("Index");
            }
        }

        public async Task<IActionResult> DetalleEmpleado(int id)
        {
            try
            {
                var modelo = await _vacacionesDataAccess.ObtenerDetalleEmpleadoAsync(id);

                if (modelo == null)
                {
                    TempData["error"] = "No se encontró el colaborador solicitado.";
                    return RedirectToAction("Index");
                }

                ViewBag.Title = $"Detalle de vacaciones - {modelo.NombreEmpleado}";
                return View(modelo);
            }
            catch (UnauthorizedAccessException ex)
            {
                TempData["error"] = ex.Message;
                return RedirectToAction("Index");
            }
        }

        [SecurityFilter("Index")]
        public async Task<IActionResult> Comprobante(int id)
        {
            if (!PuedeDescargarRecurso())
            {
                TempData["error"] = "No tienes permiso para descargar comprobantes en este modulo.";
                return RedirectToAction("Index");
            }

            try
            {
                var modelo = await _vacacionesDataAccess.ObtenerComprobanteSolicitudAsync(id);

                if (modelo == null)
                {
                    TempData["error"] = "No se encontró la solicitud de vacaciones.";
                    return RedirectToAction("Index");
                }

                ViewBag.Title = $"Comprobante de vacaciones #{modelo.Id}";
                return View(modelo);
            }
            catch (UnauthorizedAccessException ex)
            {
                TempData["error"] = ex.Message;
                return RedirectToAction("Index");
            }
            catch (InvalidOperationException ex)
            {
                TempData["error"] = ex.Message;
                return RedirectToAction("Index");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [SecurityFilter("Index")]
        public async Task<IActionResult> CrearSolicitud(
            int? empleadoId,
            DateTime fechaInicio,
            DateTime fechaFin,
            string? observacionEmpleado,
            decimal? diasSolicitadosManual)
        {
            try
            {
                if (!PuedeEditarRecurso())
                    return JsonPermisoDenegado("crear solicitudes de vacaciones");

                await _vacacionesDataAccess.CrearSolicitudAsync(
                    empleadoId,
                    fechaInicio,
                    fechaFin,
                    observacionEmpleado,
                    _userLoggedId,
                    diasSolicitadosManual);

                return Json(new
                {
                    success = true,
                    message = "La solicitud de vacaciones fue registrada correctamente."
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
        public async Task<IActionResult> Aprobar(int id, string? observacionRevision)
        {
            try
            {
                if (!PuedeEditarRecurso())
                    return JsonPermisoDenegado("aprobar solicitudes de vacaciones");

                await _vacacionesDataAccess.AprobarSolicitudAsync(id, _userLoggedId, observacionRevision);

                return Json(new
                {
                    success = true,
                    message = "La solicitud fue aprobada correctamente."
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
        public async Task<IActionResult> Rechazar(int id, string? observacionRevision)
        {
            try
            {
                if (!PuedeEliminarRecurso())
                    return JsonPermisoDenegado("rechazar solicitudes de vacaciones");

                await _vacacionesDataAccess.RechazarSolicitudAsync(id, _userLoggedId, observacionRevision);

                return Json(new
                {
                    success = true,
                    message = "La solicitud fue rechazada correctamente."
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
        public async Task<IActionResult> Anular(int id, string? observacionRevision)
        {
            try
            {
                if (!PuedeEliminarRecurso())
                    return JsonPermisoDenegado("anular solicitudes de vacaciones");

                await _vacacionesDataAccess.AnularSolicitudAsync(id, _userLoggedId, observacionRevision);

                return Json(new
                {
                    success = true,
                    message = "La solicitud fue anulada correctamente."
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
