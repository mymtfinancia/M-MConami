using DocumentFormat.OpenXml.Office2010.Excel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Security.Claims;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Component.RecursosHumanos;
using taurus_cm.Models.RecursosHumanos.ViewModel;
using taurus_cm.Utils;
using taurus_data.Models.Database;

namespace taurus_cm.Areas.RecursosHumanos.Controllers
{
    [SecurityFilter(actionName: "")]
    [Area("RecursosHumanos")]
    public class NominaController : BaseController
    {

        private readonly credit_managerContext _context;
        private readonly IConfiguration _configuration;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly NominaComponent _nominaComponent;
        public NominaController(credit_managerContext context,IConfiguration configuration,IHttpContextAccessor httpContextAccessor):base(httpContextAccessor,configuration) 
        {
            _context = context;
            _configuration = configuration;
            _httpContextAccessor = httpContextAccessor;
            _nominaComponent = new NominaComponent(context, httpContextAccessor);
        }
        public IActionResult PeriodosNomina()
        {
            var lista = _nominaComponent.ObtenerListadoPeriodos();
            ViewBag.Title = "Listado de nómina por periodos";
            return View(lista);
        }

        public IActionResult CrearPeriodoNomina()
        {
            CargarViewBagsCreacion();
            var modelo = new NominaViewModels.CrearPeriodoViewModel
            {
                Anio = DateTime.Now.Year,
                Mes = DateTime.Now.Month,
                FechaInicio = DateOnly.FromDateTime(DateTime.Now),
                FechaFin = DateOnly.FromDateTime(DateTime.Now)
            };
            return View(modelo);
        }

        [HttpPost]
        public IActionResult CrearPeriodoNomina(NominaViewModels.CrearPeriodoViewModel modelo)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    CargarViewBagsCreacion();
                    return View(modelo);
                }

                _nominaComponent.CrearNuevoPeriodo(modelo);
                TempData["MensajeExito"] = "El período de nómina se ha creado correctamente.";
                return RedirectToAction("PeriodosNomina");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                CargarViewBagsCreacion();
                return View(modelo);
            }
        }

        public IActionResult CrearNomina(int id)
        {
            try
            {
                if (id <= 0) return RedirectToAction("PeriodosNomina");
                var modelo = _nominaComponent.ObtenerGestionNomina(id);
                return View(modelo);
            }
            catch (Exception)
            {
                return RedirectToAction("PeriodosNomina");
            }
        }

        [HttpPost]
        public async Task<IActionResult> GenerarNomina(int id)
        {
            try
            {
                await _nominaComponent.GenerarNominaAsync(id);
                TempData["MensajeExito"] = "La nómina se ha generado y calculado correctamente.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction("CrearNomina", new { id });
        }

        public IActionResult ConfirmarCierreNomina(int id)
        {
            try
            {
                if (id <= 0) return RedirectToAction("PeriodosNomina");
                var modelo = _nominaComponent.ObtenerGestionNomina(id);
                return View(modelo);
            }
            catch (Exception)
            {
                return RedirectToAction("PeriodosNomina");
            }
        }

        [HttpPost]
        public async Task<IActionResult> CerrarNomina(int id)
        {
            try
            {
                await _nominaComponent.CerrarNominaAsync(id);
                TempData["MensajeExito"] = "El período de nómina se ha CERRADO correctamente.";
                return RedirectToAction("PeriodosNomina");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "No se pudo cerrar la nómina: " + ex.Message;
                return RedirectToAction("CrearNomina", new { id });
            }
        }

        public async Task<IActionResult> DetNominaEmpleado(int id)
        {
            try
            {
                if (id <= 0) return RedirectToAction("PeriodosNomina");

                var modelo = await _nominaComponent.ObtenerDetalleEmpleadoAsync(id);
                return View(modelo);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "No se pudo cargar el detalle: " + ex.Message;
                return RedirectToAction("PeriodosNomina");
            }
        }

        private void CargarViewBagsCreacion()
        {
            ViewBag.Title = "Crear Periodo nomina";
            ViewBag.UltimoPeriodo = _nominaComponent.ObtenerTextoUltimoPeriodo();
            var ultimaFecha = _nominaComponent.ObtenerFechaFinUltimoPeriodo();
            ViewBag.UltimaFechaFinStr = ultimaFecha.HasValue ? ultimaFecha.Value.ToString("yyyy-MM-dd") : "";
            ViewBag.Ciclos = _nominaComponent.ObtenerSelectorCiclos();
        }

        public IActionResult ListadoNomina()
        {
            return View();
        }
    }
}
