using Microsoft.AspNetCore.Mvc;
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

namespace taurus_cm.Areas.Credit.Controllers;

[SecurityFilter(actionName: "")]
[Area("Credit")]
public class BitacorasController : BaseController
{
    private readonly credit_managerContext _context;
    private readonly IApplicationUser _applicationUser;

    public BitacorasController(
        IHttpContextAccessor accessor,
        IConfiguration configuration,
        credit_managerContext context,
        IApplicationUser applicationUser) : base(accessor, configuration)
    {
        _context = context;
        _applicationUser = applicationUser;
    }

    [SecurityFilter("Bitacoras")]
    public async Task<IActionResult> RetornoCreditos()
    {
        ViewBag.Sucursal = await ObtenerSucursalesPermitidasAsync();
        return View();
    }

    [HttpPost]
    [SecurityFilter("Bitacoras")]
    public async Task<IActionResult> RetornoCreditosTable(
        DataTableAjaxRequest dataTableRequest,
        DateTime fechaInicio,
        DateTime fechaFin,
        int sucursal = 0)
    {
        var dataTable = dataTableRequest.GetProcessed();
        var inicio = fechaInicio == default ? DateTime.Today : fechaInicio.Date;
        var fin = (fechaFin == default ? inicio : fechaFin.Date).AddDays(1);

        var query = _context.RetornoCreditBitacoraV.AsNoTracking()
            .Where(x => x.RetornadoEn >= inicio && x.RetornadoEn < fin);
        query = await AplicarRestriccionesAsync(query);

        if (sucursal > 0)
            query = query.Where(x => x.IdSucursal == sucursal);

        query = query.OrderByDescending(x => x.RetornadoEn);
        return Json(await query.GetPaginatedForDataTable(dataTable,
            x => x.Cliente.Contains(dataTable.Search) ||
                 x.Cedula.Contains(dataTable.Search) ||
                 x.Sucursal.Contains(dataTable.Search) ||
                 x.Gestor.Contains(dataTable.Search) ||
                 x.RetornadoPor.Contains(dataTable.Search)));
    }

    [HttpGet]
    [SecurityFilter("Bitacoras")]
    public async Task<IActionResult> DescargarRetornoCreditosExcel(
        DateTime fechaInicio,
        DateTime fechaFin,
        int sucursal = 0)
    {
        var inicio = fechaInicio == default ? DateTime.Today : fechaInicio.Date;
        var fin = (fechaFin == default ? inicio : fechaFin.Date).AddDays(1);
        var query = _context.RetornoCreditBitacoraV.AsNoTracking()
            .Where(x => x.RetornadoEn >= inicio && x.RetornadoEn < fin);
        query = await AplicarRestriccionesAsync(query);
        if (sucursal > 0)
            query = query.Where(x => x.IdSucursal == sucursal);

        var registros = await query.OrderByDescending(x => x.RetornadoEn).ToListAsync();
        var reporte = registros.Select(x => new
        {
            Solicitud = x.IdSolicitudCredito,
            Cliente = x.Cliente,
            Cedula = x.Cedula,
            Sucursal = x.Sucursal,
            Gestor = x.Gestor,
            MontoSolicitado = x.MontoSolicitado,
            RetornadoPor = x.RetornadoPor,
            RetornadoEn = x.RetornadoEn
        }).ToList();

        using var package = new ExcelPackage();
        var sheet = package.Workbook.Worksheets.Add("Retorno de créditos");
        sheet.Cells["A1"].Value = "Bitácora de retorno de créditos";
        sheet.Cells["A2"].Value = "Rango";
        sheet.Cells["B2"].Value = $"{inicio:dd/MM/yyyy} - {fechaFin:dd/MM/yyyy}";
        var range = sheet.Cells["A4"].LoadFromCollection(reporte, true, TableStyles.Medium2);
        if (reporte.Any())
        {
            sheet.Column(6).Style.Numberformat.Format = "#,##0.00";
            sheet.Column(8).Style.Numberformat.Format = "dd/MM/yyyy HH:mm";
        }
        range.AutoFitColumns();
        return File(new MemoryStream(package.GetAsByteArray()), MimeType.EXCEL,
            $"Bitacora_Retorno_Creditos_{inicio:yyyyMMdd}_{fechaFin:yyyyMMdd}.xlsx");
    }

    private async Task<IQueryable<RetornoCreditBitacoraV>> AplicarRestriccionesAsync(
        IQueryable<RetornoCreditBitacoraV> query)
    {
        var usuario = await _context.DatosGeneralesColaboradorV.AsNoTracking()
            .FirstOrDefaultAsync(x => x.UserId == _userLoggedId.ToString());
        var sucursales = await _applicationUser.ObtenerSucursalesAsignadasAsync();
        var idsSucursales = sucursales.Select(x => x.IdSucursal).ToList();

        if (usuario == null)
            return query.Where(_ => false);

        return RestriccionesHelper.AplicarRestricciones(
            query,
            _applicationUser.UsuarioLogeado,
            data => data.Where(x => x.IdSucursal == usuario.Sucursal),
            data => data.Where(x => idsSucursales.Contains(x.IdSucursal ?? 0)),
            data => data.Where(x => x.Gestor == usuario.Nombres + " " + usuario.Apellidos));
    }

    private async Task<List<Sucursal>> ObtenerSucursalesPermitidasAsync()
    {
        var usuario = await _context.DatosGeneralesColaboradorV.AsNoTracking()
            .FirstOrDefaultAsync(x => x.UserId == _userLoggedId.ToString());
        var asignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
        var ids = asignadas.Select(x => x.IdSucursal).ToList();
        var query = _context.Sucursal.AsNoTracking();
        return RestriccionesHelper.AplicarRestricciones_SP(
            await query.ToListAsync(),
            _applicationUser.UsuarioLogeado,
            data => data.Where(x => x.Id == usuario.Sucursal).ToList(),
            data => data.Where(x => ids.Contains(x.Id)).ToList(),
            data => data).OrderBy(x => x.Nombre).ToList();
    }
}
