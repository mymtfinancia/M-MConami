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
using Azure.Core;
using taurus_data.Extensions;
using DocumentFormat.OpenXml.Office2016.Excel;
using taurus_data.Interfaces;

namespace taurus_cm.Areas.Reports.Controllers
{
    [SecurityFilter(actionName: "")]
    [Area("Reports")]
    public class CreditoController : BaseController
    {
        private readonly credit_managerContext _context;
        private readonly IConfiguration _configuration;
        private readonly IApplicationUser _applicationUser;
        public CreditoController(credit_managerContext context, IHttpContextAccessor accessor, IConfiguration configuration, IApplicationUser applicationUser) : base(accessor, configuration)
        {
            _context = context;
            _configuration = configuration;
            _applicationUser = applicationUser;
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

        public IActionResult HistorialCreditoInterno(int idCliente)
        {
            return View("TemplateStandalone", new ReportRecord("Credito/HistorialCreditoInterno", new
            {
                IdCliente = idCliente
            }));
        }

        public IActionResult EstadoDeCuentaComite(int id)
        {
            return View("Template", new ReportRecord("Credito/EstadoDeCuentaComite", new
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
        public IActionResult PlanDePagoInterno(int id)
        {
            return View("Template", new ReportRecord("Credito/PlanDePagoInterno", new
            {
                IdSolicitud = id
            }));
        }

        public IActionResult Pic(int idCliente, int idCredito)
        {
            return View("Template", new ReportRecord("Credito/PIC", new
            {
                IdCliente = idCliente,
                IdCredito = idCredito
            }));
        }

        public async Task<IActionResult> CobrosDelDia()
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            var sucursales = await _context.Sucursal.ToListAsync();

            sucursales = RestriccionesHelper.AplicarRestricciones_SP(
              sucursales,
              _applicationUser.UsuarioLogeado,
              data => data.Where(a => a.Id == usuarioLogeado.Sucursal).ToList(),
              data => data.Where(a => idsSucursales.Contains(a.Id)).ToList(),
              data => data.Where(a => a.Id == usuarioLogeado.Id).ToList());

            var sucursalesPermitidasIds = sucursales
            .Select(s => s.Id)
            .ToList();

            List<ObtenerUsuariosConCarteraResult> oficial = await _context.Procedures.ObtenerUsuariosConCarteraAsync(this._userLoggedId);

            oficial = oficial.Where(c => sucursalesPermitidasIds.Contains(c.IdSucursal)).ToList();

            IQueryable<CobroDelDia> data = _context.CobroDelDia;//.OrderBy(a => a.Cliente).ToListAsync();

            data = RestriccionesHelper.AplicarRestricciones(
               data,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal),
               data => data.Where(a => idsSucursales.Contains(a.IdSucursal.Value)),
               data => data.Where(a => a.IdPromotor == usuarioLogeado.Id));

            ViewBag.oficiales = oficial;
            ViewBag.sucursales = sucursales;
            return View(data.OrderBy(a => a.Cliente).ToList());
        }

        public async Task<IActionResult> DescargaExcel( int idPromotor, int idSucursal)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
               .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            using var package = new ExcelPackage();
            IQueryable<CobroDelDia> data = _context.CobroDelDia;

            data = RestriccionesHelper.AplicarRestricciones(
              data,
              _applicationUser.UsuarioLogeado,
              data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal),
              data => data.Where(a => idsSucursales.Contains(a.IdSucursal.Value)),
              data => data.Where(a => a.IdPromotor == usuarioLogeado.Id));

            if (idSucursal > 0)
            {
                data = data.Where(a => a.IdSucursal == idSucursal);
            }
            if (idPromotor > 0)
                data = data.Where(a => a.IdPromotor == idPromotor);

            List<CobroDelDia> result = data.ToList();

            //Nombre de la hoja excel
            using ExcelWorksheet sheet = package.Workbook.Worksheets.Add("CobrosDelDia");

            //Columna y Fila donde se escribe el Titulo del Reporte.
            sheet.Cells["A1"].Value = "Reporte de Cobros del Dia";

            //sheet.Cells["C1"].Value = (ViewData[this.SecurityKey] as SecurityFilterModel).proyeccionrecuperaciones.CodigoCredito;

            var range = sheet.Cells["A4"].LoadFromCollection(result, true, TableStyles.Light20);
            var table = sheet.Tables.FirstOrDefault();

            int[] numberColumns = new[] {11,12,13,14};

            //Formato de columnas de tabla.
            if (table is not null)
            {
                table.ShowTotal = true;

                ExcelHelper.SetColumnsFormat(sheet, table, numberColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
            }

            //Ajustando todas las columnas.
            range.AutoFitColumns();

            return File(new MemoryStream(package.GetAsByteArray()), MimeType.EXCEL, $"Reporte_CobrosDelDia {DateTime.Now}.xlsx");
        }
        public async Task<IActionResult> FiltroReporteCobrosDelDia(int idpromotor, int idSucursal)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                 .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            IQueryable<CobroDelDia> data = _context.CobroDelDia;

            data = RestriccionesHelper.AplicarRestricciones(
               data,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal),
               data => data.Where(a => idsSucursales.Contains(a.IdSucursal.Value)),
               data => data.Where(a => a.IdPromotor == usuarioLogeado.Id));

