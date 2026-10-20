using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using OfficeOpenXml.Table;
using DrawingColor = System.Drawing.Color;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.DataAccess.RecursosHumanos;
using taurus_cm.Models.RecursosHumanos.ViewModel;
using taurus_cm.Utils;
using taurus_data.Interfaces;
using taurus_data.Models.Database;
using taurus_data.Models.Vendor;

namespace taurus_cm.Areas.RecursosHumanos.Controllers
{
    [SecurityFilter(actionName: "")]
    [Area("RecursosHumanos")]
    public class VacacionesController : BaseController
    {
        private readonly credit_managerContext _context;
        private readonly IConfiguration _configuration;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IApplicationUser _applicationUser;
        private readonly VacacionesDataAccess _vacacionesDataAccess;

        public VacacionesController(
            credit_managerContext context,
            IConfiguration configuration,
            IHttpContextAccessor httpContextAccessor,
            IApplicationUser applicationUser) : base(httpContextAccessor, configuration)
        {
            _context = context;
            _configuration = configuration;
            _httpContextAccessor = httpContextAccessor;
            _applicationUser = applicationUser;
            _vacacionesDataAccess = new VacacionesDataAccess(context, httpContextAccessor, applicationUser);
        }
        #region Listado de empleados activos
        public async Task<IActionResult> Index(int? sucursalId = null)
        {
            ViewBag.Title = "Mis vacaciones";
            var modelo = await _vacacionesDataAccess.ObtenerInicioAsync(sucursalId);
            return View(modelo);
        }
        #endregion

        [HttpPost]
        [SecurityFilter("Index")]
        public async Task<IActionResult> SaldosTabla(DataTableAjaxRequest dataTableRequest, int? sucursalId = null)
        {
            try
            {
                var dataTable = await _vacacionesDataAccess.ObtenerSaldosDatatableAsync(dataTableRequest, sucursalId);
                return Json(dataTable);
            }
            catch (UnauthorizedAccessException)
            {
                Response.StatusCode = 403;
                return Json(new DataTableAjaxResult<VacacionEmpleadoListadoViewModel>
                {
                    Draw = dataTableRequest.Draw,
                    RecordsTotal = 0,
                    RecordsFiltered = 0,
                    Data = new List<VacacionEmpleadoListadoViewModel>()
                });
            }
        }

        [SecurityFilter("Index")]
        public async Task<IActionResult> DescargarExcelSaldos(int? sucursalId = null)
        {
            if (!PuedeDescargarRecurso())
            {
                TempData["error"] = "No tienes permiso para descargar el reporte de vacaciones.";
                return RedirectToAction("Index");
            }

            var filas = await _vacacionesDataAccess.ObtenerSaldosExcelAsync(sucursalId);
            return DescargarExcelSaldosVacaciones(filas, sucursalId);
        }

        [HttpGet]
        [SecurityFilter("Index")]
        public async Task<IActionResult> SucursalesFiltro(string? term = null)
        {
            var query = _context.Sucursal
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(term))
            {
                var filtro = term.Trim();
                query = query.Where(x => (x.Nombre ?? string.Empty).Contains(filtro));
            }

            var sucursales = await query
                .OrderBy(x => x.Nombre)
                .Select(x => new
                {
                    id = x.Id,
                    text = x.Nombre ?? "N/A"
                })
                .ToListAsync();

            return Json(new
            {
                results = sucursales
            });
        }

        [HttpGet]
        [SecurityFilter("Index")]
        public async Task<IActionResult> TopSaldosAltos(int? sucursalId = null)
        {
            var filas = await _vacacionesDataAccess.ObtenerTopSaldosAltosAsync(sucursalId);
            return Json(filas);
        }

        [HttpGet]
        [SecurityFilter("Index")]
        public async Task<IActionResult> DiasFeriadosNacionales()
        {
            var dias = await _vacacionesDataAccess.ObtenerDiasFeriadosNacionalesActivosAsync();
            return Json(dias);
        }

