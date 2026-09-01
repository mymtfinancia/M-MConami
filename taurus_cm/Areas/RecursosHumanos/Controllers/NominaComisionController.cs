using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Component.RecursosHumanos;
using taurus_cm.DataAccess.RecursosHumanos;
using taurus_cm.Models.RecursosHumanos.ViewModel;
using taurus_cm.Utils;
using taurus_data.Models.Database;

namespace taurus_cm.Areas.RecursosHumanos.Controllers
{
    [SecurityFilter(actionName: "")]
    [Area("RecursosHumanos")]
    public class NominaComisionController : BaseController
    {
        private const string TipoNominaComision = "COMISION";

        private readonly credit_managerContext _context;
        private readonly NominaComponent _nominaComponent;
        private readonly ComisionRevisionRhDataAccess _comisionRevisionDataAccess;

        public NominaComisionController(
            credit_managerContext context,
            IConfiguration configuration,
            IHttpContextAccessor httpContextAccessor) : base(httpContextAccessor, configuration)
        {
            _context = context;
            _nominaComponent = new NominaComponent(context, httpContextAccessor);
            _comisionRevisionDataAccess = new ComisionRevisionRhDataAccess(context);
        }

        public IActionResult PeriodosComision()
        {
            var lista = _nominaComponent.ObtenerListadoPeriodos()
                .Where(x => x.TipoNominaCodigo == TipoNominaComision)
                .ToList();

            ViewBag.Title = "Listado de nómina de comisión";
            ViewBag.EsComision = true;
            return View("~/Areas/RecursosHumanos/Views/Nomina/PeriodosNomina.cshtml", lista);
        }

        [SecurityFilter("PeriodosComision")]
        public IActionResult CrearPeriodoComision()
        {
            if (!PuedeEditarRecurso())
            {
                TempData["Error"] = "No tienes permiso para crear periodos de comision.";
                return RedirectToAction("PeriodosComision");
            }

            CargarViewBagsCreacion();
            var modelo = new NominaViewModels.CrearPeriodoViewModel
            {
                Anio = DateTime.Now.Year,
                Mes = DateTime.Now.Month,
                FechaInicio = DateOnly.FromDateTime(DateTime.Now),
                FechaFin = DateOnly.FromDateTime(DateTime.Now),
                TipoNomina = TipoNominaComision
            };

            return View("~/Areas/RecursosHumanos/Views/Nomina/CrearPeriodoNomina.cshtml", modelo);
        }

        [HttpPost]
        [SecurityFilter("PeriodosComision")]
        public IActionResult CrearPeriodoComision(NominaViewModels.CrearPeriodoViewModel modelo)
        {
            try
            {
                modelo.TipoNomina = TipoNominaComision;

                if (!PuedeEditarRecurso())
                {
                    TempData["Error"] = "No tienes permiso para crear periodos de comision.";
                    return RedirectToAction("PeriodosComision");
                }

                if (!ModelState.IsValid)
                {
                    CargarViewBagsCreacion();
                    return View("~/Areas/RecursosHumanos/Views/Nomina/CrearPeriodoNomina.cshtml", modelo);
                }

                _nominaComponent.CrearNuevoPeriodo(modelo);
                TempData["MensajeExito"] = "El período de comisión se ha creado correctamente.";
                return RedirectToAction("PeriodosComision");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                CargarViewBagsCreacion();
                return View("~/Areas/RecursosHumanos/Views/Nomina/CrearPeriodoNomina.cshtml", modelo);
            }
        }
        [SecurityFilter("PeriodosComision")]
        public async Task<IActionResult> GestionComision(int id)
        {
            try
            {
                if (id <= 0) return RedirectToAction("PeriodosComision");
                if (!await EsNominaComisionAsync(id))
                    return RedirectToAction("CrearNomina", "Nomina", new { area = "RecursosHumanos", id });

                var modelo = _nominaComponent.ObtenerGestionNomina(id);
                ViewBag.EsComision = true;
                ViewBag.RevisionComision = await _comisionRevisionDataAccess.ObtenerEstadoAsync(id);
                return View("~/Areas/RecursosHumanos/Views/Nomina/CrearNomina.cshtml", modelo);
            }
            catch (Exception)
            {
                return RedirectToAction("PeriodosComision");
            }
        }

