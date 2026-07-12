using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using DrawingColor = System.Drawing.Color;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Component.RecursosHumanos;
using taurus_cm.DataAccess.RecursosHumanos;
using taurus_cm.Models.RecursosHumanos.ViewModel;
using taurus_cm.Utils;
using taurus_data.Models.Database;

namespace taurus_cm.Areas.RecursosHumanos.Controllers
{
    [SecurityFilter(actionName: "")]
    [Area("RecursosHumanos")]
    public class AguinaldoController : BaseController
    {
        private readonly credit_managerContext _context;
        private readonly IConfiguration _configuration;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly AguinaldoDataAccess _aguinaldoDataAccess;

        public AguinaldoController(credit_managerContext context, IConfiguration configuration, IHttpContextAccessor httpContextAccessor) : base(httpContextAccessor, configuration)
        {
            _context = context;
            _configuration = configuration;
            _httpContextAccessor = httpContextAccessor;
            _aguinaldoDataAccess = new AguinaldoDataAccess(context, httpContextAccessor);
        }
        public async Task<IActionResult> Index()
        {
            var vm = new AguinaldoIndexViewModel
            {
                Lista = await _aguinaldoDataAccess.ObtenerListadoAsync()
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [SecurityFilter("Index")]
        public async Task<IActionResult> Generar(int anio, string? observacion)
        {
            try
            {
                if (!PuedeEditarRecurso())
                    return JsonPermisoDenegado("generar aguinaldos");

                var usuarioId = this._userLoggedId;

                await _aguinaldoDataAccess.GenerarAsync(anio, usuarioId, observacion);

                return Json(new
                {
                    success = true,
                    message = "El aguinaldo fue generado correctamente."
                });
            }
            catch (Exception ex)
            {
                Response.StatusCode = 500;

                return Json(new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }
        [SecurityFilter("Index")]
        public async Task<IActionResult> Detalle(int id, int? sucursalId = null)
        {
            var lista = await _aguinaldoDataAccess.ObtenerDetalleAsync(id, sucursalId);
            ViewBag.AguinaldoId = id;
            await CargarSucursalesDetalleAsync(id, sucursalId);

            return View(lista);
        }

        [SecurityFilter("Index")]
        public async Task<IActionResult> ExcelDetalle(int id, int? sucursalId = null)
        {
            try
            {
                if (!PuedeDescargarRecurso())
                {
                    TempData["Error"] = "No tienes permiso para exportar aguinaldos.";
                    return RedirectToAction("Detalle", new { id, sucursalId });
                }

                var lista = await _aguinaldoDataAccess.ObtenerDetalleAsync(id, sucursalId);
                return DescargarExcelDetalle(lista, id, sucursalId);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "No se pudo exportar el detalle de aguinaldo: " + ex.Message;
                return RedirectToAction("Detalle", new { id, sucursalId });
            }
        }

        private async Task CargarSucursalesDetalleAsync(int aguinaldoId, int? sucursalId)
        {
            var sucursales = await _context.AguinaldoDetalle
                .AsNoTracking()
                .Where(x => x.AguinaldoId == aguinaldoId && x.Empleado.SucursalTrabajoId.HasValue)
                .Select(x => x.Empleado.SucursalTrabajoId!.Value)
                .Distinct()
                .Join(
                    _context.Sucursal.AsNoTracking(),
                    id => id,
                    sucursal => sucursal.Id,
                    (id, sucursal) => new NominaViewModels.SucursalFiltroViewModel
                    {
                        Id = id,
                        Nombre = sucursal.Nombre ?? "Sin sucursal"
                    })
                .OrderBy(x => x.Nombre)
                .ToListAsync();

            ViewBag.Sucursales = sucursales;
            ViewBag.SucursalId = sucursalId;
        }

        private IActionResult DescargarExcelDetalle(List<AguinaldoDetalleViewModel> lista, int aguinaldoId, int? sucursalId)
        {
            using var package = new ExcelPackage();
            var sheet = package.Workbook.Worksheets.Add("Detalle");
            const int totalColumns = 11;

            sheet.Cells[1, 1, 1, totalColumns].Merge = true;
            sheet.Cells[1, 1].Value = "DETALLE DE AGUINALDO";
            sheet.Cells[2, 1, 2, totalColumns].Merge = true;
            sheet.Cells[2, 1].Value = sucursalId.HasValue
                ? $"Sucursal: {lista.Select(x => x.Sucursal).FirstOrDefault() ?? $"Sucursal {sucursalId.Value}"}"
                : "Sucursal: Todas las sucursales";

            var headers = new[]
            {
                "Codigo", "Colaborador", "Sucursal", "Fecha ingreso", "Dias", "Meses",
                "Salario base", "Salario mas alto", "Bruto", "INSS", "Neto"
            };

            for (var i = 0; i < headers.Length; i++)
                sheet.Cells[4, i + 1].Value = headers[i];

            var row = 5;
            foreach (var item in lista)
            {
                sheet.Cells[row, 1].Value = item.CodigoEmpleado;
                sheet.Cells[row, 2].Value = item.NombreEmpleado;
                sheet.Cells[row, 3].Value = item.Sucursal;
                sheet.Cells[row, 4].Value = item.FechaIngreso?.ToString("dd/MM/yyyy");
                sheet.Cells[row, 5].Value = item.DiasLaborados;
                sheet.Cells[row, 6].Value = item.MesesLaborados;
                sheet.Cells[row, 7].Value = item.SalarioBase;
                sheet.Cells[row, 8].Value = item.SalarioPromedio;
                sheet.Cells[row, 9].Value = item.MontoAguinaldo;
                sheet.Cells[row, 10].Value = item.INSS;
                sheet.Cells[row, 11].Value = item.NetoPagar;
                row++;
            }

            var totalRow = row;
            sheet.Cells[totalRow, 1].Value = "Totales";
            sheet.Cells[totalRow, 1, totalRow, 8].Merge = true;
            sheet.Cells[totalRow, 9].Value = lista.Sum(x => x.MontoAguinaldo);
            sheet.Cells[totalRow, 10].Value = lista.Sum(x => x.INSS);
            sheet.Cells[totalRow, 11].Value = lista.Sum(x => x.NetoPagar);

            sheet.Cells[1, 1, 2, totalColumns].Style.Font.Bold = true;
            sheet.Cells[1, 1, 2, totalColumns].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            sheet.Cells[4, 1, 4, totalColumns].Style.Font.Bold = true;
            sheet.Cells[4, 1, 4, totalColumns].Style.Fill.PatternType = ExcelFillStyle.Solid;
            sheet.Cells[4, 1, 4, totalColumns].Style.Fill.BackgroundColor.SetColor(DrawingColor.FromArgb(221, 235, 247));
            sheet.Cells[5, 7, totalRow, 11].Style.Numberformat.Format = "#,##0.00";
            sheet.Cells[totalRow, 1, totalRow, totalColumns].Style.Font.Bold = true;
            sheet.Cells[totalRow, 1, totalRow, totalColumns].Style.Fill.PatternType = ExcelFillStyle.Solid;
            sheet.Cells[totalRow, 1, totalRow, totalColumns].Style.Fill.BackgroundColor.SetColor(DrawingColor.FromArgb(242, 242, 242));
            sheet.Cells[1, 1, totalRow, totalColumns].Style.Border.Top.Style = ExcelBorderStyle.Thin;
            sheet.Cells[1, 1, totalRow, totalColumns].Style.Border.Left.Style = ExcelBorderStyle.Thin;
            sheet.Cells[1, 1, totalRow, totalColumns].Style.Border.Right.Style = ExcelBorderStyle.Thin;
            sheet.Cells[1, 1, totalRow, totalColumns].Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
            sheet.Cells[1, 1, totalRow, totalColumns].AutoFitColumns();

            var sufijoSucursal = sucursalId.HasValue ? $"_Sucursal_{sucursalId.Value}" : string.Empty;
            return File(
                package.GetAsByteArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"Detalle_Aguinaldo_{aguinaldoId}{sufijoSucursal}.xlsx");
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        [SecurityFilter("Index")]
        public async Task<IActionResult> Aprobar(int id)
        {
            try
            {
                if (!PuedeEditarRecurso())
                    return JsonPermisoDenegado("aprobar aguinaldos");

                var usuarioId = this._userLoggedId;
                await _aguinaldoDataAccess.AprobarAsync(id, usuarioId);

                return Json(new
                {
                    success = true,
                    message = "El aguinaldo fue aprobado correctamente."
                });
            }
            catch (Exception ex)
            {
                Response.StatusCode = 500;

                return Json(new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [SecurityFilter("Index")]
        public async Task<IActionResult> Anular(int id)
        {
            try
            {
                if (!PuedeEliminarRecurso())
                    return JsonPermisoDenegado("anular aguinaldos");

                var usuarioId = this._userLoggedId;
                await _aguinaldoDataAccess.AnularAsync(id, usuarioId);

                return Json(new
                {
                    success = true,
                    message = "El aguinaldo fue anulado correctamente."
                });
            }
            catch (Exception ex)
            {
                Response.StatusCode = 500;

                return Json(new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }
    }
}