        [SecurityFilter("Index")]
        public async Task<IActionResult> Bandeja(int? empleadoId = null)
        {
            try
            {
                ViewBag.Title = "Historial y gestión de solicitudes";
                ViewBag.FechaDesde = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).ToString("yyyy-MM-dd");
                ViewBag.FechaHasta = DateTime.Today.ToString("yyyy-MM-dd");

                var modelo = await _vacacionesDataAccess.ObtenerBandejaAsync(empleadoId);
                return View(modelo);
            }
            catch (UnauthorizedAccessException ex)
            {
                TempData["error"] = ex.Message;
                return RedirectToAction("Index");
            }
        }

        [HttpPost]
        [SecurityFilter("Index")]
        public async Task<IActionResult> BandejaTabla(
            DataTableAjaxRequest dataTableRequest,
            int? empleadoId = null,
            string? estadoCodigo = null,
            string? sucursal = null,
            DateTime? fechaDesde = null,
            DateTime? fechaHasta = null)
        {
            try
            {
                var dataTable = dataTableRequest.GetProcessed();
                var modelo = await _vacacionesDataAccess.ObtenerBandejaAsync(empleadoId);
                var filas = modelo.Solicitudes.ToList();
                var totalGlobal = filas.Count;

                if (!string.IsNullOrWhiteSpace(estadoCodigo))
                {
                    filas = filas
                        .Where(x => string.Equals(x.EstadoCodigo, estadoCodigo.Trim(), StringComparison.OrdinalIgnoreCase))
                        .ToList();
                }

                if (!string.IsNullOrWhiteSpace(sucursal))
                {
                    filas = filas
                        .Where(x => (x.Sucursal ?? string.Empty).Contains(sucursal.Trim(), StringComparison.OrdinalIgnoreCase))
                        .ToList();
                }

                if (fechaDesde.HasValue)
                {
                    var desde = fechaDesde.Value.Date;
                    filas = filas.Where(x => x.FechaSolicitud.Date >= desde).ToList();
                }

                if (fechaHasta.HasValue)
                {
                    var hasta = fechaHasta.Value.Date;
                    filas = filas.Where(x => x.FechaSolicitud.Date <= hasta).ToList();
                }

                if (!string.IsNullOrWhiteSpace(dataTable.Search))
                {
                    var search = dataTable.Search.Trim();
                    filas = filas.Where(x =>
                            (x.NombreEmpleado ?? string.Empty).Contains(search, StringComparison.OrdinalIgnoreCase)
                         || (x.CodigoEmpleado ?? string.Empty).Contains(search, StringComparison.OrdinalIgnoreCase)
                         || (x.Cargo ?? string.Empty).Contains(search, StringComparison.OrdinalIgnoreCase)
                         || (x.Sucursal ?? string.Empty).Contains(search, StringComparison.OrdinalIgnoreCase)
                         || (x.EstadoNombre ?? string.Empty).Contains(search, StringComparison.OrdinalIgnoreCase)
                         || (x.ObservacionEmpleado ?? string.Empty).Contains(search, StringComparison.OrdinalIgnoreCase))
                        .ToList();
                }

                var totalFiltrado = filas.Count;
                filas = OrdenarSolicitudesVacaciones(filas, dataTable.SortColumnName, dataTable.SortAscending);

                var data = filas
                    .Skip(dataTable.Start)
                    .Take(dataTable.Length)
                    .ToList();

                return Json(new DataTableAjaxResult<VacacionSolicitudListadoViewModel>
                {
                    Draw = dataTable.Draw,
                    RecordsTotal = totalGlobal,
                    RecordsFiltered = totalFiltrado,
                    Data = data
                });
            }
            catch (UnauthorizedAccessException ex)
            {
                Response.StatusCode = 403;
                return Json(new DataTableAjaxResult<VacacionSolicitudListadoViewModel>
                {
                    Draw = dataTableRequest.Draw,
                    RecordsTotal = 0,
                    RecordsFiltered = 0,
                    Data = new List<VacacionSolicitudListadoViewModel>()
                });
            }
        }

        public async Task<IActionResult> ControlMensual(int? anio = null, int? mes = null, int? sucursalId = null)
        {
            try
            {
                ViewBag.Title = "Control mensual de vacaciones";
                var modelo = await _vacacionesDataAccess.ObtenerControlMensualAsync(anio, mes, sucursalId);
                return View(modelo);
            }
            catch (UnauthorizedAccessException ex)
            {
                TempData["error"] = ex.Message;
                return RedirectToAction("Index");
            }
        }

        [SecurityFilter("Index")]
        public async Task<IActionResult> CargaInicial(int? anio = null)
        {
            try
            {
                ViewBag.Title = "Carga inicial de vacaciones";
                var modelo = await _vacacionesDataAccess.ObtenerCargaInicialAsync(anio);
                return View(modelo);
            }
            catch (UnauthorizedAccessException ex)
            {
                TempData["error"] = ex.Message;
                return RedirectToAction("Index");
            }
        }

        public async Task<IActionResult> DetalleEmpleado(int id)
        {
            try
            {
                var modelo = await _vacacionesDataAccess.ObtenerDetalleEmpleadoAsync(id);

                if (modelo == null)
                {
                    TempData["error"] = "No se encontró el colaborador solicitado.";
                    return RedirectToAction("Index");
                }

                ViewBag.Title = $"Detalle de vacaciones - {modelo.NombreEmpleado}";
                return View(modelo);
            }
            catch (UnauthorizedAccessException ex)
            {
                TempData["error"] = ex.Message;
                return RedirectToAction("Index");
            }
        }

        [SecurityFilter("Index")]
        public async Task<IActionResult> Comprobante(int id)
        {
            if (!PuedeDescargarRecurso() && !_vacacionesDataAccess.UsuarioActualPuedeDescargarComprobanteCaja())
            {
                TempData["error"] = "No tienes permiso para descargar comprobantes en este modulo.";
                return RedirectToAction("Index");
            }

            try
            {
                var modelo = await _vacacionesDataAccess.ObtenerComprobanteSolicitudAsync(id);

                if (modelo == null)
                {
                    TempData["error"] = "No se encontró la solicitud de vacaciones.";
                    return RedirectToAction("Index");
                }

                ViewBag.Title = $"Comprobante de vacaciones #{modelo.Id}";
                return View(modelo);
            }
            catch (UnauthorizedAccessException ex)
            {
                TempData["error"] = ex.Message;
                return RedirectToAction("Index");
            }
            catch (InvalidOperationException ex)
            {
                TempData["error"] = ex.Message;
                return RedirectToAction("Index");
            }
        }

        [HttpGet]
        [SecurityFilter("Index")]
        public async Task<IActionResult> DetalleSolicitud(int id)
        {
            try
            {
                var detalle = await _vacacionesDataAccess.ObtenerDetalleSolicitudAprobadaAsync(id);

                if (detalle == null)
                {
                    Response.StatusCode = 404;
                    return Json(new
                    {
                        success = false,
                        message = "No se encontro la solicitud de vacaciones."
                    });
                }

                return Json(new
                {
                    success = true,
                    data = detalle
                });
            }
            catch (Exception ex)
            {
                Response.StatusCode = ex is UnauthorizedAccessException ? 403 : 500;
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
        public async Task<IActionResult> CargarSaldoInicial(int empleadoId, int anio, decimal dias, string? observacion)
        {
            try
            {
                if (!PuedeEditarRecurso())
                    return JsonPermisoDenegado("cargar saldo inicial de vacaciones");

                await _vacacionesDataAccess.CargarSaldoInicialAsync(empleadoId, anio, dias, _userLoggedId, observacion);

                return Json(new
                {
                    success = true,
                    message = "La carga inicial de vacaciones fue registrada correctamente."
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
        public async Task<IActionResult> CrearSolicitud(
            int? empleadoId,
            DateTime fechaInicio,
            DateTime fechaFin,
            string? observacionEmpleado,
            decimal? diasSolicitadosManual,
            string? detalleJson)
        {
            try
            {
                if (!PuedeEditarRecurso())
                    return JsonPermisoDenegado("crear solicitudes de vacaciones");

                await _vacacionesDataAccess.CrearSolicitudAsync(
                    empleadoId,
                    fechaInicio,
                    fechaFin,
                    observacionEmpleado,
                    _userLoggedId,
                    diasSolicitadosManual,
                    detalleJson);

                return Json(new
                {
                    success = true,
                    message = "La solicitud de vacaciones fue registrada correctamente."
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
        public async Task<IActionResult> Aprobar(int id, string? observacionRevision)
        {
            try
            {
                if (!PuedeEditarRecurso())
                    return JsonPermisoDenegado("aprobar solicitudes de vacaciones");

                await _vacacionesDataAccess.AprobarSolicitudAsync(id, _userLoggedId, observacionRevision);

                return Json(new
                {
                    success = true,
                    message = "La solicitud fue aprobada correctamente."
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
        public async Task<IActionResult> Rechazar(int id, string? observacionRevision)
        {
            try
            {
                if (!PuedeEliminarRecurso())
                    return JsonPermisoDenegado("rechazar solicitudes de vacaciones");

                await _vacacionesDataAccess.RechazarSolicitudAsync(id, _userLoggedId, observacionRevision);

                return Json(new
                {
                    success = true,
                    message = "La solicitud fue rechazada correctamente."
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
        public async Task<IActionResult> Anular(int id, string? observacionRevision)
        {
            try
            {
                if (!PuedeEditarRecurso() && !PuedeEliminarRecurso())
                    return JsonPermisoDenegado("anular solicitudes de vacaciones");

                await _vacacionesDataAccess.AnularSolicitudAsync(id, _userLoggedId, observacionRevision);

                return Json(new
                {
                    success = true,
                    message = "La solicitud fue anulada correctamente."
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

        private IActionResult DescargarExcelSaldosVacaciones(List<VacacionEmpleadoListadoViewModel> filas, int? sucursalId)
        {
            using var package = new ExcelPackage();
            var sheet = package.Workbook.Worksheets.Add("Saldos vacaciones");

            sheet.Cells["A1:D1"].Merge = true;
            sheet.Cells["A1"].Value = "REPORTE DE SALDOS DE VACACIONES";
            sheet.Cells["A1"].Style.Font.Bold = true;
            sheet.Cells["A1"].Style.Font.Size = 14;
            sheet.Cells["A1"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

            sheet.Cells["A2:D2"].Merge = true;
            sheet.Cells["A2"].Value = sucursalId.HasValue && filas.Any()
                ? $"Sucursal: {filas.First().Sucursal}"
                : "Todas las sucursales visibles";
            sheet.Cells["A2"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

            sheet.Cells["A3:D3"].Merge = true;
            sheet.Cells["A3"].Value = $"Generado: {DateTime.Now:dd/MM/yyyy hh:mm tt}";
            sheet.Cells["A3"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            sheet.Cells["A3"].Style.Font.Color.SetColor(DrawingColor.DimGray);

            var startRow = 5;
            sheet.Cells[startRow, 1].Value = "Nombre del colaborador";
            sheet.Cells[startRow, 2].Value = "Sucursal de trabajo";
            sheet.Cells[startRow, 3].Value = "Saldo dias de vacaciones";
            sheet.Cells[startRow, 4].Value = "Firma";

            var row = startRow + 1;
            foreach (var item in filas)
            {
                sheet.Cells[row, 1].Value = item.NombreEmpleado;
                sheet.Cells[row, 2].Value = item.Sucursal;
                sheet.Cells[row, 3].Value = item.SaldoDisponible;
                sheet.Cells[row, 4].Value = string.Empty;
                row++;
            }

            var lastRow = Math.Max(row - 1, startRow + 1);

            if (!filas.Any())
            {
                sheet.Cells[startRow + 1, 1].Value = "No hay colaboradores para el filtro seleccionado.";
            }

            var tableRange = sheet.Cells[startRow, 1, lastRow, 4];
            var table = sheet.Tables.Add(tableRange, "TablaSaldosVacaciones");
            table.TableStyle = TableStyles.Medium2;
            table.ShowFilter = true;
            table.ShowTotal = filas.Any();

            if (filas.Any())
            {
                table.Columns[0].TotalsRowLabel = "Total";
                table.Columns[2].TotalsRowFunction = RowFunctions.Sum;
                sheet.Cells[lastRow + 1, 3].Style.Numberformat.Format = "#,##0.0000";
                sheet.Cells[lastRow + 1, 3].Style.Font.Bold = true;
            }

            sheet.Cells[startRow + 1, 3, lastRow, 3].Style.Numberformat.Format = "#,##0.0000";
            sheet.Cells[startRow, 1, startRow, 4].Style.Font.Bold = true;
            sheet.Cells[startRow, 1, lastRow, 4].Style.Border.Top.Style = ExcelBorderStyle.Thin;
            sheet.Cells[startRow, 1, lastRow, 4].Style.Border.Left.Style = ExcelBorderStyle.Thin;
            sheet.Cells[startRow, 1, lastRow, 4].Style.Border.Right.Style = ExcelBorderStyle.Thin;
            sheet.Cells[startRow, 1, lastRow, 4].Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
            sheet.Column(1).Width = 42;
            sheet.Column(2).Width = 26;
            sheet.Column(3).Width = 24;
            sheet.Column(4).Width = 28;
            sheet.View.FreezePanes(startRow + 1, 1);

            var fileName = $"saldos-vacaciones-{DateTime.Now:yyyyMMddHHmm}.xlsx";
            ExcelProtectionHelper.ProtegerLibroSoloLectura(package);

            return File(
                package.GetAsByteArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                fileName);
        }

        private static List<VacacionSolicitudListadoViewModel> OrdenarSolicitudesVacaciones(
            List<VacacionSolicitudListadoViewModel> filas,
            string? sortColumn,
            bool ascending)
        {
            IOrderedEnumerable<VacacionSolicitudListadoViewModel> ordenado = (sortColumn ?? string.Empty).ToLowerInvariant() switch
            {
                "nombreempleado" => ascending ? filas.OrderBy(x => x.NombreEmpleado) : filas.OrderByDescending(x => x.NombreEmpleado),
                "sucursal" => ascending ? filas.OrderBy(x => x.Sucursal) : filas.OrderByDescending(x => x.Sucursal),
                "fechasolicitud" => ascending ? filas.OrderBy(x => x.FechaSolicitud) : filas.OrderByDescending(x => x.FechaSolicitud),
                "rangofechas" => ascending ? filas.OrderBy(x => x.FechaInicio) : filas.OrderByDescending(x => x.FechaInicio),
                "diassolicitados" => ascending ? filas.OrderBy(x => x.DiasSolicitados) : filas.OrderByDescending(x => x.DiasSolicitados),
                "estadonombre" => ascending ? filas.OrderBy(x => x.EstadoNombre) : filas.OrderByDescending(x => x.EstadoNombre),
                _ => ascending ? filas.OrderBy(x => x.Id) : filas.OrderByDescending(x => x.Id)
            };

            return ordenado.ToList();
        }
    }
}
