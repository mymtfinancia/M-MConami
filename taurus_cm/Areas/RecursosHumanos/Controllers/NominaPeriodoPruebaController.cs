using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Component.RecursosHumanos;
using taurus_cm.Models.RecursosHumanos.ViewModel;
using taurus_cm.Utils;
using taurus_data.Models.Database;

namespace taurus_cm.Areas.RecursosHumanos.Controllers
{
    [SecurityFilter(actionName: "")]
    [Area("RecursosHumanos")]
    public class NominaPeriodoPruebaController : BaseController
    {
        private const string TipoNominaPeriodoPrueba = "PERIODO_PRUEBA";

        private readonly credit_managerContext _context;
        private readonly NominaComponent _nominaComponent;

        public NominaPeriodoPruebaController(
            credit_managerContext context,
            IConfiguration configuration,
            IHttpContextAccessor httpContextAccessor) : base(httpContextAccessor, configuration)
        {
            _context = context;
            _nominaComponent = new NominaComponent(context, httpContextAccessor);
        }

        [SecurityFilter("PeriodosPeriodoPrueba")]
        public IActionResult PeriodosPeriodoPrueba()
        {
            var lista = _nominaComponent.ObtenerListadoPeriodos()
                .Where(x => x.TipoNominaCodigo == TipoNominaPeriodoPrueba)
                .ToList();

            ViewBag.Title = "Listado de nómina período de prueba";
            CargarViewBagsTipo();
            return View("~/Areas/RecursosHumanos/Views/Nomina/PeriodosNomina.cshtml", lista);
        }

        [SecurityFilter("PeriodosPeriodoPrueba")]
        public IActionResult CrearPeriodoPrueba()
        {
            if (!PuedeEditarRecurso())
            {
                TempData["Error"] = "No tienes permiso para crear periodos de prueba.";
                return RedirectToAction("PeriodosPeriodoPrueba");
            }

            CargarViewBagsCreacion();
            var modelo = new NominaViewModels.CrearPeriodoViewModel
            {
                Anio = DateTime.Now.Year,
                Mes = DateTime.Now.Month,
                FechaInicio = DateOnly.FromDateTime(DateTime.Now),
                FechaFin = DateOnly.FromDateTime(DateTime.Now),
                TipoNomina = TipoNominaPeriodoPrueba
            };

            return View("~/Areas/RecursosHumanos/Views/Nomina/CrearPeriodoNomina.cshtml", modelo);
        }

        [HttpPost]
        [SecurityFilter("PeriodosPeriodoPrueba")]
        public IActionResult CrearPeriodoPrueba(NominaViewModels.CrearPeriodoViewModel modelo)
        {
            try
            {
                modelo.TipoNomina = TipoNominaPeriodoPrueba;

                if (!PuedeEditarRecurso())
                {
                    TempData["Error"] = "No tienes permiso para crear periodos de prueba.";
                    return RedirectToAction("PeriodosPeriodoPrueba");
                }

                if (!ModelState.IsValid)
                {
                    CargarViewBagsCreacion();
                    return View("~/Areas/RecursosHumanos/Views/Nomina/CrearPeriodoNomina.cshtml", modelo);
                }

                _nominaComponent.CrearNuevoPeriodo(modelo);
                TempData["MensajeExito"] = "El período de prueba se ha creado correctamente.";
                return RedirectToAction("PeriodosPeriodoPrueba");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                CargarViewBagsCreacion();
                return View("~/Areas/RecursosHumanos/Views/Nomina/CrearPeriodoNomina.cshtml", modelo);
            }
        }

        [SecurityFilter("PeriodosPeriodoPrueba")]
        public async Task<IActionResult> GestionPeriodoPrueba(int id)
        {
            try
            {
                if (id <= 0) return RedirectToAction("PeriodosPeriodoPrueba");
                if (!await EsNominaPeriodoPruebaAsync(id))
                    return RedirectToAction("CrearNomina", "Nomina", new { area = "RecursosHumanos", id });

                var modelo = _nominaComponent.ObtenerGestionNomina(id);
                CargarViewBagsTipo();
                return View("~/Areas/RecursosHumanos/Views/Nomina/CrearNomina.cshtml", modelo);
            }
            catch (Exception)
            {
                return RedirectToAction("PeriodosPeriodoPrueba");
            }
        }

