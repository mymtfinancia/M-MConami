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
                ViewBag.FechaDesde = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).ToString("yyyy-MM-dd");
                ViewBag.FechaHasta = DateTime.Today.ToString("yyyy-MM-dd");

                var modelo = await _vacacionesDataAccess.ObtenerBandejaAsync(empleadoId);
                return View(modelo);
            }
            catch (UnauthorizedAccessException ex)
            {
                TempData["error"] = ex.Message;
                return RedirectToAction("Index");
            }
        }

        [HttpPost]
        [SecurityFilter("Index")]
        public async Task<IActionResult> BandejaTabla(
            DataTableAjaxRequest dataTableRequest,
            int? empleadoId = null,
            string? estadoCodigo = null,
            string? sucursal = null,
            DateTime? fechaDesde = null,
            DateTime? fechaHasta = null)
        {
            try
            {
                var dataTable = dataTableRequest.GetProcessed();
                var modelo = await _vacacionesDataAccess.ObtenerBandejaAsync(empleadoId);
                var filas = modelo.Solicitudes.ToList();
                var totalGlobal = filas.Count;

                if (!string.IsNullOrWhiteSpace(estadoCodigo))
                {
                    filas = filas
                        .Where(x => string.Equals(x.EstadoCodigo, estadoCodigo.Trim(), StringComparison.OrdinalIgnoreCase))
                        .ToList();
                }

                if (!string.IsNullOrWhiteSpace(sucursal))
                {
                    filas = filas
                        .Where(x => (x.Sucursal ?? string.Empty).Contains(sucursal.Trim(), StringComparison.OrdinalIgnoreCase))
                        .ToList();
                }

                if (fechaDesde.HasValue)
                {
                    var desde = fechaDesde.Value.Date;
                    filas = filas.Where(x => x.FechaSolicitud.Date >= desde).ToList();
                }

                if (fechaHasta.HasValue)
                {
                    var hasta = fechaHasta.Value.Date;
                    filas = filas.Where(x => x.FechaSolicitud.Date <= hasta).ToList();
                }

                if (!string.IsNullOrWhiteSpace(dataTable.Search))
                {
                    var search = dataTable.Search.Trim();
                    filas = filas.Where(x =>
                            (x.NombreEmpleado ?? string.Empty).Contains(search, StringComparison.OrdinalIgnoreCase)
                         || (x.CodigoEmpleado ?? string.Empty).Contains(search, StringComparison.OrdinalIgnoreCase)
                         || (x.Cargo ?? string.Empty).Contains(search, StringComparison.OrdinalIgnoreCase)
                         || (x.Sucursal ?? string.Empty).Contains(search, StringComparison.OrdinalIgnoreCase)
                         || (x.EstadoNombre ?? string.Empty).Contains(search, StringComparison.OrdinalIgnoreCase)
                         || (x.ObservacionEmpleado ?? string.Empty).Contains(search, StringComparison.OrdinalIgnoreCase))
                        .ToList();
                }

                var totalFiltrado = filas.Count;
                filas = OrdenarSolicitudesVacaciones(filas, dataTable.SortColumnName, dataTable.SortAscending);

                var data = filas
                    .Skip(dataTable.Start)
                    .Take(dataTable.Length)
                    .ToList();

                return Json(new DataTableAjaxResult<VacacionSolicitudListadoViewModel>
                {
                    Draw = dataTable.Draw,
                    RecordsTotal = totalGlobal,
                    RecordsFiltered = totalFiltrado,
                    Data = data
                });
            }
            catch (UnauthorizedAccessException ex)
            {
                Response.StatusCode = 403;
                return Json(new DataTableAjaxResult<VacacionSolicitudListadoViewModel>
                {
                    Draw = dataTableRequest.Draw,
                    RecordsTotal = 0,
                    RecordsFiltered = 0,
                    Data = new List<VacacionSolicitudListadoViewModel>()
                });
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

        [SecurityFilter("Index")]
        public async Task<IActionResult> CargaInicial(int? anio = null)
        {
            try
            {
                ViewBag.Title = "Carga inicial de vacaciones";
                var modelo = await _vacacionesDataAccess.ObtenerCargaInicialAsync(anio);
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
            if (!PuedeDescargarRecurso() && !_vacacionesDataAccess.UsuarioActualPuedeDescargarComprobanteCaja())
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
        public async Task<IActionResult> CargarSaldoInicial(int empleadoId, int anio, decimal dias, string? observacion)
        {
            try
            {
                if (!PuedeEditarRecurso())
                    return JsonPermisoDenegado("cargar saldo inicial de vacaciones");

                await _vacacionesDataAccess.CargarSaldoInicialAsync(empleadoId, anio, dias, _userLoggedId, observacion);

                return Json(new
                {
                    success = true,
                    message = "La carga inicial de vacaciones fue registrada correctamente."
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
                if (!PuedeEditarRecurso() && !PuedeEliminarRecurso())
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

        private static List<VacacionSolicitudListadoViewModel> OrdenarSolicitudesVacaciones(
            List<VacacionSolicitudListadoViewModel> filas,
            string? sortColumn,
            bool ascending)
        {
            IOrderedEnumerable<VacacionSolicitudListadoViewModel> ordenado = (sortColumn ?? string.Empty).ToLowerInvariant() switch
            {
                "nombreempleado" => ascending ? filas.OrderBy(x => x.NombreEmpleado) : filas.OrderByDescending(x => x.NombreEmpleado),
                "sucursal" => ascending ? filas.OrderBy(x => x.Sucursal) : filas.OrderByDescending(x => x.Sucursal),
                "fechasolicitud" => ascending ? filas.OrderBy(x => x.FechaSolicitud) : filas.OrderByDescending(x => x.FechaSolicitud),
                "rangofechas" => ascending ? filas.OrderBy(x => x.FechaInicio) : filas.OrderByDescending(x => x.FechaInicio),
                "diassolicitados" => ascending ? filas.OrderBy(x => x.DiasSolicitados) : filas.OrderByDescending(x => x.DiasSolicitados),
                "estadonombre" => ascending ? filas.OrderBy(x => x.EstadoNombre) : filas.OrderByDescending(x => x.EstadoNombre),
                _ => ascending ? filas.OrderBy(x => x.Id) : filas.OrderByDescending(x => x.Id)
            };

            return ordenado.ToList();
        }
    }
}
