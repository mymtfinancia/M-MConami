using Microsoft.AspNetCore.Mvc;
using OfficeOpenXml;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Utils;
using taurus_data.Models.Database;
using OfficeOpenXml.Table;
using taurus_cm.Helpers;
using taurus_data.Constants;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using taurus_data.Repositories.Reports;
using DocumentFormat.OpenXml.EMMA;
using taurus_cm.Models;
using taurus_cm.Areas.Reports;

namespace taurus_cm.Areas.Reports.Controllers
{
    [SecurityFilter(actionName: "")]
    [Area("Reports")]
    public class RecuperacionesController : BaseController
    {
        private readonly credit_managerContext _context;
        private readonly IConfiguration _configuration;

        public RecuperacionesController(credit_managerContext context, IHttpContextAccessor accessor, IConfiguration configuration) : base(accessor, configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        public async Task<IActionResult> ProyecciondeRecuperaciones()
        {
            //List<CarteraRecuperacionV> rec = await _context.CarteraRecuperacionV.OrderBy(a => a.NombreCompleto).ToListAsync();
            List<ObtenerUsuariosResult> oficial = await _context.Procedures.ObtenerUsuariosAsync(this._userLoggedId);
            ViewBag.oficiales = oficial;
            //ViewBag.recuperacion = rec;
            return View();
        }
        public async Task<IActionResult> DescargaExcel(DateTime? fecInicio, DateTime? fecFinal, int idPromotor)
        {
            using var package = new ExcelPackage();
            List<CarteraRecuperacionV> data = new List<CarteraRecuperacionV>();

            if (fecInicio.HasValue && fecFinal.HasValue)
            {
                if (idPromotor > 0)
                {
                    data = await _context.CarteraRecuperacionV
                        .Where(a => a.IdPromotor == idPromotor && a.FechaPago >= fecInicio.Value.Date && a.FechaPago <= fecFinal.Value.Date)
                        .OrderBy(a => a.FechaPago)
                        .ToListAsync();
                }
                else
                {
                    data = await _context.CarteraRecuperacionV
                        .Where(a => a.FechaPago >= fecInicio.Value.Date && a.FechaPago <= fecFinal.Value.Date)
                        .OrderBy(a => a.FechaPago)
                        .ToListAsync();
                }
            }

            //Nombre de la hoja excel
            using ExcelWorksheet sheet = package.Workbook.Worksheets.Add("RecuperaciondeCreditos");

            //Columna y Fila donde se escribe el Titulo del Reporte.
            sheet.Cells["A2"].Value = "Proyección de Recuperaciones de créditos";

            //sheet.Cells["C1"].Value = (ViewData[this.SecurityKey] as SecurityFilterModel).proyeccionrecuperaciones.CodigoCredito;

            var range = sheet.Cells["A4"].LoadFromCollection(data, true, TableStyles.Light20);
            var table = sheet.Tables.FirstOrDefault();

            int[] numberColumns = new[] { 8, 9, 10, 15, 18, 19, 20, 23 };
            int[] dateColumns = new[] { 14, 21 };

            //Formato de columnas de tabla.
            if (table is not null)
            {
                table.ShowTotal = true;

                ExcelHelper.SetColumnsFormat(sheet, table, numberColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheet, table, dateColumns, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
            }

            //Ajustando todas las columnas.
            range.AutoFitColumns();

            return File(new MemoryStream(package.GetAsByteArray()), MimeType.EXCEL, $"Reporte_Recuperaciones {DateTime.Now}.xlsx");
        }

        // Filtro de Proyeccion de Recuperacion de Cartera de un rango de fecha
        public async Task<IActionResult> CarteraProyeccionFiltro(DateTime fecInicio, DateTime fecFinal, int OficialCredito)
        {
            List<CarteraRecuperacionV> recuperacioncart = new List<CarteraRecuperacionV>();
            recuperacioncart = await _context.CarteraRecuperacionV.Where(x => x.FechaPago.Date >= fecInicio.Date && x.FechaPago.Date <= fecFinal.Date)
                .OrderByDescending(a => a.FechaPago)
                .ThenByDescending(a => a.CodigoCredito).ToListAsync();

            if (OficialCredito > 0)
                recuperacioncart = recuperacioncart.Where(a => a.IdPromotor == OficialCredito).ToList();

            return PartialView("_ReporteProyeccionRecuperacionCartera", recuperacioncart);
        }
    }
}
