using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Models.RecursosHumanos.ViewModel;
using taurus_cm.Utils;
using taurus_data.Models.Database;
using taurus_data.Models.Vendor;

namespace taurus_cm.Areas.RecursosHumanos.Controllers;

[SecurityFilter(actionName: "")]
[Area("RecursosHumanos")]
public class ReporteController : BaseController
{
    private readonly credit_managerContext _context;

    public ReporteController(
        credit_managerContext context,
        IConfiguration configuration,
        IHttpContextAccessor httpContextAccessor)
        : base(httpContextAccessor, configuration)
    {
        _context = context;
    }

    public Task<IActionResult> Index(DateTime? fechaInicio = null, DateTime? fechaFin = null, int? sucursalId = null)
        => Liquidaciones(fechaInicio, fechaFin, sucursalId);

    public async Task<IActionResult> Liquidaciones(DateTime? fechaInicio = null, DateTime? fechaFin = null, int? sucursalId = null)
    {
        var (inicio, fin) = NormalizarFechas(fechaInicio, fechaFin);
        var modelo = await CrearModeloAsync(inicio, fin, sucursalId);
        return View("Liquidaciones", modelo);
    }

    [HttpPost]
    [SecurityFilter("Liquidaciones")]
    public async Task<IActionResult> LiquidacionesTabla(
        DataTableAjaxRequest request,
        DateTime? fechaInicio = null,
        DateTime? fechaFin = null,
        int? sucursalId = null)
    {
        var (inicio, fin) = NormalizarFechas(fechaInicio, fechaFin);
        var procesado = ProcesarRequest(request);
        var query = FiltrarDetalle(inicio, fin, sucursalId);
        var total = await query.CountAsync();

        if (!string.IsNullOrWhiteSpace(procesado.Search))
        {
            var buscar = procesado.Search;
            query = query.Where(x =>
                (x.NombreCompleto ?? "").Contains(buscar) ||
                (x.Sucursal ?? "").Contains(buscar));
        }

        var filtrados = await query.CountAsync();
        var resumen = await query.Select(x => new
        {
            Neto = x.NetoPagar ?? 0,
            Vacaciones = x.VacacionesPendientes ?? 0
        }).ToListAsync();
        query = OrdenarDetalle(query, procesado.SortColumnName, procesado.SortAscending);
        var datos = await query.Skip(procesado.Start).Take(procesado.Length).ToListAsync();
        return Json(new
        {
            draw = procesado.Draw,
            recordsTotal = total,
            recordsFiltered = filtrados,
            data = datos,
            totalNeto = resumen.Sum(x => x.Neto),
            totalVacaciones = resumen.Sum(x => x.Vacaciones)
        });
    }

    [HttpGet]
    [SecurityFilter("Liquidaciones")]
    public async Task<IActionResult> ExportarLiquidaciones(
        DateTime? fechaInicio = null,
        DateTime? fechaFin = null,
        int? sucursalId = null)
    {
        if (!PuedeDescargarRecurso())
            return Forbid();

        var (inicio, fin) = NormalizarFechas(fechaInicio, fechaFin);
        var filas = await FiltrarDetalle(inicio, fin, sucursalId)
            .OrderBy(x => x.Sucursal)
            .ThenBy(x => x.NombreCompleto)
            .ToListAsync();

        using var package = new ExcelPackage();
        var hoja = package.Workbook.Worksheets.Add("Liquidaciones");
        hoja.Cells[1, 1].Value = "REPORTE DE LIQUIDACIONES";
        hoja.Cells[2, 1].Value = $"Periodo: {inicio:dd/MM/yyyy} - {fin:dd/MM/yyyy}";
        hoja.Cells[3, 1].Value = "Empleado";
        hoja.Cells[3, 2].Value = "Sucursal";
        hoja.Cells[3, 3].Value = "Fecha ingreso";
        hoja.Cells[3, 4].Value = "Fecha salida";
        hoja.Cells[3, 5].Value = "Antigüedad (años)";
        hoja.Cells[3, 6].Value = "Días vacaciones pendientes";
        hoja.Cells[3, 7].Value = "Vacaciones pagadas";
        hoja.Cells[3, 8].Value = "Neto a pagar";

        for (var i = 0; i < filas.Count; i++)
        {
            var fila = i + 4;
            var item = filas[i];
            hoja.Cells[fila, 1].Value = item.NombreCompleto;
            hoja.Cells[fila, 2].Value = item.Sucursal;
            hoja.Cells[fila, 3].Value = item.FechaIngreso;
            hoja.Cells[fila, 4].Value = item.FechaSalida;
            hoja.Cells[fila, 5].Value = item.AntiguedadAnios;
            hoja.Cells[fila, 6].Value = item.DiasVacacionesPendientes;
            hoja.Cells[fila, 7].Value = item.VacacionesPendientes;
            hoja.Cells[fila, 8].Value = item.NetoPagar;
        }

        using (var encabezado = hoja.Cells[3, 1, 3, 8])
        {
            encabezado.Style.Font.Bold = true;
            encabezado.Style.Fill.PatternType = ExcelFillStyle.Solid;
            encabezado.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(13, 110, 253));
            encabezado.Style.Font.Color.SetColor(System.Drawing.Color.White);
        }

