using DocumentFormat.OpenXml.InkML;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using OfficeOpenXml.Table;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Helpers;
using taurus_cm.Utils;
using taurus_data.Constants;
using taurus_data.Extensions;
using taurus_data.Interfaces;
using taurus_data.Models.Database;
using taurus_data.Models.Vendor;
using static taurus_data.Models.Vendor.DataTableAjaxRequest;

namespace taurus_cm.Areas.Reports.Controllers
{
    [SecurityFilter(actionName: "")]
    [Area("Reports")]
    public class CosechaColocacionController : BaseController
    {
        private readonly credit_managerContext _context;
        private readonly IConfiguration _configuration;
        private readonly IApplicationUser _applicationUser;

        public CosechaColocacionController(
            credit_managerContext credit_ManagerContext,
            IHttpContextAccessor httpContextAccessor,
            IConfiguration configuration,
            IApplicationUser applicationUser) : base(httpContextAccessor, configuration)
        {
            _context = credit_ManagerContext;
            _configuration = configuration;
            _applicationUser = applicationUser;
        }

        [SecurityFilter("CosechaColocacion")]
        public async Task<IActionResult> CosechaColocacion()
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
               .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            var sucursales = await _context.Sucursal
                .AsNoTracking()
                .ToListAsync();

            sucursales = RestriccionesHelper.AplicarRestricciones_SP(
              sucursales,
              _applicationUser.UsuarioLogeado,
              data => data.Where(a => a.Id == usuarioLogeado.Sucursal).ToList(),
              data => data.Where(a => idsSucursales.Contains(a.Id)).ToList(),
              data => data.Where(a => a.Id == usuarioLogeado.Id).ToList());

            var sucursalesPermitidasIds = sucursales
            .Select(s => s.Id)
            .ToList();

            List<ObtenerUsuariosResult> colaboradores = await _context.Procedures.ObtenerUsuariosAsync(this._userLoggedId);

            colaboradores = colaboradores.Where(c => sucursalesPermitidasIds.Contains(c.IdSucursal)).ToList();

            ViewBag.Sucursales = sucursales;
            ViewBag.Promotores = colaboradores;

            return View();
        }
        [HttpPost]
        public async Task<IActionResult> TablaCosechaColocacion(
            DataTableAjaxRequest dataTableRequest,
            int idSucursal,
            int idGestor,
            DateTime fechaInicio,
            DateTime fechaFin)
        {
            var dt = dataTableRequest.GetProcessed();

            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .FirstOrDefaultAsync(a => a.UserId.ToLower() == _userLoggedId.ToString().ToLower());

            IQueryable<CosechaColocacionV> data = _context.CosechaColocacionV;

            data = data.Where(x => x.FechaDesembolso >= fechaInicio && x.FechaDesembolso <= fechaFin);

            if (idSucursal > 0)
                data = data.Where(x => x.IdSucursal == idSucursal);

            if (idGestor > 0)
                data = data.Where(x => x.IdPromotor == idGestor);

            data = RestriccionesHelper.AplicarRestricciones(
               data,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal),
               data => data.Where(a => idsSucursales.Contains(a.IdSucursal.Value)),
               data => data.Where(a => a.IdPromotor == usuarioLogeado.Id));

            var dataTableResult = await data.GetPaginatedForDataTable(dt,
                x =>
                x.Cliente.Contains(dt.Search) ||
                x.OficialCredito.Contains(dt.Search) ||
                x.Sucursal.Contains(dt.Search)); ;