        [HttpPost]
        [SecurityFilter("PeriodosComision")]
        public async Task<IActionResult> GenerarComision(int id)
        {
            try
            {
                if (!PuedeEditarRecurso())
                {
                    TempData["Error"] = "No tienes permiso para generar nomina de comision.";
                    return RedirectToAction("GestionComision", new { id });
                }

                var estadoRevision = await _comisionRevisionDataAccess.ObtenerEstadoAsync(id);
                if (!estadoRevision.TodoRevisado || estadoRevision.TieneInconsistencias)
                {
                    TempData["Error"] = "Debes completar la revision de comisiones por sucursal antes de generar la nomina.";
                    return RedirectToAction("GestionComision", new { id });
                }

                await _nominaComponent.GenerarNominaAsync(id);
                TempData["MensajeExito"] = "La nómina de comisión se ha generado correctamente.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction("GestionComision", new { id });
        }

        [SecurityFilter("PeriodosComision")]
        public async Task<IActionResult> RevisionComision(int id)
        {
            try
            {
                if (id <= 0) return RedirectToAction("PeriodosComision");
                if (!await EsNominaComisionAsync(id))
                    return RedirectToAction("PeriodosComision");

                var modelo = await _comisionRevisionDataAccess.ObtenerPaginaAsync(id, PuedeEditarRecurso());
                return View(modelo);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "No se pudo cargar la revision de comisiones: " + ex.Message;
                return RedirectToAction("GestionComision", new { id });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [SecurityFilter("PeriodosComision")]
        public async Task<IActionResult> InicializarRevision(int id)
        {
            try
            {
                if (!PuedeEditarRecurso())
                    return JsonPermisoDenegado("revisar comisiones");

                await _comisionRevisionDataAccess.InicializarRevisionAsync(id, _userLoggedId);

                return Json(new
                {
                    success = true,
                    message = "Revision de comisiones inicializada correctamente."
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [SecurityFilter("PeriodosComision")]
        public async Task<IActionResult> GuardarRevisionSucursal([FromBody] ComisionRevisionGuardarSucursalRequest request)
        {
            try
            {
                if (!PuedeEditarRecurso())
                    return JsonPermisoDenegado("guardar revision de comisiones");

                if (request == null || request.PeriodoId <= 0 || request.SucursalId <= 0)
                    return Json(new { success = false, message = "Solicitud invalida." });

                await _comisionRevisionDataAccess.GuardarSucursalAsync(request, _userLoggedId);

                return Json(new
                {
                    success = true,
                    message = "Sucursal revisada correctamente."
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [SecurityFilter("PeriodosComision")]
        public async Task<IActionResult> ConfirmarCierreComision(int id)
        {
            try
            {
                if (id <= 0) return RedirectToAction("PeriodosComision");
                if (!await EsNominaComisionAsync(id))
                    return RedirectToAction("ConfirmarCierreNomina", "Nomina", new { area = "RecursosHumanos", id });

                var modelo = _nominaComponent.ObtenerGestionNomina(id);
                ViewBag.EsComision = true;
                return View("~/Areas/RecursosHumanos/Views/Nomina/ConfirmarCierreNomina.cshtml", modelo);
            }
            catch (Exception)
            {
                return RedirectToAction("PeriodosComision");
            }
        }

        [HttpPost]
        [SecurityFilter("PeriodosComision")]
        public async Task<IActionResult> CerrarComision(int id)
        {
            try
            {
                if (!PuedeEditarRecurso())
                {
                    TempData["Error"] = "No tienes permiso para cerrar nomina de comision.";
                    return RedirectToAction("GestionComision", new { id });
                }

                await _nominaComponent.CerrarNominaAsync(id);
                TempData["MensajeExito"] = "La nómina de comisión se ha cerrado correctamente.";
                return RedirectToAction("PeriodosComision");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "No se pudo cerrar la nómina de comisión: " + ex.Message;
                return RedirectToAction("GestionComision", new { id });
            }
        }

        [SecurityFilter("PeriodosComision")]
        public IActionResult ExcelNominaComision(int id, int? sucursalId = null)
        {
            if (!PuedeDescargarRecurso())
            {
                TempData["Error"] = "No tienes permiso para exportar nomina de comision.";
                return RedirectToAction("GestionComision", new { id });
            }

            return RedirectToAction("ExcelNominaPeriodo", "Nomina", new { area = "RecursosHumanos", id, sucursalId });
        }

        [SecurityFilter("PeriodosComision")]
        public async Task<IActionResult> DetNominaEmpleado(int id)
        {
            try
            {
                if (id <= 0)
                    return RedirectToAction("PeriodosComision");

                var perteneceAComision = await
                    (from ne in _context.NominaEmpleados.AsNoTracking()
                     join np in _context.NominaPeriodos.AsNoTracking()
                        on ne.NominaPeriodoId equals np.Id
                     where ne.Id == id && (np.TipoNomina ?? "EMPLEADO") == TipoNominaComision
                     select ne.Id)
                    .AnyAsync();

                if (!perteneceAComision)
                    return RedirectToAction("DetNominaEmpleado", "Nomina", new { area = "RecursosHumanos", id });

                var modelo = await _nominaComponent.ObtenerDetalleEmpleadoAsync(id);
                ViewBag.EsComision = true;

                return View("~/Areas/RecursosHumanos/Views/Nomina/DetNominaEmpleado.cshtml", modelo);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "No se pudo cargar el detalle de la nomina de comision: " + ex.Message;
                return RedirectToAction("PeriodosComision");
            }
        }

        private void CargarViewBagsCreacion()
        {
            ViewBag.Title = "Crear período de comisión";
            ViewBag.EsComision = true;
            ViewBag.UltimoPeriodo = _nominaComponent.ObtenerTextoUltimoPeriodo(TipoNominaComision);
            var ultimaFecha = _nominaComponent.ObtenerFechaFinUltimoPeriodo(TipoNominaComision);
            ViewBag.UltimaFechaFinStr = ultimaFecha.HasValue ? ultimaFecha.Value.ToString("yyyy-MM-dd") : "";
            ViewBag.Ciclos = _nominaComponent.ObtenerSelectorCiclos();
        }

        private async Task<bool> EsNominaComisionAsync(int periodoId)
        {
            return await _context.NominaPeriodos
                .AsNoTracking()
                .AnyAsync(x => x.Id == periodoId && (x.TipoNomina ?? "EMPLEADO") == TipoNominaComision);
        }
    }
}
