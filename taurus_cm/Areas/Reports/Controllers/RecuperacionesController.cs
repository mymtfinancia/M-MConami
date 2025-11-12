using DocumentFormat.OpenXml.EMMA;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using OfficeOpenXml.Table;
using System.Linq;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Areas.Reports;
using taurus_cm.Helpers;
using taurus_cm.Models;
using taurus_cm.Utils;
using taurus_data.Constants;
using taurus_data.Interfaces;
using taurus_data.Models.Database;
using taurus_data.Repositories.Reports;

namespace taurus_cm.Areas.Reports.Controllers
{
    [SecurityFilter(actionName: "")]
    [Area("Reports")]
    public class RecuperacionesController : BaseController
    {
        private readonly credit_managerContext _context;
        private readonly IConfiguration _configuration;
        private readonly IApplicationUser _applicationUser;
        public RecuperacionesController(credit_managerContext context, IHttpContextAccessor accessor, IConfiguration configuration,
            IApplicationUser applicationUser) : base(accessor, configuration)
        {
            _context = context;
            _configuration = configuration;
            _applicationUser = applicationUser;
        }

        public async Task<IActionResult> ProyecciondeRecuperaciones()
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            //List<CarteraRecuperacionV> rec = await _context.CarteraRecuperacionV.OrderBy(a => a.NombreCompleto).ToListAsync();
            List<ObtenerUsuariosConCarteraResult> oficial = await _context.Procedures.ObtenerUsuariosConCarteraAsync(this._userLoggedId);
            oficial = RestriccionesHelper.AplicarRestricciones_SP(
               oficial,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursal == _applicationUser.UsuarioLogeado.IdSucursal).ToList(),
               data => data.Where(a => idsSucursales.Contains( a.IdSucursal )).ToList(),
               data => data.Where(a => a.Id == _applicationUser.UsuarioLogeado.Id).ToList());

            var sucursales = await _context.Sucursal.ToListAsync();

            ViewBag.oficiales = oficial;
            ViewBag.Sucursal = sucursales;
            //ViewBag.recuperacion = rec;
            return View();
        }
        public async Task<IActionResult> DescargaExcel(DateTime? fecInicio, DateTime? fecFinal, int idPromotor, int sucursal)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
              .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower()))
              .FirstOrDefaultAsync();

            using var package = new ExcelPackage();
            var query = _context.CarteraRecuperacionV
                        .Where(a => a.FechaPago.Date >= fecInicio.Value.Date && a.FechaPago.Date <= fecFinal.Value.Date)
                        .AsQueryable();

            query = RestriccionesHelper.AplicarRestricciones(
               query,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal),
               data => data.Where(a => idsSucursales.Contains(a.IdSucursal.Value)),
               data => data.Where(a => a.IdPromotor == usuarioLogeado.Id));

            // Aplicar filtros adicionales
            if (idPromotor > 0)
            {
                query = query.Where(a => a.IdPromotor == idPromotor);
            }

            if (sucursal != 0)
            {
                query = query.Where(a => a.IdSucursal == sucursal);
            }

            var data = await query
                        .OrderBy(a => a.FechaPago)
                        .ThenBy(a => a.Nombres)
                        .ToListAsync();
           
            //Nombre de la hoja excel
            using ExcelWorksheet sheet = package.Workbook.Worksheets.Add("RecuperaciondeCreditos");

            //Columna y Fila donde se escribe el Titulo del Reporte.
            sheet.Cells["A2"].Value = "Proyección de Recuperaciones";

            //sheet.Cells["C1"].Value = (ViewData[this.SecurityKey] as SecurityFilterModel).proyeccionrecuperaciones.CodigoCredito;

            var range = sheet.Cells["A4"].LoadFromCollection(data, true, TableStyles.Light20);
            var table = sheet.Tables.FirstOrDefault();

            int[] numberColumns = new[] {10, 11, 12, 13, 14, 15,16,17, 24, 25,26,27,30};
            int[] dateColumns = new[] { 18, 23 };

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
        public async Task<IActionResult> CarteraProyeccionFiltro(DateTime fecInicio, DateTime fecFinal, int OficialCredito,int sucursal)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
               .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower()))
               .FirstOrDefaultAsync();

            var query = _context.CarteraRecuperacionV
                      .Where(x => x.FechaPago.Date >= fecInicio.Date && x.FechaPago.Date <= fecFinal.Date)
                      .AsQueryable();

            query = RestriccionesHelper.AplicarRestricciones(
               query,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal),
               data => data.Where(a => idsSucursales.Contains(a.IdSucursal.Value)),
               data => data.Where(a => a.IdPromotor == usuarioLogeado.Id));

            if (OficialCredito > 0)
                query = query.Where(a => a.IdPromotor == OficialCredito);

            if (sucursal != 0)
            {
                query = query.Where(a => a.IdSucursal == sucursal);
            }

            var recuperacioncart = await query
                   .OrderBy(a => a.FechaPago)
                   .ThenBy(a => a.Nombres)
                   .ToListAsync();

            return PartialView("_ReporteProyeccionRecuperacionCartera", recuperacioncart);
        }
    }
}