            await _context.DisposeAsync();
            return Json(dataTableResult);
        }

        [HttpPost]
        public async Task<IActionResult> TablaEficienciaGestor(
            DataTableAjaxRequest dataTableRequest,
            int idSucursal,
            int idGestor,
            DateTime fechaInicio,
            DateTime fechaFin)
        {
            var dt = dataTableRequest.GetProcessed();

            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();
            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
            .FirstOrDefaultAsync(a => a.UserId.ToLower() == _userLoggedId.ToString().ToLower());

            // SP solo acepta fechas en tu contexto
            var result = await _context.Procedures.EficienciaCosecha_SPAsync(fechaInicio, fechaFin);

            if (idSucursal > 0)
                result = result.Where(x => x.IdSucursal == idSucursal).ToList();

            if (idGestor > 0)
                result = result.Where(x => x.IdPromotor == idGestor).ToList();

            result = RestriccionesHelper.AplicarRestricciones_SP(
            result,
            _applicationUser.UsuarioLogeado,
            data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal).ToList(),
            data => data.Where(a => idsSucursales.Contains(a.IdSucursal)).ToList(),
            data => data.Where(a => a.IdPromotor == usuarioLogeado.Id).ToList());


            return Json(new
            {
                draw = dt.Draw,
                recordsTotal = result.Count,
                recordsFiltered = result.Count,
                data = result.Skip(dt.Start).Take(dt.Length)
            });
        }

        #region Excel
        [HttpGet]
        public async Task<IActionResult> ExcelCosechaColocacion(int idSucursal, int idPromotor, DateTime fechaInicio, DateTime fechaFin)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .FirstOrDefaultAsync(a => a.UserId.ToLower() == _userLoggedId.ToString().ToLower());

            IQueryable<CosechaColocacionV> vista = _context.CosechaColocacionV.AsNoTracking()
                .Where(x => x.FechaDesembolso >= fechaInicio && x.FechaDesembolso <= fechaFin);

            if (idSucursal > 0)
                vista = vista.Where(x => x.IdSucursal == idSucursal);

            if (idPromotor > 0)
                vista = vista.Where(x => x.IdPromotor == idPromotor);

            vista = RestriccionesHelper.AplicarRestricciones(
                vista,
                _applicationUser.UsuarioLogeado,
                data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal),
                data => data.Where(a => a.IdSucursal.HasValue && idsSucursales.Contains(a.IdSucursal.Value)),
                data => data.Where(a => a.IdPromotor == usuarioLogeado.Id));

            var vistaRows = await vista
                .OrderByDescending(x => x.FechaDesembolso)
                .ThenBy(x => x.Sucursal)
                .ThenBy(x => x.Promotor)
                .ToListAsync();

            var sp = await _context.Procedures.EficienciaCosecha_SPAsync(fechaInicio, fechaFin);

            if (idSucursal > 0)
                sp = sp.Where(x => x.IdSucursal == idSucursal).ToList();

            if (idPromotor > 0)
                sp = sp.Where(x => x.IdPromotor == idPromotor).ToList();

            sp = RestriccionesHelper.AplicarRestricciones_SP(
                sp,
                _applicationUser.UsuarioLogeado,
                data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal).ToList(),
                data => data.Where(a => idsSucursales.Contains(a.IdSucursal)).ToList(),
                data => data.Where(a => a.IdPromotor == usuarioLogeado.Id).ToList());

            sp = sp
                .OrderBy(x => x.Promotor)
                .ThenBy(x => x.Sucursal)
                .ToList();

            using var package = new ExcelPackage();

            // Hoja 1 - Vista
            var sheet1 = package.Workbook.Worksheets.Add("CosechaColocacion");
            sheet1.Cells["A1"].Value = (ViewData[this.SecurityKey] as SecurityFilterModel)?.PerfilEmpresa?.NombreEmpresa ?? "";
            sheet1.Cells["A2"].Value = $"REPORTE COSECHA / COLOCACIÓN  {DateTime.Now:dd/MM/yyyy hh:mm tt}";
            sheet1.Cells["A3"].Value = $"Rango: {fechaInicio:dd/MM/yyyy} - {fechaFin:dd/MM/yyyy}";

            var vistaExport = vistaRows.Select(x => new
            {
                x.OficialCredito,
                x.Promotor,
                x.TipoCredito,
                x.Cliente,
                x.Sucursal,
                x.ActividadEconomica,
                Solicitud = x.Solicitud,
                Aprobacion = x.Aprobacion,
                FechaDesembolso = x.FechaDesembolso,
                x.CuotasPagadas,
                x.CuotasPendientes,
                x.CuotasEnMora,
                x.DiasMora,
                MontoCuota = x.MontoCuota,
                MontoEnMora = x.MontoEnMora,
                Saldo = x.Saldo,
                x.Estado,
            }).ToList();

            var range1 = sheet1.Cells["A5"].LoadFromCollection(vistaExport, true, TableStyles.Light20);
            range1.AutoFitColumns();

            // Formatos 
            sheet1.Column(7).Style.Numberformat.Format = "#,##0";
            sheet1.Column(8).Style.Numberformat.Format = "#,##0";
            sheet1.Column(9).Style.Numberformat.Format = "dd/MM/yyyy";
            sheet1.Column(14).Style.Numberformat.Format = "#,##0";
            sheet1.Column(15).Style.Numberformat.Format = "#,##0";
            sheet1.Column(16).Style.Numberformat.Format = "#,##0";

            // Hoja 2 - SP
            var sheet2 = package.Workbook.Worksheets.Add("EficienciaGestor");
            sheet2.Cells["A1"].Value = (ViewData[this.SecurityKey] as SecurityFilterModel)?.PerfilEmpresa?.NombreEmpresa ?? "";
            sheet2.Cells["A2"].Value = $"ANÁLISIS POR PROMOTOR  {DateTime.Now:dd/MM/yyyy hh:mm tt}";
            sheet2.Cells["A3"].Value = $"Rango: {fechaInicio:dd/MM/yyyy} - {fechaFin:dd/MM/yyyy}";

            var spExport = sp.Select(x => new
            {
                x.Promotor,
                x.Sucursal,

                x.TipoNuevo,
                x.ClientesColocadosNuevo,
                x.EnMoraNuevos,
                x.AldiaNuevos,
                PorNuevos = x.PorNuevos,

                x.TipoReprestamo,
                x.ClientesColocadosReprestamos,
                x.EnMoraReprestamos,
                x.AldiaReprestamos,
                PorReprestamos = x.PorReprestamos,

                x.TipoReactivacion,
                x.ClientesColocadosReactivacion,
                x.EnMoraReactivacion,
                x.AldiaReactivacion,
                PorReactivacion = x.PorReactivacion
            }).ToList();

            var range2 = sheet2.Cells["A5"].LoadFromCollection(spExport, true, TableStyles.Light20);
            range2.AutoFitColumns();

            // Formato % (ajusta columnas según el export)
            sheet2.Column(7).Style.Numberformat.Format = "0.00%";
            sheet2.Column(12).Style.Numberformat.Format = "0.00%";
            sheet2.Column(17).Style.Numberformat.Format = "0.00%";

            return File(
                new MemoryStream(package.GetAsByteArray()),
                MimeType.EXCEL,
                $"Reporte_CosechaColocacion_{DateTime.Now:yyyyMMdd_HHmm}.xlsx");
        }
        #endregion
    }
}