            List<CobroDelDia> filtered = data.ToList();

            if (idSucursal > 0)
            {
                filtered = filtered.Where(a => a.IdSucursal == idSucursal).ToList();
            }
            if (idpromotor > 0)
                filtered = filtered.Where(a => a.IdPromotor == idpromotor).ToList();

            return PartialView("_ReporteCobrosDelDia", filtered);
        }
        public async Task<IActionResult> PrimerasCuotas()
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower()))
                .FirstOrDefaultAsync();

            if (usuarioLogeado == null)
            {
                return NotFound("Usuario no encontrado.");
            }

            IQueryable<PrimerasCuotas> data = _context.PrimerasCuotas;
            data = data.Where(a => a.FechaPrimerCuota.Value.Date == DateTime.Now.Date);

            data = RestriccionesHelper.AplicarRestricciones(
               data,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal),
               data => data.Where(a => idsSucursales.Contains(a.IdSucursal.Value)),
               data => data.Where(a => a.IdPromotor == usuarioLogeado.Id));

            List<PrimerasCuotas> result = await data.ToListAsync();

            var sucursales = await _context.Sucursal.ToListAsync();

            ViewBag.Sucursal = sucursales;

            return View(result);
        }
        public async Task<IActionResult> FiltroReportePrimerasCuotas(DateTime start, DateTime end, int sucursal)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            IQueryable<PrimerasCuotas> data = _context.PrimerasCuotas; 

            data = RestriccionesHelper.AplicarRestricciones(
               data,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal),
               data => data.Where(a => idsSucursales.Contains(a.IdSucursal.Value)),
               data => data.Where(a => a.IdPromotor == usuarioLogeado.Id));

            data = data.Where(a => a.FechaPrimerCuota.Value.Date >= start.Date && a.FechaPrimerCuota.Value.Date <= end.Date);

            if (sucursal != 0)
            {
                data = data.Where(a => a.IdSucursal == sucursal);
            }
            List<PrimerasCuotas> result = await data.ToListAsync();

            return PartialView("_ReportePrimerasCuotas",result);
        }

        public async Task<IActionResult> DescargaExcelPrimerasCuotas(DateTime start, DateTime end, int sucursal)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower()))
                .FirstOrDefaultAsync();

            IQueryable<PrimerasCuotas> data = _context.PrimerasCuotas;

            data = data.Where(a => a.FechaPrimerCuota >= start.Date && a.FechaPrimerCuota <= end.Date);

            data = RestriccionesHelper.AplicarRestricciones(
               data,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal),
               data => data.Where(a => idsSucursales.Contains(a.IdSucursal.Value)),
               data => data.Where(a => a.IdPromotor == usuarioLogeado.Id));

            if (sucursal != 0)
            {
                data = data.Where(a => a.IdSucursal == sucursal);
            }

            List<PrimerasCuotas> result = await data.ToListAsync();

            // Crear el paquete de Excel
            using var package = new ExcelPackage();
            using ExcelWorksheet sheet = package.Workbook.Worksheets.Add("Primeras Cuotas");

            
            sheet.Cells["C1"].Value = $"Primeras Cuotas {start:dd/MM/yyyy}";
            sheet.Cells["C2"].Value = $"{start:dd/MM/yyyy} - {end:dd/MM/yyyy}";

            // Cargar los datos en la hoja de Excel
            var range = sheet.Cells["A4"].LoadFromCollection(result, true, TableStyles.Light20);
            var table = sheet.Tables.FirstOrDefault();

            // Aplicar formato de fecha a las columnas 10 y 11
            if (table is not null)
            {
                table.ShowTotal = true;
                int[] numberColumns = new[] { 13};
                int[] actaDateColumns = new[] { 11, 12 }; // Columnas que contienen fechas
                ExcelHelper.SetColumnsFormat(sheet, table, actaDateColumns, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
                ExcelHelper.SetColumnsFormat(sheet, table, numberColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
            }

        
            range.AutoFitColumns();

            // Retornar el archivo Excel
            return File(new MemoryStream(package.GetAsByteArray()), MimeType.EXCEL, $"Primeras Cuotas {start:dd/MM/yyyy} - {end:dd/MM/yyyy}.xlsx");
        }

        public async Task<IActionResult> ClientesParaReprestamo()
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower()))
                .FirstOrDefaultAsync();

            var promotores = await _context.Procedures.ObtenerUsuariosConCarteraAsync(this._userLoggedId);

            promotores = RestriccionesHelper.AplicarRestricciones_SP(
              promotores,
              _applicationUser.UsuarioLogeado,
              data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal).ToList(),
              data => data.Where(a => idsSucursales.Contains(a.IdSucursal)).ToList(),
              data => data.Where(a => a.Id == usuarioLogeado.Id).ToList());

            if (usuarioLogeado == null)
            {
                return NotFound("Usuario no encontrado.");
            }

            IQueryable<ClientesReprestamo> data = _context.ClientesReprestamo;

            data = RestriccionesHelper.AplicarRestricciones(
               data,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal),
               data => data.Where(a => idsSucursales.Contains(a.IdSucursal.Value)),
               data => data.Where(a => a.IdPromotor == usuarioLogeado.Id));

            List<ClientesReprestamo> result = await data.ToListAsync();

            var sucursales = await _context.Sucursal.ToListAsync();

            ViewBag.Sucursal = sucursales;
            this.ViewBag.Promotores = promotores;

            return View(result);
        }

        public async Task<IActionResult> FiltroClientesReprestamo(int sucursal, int promotor)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            IQueryable<ClientesReprestamo> data = _context.ClientesReprestamo;

            data = RestriccionesHelper.AplicarRestricciones(
               data,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal),
               data => data.Where(a => idsSucursales.Contains(a.IdSucursal.Value)),
               data => data.Where(a => a.IdPromotor == usuarioLogeado.Id));

            if (sucursal != 0)
            {
                data = data.Where(a => a.IdSucursal == sucursal);
            }

            if (promotor != 0)
            {
                data = data.Where(a => a.IdPromotor == promotor);
            }

            List<ClientesReprestamo> result = await data.ToListAsync();

            return PartialView("_ReporteClientesReprestamo", result);
        }

        public async Task<IActionResult> DescargaExcelClientesRepres(int sucursal, int promotor)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower()))
                .FirstOrDefaultAsync();

            IQueryable<ClientesReprestamo> data = _context.ClientesReprestamo;

            data = RestriccionesHelper.AplicarRestricciones(
               data,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal),
               data => data.Where(a => idsSucursales.Contains(a.IdSucursal.Value)),
               data => data.Where(a => a.IdPromotor == usuarioLogeado.Id));

            if (sucursal != 0)
            {
                data = data.Where(a => a.IdSucursal == sucursal);
            }

            if (promotor != 0)
            {
                data = data.Where(a => a.IdPromotor == promotor);
            }

            List<ClientesReprestamo> result = await data.ToListAsync();

            // Crear el paquete de Excel
            using var package = new ExcelPackage();
            using ExcelWorksheet sheet = package.Workbook.Worksheets.Add("Clientes para Represtamo");


            sheet.Cells["C1"].Value = $"Clientes para Represtamo";

            // Cargar los datos en la hoja de Excel
            var range = sheet.Cells["A4"].LoadFromCollection(result, true, TableStyles.Light20);
            var table = sheet.Tables.FirstOrDefault();

            // Aplicar formato de fecha a las columnas 10 y 11
            if (table is not null)
            {
                table.ShowTotal = true;
                int[] actaNumberColumns = new[] { 10, 12 };
                int[] actaDateColumns = new[] { 16, 17 }; // Columnas que contienen fechas
                ExcelHelper.SetColumnsFormat(sheet, table, actaNumberColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheet, table, actaDateColumns, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
            }

            range.AutoFitColumns();

            // Retornar el archivo Excel
            return File(new MemoryStream(package.GetAsByteArray()), MimeType.EXCEL, $"Clientes para Represtamo {DateTime.Now}.xlsx");
        }
        public IActionResult Pagos() => View("Template", new ReportRecord("Credito/Pagos", new { }));

        public IActionResult PagosPorPromotor() => View("Template", new ReportRecord("Credito/PagosPorPromotor", new { }));

        //public IActionResult CobrosDelDia() => View("Template", new ReportRecord("Credito/CobrosDelDia", new { }));

       
        //public IActionResult ClientesParaReprestamo() => View("Template", new ReportRecord("Credito/ClientesParaReprestamo", new { }));

        public IActionResult NotaCredito(int idNota) => View("Template", new ReportRecord("Credito/RepNotaCredito", new { IdReferencia = idNota }));

        public IActionResult FichaCliente(int idCliente) => View("Template", new ReportRecord("Credito/FichaCliente", new { IdCliente = idCliente }));
    }

}