        hoja.Cells[4, 3, Math.Max(4, filas.Count + 3), 4].Style.Numberformat.Format = "dd/mm/yyyy";
        hoja.Cells[4, 7, Math.Max(4, filas.Count + 3), 8].Style.Numberformat.Format = "C$ #,##0.00";
        hoja.Cells[1, 1, 1, 8].Merge = true;
        hoja.Cells[2, 1, 2, 8].Merge = true;
        hoja.Cells.AutoFitColumns();
        hoja.View.FreezePanes(4, 1);
        ExcelProtectionHelper.ProtegerLibroSoloLectura(package);

        return File(package.GetAsByteArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"Reporte_Liquidaciones_{inicio:yyyyMMdd}_{fin:yyyyMMdd}.xlsx");
    }

    private async Task<ReporteLiquidacionesViewModel> CrearModeloAsync(DateTime inicio, DateTime fin, int? sucursalId)
    {
        var sucursales = await _context.Sucursal.AsNoTracking().OrderBy(x => x.Nombre).ToListAsync();
        var consolidado = await _context.Procedures
            .sp_ConsolidadoLiquidacionesAsync(inicio, fin, sucursalId);

        return new ReporteLiquidacionesViewModel
        {
            FechaInicio = inicio,
            FechaFin = fin,
            SucursalId = sucursalId,
            Sucursales = sucursales,
            Consolidado = consolidado
        };
    }

    private IQueryable<VReporteLiquidacionesDetalle> FiltrarDetalle(DateTime inicio, DateTime fin, int? sucursalId)
    {
        var query = _context.VReporteLiquidacionesDetalle.AsNoTracking();
        query = query.Where(x => x.FechaSalida >= inicio && x.FechaSalida < fin.AddDays(1));

        if (sucursalId.HasValue && sucursalId.Value > 0)
            query = query.Where(x => x.SucursalId == sucursalId.Value);

        return query;
    }

    private static IQueryable<VReporteLiquidacionesDetalle> OrdenarDetalle(
        IQueryable<VReporteLiquidacionesDetalle> query,
        string? columna,
        bool ascendente)
    {
        return columna?.ToLowerInvariant() switch
        {
            "nombrecompleto" => ascendente ? query.OrderBy(x => x.NombreCompleto) : query.OrderByDescending(x => x.NombreCompleto),
            "sucursal" => ascendente ? query.OrderBy(x => x.Sucursal) : query.OrderByDescending(x => x.Sucursal),
            "fechaingreso" => ascendente ? query.OrderBy(x => x.FechaIngreso) : query.OrderByDescending(x => x.FechaIngreso),
            "fechasalida" => ascendente ? query.OrderBy(x => x.FechaSalida) : query.OrderByDescending(x => x.FechaSalida),
            "antiguedadanios" => ascendente ? query.OrderBy(x => x.AntiguedadAnios) : query.OrderByDescending(x => x.AntiguedadAnios),
            "vacacionespendientes" => ascendente ? query.OrderBy(x => x.VacacionesPendientes) : query.OrderByDescending(x => x.VacacionesPendientes),
            "netopagar" => ascendente ? query.OrderBy(x => x.NetoPagar) : query.OrderByDescending(x => x.NetoPagar),
            _ => query.OrderBy(x => x.Sucursal).ThenBy(x => x.NombreCompleto)
        };
    }

    private static DataTableAjaxRequest.DataTableProcessedModel ProcesarRequest(DataTableAjaxRequest request)
    {
        var draw = request?.Draw ?? 0;
        var start = Math.Max(request?.Start ?? 0, 0);
        var length = request?.Length > 0 ? request.Length : 10;
        var search = request?.Search != null && request.Search.TryGetValue("value", out var value)
            ? value?.Trim() ?? string.Empty
            : string.Empty;
        var sort = request?.Order?.FirstOrDefault();
        var columna = request?.Columns != null && sort != null && sort.TryGetValue("column", out var indexText) &&
                      int.TryParse(indexText, out var index) && index >= 0 && index < request.Columns.Length
            ? request.Columns[index].GetValueOrDefault("name", request.Columns[index].GetValueOrDefault("data", ""))
            : string.Empty;
        var ascendente = sort == null || !sort.TryGetValue("dir", out var direction) || direction.Equals("asc", StringComparison.OrdinalIgnoreCase);

        return new DataTableAjaxRequest.DataTableProcessedModel(draw, start, length, search, columna, ascendente);
    }

    private static (DateTime Inicio, DateTime Fin) NormalizarFechas(DateTime? inicio, DateTime? fin)
    {
        var hoy = DateTime.Today;
        var fechaInicio = (inicio ?? new DateTime(hoy.Year, hoy.Month, 1)).Date;
        var fechaFin = (fin ?? hoy).Date;
        return fechaFin < fechaInicio ? (fechaFin, fechaInicio) : (fechaInicio, fechaFin);
    }
}
