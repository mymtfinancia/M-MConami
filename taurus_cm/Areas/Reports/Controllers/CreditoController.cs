using DocumentFormat.OpenXml.InkML;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml.Table;
using OfficeOpenXml;
using System.Globalization;
using System.Xml.Serialization;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Areas.Reports.Models;
using taurus_cm.Helpers;
using taurus_cm.Utils;
using taurus_data.Constants;
using taurus_data.Models.Database;
using taurus_reports.Service;
using Telerik.Reporting;
using Telerik.Reporting.Processing;
using Telerik.Reporting.Services.AspNetCore;

namespace taurus_cm.Areas.Reports.Controllers
{
    [SecurityFilter(actionName: "")]
    [Area("Reports")]
    public class CreditoController : BaseController
    {
        private readonly credit_managerContext _context;
        private readonly IConfiguration _configuration;
        public CreditoController(credit_managerContext context, IHttpContextAccessor accessor, IConfiguration configuration) : base(accessor, configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        public IActionResult EstadoDeCuenta(int id)
        {
            return View("Template", new ReportRecord("Credito/EstadoDeCuenta", new
            {
                IdSolicitud = id
            }));
        }

        public IActionResult EstadoDeCuentaInterno(int id)
        {
            return View("Template", new ReportRecord("Credito/EstadoDeCuentaInterno", new
            {
                IdSolicitud = id
            }));
        }

        public IActionResult PlanDePago(int id)
        {
            return View("Template", new ReportRecord("Credito/PlanDePago", new
            {
                IdSolicitud = id
            }));
        }

        public async Task<IActionResult> CobrosDelDia()
        {
            List<ObtenerUsuariosResult> oficial = await _context.Procedures.ObtenerUsuariosAsync(this._userLoggedId);
            ViewBag.oficiales = oficial;
            return View();
        }

        public async Task<IActionResult> DescargaExcel( int idPromotor)
        {
            using var package = new ExcelPackage();
            List<CobrosDelDiaV> data = new List<CobrosDelDiaV>();

                if (idPromotor != 0)
                {
                    data = await _context.CobrosDelDiaV
                        .Where(a => a.IdPromotor == idPromotor )
                        .OrderBy(a => a.IdPromotor)
                        .ToListAsync();
                }
                else
                {
                    data = await _context.CobrosDelDiaV
                        .OrderBy(a => a.Cliente)
                        .ToListAsync();
                }
        

            //Nombre de la hoja excel
            using ExcelWorksheet sheet = package.Workbook.Worksheets.Add("CobrosDelDia");

            //Columna y Fila donde se escribe el Titulo del Reporte.
            sheet.Cells["A1"].Value = "Reporte de Cobros del Dia";

            //sheet.Cells["C1"].Value = (ViewData[this.SecurityKey] as SecurityFilterModel).proyeccionrecuperaciones.CodigoCredito;

            var range = sheet.Cells["A4"].LoadFromCollection(data, true, TableStyles.Light20);
            var table = sheet.Tables.FirstOrDefault();

            int[] numberColumns = new[] {20,21,22,23,24,25,28,29,30,35,36,37};
            int[] dateColumns = new[] { 13,14,27,31,32,33,34};


            //Formato de columnas de tabla.
            if (table is not null)
            {
                table.ShowTotal = true;

                ExcelHelper.SetColumnsFormat(sheet, table, numberColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheet, table, dateColumns, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);

            }

            //Ajustando todas las columnas.
            range.AutoFitColumns();

            return File(new MemoryStream(package.GetAsByteArray()), MimeType.EXCEL, $"Reporte_CobrosDelDia {DateTime.Now}.xlsx");
        }
        public async Task<IActionResult> FiltroReporteCobrosDelDia(int idpromotor)
        {
            List<CobrosDelDiaV> cobrosdia = new List<CobrosDelDiaV>();
            cobrosdia = await _context.CobrosDelDiaV.Where(x => x.IdPromotor == idpromotor)
                .OrderBy(a => a.IdPromotor)
                .ThenBy(a => a.IdPromotor).ToListAsync();

            if (idpromotor != 0)
                cobrosdia = cobrosdia.Where(a => a.IdPromotor == idpromotor).ToList();

            return PartialView("_ReporteCobrosDelDia", cobrosdia);
        }


        public IActionResult Pagos() => View("Template", new ReportRecord("Credito/Pagos", new { }));

        public IActionResult PagosPorPromotor() => View("Template", new ReportRecord("Credito/PagosPorPromotor", new { }));

        //public IActionResult CobrosDelDia() => View("Template", new ReportRecord("Credito/CobrosDelDia", new { }));

        public IActionResult PrimerasCuotas() => View("Template", new ReportRecord("Credito/PrimerasCuotas", new { }));

        public IActionResult ClientesParaReprestamo() => View("Template", new ReportRecord("Credito/ClientesParaReprestamo", new { }));

        public IActionResult NotaCredito(int idNota) => View("Template", new ReportRecord("Credito/RepNotaCredito", new { IdReferencia = idNota }));
    }

}