        [HttpPost]
        [SecurityFilter("PeriodosPeriodoPrueba")]
        public async Task<IActionResult> GenerarPeriodoPrueba(int id)
        {
            try
            {
                if (!PuedeEditarRecurso())
                {
                    TempData["Error"] = "No tienes permiso para generar nómina de período de prueba.";
                    return RedirectToAction("GestionPeriodoPrueba", new { id });
                }

                await _nominaComponent.GenerarNominaAsync(id);
                TempData["MensajeExito"] = "La nómina de período de prueba se ha generado correctamente.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction("GestionPeriodoPrueba", new { id });
        }

        [SecurityFilter("PeriodosPeriodoPrueba")]
        public async Task<IActionResult> ConfirmarCierrePeriodoPrueba(int id)
        {
            try
            {
                if (id <= 0) return RedirectToAction("PeriodosPeriodoPrueba");
                if (!await EsNominaPeriodoPruebaAsync(id))
                    return RedirectToAction("ConfirmarCierreNomina", "Nomina", new { area = "RecursosHumanos", id });

                var modelo = _nominaComponent.ObtenerGestionNomina(id);
                CargarViewBagsTipo();
                return View("~/Areas/RecursosHumanos/Views/Nomina/ConfirmarCierreNomina.cshtml", modelo);
            }
            catch (Exception)
            {
                return RedirectToAction("PeriodosPeriodoPrueba");
            }
        }

        [HttpPost]
        [SecurityFilter("PeriodosPeriodoPrueba")]
        public async Task<IActionResult> CerrarPeriodoPrueba(int id)
        {
            try
            {
                if (!PuedeEditarRecurso())
                {
                    TempData["Error"] = "No tienes permiso para cerrar nómina de período de prueba.";
                    return RedirectToAction("GestionPeriodoPrueba", new { id });
                }

                await _nominaComponent.CerrarNominaAsync(id);
                TempData["MensajeExito"] = "La nómina de período de prueba se ha cerrado correctamente.";
                return RedirectToAction("PeriodosPeriodoPrueba");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "No se pudo cerrar la nómina de período de prueba: " + ex.Message;
                return RedirectToAction("GestionPeriodoPrueba", new { id });
            }
        }

        [SecurityFilter("PeriodosPeriodoPrueba")]
        public IActionResult ExcelNominaPeriodoPrueba(int id, int? sucursalId = null)
        {
            if (!PuedeDescargarRecurso())
            {
                TempData["Error"] = "No tienes permiso para exportar nómina de período de prueba.";
                return RedirectToAction("GestionPeriodoPrueba", new { id });
            }

            return RedirectToAction("ExcelNominaPeriodo", "Nomina", new { area = "RecursosHumanos", id, sucursalId });
        }

        [SecurityFilter("PeriodosPeriodoPrueba")]
        public async Task<IActionResult> DetNominaEmpleado(int id)
        {
            try
            {
                if (id <= 0)
                    return RedirectToAction("PeriodosPeriodoPrueba");

                var pertenece = await
                    (from ne in _context.NominaEmpleados.AsNoTracking()
                     join np in _context.NominaPeriodos.AsNoTracking()
                        on ne.NominaPeriodoId equals np.Id
                     where ne.Id == id && (np.TipoNomina ?? "EMPLEADO") == TipoNominaPeriodoPrueba
                     select ne.Id)
                    .AnyAsync();

                if (!pertenece)
                    return RedirectToAction("DetNominaEmpleado", "Nomina", new { area = "RecursosHumanos", id });

                var modelo = await _nominaComponent.ObtenerDetalleEmpleadoAsync(id);
                CargarViewBagsTipo();

                return View("~/Areas/RecursosHumanos/Views/Nomina/DetNominaEmpleado.cshtml", modelo);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "No se pudo cargar el detalle de la nómina de período de prueba: " + ex.Message;
                return RedirectToAction("PeriodosPeriodoPrueba");
            }
        }

        private void CargarViewBagsCreacion()
        {
            ViewBag.Title = "Crear período de prueba";
            CargarViewBagsTipo();
            ViewBag.UltimoPeriodo = _nominaComponent.ObtenerTextoUltimoPeriodo(TipoNominaPeriodoPrueba);
            var ultimaFecha = _nominaComponent.ObtenerFechaFinUltimoPeriodo(TipoNominaPeriodoPrueba);
            ViewBag.UltimaFechaFinStr = ultimaFecha.HasValue ? ultimaFecha.Value.ToString("yyyy-MM-dd") : "";
            ViewBag.Ciclos = _nominaComponent.ObtenerSelectorCiclos();
        }

        private void CargarViewBagsTipo()
        {
            ViewBag.EsComision = false;
            ViewBag.TipoNominaActual = TipoNominaPeriodoPrueba;
            ViewBag.TipoNominaTexto = "Nómina período de prueba";
            ViewBag.ControllerNomina = "NominaPeriodoPrueba";
            ViewBag.ActionListado = "PeriodosPeriodoPrueba";
            ViewBag.ActionCrearPeriodo = "CrearPeriodoPrueba";
            ViewBag.ActionGestionar = "GestionPeriodoPrueba";
            ViewBag.ActionGenerar = "GenerarPeriodoPrueba";
            ViewBag.ActionConfirmarCierre = "ConfirmarCierrePeriodoPrueba";
            ViewBag.ActionCerrar = "CerrarPeriodoPrueba";
            ViewBag.ActionExcel = "ExcelNominaPeriodoPrueba";
        }

        private async Task<bool> EsNominaPeriodoPruebaAsync(int periodoId)
        {
            return await _context.NominaPeriodos
                .AsNoTracking()
                .AnyAsync(x => x.Id == periodoId && (x.TipoNomina ?? "EMPLEADO") == TipoNominaPeriodoPrueba);
        }
    }
}
