using DocumentFormat.OpenXml.Office2010.Excel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using OfficeOpenXml.Table;
using System.Data;
using System.Data.SqlClient;
using DrawingColor = System.Drawing.Color;
using System.Globalization;
using System.IO.Compression;
using System.Security.Claims;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Component.RecursosHumanos;
using taurus_cm.Models.RecursosHumanos.ViewModel;
using taurus_cm.Services.RecursosHumanos;
using taurus_cm.Utils;
using taurus_data.Models.Database;
using taurus_data.Models.Vendor;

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
        private readonly IColillaWhatsappQueueService _colillaWhatsappQueueService;
        private readonly ColillaPdfGenerator _colillaPdfGenerator;
        public NominaController(
            credit_managerContext context,
            IConfiguration configuration,
            IHttpContextAccessor httpContextAccessor,
            IColillaWhatsappQueueService colillaWhatsappQueueService,
            ColillaPdfGenerator colillaPdfGenerator) : base(httpContextAccessor,configuration)
        {
            _context = context;
            _configuration = configuration;
            _httpContextAccessor = httpContextAccessor;
            _nominaComponent = new NominaComponent(context, httpContextAccessor);
            _colillaWhatsappQueueService = colillaWhatsappQueueService;
            _colillaPdfGenerator = colillaPdfGenerator;
        }
        public IActionResult PeriodosNomina()
        {
            var lista = _nominaComponent.ObtenerListadoPeriodos()
                .Where(x => x.TipoNominaCodigo == "EMPLEADO")
                .ToList();
            ViewBag.Title = "Listado de nómina por periodos";
            ViewBag.EsComision = false;
            return View(lista);
        }

        [SecurityFilter("PeriodosNomina")]
        public IActionResult CrearPeriodoNomina()
        {
            if (!PuedeEditarRecurso())
            {
                TempData["Error"] = "No tienes permiso para crear periodos de nomina.";
                return RedirectToAction("PeriodosNomina");
            }

            CargarViewBagsCreacion();
            var modelo = new NominaViewModels.CrearPeriodoViewModel
            {
                Anio = DateTime.Now.Year,
                Mes = DateTime.Now.Month,
                FechaInicio = DateOnly.FromDateTime(DateTime.Now),
                FechaFin = DateOnly.FromDateTime(DateTime.Now),
                TipoNomina = "EMPLEADO"
            };
            ViewBag.EsComision = false;
            return View(modelo);
        }

        [HttpPost]
        [SecurityFilter("PeriodosNomina")]
        public IActionResult CrearPeriodoNomina(NominaViewModels.CrearPeriodoViewModel modelo)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    CargarViewBagsCreacion();
                    ViewBag.EsComision = false;
                    return View(modelo);
                }

                if (!PuedeEditarRecurso())
                {
                    TempData["Error"] = "No tienes permiso para crear periodos de nomina.";
                    return RedirectToAction("PeriodosNomina");
                }

                modelo.TipoNomina = "EMPLEADO";
                _nominaComponent.CrearNuevoPeriodo(modelo);
                TempData["MensajeExito"] = "El período de nómina se ha creado correctamente.";
                return RedirectToAction("PeriodosNomina");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                CargarViewBagsCreacion();
                ViewBag.EsComision = false;
                return View(modelo);
            }
        }
        [SecurityFilter("PeriodosNomina")]
        public async Task<IActionResult> CrearNomina(int id)
        {
            try
            {
                if (id <= 0) return RedirectToAction("PeriodosNomina");
                if (!await EsNominaEmpleadoAsync(id))
                    return await RedirigirGestionSegunTipoAsync(id);

                var modelo = _nominaComponent.ObtenerGestionNomina(id);
                return View(modelo);
            }
            catch (Exception)
            {
                return RedirectToAction("PeriodosNomina");
            }
        }

        [HttpPost]
        [SecurityFilter("PeriodosNomina")]
        public async Task<IActionResult> GenerarNomina(int id)
        {
            try
            {
                if (!await EsNominaEmpleadoAsync(id))
                    return await RedirigirGestionSegunTipoAsync(id);

                if (!PuedeEditarRecurso())
                {
                    TempData["Error"] = "No tienes permiso para generar nomina.";
                    return RedirectToAction("CrearNomina", new { id });
                }

                await _nominaComponent.GenerarNominaAsync(id);
                TempData["MensajeExito"] = "La nomina se ha generado y calculado correctamente.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction("CrearNomina", new { id });
        }

        [SecurityFilter("PeriodosNomina")]
        public async Task<IActionResult> ConfirmarCierreNomina(int id)
        {
            try
            {
                if (id <= 0) return RedirectToAction("PeriodosNomina");
                if (!await EsNominaEmpleadoAsync(id))
                    return await RedirigirCierreSegunTipoAsync(id);

                var modelo = _nominaComponent.ObtenerGestionNomina(id);
                return View(modelo);
            }
            catch (Exception)
            {
                return RedirectToAction("PeriodosNomina");
            }
        }

        [HttpPost]
        [SecurityFilter("PeriodosNomina")]
        public async Task<IActionResult> CerrarNomina(int id)
        {
            try
            {
                if (!await EsNominaEmpleadoAsync(id))
                    return await RedirigirCierreSegunTipoAsync(id);

                if (!PuedeEditarRecurso())
                {
                    TempData["Error"] = "No tienes permiso para cerrar nomina.";
                    return RedirectToAction("CrearNomina", new { id });
                }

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

        [HttpPost]
        [SecurityFilter("PeriodosNomina")]
        public async Task<IActionResult> EncolarColillas(int id)
        {
            try
            {
                if (!await EsNominaEmpleadoAsync(id))
                {
                    TempData["Error"] = "Las colillas solo se generan para nómina de empleado.";
                    return RedirectToAction("CrearNomina", new { id });
                }

                if (!PuedeEditarRecurso())
                {
                    TempData["Error"] = "No tienes permiso para enviar colillas.";
                    return RedirectToAction("CrearNomina", new { id });
                }

                Guid? userId = null;
                var rawUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (Guid.TryParse(rawUserId, out var parsedUserId))
                {
                    userId = parsedUserId;
                }

                var result = await _colillaWhatsappQueueService.EnqueuePeriodoAsync(id, userId);
                TempData["MensajeExito"] =
                    $"Colas generadas: {result.Creados}. Saltadas: {result.Saltados}. Sin telefono: {result.SinTelefono}. Sin correo: {result.SinCorreo}.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"No se pudieron encolar las colillas: {ex.Message}";
            }

            return RedirectToAction("CrearNomina", new { id });
        }
        [SecurityFilter("PeriodosNomina")]
        public async Task<IActionResult> DetNominaEmpleado(int id)
        {
            try
            {
                if (id <= 0) return RedirectToAction("PeriodosNomina");

                var modelo = await _nominaComponent.ObtenerDetalleEmpleadoAsync(id);
                await CargarDatosInstitucionColillaAsync();
                return View(modelo);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "No se pudo cargar el detalle: " + ex.Message;
                return RedirectToAction("PeriodosNomina");
            }
        }

        [HttpGet]
        [SecurityFilter("PeriodosNomina")]
        public async Task<IActionResult> DetalleNominaRapido(int id)
        {
            try
            {
                if (id <= 0)
                    return Json(new { success = false, message = "Nomina de empleado invalida." });

                var modelo = await _nominaComponent.ObtenerDetalleEmpleadoAsync(id);

                return Json(new
                {
                    success = true,
                    data = new
                    {
                        modelo.NominaEmpleadoId,
                        modelo.NombreEmpleado,
                        modelo.CodigoEmpleado,
                        modelo.Cargo,
                        modelo.NombrePeriodo,
                        modelo.FechaPago,
                        modelo.Estado,
                        modelo.TotalIngresos,
                        modelo.TotalDeducciones,
                        modelo.NetoPagar,
                        ingresos = modelo.ListaIngresos.Select(x => new
                        {
                            concepto = x.Nombre,
                            detalle = x.Detalle,
                            monto = x.Monto
                        }),
                        deducciones = modelo.ListaDeducciones.Select(x => new
                        {
                            concepto = x.Nombre,
                            detalle = x.Detalle,
                            monto = x.Monto
                        })
                    }
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "No se pudo cargar el detalle rapido: " + ex.Message });
            }
        }

        [SecurityFilter("PeriodosNomina")]
        public async Task<IActionResult> ColillaPdf(int id, CancellationToken cancellationToken)
        {
            try
            {
                if (id <= 0) return RedirectToAction("PeriodosNomina");

                var result = await _colillaPdfGenerator.GeneratePreviewAsync(id, cancellationToken);
                Response.Headers["Content-Disposition"] = $"inline; filename=\"{result.FileName}\"";
                return File(result.Bytes, "application/pdf");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "No se pudo generar la colilla PDF: " + ex.Message;
                return RedirectToAction("DetNominaEmpleado", new { id });
            }
        }

        private async Task CargarDatosInstitucionColillaAsync()
        {
            var institucion = await _context.DatosInstitucion
                .AsNoTracking()
                .Select(x => new
                {
                    x.Nombre,
                    x.Acronimo,
                    x.Eslogan,
                    x.Logo
                })
                .FirstOrDefaultAsync();

            ViewBag.InstitucionNombre = institucion?.Nombre ?? "M&M T-Financia";
            ViewBag.InstitucionAcronimo = institucion?.Acronimo ?? string.Empty;
            ViewBag.InstitucionEslogan = institucion?.Eslogan ?? string.Empty;
            ViewBag.InstitucionLogoDataUri = institucion?.Logo != null && institucion.Logo.Length > 0
                ? $"data:image/png;base64,{Convert.ToBase64String(institucion.Logo)}"
                : string.Empty;
        }
        [SecurityFilter("PeriodosNomina")]
        public async Task<IActionResult> ReporteInss(int id)
        {
            try
            {
                if (id <= 0) return RedirectToAction("PeriodosNomina");
                if (!await EsNominaSalarialAsync(id))
                {
                    TempData["Error"] = "Los reportes solo estan disponibles para nómina salarial.";
                    return RedirectToAction("CrearNomina", new { id });
                }

                if (!PuedeDescargarRecurso())
                {
                    TempData["Error"] = "No tienes permiso para exportar reportes.";
                    return RedirectToAction("CrearNomina", new { id });
                }

                var modelo = await _nominaComponent.ObtenerReporteInssAsync(id);
                ViewBag.Title = "Reporte INSS";
                return View(modelo);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "No se pudo cargar el reporte INSS: " + ex.Message;
                return RedirectToAction("CrearNomina", new { id });
            }
        }
        [SecurityFilter("PeriodosNomina")]
        public async Task<IActionResult> ReporteBaseBono(int id, int? sucursalId = null)
        {
            try
            {
                if (id <= 0) return RedirectToAction("PeriodosNomina");
                if (!await EsNominaSalarialAsync(id))
                {
                    TempData["Error"] = "Los reportes solo estan disponibles para nómina salarial.";
                    return RedirectToAction("CrearNomina", new { id });
                }

                if (!PuedeDescargarRecurso())
                {
                    TempData["Error"] = "No tienes permiso para exportar reportes.";
                    return RedirectToAction("CrearNomina", new { id });
                }

                var modelo = await _nominaComponent.ObtenerReporteBaseBonoAsync(id, sucursalId);
                ViewBag.Title = "Reporte nómina base y viatico";
                return View(modelo);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "No se pudo cargar el reporte base/viatico: " + ex.Message;
                return RedirectToAction("CrearNomina", new { id });
            }
        }

        [HttpPost]
        [SecurityFilter("PeriodosNomina")]
        public async Task<IActionResult> ReporteBaseBonoTabla(
            DataTableAjaxRequest dataTableRequest,
            int id,
            int? sucursalId = null,
            string tipo = "BASE")
        {
            var dataTable = dataTableRequest.GetProcessed();
            var modelo = await _nominaComponent.ObtenerReporteBaseBonoAsync(id, sucursalId);
            var esBono = string.Equals(tipo, "BONO", StringComparison.OrdinalIgnoreCase);

            var filas = modelo.Filas
                .Where(x => esBono ? x.BonoTotalIngresos > 0 : x.BaseTotalIngresos > 0)
                .ToList();

            var totalGlobal = filas.Count;

            if (!string.IsNullOrWhiteSpace(dataTable.Search))
            {
                var search = dataTable.Search.Trim();
                filas = filas
                    .Where(x =>
                        (x.CodigoEmpleado ?? string.Empty).Contains(search, StringComparison.OrdinalIgnoreCase)
                        || (x.CodigoInss ?? string.Empty).Contains(search, StringComparison.OrdinalIgnoreCase)
                        || (x.NombreEmpleado ?? string.Empty).Contains(search, StringComparison.OrdinalIgnoreCase)
                        || (x.Sucursal ?? string.Empty).Contains(search, StringComparison.OrdinalIgnoreCase)
                        || (x.Cargo ?? string.Empty).Contains(search, StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            var totalFiltrado = filas.Count;
            filas = OrdenarReporteBaseBono(filas, dataTable.SortColumnName, dataTable.SortAscending, esBono);

            var data = filas
                .Skip(dataTable.Start)
                .Take(dataTable.Length)
                .ToList();

            return Json(new DataTableAjaxResult<NominaViewModels.ReporteNominaBaseBonoFilaViewModel>
            {
                Draw = dataTable.Draw,
                RecordsTotal = totalGlobal,
                RecordsFiltered = totalFiltrado,
                Data = data
            });
        }

        [SecurityFilter("PeriodosNomina")]
        public IActionResult ReporteCompleto(int id, int? sucursalId = null)
        {
            return RedirectToAction("ReporteBaseBono", new { id, sucursalId });
        }

        [SecurityFilter("PeriodosNomina")]
        public async Task<IActionResult> ExcelReporteInss(int id)
        {
            try
            {
                if (id <= 0) return RedirectToAction("PeriodosNomina");
                if (!await EsNominaSalarialAsync(id))
                {
                    TempData["Error"] = "Los reportes solo estan disponibles para nómina salarial.";
                    return RedirectToAction("CrearNomina", new { id });
                }

                if (!PuedeDescargarRecurso())
                {
                    TempData["Error"] = "No tienes permiso para exportar reportes.";
                    return RedirectToAction("CrearNomina", new { id });
                }

                var modelo = await _nominaComponent.ObtenerReporteInssAsync(id);
                return DescargarExcelReporteInss(modelo);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "No se pudo exportar el reporte INSS: " + ex.Message;
                return RedirectToAction("CrearNomina", new { id });
            }
        }

        [SecurityFilter("PeriodosNomina")]
        public async Task<IActionResult> ExcelReporteBaseBono(int id, int? sucursalId = null)
        {
            try
            {
                if (id <= 0) return RedirectToAction("PeriodosNomina");
                if (!await EsNominaSalarialAsync(id))
                {
                    TempData["Error"] = "Los reportes solo estan disponibles para nómina salarial.";
                    return RedirectToAction("CrearNomina", new { id });
                }

                if (!PuedeDescargarRecurso())
                {
                    TempData["Error"] = "No tienes permiso para exportar reportes.";
                    return RedirectToAction("CrearNomina", new { id });
                }

                var modelo = await _nominaComponent.ObtenerReporteBaseBonoAsync(id, sucursalId);
                return DescargarExcelReporteBaseBono(modelo);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "No se pudo exportar el reporte base/viatico: " + ex.Message;
                return RedirectToAction("CrearNomina", new { id });
            }
        }

        [SecurityFilter("PeriodosNomina")]
        public IActionResult ExcelReporteCompleto(int id, int? sucursalId = null)
        {
            return RedirectToAction("ExcelReporteBaseBono", new { id, sucursalId });
        }

        [SecurityFilter("PeriodosNomina")]
        public IActionResult ExcelNominaPeriodo(int id, int? sucursalId = null)
        {
            try
            {
                if (id <= 0) return RedirectToAction("PeriodosNomina");

                if (!PuedeDescargarRecurso())
                {
                    TempData["Error"] = "No tienes permiso para exportar nomina.";
                    return RedirectToAction("CrearNomina", new { id });
                }

                var modelo = _nominaComponent.ObtenerGestionNomina(id);
                return DescargarExcelNominaPeriodo(modelo, sucursalId);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "No se pudo exportar la nómina: " + ex.Message;
                return RedirectToAction("CrearNomina", new { id });
            }
        }

        private void CargarViewBagsCreacion()
        {
            ViewBag.Title = "Crear Periodo nomina";
            ViewBag.EsComision = false;
            ViewBag.UltimoPeriodo = _nominaComponent.ObtenerTextoUltimoPeriodo("EMPLEADO");
            var ultimaFecha = _nominaComponent.ObtenerFechaFinUltimoPeriodo("EMPLEADO");
            ViewBag.UltimaFechaFinStr = ultimaFecha.HasValue ? ultimaFecha.Value.ToString("yyyy-MM-dd") : "";
            ViewBag.Ciclos = _nominaComponent.ObtenerSelectorCiclos();
        }
        [SecurityFilter("PeriodosNomina")]
        public IActionResult ListadoNomina()
        {
            return View();
        }

        private async Task<bool> EsNominaEmpleadoAsync(int periodoId)
        {
            return await _context.NominaPeriodos
                .AsNoTracking()
                .AnyAsync(x => x.Id == periodoId && (x.TipoNomina ?? "EMPLEADO") == "EMPLEADO");
        }

        private async Task<bool> EsNominaSalarialAsync(int periodoId)
        {
            return await _context.NominaPeriodos
                .AsNoTracking()
                .AnyAsync(x =>
                    x.Id == periodoId
                    && ((x.TipoNomina ?? "EMPLEADO") == "EMPLEADO"
                        || (x.TipoNomina ?? "EMPLEADO") == "PERIODO_PRUEBA"));
        }

        private async Task<IActionResult> RedirigirGestionSegunTipoAsync(int periodoId)
        {
            var tipo = await ObtenerTipoNominaAsync(periodoId);

            if (tipo == "PERIODO_PRUEBA")
                return RedirectToAction("GestionPeriodoPrueba", "NominaPeriodoPrueba", new { area = "RecursosHumanos", id = periodoId });

            return RedirectToAction("GestionComision", "NominaComision", new { area = "RecursosHumanos", id = periodoId });
        }

        private async Task<IActionResult> RedirigirCierreSegunTipoAsync(int periodoId)
        {
            var tipo = await ObtenerTipoNominaAsync(periodoId);

            if (tipo == "PERIODO_PRUEBA")
                return RedirectToAction("ConfirmarCierrePeriodoPrueba", "NominaPeriodoPrueba", new { area = "RecursosHumanos", id = periodoId });

            return RedirectToAction("ConfirmarCierreComision", "NominaComision", new { area = "RecursosHumanos", id = periodoId });
        }

        private async Task<string> ObtenerTipoNominaAsync(int periodoId)
        {
            var tipo = await _context.NominaPeriodos
                .AsNoTracking()
                .Where(x => x.Id == periodoId)
                .Select(x => x.TipoNomina)
                .FirstOrDefaultAsync();

            return (tipo ?? "EMPLEADO").Trim().ToUpperInvariant();
        }

        private static List<NominaViewModels.ReporteNominaBaseBonoFilaViewModel> OrdenarReporteBaseBono(
            List<NominaViewModels.ReporteNominaBaseBonoFilaViewModel> filas,
            string sortColumn,
            bool ascending,
            bool esBono)
        {
            var column = (sortColumn ?? string.Empty).ToLowerInvariant();
            IOrderedEnumerable<NominaViewModels.ReporteNominaBaseBonoFilaViewModel> ordenado = column switch
            {
                "codigoempleado" => ascending ? filas.OrderBy(x => x.CodigoEmpleado) : filas.OrderByDescending(x => x.CodigoEmpleado),
                "codigoinss" => ascending ? filas.OrderBy(x => x.CodigoInss) : filas.OrderByDescending(x => x.CodigoInss),
                "nombreempleado" => ascending ? filas.OrderBy(x => x.NombreEmpleado) : filas.OrderByDescending(x => x.NombreEmpleado),
                "sucursal" => ascending ? filas.OrderBy(x => x.Sucursal) : filas.OrderByDescending(x => x.Sucursal),
                "cargo" => ascending ? filas.OrderBy(x => x.Cargo) : filas.OrderByDescending(x => x.Cargo),
                "valorapagar" => ascending
                    ? filas.OrderBy(x => esBono ? x.BonoValorPagar : x.BaseValorPagar)
                    : filas.OrderByDescending(x => esBono ? x.BonoValorPagar : x.BaseValorPagar),
                "totalingresos" => ascending
                    ? filas.OrderBy(x => esBono ? x.BonoTotalIngresos : x.BaseTotalIngresos)
                    : filas.OrderByDescending(x => esBono ? x.BonoTotalIngresos : x.BaseTotalIngresos),
                "inss" => ascending ? filas.OrderBy(x => x.BaseInssLaboral) : filas.OrderByDescending(x => x.BaseInssLaboral),
                "otrasdeducciones" => ascending
                    ? filas.OrderBy(x => esBono ? x.BonoOtrasDeducciones : x.BaseOtrasDeducciones)
                    : filas.OrderByDescending(x => esBono ? x.BonoOtrasDeducciones : x.BaseOtrasDeducciones),
                "adelanto" => ascending
                    ? filas.OrderBy(x => esBono ? x.BonoAdelanto : x.BaseAdelanto)
                    : filas.OrderByDescending(x => esBono ? x.BonoAdelanto : x.BaseAdelanto),
                "prestamo" => ascending
                    ? filas.OrderBy(x => esBono ? x.BonoPrestamo : x.BasePrestamo)
                    : filas.OrderByDescending(x => esBono ? x.BonoPrestamo : x.BasePrestamo),
                "totaldeducciones" => ascending
                    ? filas.OrderBy(x => esBono ? x.BonoTotalDeduccionesPlanilla : x.BaseTotalDeduccionesPlanilla)
                    : filas.OrderByDescending(x => esBono ? x.BonoTotalDeduccionesPlanilla : x.BaseTotalDeduccionesPlanilla),
                "neto" => ascending
                    ? filas.OrderBy(x => esBono ? x.BonoNetoPagar : x.BaseNetoPagar)
                    : filas.OrderByDescending(x => esBono ? x.BonoNetoPagar : x.BaseNetoPagar),
                _ => ascending ? filas.OrderBy(x => x.NombreEmpleado) : filas.OrderByDescending(x => x.NombreEmpleado)
            };

            return ordenado.ToList();
        }

        private IActionResult DescargarExcelNominaPeriodo(NominaViewModels.GestionNominaViewModel modelo, int? sucursalId)
        {
            var filas = modelo.Detalles
                .Where(x => !sucursalId.HasValue || x.SucursalTrabajoId == sucursalId.Value)
                .OrderBy(x => x.Sucursal)
                .ThenBy(x => x.NombreCompleto)
                .ToList();

            var sucursalNombre = sucursalId.HasValue
                ? filas.Select(x => x.Sucursal).FirstOrDefault() ?? $"Sucursal {sucursalId.Value}"
                : "Todas las sucursales";

            if (modelo.TipoNomina == "COMISION")
            {
                if (!sucursalId.HasValue)
                    return DescargarZipNominaComisionPorSucursal(modelo, filas);

                return DescargarExcelNominaComisionSucursal(modelo, filas, sucursalNombre, sucursalId);
            }

            using var package = new ExcelPackage();
            var sheet = package.Workbook.Worksheets.Add("Nomina");

            sheet.Cells["A1"].Value = $"NOMINA {modelo.TipoNominaTexto}".ToUpperInvariant();
            sheet.Cells["A2"].Value = modelo.NombrePeriodo;
            sheet.Cells["A3"].Value = modelo.RangoFechas;
            sheet.Cells["A4"].Value = $"Sucursal: {sucursalNombre}";

            var headersBase = new List<string>
            {
                "Codigo", "Empleado", "Sucursal", "Cargo", "Salario Base", "Viatico",
                "Ingresos Base", "Ingresos Viatico", "Total Ingresos",
                "Deducciones Base", "Deducciones Viatico", "Total Deducciones",
                "INSS", "IR", "Neto Base", "Neto Viatico", "Neto Pagar"
            };

            var headers = headersBase.ToArray();

            for (var i = 0; i < headers.Length; i++)
            {
                sheet.Cells[6, i + 1].Value = headers[i];
            }

            var row = 7;
            foreach (var item in filas)
            {
                sheet.Cells[row, 1].Value = item.CodigoEmpleado;
                sheet.Cells[row, 2].Value = item.NombreCompleto;
                sheet.Cells[row, 3].Value = item.Sucursal;
                sheet.Cells[row, 4].Value = item.Cargo;
                sheet.Cells[row, 5].Value = item.SalarioBase;
                sheet.Cells[row, 6].Value = item.BonoFijo;
                sheet.Cells[row, 7].Value = item.IngresosBase;
                sheet.Cells[row, 8].Value = item.IngresosBono;
                sheet.Cells[row, 9].Value = item.Ingresos;
                sheet.Cells[row, 10].Value = item.DeduccionesBase;
                sheet.Cells[row, 11].Value = item.DeduccionesBono;
                sheet.Cells[row, 12].Value = item.Deducciones;
                sheet.Cells[row, 13].Value = item.InssLaboral;
                sheet.Cells[row, 14].Value = item.Ir;
                sheet.Cells[row, 15].Value = item.NetoBase;
                sheet.Cells[row, 16].Value = item.NetoBono;
                sheet.Cells[row, 17].Value = item.Neto;

                row++;
            }

            AplicarEstiloReporte(sheet, 6, Math.Max(row - 1, 6), headers.Length);

            sheet.Cells[row, 4].Value = "Totales";
            sheet.Cells[row, 5].Value = filas.Sum(x => x.SalarioBase);
            sheet.Cells[row, 6].Value = filas.Sum(x => x.BonoFijo);
            sheet.Cells[row, 7].Value = filas.Sum(x => x.IngresosBase);
            sheet.Cells[row, 8].Value = filas.Sum(x => x.IngresosBono);
            sheet.Cells[row, 9].Value = filas.Sum(x => x.Ingresos);
            sheet.Cells[row, 10].Value = filas.Sum(x => x.DeduccionesBase);
            sheet.Cells[row, 11].Value = filas.Sum(x => x.DeduccionesBono);
            sheet.Cells[row, 12].Value = filas.Sum(x => x.Deducciones);
            sheet.Cells[row, 13].Value = filas.Sum(x => x.InssLaboral);
            sheet.Cells[row, 14].Value = filas.Sum(x => x.Ir);
            sheet.Cells[row, 15].Value = filas.Sum(x => x.NetoBase);
            sheet.Cells[row, 16].Value = filas.Sum(x => x.NetoBono);
            sheet.Cells[row, 17].Value = filas.Sum(x => x.Neto);

            AplicarFilaTotales(sheet, row, headers.Length);

            var tipo = (modelo.TipoNomina ?? "EMPLEADO").ToUpperInvariant();
            var sufijoSucursal = sucursalId.HasValue ? $"_Sucursal_{sucursalId}" : string.Empty;
            return ArchivoExcel(package, $"Nomina_{tipo}_{modelo.PeriodoId}{sufijoSucursal}.xlsx");
        }

        private IActionResult DescargarZipNominaComisionPorSucursal(
            NominaViewModels.GestionNominaViewModel modelo,
            List<NominaViewModels.DetalleEmpleadoNominaViewModel> filas)
        {
            var gruposSucursal = ObtenerGruposNominaComisionPorSucursal(filas);

            using var zipStream = new MemoryStream();
            using (var zip = new ZipArchive(zipStream, ZipArchiveMode.Create, true))
            {
                if (!gruposSucursal.Any())
                {
                    var bytesSinDatos = CrearBytesNominaComisionSucursal(
                        modelo,
                        new List<NominaViewModels.DetalleEmpleadoNominaViewModel>(),
                        "Sin datos");

                    AgregarArchivoZip(zip, "Nomina_COMISION_Sin_Datos.xlsx", bytesSinDatos);
                }

                foreach (var grupo in gruposSucursal)
                {
                    var filasSucursal = grupo.Filas
                        .OrderBy(x => x.NombreCompleto)
                        .ToList();

                    var bytes = CrearBytesNominaComisionSucursal(modelo, filasSucursal, grupo.Nombre);
                    var sufijoSucursal = grupo.SucursalId.HasValue
                        ? $"{grupo.SucursalId}_{SanitizarNombreArchivo(grupo.Nombre)}"
                        : SanitizarNombreArchivo(grupo.Nombre);
                    var nombreArchivo = $"Nomina_COMISION_{modelo.PeriodoId}_{sufijoSucursal}.xlsx";

                    AgregarArchivoZip(zip, nombreArchivo, bytes);
                }
            }

            return File(
                zipStream.ToArray(),
                "application/zip",
                $"Nomina_COMISION_{modelo.PeriodoId}_Sucursales.zip");
        }

        private IActionResult DescargarExcelNominaComisionSucursal(
            NominaViewModels.GestionNominaViewModel modelo,
            List<NominaViewModels.DetalleEmpleadoNominaViewModel> filas,
            string sucursalNombre,
            int? sucursalId)
        {
            using var package = CrearPackageNominaComisionSucursal(modelo, filas, sucursalNombre);
            var sufijoSucursalComision = sucursalId.HasValue ? $"_Sucursal_{sucursalId}" : string.Empty;

            return ArchivoExcel(package, $"Nomina_COMISION_{modelo.PeriodoId}{sufijoSucursalComision}.xlsx");
        }

        private static byte[] CrearBytesNominaComisionSucursal(
            NominaViewModels.GestionNominaViewModel modelo,
            List<NominaViewModels.DetalleEmpleadoNominaViewModel> filas,
            string sucursal)
        {
            using var package = CrearPackageNominaComisionSucursal(modelo, filas, sucursal);
            ExcelProtectionHelper.ProtegerLibroSoloLectura(package);
            return package.GetAsByteArray();
        }

        private static ExcelPackage CrearPackageNominaComisionSucursal(
            NominaViewModels.GestionNominaViewModel modelo,
            List<NominaViewModels.DetalleEmpleadoNominaViewModel> filas,
            string sucursal)
        {
            var package = new ExcelPackage();
            var hojaCreada = CrearHojaPlanillaComisionSucursal(
                package,
                modelo,
                sucursal,
                filas.OrderBy(x => x.NombreCompleto).ToList());

            if (!hojaCreada)
                CrearHojaSinDatos(package, "Sin datos", "No hay registros de comision disponibles para exportar.");

            return package;
        }

        private static List<NominaComisionSucursalGrupo> ObtenerGruposNominaComisionPorSucursal(
            List<NominaViewModels.DetalleEmpleadoNominaViewModel> filas)
        {
            return filas
                .GroupBy(x => new
                {
                    Id = x.SucursalTrabajoId,
                    Nombre = string.IsNullOrWhiteSpace(x.Sucursal) ? "Sin sucursal" : x.Sucursal
                })
                .OrderBy(x => x.Key.Nombre)
                .Select(x => new NominaComisionSucursalGrupo
                {
                    SucursalId = x.Key.Id,
                    Nombre = x.Key.Nombre,
                    Filas = x.ToList()
                })
                .ToList();
        }

        private sealed class NominaComisionSucursalGrupo
        {
            public int? SucursalId { get; set; }
            public string Nombre { get; set; }
            public List<NominaViewModels.DetalleEmpleadoNominaViewModel> Filas { get; set; } = new();
        }

        private Dictionary<int, ComisionFuenteNominaRow> ObtenerComisionesFuenteNomina(int periodoId)
        {
            var periodo = _context.NominaPeriodos
                .AsNoTracking()
                .Where(x => x.Id == periodoId)
                .Select(x => new { x.FechaInicio, x.FechaFin })
                .FirstOrDefault();

            if (periodo?.FechaInicio == null)
                return new Dictionary<int, ComisionFuenteNominaRow>();

            var fechaInicio = new DateTime(periodo.FechaInicio.Value.Year, periodo.FechaInicio.Value.Month, 1);
            var fechaFin = fechaInicio.AddMonths(1);

            var rows = _context.ComisionesMensualesV
                .AsNoTracking()
                .Where(x => x.FechaGeneracion >= fechaInicio
                    && x.FechaGeneracion < fechaFin
                    && x.Comision > 0
                    && x.Tipo == 1)
                .Select(x => new
                {
                    x.ColaboradorId,
                    x.ClientesTotales,
                    x.ClientesVencidos,
                    x.ClientesCorrientes,
                    x.RecuperacionMes,
                    x.PorMora,
                    x.Comision
                })
                .ToList();

            var usuarioIds = rows
                .Where(x => x.ColaboradorId.HasValue)
                .Select(x => x.ColaboradorId!.Value)
                .Distinct()
                .ToList();

            var usuarios = _context.Usuarios
                .AsNoTracking()
                .Where(x => usuarioIds.Contains(x.Id))
                .Select(x => new { x.Id, x.UserId })
                .ToList();

            var usuarioPorId = usuarios.ToDictionary(x => x.Id, x => x.UserId?.ToString() ?? string.Empty);

            var empleadoPorUsuario = _context.Empleados
                .AsNoTracking()
                .Where(x => x.EstadoId == 2 && !string.IsNullOrWhiteSpace(x.UsuarioVinculadoId))
                .Select(x => new { x.Id, x.UsuarioVinculadoId })
                .ToList()
                .Select(x => new
                {
                    EmpleadoId = x.Id,
                    UsuarioIdEntero = int.TryParse(x.UsuarioVinculadoId, out var usuarioIdEntero) ? usuarioIdEntero : (int?)null,
                    UserId = x.UsuarioVinculadoId
                })
                .ToList();

            return rows
                .Where(x => x.ColaboradorId.HasValue)
                .Select(x =>
                {
                    var userId = usuarioPorId.TryGetValue(x.ColaboradorId!.Value, out var resolvedUserId)
                        ? resolvedUserId
                        : string.Empty;

                    var empleado = empleadoPorUsuario.FirstOrDefault(e =>
                        e.UsuarioIdEntero == x.ColaboradorId.Value
                        || (!string.IsNullOrWhiteSpace(userId)
                            && string.Equals(e.UserId, userId, StringComparison.OrdinalIgnoreCase)));

                    return new { Row = x, EmpleadoId = empleado?.EmpleadoId ?? 0 };
                })
                .Where(x => x.EmpleadoId > 0)
                .GroupBy(x => x.EmpleadoId)
                .ToDictionary(
                    x => x.Key,
                    x => new ComisionFuenteNominaRow
                    {
                        ClientesTotales = x.Sum(y => y.Row.ClientesTotales ?? 0),
                        ClientesVencidos = x.Sum(y => y.Row.ClientesVencidos ?? 0),
                        ClientesCorrientes = x.Sum(y => y.Row.ClientesCorrientes ?? 0),
                        RecuperacionMes = x.Sum(y => y.Row.RecuperacionMes ?? 0),
                        PorMora = x.Max(y => y.Row.PorMora ?? 0),
                        Comision = x.Sum(y => y.Row.Comision ?? 0)
                    });
        }

        private IActionResult DescargarExcelReporteInss(NominaViewModels.ReporteInssNominaViewModel modelo)
        {
            using var package = new ExcelPackage();
            var sheet = package.Workbook.Worksheets.Add("INSS");

            sheet.Cells["A1"].Value = "REPORTE INSS";
            sheet.Cells["A2"].Value = modelo.NombrePeriodo;
            sheet.Cells["A3"].Value = modelo.RangoFechas;

            var headers = new[]
            {
                "Codigo", "Empleado", "Cargo", "Salario Base", "INSS Laboral", "INSS Patronal", "INATEC"
            };

            for (var i = 0; i < headers.Length; i++)
            {
                sheet.Cells[5, i + 1].Value = headers[i];
            }

            var row = 6;
            foreach (var item in modelo.Filas)
            {
                sheet.Cells[row, 1].Value = item.CodigoEmpleado;
                sheet.Cells[row, 2].Value = item.NombreEmpleado;
                sheet.Cells[row, 3].Value = item.Cargo;
                sheet.Cells[row, 4].Value = item.SalarioBase;
                sheet.Cells[row, 5].Value = item.InssLaboral;
                sheet.Cells[row, 6].Value = item.InssPatronal;
                sheet.Cells[row, 7].Value = item.Inatec;
                row++;
            }

            AplicarEstiloReporte(sheet, 5, row - 1, 7);
            sheet.Cells[row, 3].Value = "Totales";
            sheet.Cells[row, 4].Value = modelo.TotalSalarioBase;
            sheet.Cells[row, 5].Value = modelo.TotalInssLaboral;
            sheet.Cells[row, 6].Value = modelo.TotalInssPatronal;
            sheet.Cells[row, 7].Value = modelo.TotalInatec;
            AplicarFilaTotales(sheet, row, 7);

            return ArchivoExcel(package, $"Reporte_INSS_Nomina_{modelo.PeriodoId}.xlsx");
        }

        private IActionResult DescargarExcelReporteBaseBono(NominaViewModels.ReporteNominaBaseBonoViewModel modelo)
        {
            if (!modelo.SucursalId.HasValue)
                return DescargarZipReporteBaseBonoPorSucursal(modelo);

            return DescargarExcelReporteBaseBonoSucursal(modelo, modelo.Filas, modelo.SucursalNombre);
        }

        private IActionResult DescargarZipReporteBaseBonoPorSucursal(NominaViewModels.ReporteNominaBaseBonoViewModel modelo)
        {
            var gruposSucursal = ObtenerGruposReporteBaseBonoPorSucursal(modelo);

            using var zipStream = new MemoryStream();
            using (var zip = new ZipArchive(zipStream, ZipArchiveMode.Create, true))
            {
                if (!gruposSucursal.Any())
                {
                    var bytesSinDatos = CrearBytesExcelReporteBaseBonoSucursal(modelo, new List<NominaViewModels.ReporteNominaBaseBonoFilaViewModel>(), "Sin datos");
                    AgregarArchivoZip(zip, "Reporte_Base_Viatico_Sin_Datos.xlsx", bytesSinDatos);
                }

                foreach (var grupo in gruposSucursal)
                {
                    var filasSucursal = grupo.Filas
                        .OrderBy(x => x.NombreEmpleado)
                        .ToList();

                    var bytes = CrearBytesExcelReporteBaseBonoSucursal(modelo, filasSucursal, grupo.Nombre);
                    var sufijoSucursal = grupo.SucursalId.HasValue
                        ? $"{grupo.SucursalId}_{SanitizarNombreArchivo(grupo.Nombre)}"
                        : SanitizarNombreArchivo(grupo.Nombre);
                    var nombreArchivo = $"Reporte_Base_Viatico_Nomina_{modelo.PeriodoId}_{sufijoSucursal}.xlsx";

                    AgregarArchivoZip(zip, nombreArchivo, bytes);
                }
            }

            return File(
                zipStream.ToArray(),
                "application/zip",
                $"Reporte_Base_Viatico_Nomina_{modelo.PeriodoId}_Sucursales.zip");
        }

        private IActionResult DescargarExcelReporteBaseBonoSucursal(
            NominaViewModels.ReporteNominaBaseBonoViewModel modelo,
            List<NominaViewModels.ReporteNominaBaseBonoFilaViewModel> filas,
            string sucursal)
        {
            using var package = CrearPackageReporteBaseBonoSucursal(modelo, filas, sucursal);

            var sufijoSucursal = modelo.SucursalId.HasValue ? $"_Sucursal_{modelo.SucursalId}" : string.Empty;
            return ArchivoExcel(package, $"Reporte_Base_Viatico_Nomina_{modelo.PeriodoId}{sufijoSucursal}.xlsx");
        }

        private static byte[] CrearBytesExcelReporteBaseBonoSucursal(
            NominaViewModels.ReporteNominaBaseBonoViewModel modelo,
            List<NominaViewModels.ReporteNominaBaseBonoFilaViewModel> filas,
            string sucursal)
        {
            using var package = CrearPackageReporteBaseBonoSucursal(modelo, filas, sucursal);
            ExcelProtectionHelper.ProtegerLibroSoloLectura(package);
            return package.GetAsByteArray();
        }

        private static ExcelPackage CrearPackageReporteBaseBonoSucursal(
            NominaViewModels.ReporteNominaBaseBonoViewModel modelo,
            List<NominaViewModels.ReporteNominaBaseBonoFilaViewModel> filas,
            string sucursal)
        {
            var package = new ExcelPackage();
            var filasOrdenadas = filas
                .OrderBy(x => x.NombreEmpleado)
                .ToList();

            var hojaCreada = false;
            hojaCreada |= CrearHojaPlanillaSucursal(package, modelo, sucursal, filasOrdenadas, false);
            hojaCreada |= CrearHojaPlanillaSucursal(package, modelo, sucursal, filasOrdenadas, true);

            if (!hojaCreada)
                CrearHojaSinDatos(package, "Sin datos", "No hay registros disponibles para exportar.");

            return package;
        }

        private static List<ReporteBaseBonoSucursalGrupo> ObtenerGruposReporteBaseBonoPorSucursal(
            NominaViewModels.ReporteNominaBaseBonoViewModel modelo)
        {
            return modelo.Filas
                .GroupBy(x => new
                {
                    Id = x.SucursalTrabajoId,
                    Nombre = string.IsNullOrWhiteSpace(x.Sucursal) ? "Sin sucursal" : x.Sucursal
                })
                .OrderBy(x => x.Key.Nombre)
                .Select(x => new ReporteBaseBonoSucursalGrupo
                {
                    SucursalId = x.Key.Id,
                    Nombre = x.Key.Nombre,
                    Filas = x.ToList()
                })
                .ToList();
        }

        private static void AgregarArchivoZip(ZipArchive zip, string nombreArchivo, byte[] bytes)
        {
            var entry = zip.CreateEntry(nombreArchivo, System.IO.Compression.CompressionLevel.Fastest);
            using var entryStream = entry.Open();
            entryStream.Write(bytes, 0, bytes.Length);
        }

        private static string SanitizarNombreArchivo(string nombre)
        {
            var invalidos = Path.GetInvalidFileNameChars();
            var limpio = new string((nombre ?? "Sucursal")
                .Select(ch => invalidos.Contains(ch) ? '_' : ch)
                .ToArray())
                .Trim();

            return string.IsNullOrWhiteSpace(limpio) ? "Sucursal" : limpio;
        }

        private sealed class ReporteBaseBonoSucursalGrupo
        {
            public int? SucursalId { get; set; }
            public string Nombre { get; set; }
            public List<NominaViewModels.ReporteNominaBaseBonoFilaViewModel> Filas { get; set; } = new();
        }

        private static bool CrearHojaPlanillaSucursal(
            ExcelPackage package,
            NominaViewModels.ReporteNominaBaseBonoViewModel modelo,
            string sucursal,
            List<NominaViewModels.ReporteNominaBaseBonoFilaViewModel> filasSucursal,
            bool esBono)
        {
            var filas = esBono
                ? filasSucursal.Where(x => x.BonoTotalIngresos > 0).ToList()
                : filasSucursal.Where(x => x.BaseTotalIngresos > 0).ToList();

            if (!filas.Any())
                return false;

            var nombreHoja = CrearNombreHoja(package, $"{(esBono ? "Viatico" : "Base")} - {sucursal}");
            var sheet = package.Workbook.Worksheets.Add(nombreHoja);
            const int totalColumns = 18;

            sheet.Cells[1, 1, 1, totalColumns].Merge = true;
            sheet.Cells[1, 1].Value = sucursal.ToUpperInvariant();
            sheet.Cells[2, 1, 2, totalColumns].Merge = true;
            sheet.Cells[2, 1].Value = $"PLANILLA SALARIAL DEL {modelo.RangoFechas}".ToUpperInvariant();
            sheet.Cells[3, 1, 3, totalColumns].Merge = true;
            sheet.Cells[3, 1].Value = esBono ? "VIATICO" : "SALARIO BASE";

            sheet.Cells[1, 1, 3, totalColumns].Style.Font.Bold = true;
            sheet.Cells[1, 1, 3, totalColumns].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            sheet.Cells[1, 1, 3, totalColumns].Style.Fill.PatternType = ExcelFillStyle.Solid;
            sheet.Cells[1, 1, 3, totalColumns].Style.Fill.BackgroundColor.SetColor(DrawingColor.FromArgb(252, 228, 214));

            var headers = new[]
            {
                "Nombre del Trabajador", "Codigo", "Codigo INSS", "Cargo", "Sucursal",
                "Periodo a Pagar", "Salario Mensual", "Moneda", "Valor a Pagar",
                "Salario Quincenal", "Total Ingresos (C$)", "INSS Laboral", "Otras Deducciones",
                "Adelanto Salarial", "Prestamos", "Suman Deducciones C$", "Salario Neto a Recibir (C$)", "Firma"
            };

            for (var i = 0; i < headers.Length; i++)
                sheet.Cells[5, i + 1].Value = headers[i];

            var row = 6;
            foreach (var item in filas)
            {
                var salarioMensual = esBono ? item.BonoSalarioMensual : item.BaseSalarioMensual;
                var valorPagar = esBono ? item.BonoValorPagar : item.BaseValorPagar;
                var totalIngresos = esBono ? item.BonoTotalIngresos : item.BaseTotalIngresos;
                var inss = esBono ? item.BonoInssLaboral : item.BaseInssLaboral;
                var otras = esBono ? item.BonoOtrasDeducciones : item.BaseOtrasDeducciones;
                var adelanto = esBono ? item.BonoAdelanto : item.BaseAdelanto;
                var prestamo = esBono ? item.BonoPrestamo : item.BasePrestamo;
                var totalDeducciones = esBono ? item.BonoTotalDeduccionesPlanilla : item.BaseTotalDeduccionesPlanilla;
                var neto = esBono ? item.BonoNetoPagar : item.BaseNetoPagar;

                sheet.Cells[row, 1].Value = item.NombreEmpleado;
                sheet.Cells[row, 2].Value = item.CodigoEmpleado;
                sheet.Cells[row, 3].Value = item.CodigoInss;
                sheet.Cells[row, 4].Value = item.Cargo;
                sheet.Cells[row, 5].Value = item.Sucursal;
                sheet.Cells[row, 6].Value = "Quincenal";
                sheet.Cells[row, 7].Value = salarioMensual;
                sheet.Cells[row, 8].Value = "Cordoba (C$)";
                sheet.Cells[row, 9].Value = valorPagar;
                sheet.Cells[row, 10].Value = valorPagar;
                sheet.Cells[row, 11].Value = totalIngresos;
                sheet.Cells[row, 12].Value = inss;
                sheet.Cells[row, 13].Value = otras;
                sheet.Cells[row, 14].Value = adelanto;
                sheet.Cells[row, 15].Value = prestamo;
                sheet.Cells[row, 16].Value = totalDeducciones;
                sheet.Cells[row, 17].Value = neto;
                sheet.Cells[row, 18].Value = string.Empty;
                row++;
            }

            var lastDataRow = row - 1;
            var table = sheet.Tables.Add(sheet.Cells[5, 1, lastDataRow, totalColumns], CrearNombreTabla(package, nombreHoja, esBono));
            table.TableStyle = TableStyles.Medium2;
            table.ShowTotal = true;
            table.ShowFilter = true;
            ConfigurarTotalesTablaPlanilla(table);

            var totalRow = lastDataRow + 1;
            sheet.Cells[totalRow, 1].Value = "Totales";

            var footerRow = totalRow + 5;
            sheet.Cells[footerRow, 3].Value = "Elaborado Por";
            sheet.Cells[footerRow, 8].Value = "Revisado Por";
            sheet.Cells[footerRow, 13].Value = "Gerente de Sucursal";
            sheet.Cells[footerRow, 3, footerRow, 6].Style.Border.Top.Style = ExcelBorderStyle.Thin;
            sheet.Cells[footerRow, 8, footerRow, 11].Style.Border.Top.Style = ExcelBorderStyle.Thin;
            sheet.Cells[footerRow, 13, footerRow, 16].Style.Border.Top.Style = ExcelBorderStyle.Thin;
            AgregarFirma(sheet, footerRow, 4, ObtenerFirma("firma3-Karlita.png"), "FirmaKarlita");
            AgregarFirma(sheet, footerRow, 9, ObtenerFirma("firma2-Valeska.png"), "FirmaValeska");

            AplicarFormatoHojaPlanilla(sheet, totalRow, footerRow, totalColumns);

            return true;
        }

        private static byte[]? ObtenerFirma(string nombreArchivo)
        {
            var ruta = Path.Combine(Directory.GetCurrentDirectory(), "Templates", "Firmas", nombreArchivo);
            return System.IO.File.Exists(ruta) ? System.IO.File.ReadAllBytes(ruta) : null;
        }

        private static void AgregarFirma(ExcelWorksheet sheet, int filaFirma, int columnaFirma, byte[]? bytes, string nombre)
        {
            if (bytes == null || bytes.Length == 0)
                return;

            using var stream = new MemoryStream(bytes);
            var picture = sheet.Drawings.AddPicture(nombre, stream);
            picture.SetPosition(Math.Max(0, filaFirma - 4), 0, Math.Max(0, columnaFirma - 1), 2);
            picture.SetSize(165, 70);
        }

        private static bool CrearHojaPlanillaComisionSucursal(
            ExcelPackage package,
            NominaViewModels.GestionNominaViewModel modelo,
            string sucursal,
            List<NominaViewModels.DetalleEmpleadoNominaViewModel> filasSucursal)
        {
            var filas = filasSucursal
                .Where(x => x.IngresosBono > 0 || x.DeduccionesBono > 0 || x.NetoBono != 0)
                .OrderBy(x => x.NombreCompleto)
                .ToList();

            if (!filas.Any())
                return false;

            var nombreHoja = CrearNombreHoja(package, $"Comision - {sucursal}");
            var sheet = package.Workbook.Worksheets.Add(nombreHoja);
            const int totalColumns = 7;

            sheet.Cells[1, 1, 1, totalColumns].Merge = true;
            sheet.Cells[1, 1].Value = sucursal.ToUpperInvariant();
            sheet.Cells[2, 1, 2, totalColumns].Merge = true;
            sheet.Cells[2, 1].Value = $"PLANILLA DE VIATICO DEL {modelo.RangoFechas}".ToUpperInvariant();
            sheet.Cells[3, 1, 3, totalColumns].Merge = true;
            sheet.Cells[3, 1].Value = "NOMINA DE COMISION";

            sheet.Cells[1, 1, 3, totalColumns].Style.Font.Bold = true;
            sheet.Cells[1, 1, 3, totalColumns].Style.Font.Color.SetColor(DrawingColor.Black);
            sheet.Cells[1, 1, 3, totalColumns].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            sheet.Cells[1, 1, 3, totalColumns].Style.Fill.PatternType = ExcelFillStyle.Solid;
            sheet.Cells[1, 1, 3, totalColumns].Style.Fill.BackgroundColor.SetColor(DrawingColor.FromArgb(252, 228, 214));

            var headers = new[]
            {
                "Nombre del Trabajador",
                "Codigo de Trabajo",
                "Codigo INSS",
                "Monto Viatico",
                "Deducciones Viatico",
                "Neto a Recibir (C$)",
                "Firma"
            };

            for (var i = 0; i < headers.Length; i++)
                sheet.Cells[5, i + 1].Value = headers[i];

            var row = 6;
            foreach (var item in filas)
            {
                sheet.Cells[row, 1].Value = item.NombreCompleto;
                sheet.Cells[row, 2].Value = item.CodigoEmpleado;
                sheet.Cells[row, 3].Value = item.CodigoInss;
                sheet.Cells[row, 4].Value = item.IngresosBono;
                sheet.Cells[row, 5].Value = item.DeduccionesBono;
                sheet.Cells[row, 6].Value = item.NetoBono;
                sheet.Cells[row, 7].Value = string.Empty;
                row++;
            }

            var lastDataRow = row - 1;
            var table = sheet.Tables.Add(sheet.Cells[5, 1, lastDataRow, totalColumns], CrearNombreTablaComision(package, nombreHoja));
            table.TableStyle = TableStyles.Medium2;
            table.ShowTotal = true;
            table.ShowFilter = true;
            ConfigurarTotalesTablaPlanillaComision(table);

            var totalRow = lastDataRow + 1;
            sheet.Cells[totalRow, 1].Value = "Totales";

            var footerRow = totalRow + 5;
            sheet.Cells[footerRow, 2].Value = "Elaborado Por";
            sheet.Cells[footerRow, 5].Value = "Revisado Por";
            sheet.Cells[footerRow, 2, footerRow, 3].Style.Border.Top.Style = ExcelBorderStyle.Thin;
            sheet.Cells[footerRow, 5, footerRow, 6].Style.Border.Top.Style = ExcelBorderStyle.Thin;
            AgregarFirma(sheet, footerRow, 2, ObtenerFirma("firma3-Karlita.png"), $"FirmaKarlita_{nombreHoja}");
            AgregarFirma(sheet, footerRow, 5, ObtenerFirma("firma2-Valeska.png"), $"FirmaValeska_{nombreHoja}");

            AplicarFormatoHojaPlanillaComision(sheet, totalRow, footerRow, totalColumns);

            return true;
        }

        private static void ConfigurarTotalesTablaPlanilla(ExcelTable table)
        {
            if (table.Columns.Count == 0)
                return;

            table.Columns[0].TotalsRowLabel = "Totales";

            var columnasSumables = new[]
            {
                "Salario Mensual",
                "Valor a Pagar",
                "Salario Quincenal",
                "Total Ingresos (C$)",
                "INSS Laboral",
                "Otras Deducciones",
                "Adelanto Salarial",
                "Prestamos",
                "Suman Deducciones C$",
                "Salario Neto a Recibir (C$)"
            };

            foreach (var nombreColumna in columnasSumables)
            {
                var columna = table.Columns.FirstOrDefault(x => x.Name == nombreColumna);
                if (columna != null)
                    columna.TotalsRowFunction = RowFunctions.Sum;
            }
        }

        private static void AplicarFormatoHojaPlanilla(ExcelWorksheet sheet, int totalRow, int footerRow, int totalColumns)
        {
            sheet.Cells[5, 1, 5, totalColumns].Style.Font.Bold = true;
            sheet.Cells[5, 1, 5, totalColumns].Style.Font.Color.SetColor(DrawingColor.Black);
            sheet.Cells[5, 1, 5, totalColumns].Style.WrapText = true;
            sheet.Cells[5, 1, 5, totalColumns].Style.Fill.PatternType = ExcelFillStyle.Solid;
            sheet.Cells[5, 1, 5, totalColumns].Style.Fill.BackgroundColor.SetColor(DrawingColor.FromArgb(221, 235, 247));

            sheet.Cells[6, 1, totalRow, totalColumns].Style.Fill.PatternType = ExcelFillStyle.Solid;
            sheet.Cells[6, 1, totalRow, 16].Style.Fill.BackgroundColor.SetColor(DrawingColor.FromArgb(253, 233, 217));
            sheet.Cells[6, 17, totalRow, 17].Style.Fill.BackgroundColor.SetColor(DrawingColor.FromArgb(226, 239, 218));
            sheet.Cells[6, 17, totalRow, 17].Style.Font.Color.SetColor(DrawingColor.FromArgb(0, 97, 0));
            sheet.Cells[6, 18, totalRow, 18].Style.Fill.BackgroundColor.SetColor(DrawingColor.FromArgb(242, 242, 242));

            sheet.Cells[5, 1, totalRow, totalColumns].Style.Border.BorderAround(ExcelBorderStyle.Thin);
            sheet.Cells[5, 1, totalRow, totalColumns].Style.Border.Top.Style = ExcelBorderStyle.Thin;
            sheet.Cells[5, 1, totalRow, totalColumns].Style.Border.Left.Style = ExcelBorderStyle.Thin;
            sheet.Cells[5, 1, totalRow, totalColumns].Style.Border.Right.Style = ExcelBorderStyle.Thin;
            sheet.Cells[5, 1, totalRow, totalColumns].Style.Border.Bottom.Style = ExcelBorderStyle.Thin;

            sheet.Cells[6, 7, totalRow, 7].Style.Numberformat.Format = "#,##0.00";
            sheet.Cells[6, 9, totalRow, 17].Style.Numberformat.Format = "#,##0.00";
            sheet.Cells[totalRow, 1, totalRow, totalColumns].Style.Font.Bold = true;
            sheet.Cells[totalRow, 1, totalRow, totalColumns].Style.Fill.BackgroundColor.SetColor(DrawingColor.FromArgb(221, 235, 247));
            sheet.Cells[totalRow, 17].Style.Font.Color.SetColor(DrawingColor.Black);

            sheet.Column(1).Width = 30;
            sheet.Column(2).Width = 13;
            sheet.Column(3).Width = 13;
            sheet.Column(4).Width = 22;
            sheet.Column(5).Width = 14;
            sheet.Column(6).Width = 16;
            sheet.Column(7).Width = 15;
            sheet.Column(8).Width = 13;
            sheet.Column(9).Width = 14;
            sheet.Column(10).Width = 16;
            sheet.Column(11).Width = 17;
            sheet.Column(12).Width = 13;
            sheet.Column(13).Width = 17;
            sheet.Column(14).Width = 16;
            sheet.Column(15).Width = 12;
            sheet.Column(16).Width = 18;
            sheet.Column(17).Width = 20;
            sheet.Column(18).Width = 10;
            sheet.Row(5).Height = 31;
            sheet.Cells[1, 1, footerRow, totalColumns].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
            sheet.Cells[1, 1, footerRow, totalColumns].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            sheet.Cells[6, 1, totalRow, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Left;
        }

        private static void ConfigurarTotalesTablaPlanillaComision(ExcelTable table)
        {
            if (table.Columns.Count == 0)
                return;

            table.Columns[0].TotalsRowLabel = "Totales";

            var columnasSumables = new[]
            {
                "Monto Viatico",
                "Deducciones Viatico",
                "Neto a Recibir (C$)"
            };

            foreach (var nombreColumna in columnasSumables)
            {
                var columna = table.Columns.FirstOrDefault(x => x.Name == nombreColumna);
                if (columna != null)
                    columna.TotalsRowFunction = RowFunctions.Sum;
            }
        }

        private static void AplicarFormatoHojaPlanillaComision(ExcelWorksheet sheet, int totalRow, int footerRow, int totalColumns)
        {
            sheet.Cells[5, 1, 5, totalColumns].Style.Font.Bold = true;
            sheet.Cells[5, 1, 5, totalColumns].Style.Font.Color.SetColor(DrawingColor.Black);
            sheet.Cells[5, 1, 5, totalColumns].Style.WrapText = true;
            sheet.Cells[5, 1, 5, totalColumns].Style.Fill.PatternType = ExcelFillStyle.Solid;
            sheet.Cells[5, 1, 5, totalColumns].Style.Fill.BackgroundColor.SetColor(DrawingColor.FromArgb(221, 235, 247));

            sheet.Cells[6, 1, totalRow, totalColumns].Style.Fill.PatternType = ExcelFillStyle.Solid;
            sheet.Cells[6, 1, totalRow, 5].Style.Fill.BackgroundColor.SetColor(DrawingColor.FromArgb(253, 233, 217));
            sheet.Cells[6, 6, totalRow, 6].Style.Fill.BackgroundColor.SetColor(DrawingColor.FromArgb(226, 239, 218));
            sheet.Cells[6, 6, totalRow, 6].Style.Font.Color.SetColor(DrawingColor.FromArgb(0, 97, 0));
            sheet.Cells[6, 7, totalRow, 7].Style.Fill.BackgroundColor.SetColor(DrawingColor.FromArgb(242, 242, 242));

            sheet.Cells[5, 1, totalRow, totalColumns].Style.Border.BorderAround(ExcelBorderStyle.Thin);
            sheet.Cells[5, 1, totalRow, totalColumns].Style.Border.Top.Style = ExcelBorderStyle.Thin;
            sheet.Cells[5, 1, totalRow, totalColumns].Style.Border.Left.Style = ExcelBorderStyle.Thin;
            sheet.Cells[5, 1, totalRow, totalColumns].Style.Border.Right.Style = ExcelBorderStyle.Thin;
            sheet.Cells[5, 1, totalRow, totalColumns].Style.Border.Bottom.Style = ExcelBorderStyle.Thin;

            sheet.Cells[6, 4, totalRow, 6].Style.Numberformat.Format = "#,##0.00";
            sheet.Cells[totalRow, 1, totalRow, totalColumns].Style.Font.Bold = true;
            sheet.Cells[totalRow, 1, totalRow, totalColumns].Style.Fill.BackgroundColor.SetColor(DrawingColor.FromArgb(221, 235, 247));
            sheet.Cells[totalRow, 6].Style.Font.Color.SetColor(DrawingColor.Black);

            sheet.Column(1).Width = 30;
            sheet.Column(2).Width = 16;
            sheet.Column(3).Width = 14;
            sheet.Column(4).Width = 15;
            sheet.Column(5).Width = 16;
            sheet.Column(6).Width = 18;
            sheet.Column(7).Width = 10;
            sheet.Row(5).Height = 31;
            sheet.Cells[1, 1, footerRow, totalColumns].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
            sheet.Cells[1, 1, footerRow, totalColumns].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            sheet.Cells[6, 1, totalRow, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Left;
        }

        private static string CrearNombreHoja(ExcelPackage package, string nombreBase)
        {
            var nombre = SanitizarNombreHoja(nombreBase);
            var candidato = nombre;
            var contador = 2;

            while (package.Workbook.Worksheets.Any(x => x.Name.Equals(candidato, StringComparison.OrdinalIgnoreCase)))
            {
                var sufijo = $" {contador}";
                var longitudBase = Math.Min(nombre.Length, 31 - sufijo.Length);
                candidato = nombre[..longitudBase] + sufijo;
                contador++;
            }

            return candidato;
        }

        private static string SanitizarNombreHoja(string nombre)
        {
            var invalidos = new[] { '[', ']', '*', '?', '/', '\\', ':' };
            var limpio = string.Join(" ", (nombre ?? "Hoja")
                .Split(invalidos, StringSplitOptions.RemoveEmptyEntries))
                .Trim();

            if (string.IsNullOrWhiteSpace(limpio))
                limpio = "Hoja";

            return limpio.Length > 31 ? limpio[..31] : limpio;
        }

        private static string CrearNombreTabla(ExcelPackage package, string nombreHoja, bool esBono)
        {
            var prefijo = esBono ? "TablaViatico" : "TablaBase";
            var nombre = new string($"{prefijo}_{nombreHoja}"
                .Select(ch => char.IsLetterOrDigit(ch) ? ch : '_')
                .ToArray());

            if (char.IsDigit(nombre[0]))
                nombre = "T_" + nombre;

            nombre = nombre.Length > 60 ? nombre[..60] : nombre;
            var candidato = nombre;
            var contador = 2;

            while (package.Workbook.Worksheets
                .SelectMany(x => x.Tables)
                .Any(x => x.Name.Equals(candidato, StringComparison.OrdinalIgnoreCase)))
            {
                candidato = $"{nombre}_{contador}";
                contador++;
            }

            return candidato;
        }

        private static string CrearNombreTablaComision(ExcelPackage package, string nombreHoja)
        {
            var nombre = new string($"TablaComision_{nombreHoja}"
                .Select(ch => char.IsLetterOrDigit(ch) ? ch : '_')
                .ToArray());

            if (char.IsDigit(nombre[0]))
                nombre = "T_" + nombre;

            nombre = nombre.Length > 60 ? nombre[..60] : nombre;
            var candidato = nombre;
            var contador = 2;

            while (package.Workbook.Worksheets
                .SelectMany(x => x.Tables)
                .Any(x => x.Name.Equals(candidato, StringComparison.OrdinalIgnoreCase)))
            {
                candidato = $"{nombre}_{contador}";
                contador++;
            }

            return candidato;
        }

        private static void CrearHojaSinDatos(ExcelPackage package, string nombreHoja, string mensaje)
        {
            var sheet = package.Workbook.Worksheets.Add(CrearNombreHoja(package, nombreHoja));
            sheet.Cells["A1"].Value = mensaje;
            sheet.Cells["A1"].Style.Font.Bold = true;
            sheet.Cells["A1"].Style.Font.Size = 14;
            sheet.Cells["A1"].AutoFitColumns();
        }

        private IActionResult DescargarExcelReporteCompleto(NominaViewModels.ReporteNominaCompletaViewModel modelo)
        {
            using var package = new ExcelPackage();
            var resumen = package.Workbook.Worksheets.Add("Resumen");

            resumen.Cells["A1"].Value = "REPORTE COMPLETO DE NOMINA";
            resumen.Cells["A2"].Value = modelo.NombrePeriodo;
            resumen.Cells["A3"].Value = modelo.RangoFechas;
            resumen.Cells["A4"].Value = $"Sucursal: {modelo.SucursalNombre}";

            var headers = new[]
            {
                "Codigo", "Empleado", "Cargo", "Sucursal", "Salario Base", "Viatico",
                "Total Ingresos", "Total Deducciones", "Neto Pagar",
                "Base INSS", "INSS Laboral", "INSS Patronal", "IR"
            };

            for (var i = 0; i < headers.Length; i++)
            {
                resumen.Cells[5, i + 1].Value = headers[i];
            }

            var row = 6;
            foreach (var item in modelo.Empleados)
            {
                resumen.Cells[row, 1].Value = item.CodigoEmpleado;
                resumen.Cells[row, 2].Value = item.NombreEmpleado;
                resumen.Cells[row, 3].Value = item.Cargo;
                resumen.Cells[row, 4].Value = item.Sucursal;
                resumen.Cells[row, 5].Value = item.SalarioBase;
                resumen.Cells[row, 6].Value = item.BonoFijo;
                resumen.Cells[row, 7].Value = item.TotalIngresos;
                resumen.Cells[row, 8].Value = item.TotalDeducciones;
                resumen.Cells[row, 9].Value = item.NetoPagar;
                resumen.Cells[row, 10].Value = item.BaseInss;
                resumen.Cells[row, 11].Value = item.InssLaboral;
                resumen.Cells[row, 12].Value = item.InssPatronal;
                resumen.Cells[row, 13].Value = item.Ir;
                row++;
            }

            AplicarEstiloReporte(resumen, 5, row - 1, 13);
            resumen.Cells[row, 4].Value = "Totales";
            resumen.Cells[row, 7].Value = modelo.TotalIngresos;
            resumen.Cells[row, 8].Value = modelo.TotalDeducciones;
            resumen.Cells[row, 9].Value = modelo.TotalNeto;
            AplicarFilaTotales(resumen, row, 13);

            foreach (var item in modelo.Empleados)
            {
                var sheetName = $"{item.CodigoEmpleado}_{item.NombreEmpleado}";
                sheetName = sheetName.Length > 31 ? sheetName[..31] : sheetName;
                var sheet = package.Workbook.Worksheets.Add(sheetName);

                sheet.Cells["A1"].Value = item.NombreEmpleado;
                sheet.Cells["A2"].Value = item.CodigoEmpleado;
                sheet.Cells["A3"].Value = item.Cargo;
                sheet.Cells["A4"].Value = modelo.NombrePeriodo;
                sheet.Cells["A6"].Value = "Ingresos";
                sheet.Cells["C6"].Value = "Deducciones";
                sheet.Cells["E6"].Value = "Aportes Patronales";

                var max = Math.Max(item.Ingresos.Count, Math.Max(item.Deducciones.Count, item.AportesPatronales.Count));
                var startRow = 7;

                for (var i = 0; i < max; i++)
                {
                    if (i < item.Ingresos.Count)
                    {
                        sheet.Cells[startRow + i, 1].Value = item.Ingresos[i].Nombre;
                        sheet.Cells[startRow + i, 2].Value = item.Ingresos[i].Monto;
                    }

                    if (i < item.Deducciones.Count)
                    {
                        sheet.Cells[startRow + i, 3].Value = item.Deducciones[i].Nombre;
                        sheet.Cells[startRow + i, 4].Value = item.Deducciones[i].Monto;
                    }

                    if (i < item.AportesPatronales.Count)
                    {
                        sheet.Cells[startRow + i, 5].Value = item.AportesPatronales[i].Nombre;
                        sheet.Cells[startRow + i, 6].Value = item.AportesPatronales[i].Monto;
                    }
                }

                var totalRow = startRow + max + 1;
                sheet.Cells[totalRow, 1].Value = "Total Ingresos";
                sheet.Cells[totalRow, 2].Value = item.TotalIngresos;
                sheet.Cells[totalRow, 3].Value = "Total Deducciones";
                sheet.Cells[totalRow, 4].Value = item.TotalDeducciones;
                sheet.Cells[totalRow, 5].Value = "Neto";
                sheet.Cells[totalRow, 6].Value = item.NetoPagar;

                sheet.Cells[1, 1, totalRow, 6].AutoFitColumns();
                sheet.Cells[7, 2, totalRow, 6].Style.Numberformat.Format = "#,##0.00";
                sheet.Cells[6, 1, 6, 6].Style.Font.Bold = true;
                sheet.Cells[6, 1, 6, 6].Style.Fill.PatternType = ExcelFillStyle.Solid;
                sheet.Cells[6, 1, 6, 6].Style.Fill.BackgroundColor.SetColor(DrawingColor.LightGray);
                sheet.Cells[totalRow, 1, totalRow, 6].Style.Font.Bold = true;
            }

            var sufijoSucursal = modelo.SucursalId.HasValue ? $"_Sucursal_{modelo.SucursalId}" : string.Empty;
            return ArchivoExcel(package, $"Reporte_Completo_Nomina_{modelo.PeriodoId}{sufijoSucursal}.xlsx");
        }

        private static void AplicarEstiloReporte(ExcelWorksheet sheet, int headerRow, int dataLastRow, int totalColumns)
        {
            sheet.Cells[1, 1, 3, totalColumns].Style.Font.Bold = true;
            sheet.Cells[headerRow, 1, headerRow, totalColumns].Style.Font.Bold = true;
            sheet.Cells[headerRow, 1, headerRow, totalColumns].Style.Fill.PatternType = ExcelFillStyle.Solid;
            sheet.Cells[headerRow, 1, headerRow, totalColumns].Style.Fill.BackgroundColor.SetColor(DrawingColor.FromArgb(222, 235, 247));

            if (dataLastRow >= headerRow + 1)
            {
                sheet.Cells[headerRow + 1, 4, dataLastRow, totalColumns].Style.Numberformat.Format = "#,##0.00";
            }

            sheet.Cells[1, 1, Math.Max(dataLastRow, headerRow), totalColumns].AutoFitColumns();
        }

        private static void AplicarFilaTotales(ExcelWorksheet sheet, int row, int totalColumns)
        {
            sheet.Cells[row, 1, row, totalColumns].Style.Font.Bold = true;
            sheet.Cells[row, 1, row, totalColumns].Style.Fill.PatternType = ExcelFillStyle.Solid;
            sheet.Cells[row, 1, row, totalColumns].Style.Fill.BackgroundColor.SetColor(DrawingColor.FromArgb(242, 242, 242));
            sheet.Cells[row, 4, row, totalColumns].Style.Numberformat.Format = "#,##0.00";
        }

        private IActionResult ArchivoExcel(ExcelPackage package, string fileName)
        {
            ExcelProtectionHelper.ProtegerLibroSoloLectura(package);

            var bytes = package.GetAsByteArray();
            return File(
                bytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                fileName);
        }

        private sealed class ComisionFuenteNominaRow
        {
            public int ClientesTotales { get; set; }
            public int ClientesVencidos { get; set; }
            public int ClientesCorrientes { get; set; }
            public decimal RecuperacionMes { get; set; }
            public decimal PorMora { get; set; }
            public decimal Comision { get; set; }
        }
    }
}
