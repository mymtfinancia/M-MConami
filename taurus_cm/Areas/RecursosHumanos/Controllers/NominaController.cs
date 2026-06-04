using DocumentFormat.OpenXml.Office2010.Excel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using System.Data;
using System.Data.SqlClient;
using DrawingColor = System.Drawing.Color;
using System.Globalization;
using System.Security.Claims;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Component.RecursosHumanos;
using taurus_cm.Models.RecursosHumanos.ViewModel;
using taurus_cm.Services.RecursosHumanos;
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
        private readonly IColillaWhatsappQueueService _colillaWhatsappQueueService;
        public NominaController(
            credit_managerContext context,
            IConfiguration configuration,
            IHttpContextAccessor httpContextAccessor,
            IColillaWhatsappQueueService colillaWhatsappQueueService) : base(httpContextAccessor,configuration) 
        {
            _context = context;
            _configuration = configuration;
            _httpContextAccessor = httpContextAccessor;
            _nominaComponent = new NominaComponent(context, httpContextAccessor);
            _colillaWhatsappQueueService = colillaWhatsappQueueService;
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

        [HttpPost]
        public async Task<IActionResult> EncolarColillas(int id)
        {
            try
            {
                Guid? userId = null;
                var rawUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (Guid.TryParse(rawUserId, out var parsedUserId))
                {
                    userId = parsedUserId;
                }

                var result = await _colillaWhatsappQueueService.EnqueuePeriodoAsync(id, userId);
                TempData["MensajeExito"] =
                    $"Colas generadas: {result.Creados}. Saltadas: {result.Saltados}. Sin telefono: {result.SinTelefono}.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"No se pudieron encolar las colillas: {ex.Message}";
            }

            return RedirectToAction("CrearNomina", new { id });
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

        public async Task<IActionResult> ReporteInss(int id)
        {
            try
            {
                if (id <= 0) return RedirectToAction("PeriodosNomina");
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

        public async Task<IActionResult> ReporteBaseBono(int id)
        {
            try
            {
                if (id <= 0) return RedirectToAction("PeriodosNomina");
                var modelo = await _nominaComponent.ObtenerReporteBaseBonoAsync(id);
                ViewBag.Title = "Reporte nómina base y bono";
                return View(modelo);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "No se pudo cargar el reporte base/bono: " + ex.Message;
                return RedirectToAction("CrearNomina", new { id });
            }
        }

        public async Task<IActionResult> ReporteCompleto(int id)
        {
            try
            {
                if (id <= 0) return RedirectToAction("PeriodosNomina");
                var modelo = await _nominaComponent.ObtenerReporteCompletoAsync(id);
                ViewBag.Title = "Reporte completo de nómina";
                return View(modelo);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "No se pudo cargar el reporte completo: " + ex.Message;
                return RedirectToAction("CrearNomina", new { id });
            }
        }

        public async Task<IActionResult> ExcelReporteInss(int id)
        {
            try
            {
                if (id <= 0) return RedirectToAction("PeriodosNomina");
                var modelo = await _nominaComponent.ObtenerReporteInssAsync(id);
                return DescargarExcelReporteInss(modelo);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "No se pudo exportar el reporte INSS: " + ex.Message;
                return RedirectToAction("CrearNomina", new { id });
            }
        }

        public async Task<IActionResult> ExcelReporteBaseBono(int id)
        {
            try
            {
                if (id <= 0) return RedirectToAction("PeriodosNomina");
                var modelo = await _nominaComponent.ObtenerReporteBaseBonoAsync(id);
                return DescargarExcelReporteBaseBono(modelo);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "No se pudo exportar el reporte base/bono: " + ex.Message;
                return RedirectToAction("CrearNomina", new { id });
            }
        }

        public async Task<IActionResult> ExcelReporteCompleto(int id)
        {
            try
            {
                if (id <= 0) return RedirectToAction("PeriodosNomina");
                var modelo = await _nominaComponent.ObtenerReporteCompletoAsync(id);
                return DescargarExcelReporteCompleto(modelo);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "No se pudo exportar el reporte completo: " + ex.Message;
                return RedirectToAction("CrearNomina", new { id });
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

        private IActionResult DescargarExcelReporteInss(NominaViewModels.ReporteInssNominaViewModel modelo)
        {
            using var package = new ExcelPackage();
            var sheet = package.Workbook.Worksheets.Add("INSS");

            sheet.Cells["A1"].Value = "REPORTE INSS";
            sheet.Cells["A2"].Value = modelo.NombrePeriodo;
            sheet.Cells["A3"].Value = modelo.RangoFechas;

            var headers = new[]
            {
                "Codigo", "Empleado", "Cargo", "Salario Base", "Ingresos Base",
                "Deducciones Base", "Base INSS", "INSS Laboral", "INSS Patronal", "INATEC"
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
                sheet.Cells[row, 5].Value = item.IngresosBase;
                sheet.Cells[row, 6].Value = item.DeduccionesBase;
                sheet.Cells[row, 7].Value = item.BaseInss;
                sheet.Cells[row, 8].Value = item.InssLaboral;
                sheet.Cells[row, 9].Value = item.InssPatronal;
                sheet.Cells[row, 10].Value = item.Inatec;
                row++;
            }

            AplicarEstiloReporte(sheet, 5, row - 1, 10);
            sheet.Cells[row, 3].Value = "Totales";
            sheet.Cells[row, 4].Value = modelo.TotalSalarioBase;
            sheet.Cells[row, 5].Value = modelo.TotalIngresosBase;
            sheet.Cells[row, 6].Value = modelo.TotalDeduccionesBase;
            sheet.Cells[row, 7].Value = modelo.TotalBaseInss;
            sheet.Cells[row, 8].Value = modelo.TotalInssLaboral;
            sheet.Cells[row, 9].Value = modelo.TotalInssPatronal;
            sheet.Cells[row, 10].Value = modelo.TotalInatec;
            AplicarFilaTotales(sheet, row, 10);

            return ArchivoExcel(package, $"Reporte_INSS_Nomina_{modelo.PeriodoId}.xlsx");
        }

        private IActionResult DescargarExcelReporteBaseBono(NominaViewModels.ReporteNominaBaseBonoViewModel modelo)
        {
            using var package = new ExcelPackage();
            var sheet = package.Workbook.Worksheets.Add("BaseBono");

            sheet.Cells["A1"].Value = "REPORTE NOMINA BASE Y BONO";
            sheet.Cells["A2"].Value = modelo.NombrePeriodo;
            sheet.Cells["A3"].Value = modelo.RangoFechas;

            var headers = new[]
            {
                "Codigo", "Empleado", "Cargo", "Ingresos Base", "Ingresos Bono",
                "Deducciones Base", "Deducciones Bono", "Neto Base", "Neto Bono", "Neto Total"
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
                sheet.Cells[row, 4].Value = item.IngresosBase;
                sheet.Cells[row, 5].Value = item.IngresosBono;
                sheet.Cells[row, 6].Value = item.DeduccionesBase;
                sheet.Cells[row, 7].Value = item.DeduccionesBono;
                sheet.Cells[row, 8].Value = item.NetoBase;
                sheet.Cells[row, 9].Value = item.NetoBono;
                sheet.Cells[row, 10].Value = item.NetoTotal;
                row++;
            }

            AplicarEstiloReporte(sheet, 5, row - 1, 10);
            sheet.Cells[row, 3].Value = "Totales";
            sheet.Cells[row, 4].Value = modelo.TotalIngresosBase;
            sheet.Cells[row, 5].Value = modelo.TotalIngresosBono;
            sheet.Cells[row, 6].Value = modelo.TotalDeduccionesBase;
            sheet.Cells[row, 7].Value = modelo.TotalDeduccionesBono;
            sheet.Cells[row, 8].Value = modelo.TotalNetoBase;
            sheet.Cells[row, 9].Value = modelo.TotalNetoBono;
            sheet.Cells[row, 10].Value = modelo.TotalNeto;
            AplicarFilaTotales(sheet, row, 10);

            return ArchivoExcel(package, $"Reporte_Base_Bono_Nomina_{modelo.PeriodoId}.xlsx");
        }

        private IActionResult DescargarExcelReporteCompleto(NominaViewModels.ReporteNominaCompletaViewModel modelo)
        {
            using var package = new ExcelPackage();
            var resumen = package.Workbook.Worksheets.Add("Resumen");

            resumen.Cells["A1"].Value = "REPORTE COMPLETO DE NOMINA";
            resumen.Cells["A2"].Value = modelo.NombrePeriodo;
            resumen.Cells["A3"].Value = modelo.RangoFechas;

            var headers = new[]
            {
                "Codigo", "Empleado", "Cargo", "Salario Base", "Bono Fijo",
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
                resumen.Cells[row, 4].Value = item.SalarioBase;
                resumen.Cells[row, 5].Value = item.BonoFijo;
                resumen.Cells[row, 6].Value = item.TotalIngresos;
                resumen.Cells[row, 7].Value = item.TotalDeducciones;
                resumen.Cells[row, 8].Value = item.NetoPagar;
                resumen.Cells[row, 9].Value = item.BaseInss;
                resumen.Cells[row, 10].Value = item.InssLaboral;
                resumen.Cells[row, 11].Value = item.InssPatronal;
                resumen.Cells[row, 12].Value = item.Ir;
                row++;
            }

            AplicarEstiloReporte(resumen, 5, row - 1, 12);
            resumen.Cells[row, 3].Value = "Totales";
            resumen.Cells[row, 6].Value = modelo.TotalIngresos;
            resumen.Cells[row, 7].Value = modelo.TotalDeducciones;
            resumen.Cells[row, 8].Value = modelo.TotalNeto;
            AplicarFilaTotales(resumen, row, 12);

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

            return ArchivoExcel(package, $"Reporte_Completo_Nomina_{modelo.PeriodoId}.xlsx");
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
            var bytes = package.GetAsByteArray();
            return File(
                bytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                fileName);
        }
    }
}
