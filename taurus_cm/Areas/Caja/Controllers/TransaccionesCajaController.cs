using DocumentFormat.OpenXml.EMMA;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using OfficeOpenXml.Table;
using OfficeOpenXml;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Helpers;
using taurus_cm.Models;
using taurus_cm.Utils;
using taurus_data.Constants;
using taurus_data.Extensions;
using taurus_data.Models.Database;
using taurus_data.Models.Vendor;
using Wangkanai.Extensions;
using System.IO;
using System.Data.SqlClient;
using System.Data;
using DocumentFormat.OpenXml.Spreadsheet;
using DocumentFormat.OpenXml.Office2016.Excel;
using TableStyles = OfficeOpenXml.Table.TableStyles;
using SixLabors.ImageSharp.PixelFormats;
using taurus_data.Interfaces;
using taurus_cm.Areas.Caja.Models;

namespace taurus_cm.Areas.Caja.Controllers
{
    [SecurityFilter]
    [Area("Caja")]
    public class TransaccionesCajaController : BaseController
    {
        private readonly ILogger<TransaccionesCajaController> _logger;
        private readonly credit_managerContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IApplicationUser _applicationUser;
        public TransaccionesCajaController(credit_managerContext context, UserManager<IdentityUser> userManager, ILogger<TransaccionesCajaController> logger,
            IHttpContextAccessor accessor, IConfiguration configuration, IApplicationUser applicationUser)
            : base(accessor, configuration)
        {
            _logger = logger;
            _context = context;
            _userManager = userManager;
            _applicationUser = applicationUser;
        }
        public async Task<IActionResult> TransaccionesEntreSucursales()
        {
            var usuario = await _context.DatosGeneralesColaboradorV
                .AsNoTracking()
                .FirstOrDefaultAsync(x =>
                    x.UserId.ToLower() == _userLoggedId.ToString().ToLower());

            if (usuario == null)
                return Forbid();

            // 1. Consultar todas las cajas activas
            var cajasActivas = await _context.ListaCajas
                .AsNoTracking()
                .Where(c => c.IdEstado == 1)
                .OrderBy(c => c.NombreSucursal)
                .ThenBy(c => c.NombreCajero)
                .ToListAsync();

            // 2. Validar permisos
            bool puedeVerTodas =
                usuario.Puesto == (int)EnumPuestos.GerenteGeneral ||
                usuario.Puesto == (int)EnumPuestos.SuperAdministrador ||
                usuario.Puesto == (int)EnumPuestos.GerenteRegional;

            // 3. Cajas destino: siempre todas las activas
            var cajasDestino = cajasActivas;

            // 4. Cajas origen: según permisos
            var cajasOrigen = puedeVerTodas
                ? cajasActivas
                : cajasActivas
                    .Where(c => c.IdSucursal == usuario.Sucursal)
                    .ToList();

            // 5. Enviar listas a la vista
            ViewBag.CajasOrigen = cajasOrigen;
            ViewBag.CajasDestino = cajasDestino;

            ViewBag.PuedeVerTodasLasCajas = puedeVerTodas;
            ViewBag.SucursalUsuario = usuario.Sucursal;

            ViewBag.CajaOrigenSeleccionada = !puedeVerTodas
                ? cajasOrigen.FirstOrDefault()?.Id
                : null;

            return View();
        }

        [HttpGet]
        public IActionResult HistorialDeTransacciones()
        {
            List<TipoTransaccion> tipoTransa = _context.TipoTransaccion.ToList();
            List<Sucursal> Sucursales = _context.Sucursal.ToList();
            this.ViewBag.Sucursal = Sucursales;
            this.ViewBag.TipoTransaccion = tipoTransa;


            return View();
        }

        [HttpGet]
        [SecurityFilter("HistorialDeTransacciones")]
        public async Task<IActionResult> ReporteTransaccionesSucursal(
            DateTime? fechaInicio = null,
            DateTime? fechaFin = null,
            int? idMoneda = null,
            int? tipoTransaccionId = null,
            int? movimientoId = null,
            int? idSucursal = null)
        {
            // Córdobas es la moneda principal del reporte cuando no se especifica otra.
            idMoneda ??= 2;
            var inicio = (fechaInicio ?? DateTime.Today).Date;
            var fin = (fechaFin ?? inicio).Date;
            if (fin < inicio)
                (inicio, fin) = (fin, inicio);

            var registros = await _context.Procedures.ReporteTransaccionesSucursal_SPAsync(
                inicio,
                fin,
                idMoneda,
                tipoTransaccionId,
                movimientoId);

            if (idSucursal.HasValue)
                registros = registros.Where(x => x.Sucursal == idSucursal.Value).ToList();

            var pagos = await _context.Procedures.ReportePagosSucursal_SPAsync(inicio, fin, idSucursal);
            var pagosPersonales = await _context.Procedures.ReportePagosPersonalesSucursal_SPAsync(inicio, fin, idSucursal);
            var desembolsos = await _context.Procedures.ReporteDesembolsosSucursal_SPAsync(inicio, fin, idSucursal);

            ViewBag.Moneda = await _context.Moneda.AsNoTracking().OrderBy(x => x.Nombre).ToListAsync();
            ViewBag.TipoTransaccion = await _context.TipoTransaccion.AsNoTracking().OrderBy(x => x.Nombre).ToListAsync();
            ViewBag.Movimiento = await _context.Movimiento.AsNoTracking().OrderBy(x => x.Nombre).ToListAsync();
            ViewBag.Sucursal = await _context.Sucursal.AsNoTracking().OrderBy(x => x.Nombre).ToListAsync();
            ViewBag.FechaInicio = inicio;
            ViewBag.FechaFin = fin;
            ViewBag.IdMoneda = idMoneda;
            ViewBag.TipoTransaccionId = tipoTransaccionId;
            ViewBag.MovimientoId = movimientoId;
            ViewBag.IdSucursal = idSucursal;

            return View(new ReporteTransaccionesSucursalViewModel
            {
                Transacciones = registros,
                Pagos = pagos,
                PagosPersonales = pagosPersonales,
                Desembolsos = desembolsos
            });
        }

        [HttpGet]
        [SecurityFilter("HistorialDeTransacciones")]
        public async Task<IActionResult> ExcelReporteTransaccionesSucursal(
            DateTime? fechaInicio = null,
            DateTime? fechaFin = null,
            int? idMoneda = null,
            int? tipoTransaccionId = null,
            int? movimientoId = null,
            int? idSucursal = null)
        {
            idMoneda ??= 2;
            var inicio = (fechaInicio ?? DateTime.Today).Date;
            var fin = (fechaFin ?? inicio).Date;
            if (fin < inicio)
                (inicio, fin) = (fin, inicio);

            var transacciones = await _context.Procedures.ReporteTransaccionesSucursal_SPAsync(
                inicio, fin, idMoneda, tipoTransaccionId, movimientoId);
            if (idSucursal.HasValue)
                transacciones = transacciones.Where(x => x.Sucursal == idSucursal.Value).ToList();

            var pagos = await _context.Procedures.ReportePagosSucursal_SPAsync(inicio, fin, idSucursal);
            var pagosPersonales = await _context.Procedures.ReportePagosPersonalesSucursal_SPAsync(inicio, fin, idSucursal);
            var desembolsos = await _context.Procedures.ReporteDesembolsosSucursal_SPAsync(inicio, fin, idSucursal);

            using var package = new ExcelPackage();
            AgregarHojaTransacciones(package, transacciones);
            AgregarHojaPagos(package, "Pagos", pagos);
            AgregarHojaPagos(package, "Pagos personales", pagosPersonales);
            AgregarHojaDesembolsos(package, desembolsos);

            return File(new MemoryStream(package.GetAsByteArray()), MimeType.EXCEL,
                $"Reporte_Caja_{inicio:yyyyMMdd}_{fin:yyyyMMdd}.xlsx");
        }

        private static void PrepararHoja(ExcelWorksheet hoja, string titulo, int columnas)
        {
            hoja.Cells[1, 1].Value = titulo;
            hoja.Cells[2, 1].Value = "Generado";
            hoja.Cells[2, 2].Value = DateTime.Now;
            hoja.Cells[1, 1, 1, columnas].Merge = true;
            hoja.Cells[1, 1, 1, columnas].Style.Font.Bold = true;
            hoja.Cells[1, 1, 1, columnas].Style.Font.Size = 14;
            hoja.Cells[1, 1, 1, columnas].Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
            hoja.Cells[1, 1, 1, columnas].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightBlue);
            hoja.Cells.AutoFitColumns();
        }

        private static void AgregarHojaTransacciones(ExcelPackage package, List<ReporteTransaccionesSucursal_SPResult> datos)
        {
            var hoja = package.Workbook.Worksheets.Add("Transacciones");
            var columnas = new[] { "Tipo transacción", "Movimiento", "Moneda", "Sucursal", "Cantidad", "Monto total" };
            for (var i = 0; i < columnas.Length; i++) hoja.Cells[4, i + 1].Value = columnas[i];
            var fila = 5;
            foreach (var item in datos.OrderBy(x => x.Moneda).ThenBy(x => x.NombreSucursal).ThenBy(x => x.TipodeTransaccion))
            {
                hoja.Cells[fila, 1].Value = item.TipodeTransaccion;
                hoja.Cells[fila, 2].Value = item.Movimiento;
                hoja.Cells[fila, 3].Value = item.Moneda;
                hoja.Cells[fila, 4].Value = item.NombreSucursal;
                hoja.Cells[fila, 5].Value = item.CantidadTransacciones ?? 0;
                hoja.Cells[fila, 6].Value = item.MontoTotal ?? 0;
                hoja.Cells[fila, 6].Style.Numberformat.Format = "#,##0.00";
                fila++;
            }
            PrepararHoja(hoja, "Reporte consolidado de Caja y Crédito", columnas.Length);
            hoja.Cells[4, 1, Math.Max(4, fila - 1), columnas.Length].AutoFilter = true;
            hoja.Cells[4, 1, 4, columnas.Length].Style.Font.Bold = true;
        }

        private static void AgregarHojaPagos<T>(ExcelPackage package, string nombre, List<T> datos) where T : class
        {
            var hoja = package.Workbook.Worksheets.Add(nombre);
            var columnas = new[] { "Sucursal", "Cantidad de pagos", "Monto total", "Capital", "Interés" };
            for (var i = 0; i < columnas.Length; i++) hoja.Cells[4, i + 1].Value = columnas[i];
            var fila = 5;
            foreach (var item in datos)
            {
                var pago = item as ReportePagosSucursal_SPResult;
                var personal = item as ReportePagosPersonalesSucursal_SPResult;
                hoja.Cells[fila, 1].Value = pago?.Sucursal ?? personal?.Sucursal;
                hoja.Cells[fila, 2].Value = pago?.CantidadPagos ?? personal?.CantidadPagos ?? 0;
                hoja.Cells[fila, 3].Value = pago?.MontoTotal ?? personal?.MontoTotal ?? 0;
                hoja.Cells[fila, 4].Value = pago?.Capital ?? personal?.Capital ?? 0;
                hoja.Cells[fila, 5].Value = pago?.Interes ?? personal?.Interes ?? 0;
                hoja.Cells[fila, 3, fila, 5].Style.Numberformat.Format = "#,##0.00";
                fila++;
            }
            PrepararHoja(hoja, nombre + " por sucursal", columnas.Length);
            hoja.Cells[4, 1, Math.Max(4, fila - 1), columnas.Length].AutoFilter = true;
            hoja.Cells[4, 1, 4, columnas.Length].Style.Font.Bold = true;
        }

        private static void AgregarHojaDesembolsos(ExcelPackage package, List<ReporteDesembolsosSucursal_SPResult> datos)
        {
            var hoja = package.Workbook.Worksheets.Add("Desembolsos");
            var columnas = new[] { "Sucursal", "Desembolsos", "Monto desembolsado", "Devueltos", "Monto devuelto", "Notas de crédito", "Total entregado" };
            for (var i = 0; i < columnas.Length; i++) hoja.Cells[4, i + 1].Value = columnas[i];
            var fila = 5;
            foreach (var item in datos)
            {
                hoja.Cells[fila, 1].Value = item.Sucursal;
                hoja.Cells[fila, 2].Value = item.CantidadDesembolsos ?? 0;
                hoja.Cells[fila, 3].Value = item.MontoTotalDesembolsado ?? 0;
                hoja.Cells[fila, 4].Value = item.CantidadDesembolsosDevueltos ?? 0;
                hoja.Cells[fila, 5].Value = item.MontoDesembolsosDevueltos ?? 0;
                hoja.Cells[fila, 6].Value = item.MontoNotasCredito ?? 0;
                hoja.Cells[fila, 7].Value = item.MontoTotalEntregado ?? 0;
                hoja.Cells[fila, 3, fila, 7].Style.Numberformat.Format = "#,##0.00";
                fila++;
            }
            PrepararHoja(hoja, "Desembolsos por sucursal", columnas.Length);
            hoja.Cells[4, 1, Math.Max(4, fila - 1), columnas.Length].AutoFilter = true;
            hoja.Cells[4, 1, 4, columnas.Length].Style.Font.Bold = true;
        }
        public async Task<IActionResult> RepTransaccionesEntreSucursalesTable(DataTableAjaxRequest dataTableRequest, DateTime? fecInicio, DateTime? fecFinal, int tipoTransa, int sucursal, string nombreSucursal)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            var dataTable = dataTableRequest.GetProcessed();
            IQueryable<TransaccionV> model = _context.TransaccionV.Where(t => t.Estado == 0);

            //IQueryable<DatosGeneralesColaborador>  = _context.DatosGeneralesColaborador;
            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();


            //Filtros personalizados
            if (sucursal != 0 && tipoTransa != 0)
            {
                //    Si tanto sucursal como cajero están seleccionados
                model = model.Where(a => a.Sucursal == sucursal && a.TipoTransaccionId == tipoTransa);
            }
            if (sucursal != 0 && tipoTransa == 0)
            {
                // Solo filtrar por sucursal
                model = model.Where(a => a.Sucursal == sucursal);
            }
            if (sucursal == 0 && tipoTransa != 0)
            {
                // Solo filtrar por tipo de transaccion
                model = model.Where(a => a.TipoTransaccionId == tipoTransa);
            }

            if (fecInicio != null && fecFinal != null)
            {
                model = model.Where(a => a.FechaTransaccion.Date >= fecInicio && a.FechaTransaccion.Date <= fecFinal);
            }
            //Aplicar filtro por sucursal
            model = RestriccionesHelper.AplicarRestricciones(
              model,
              _applicationUser.UsuarioLogeado,
              data => data.Where(a => a.Sucursal == usuarioLogeado.Sucursal),
              data => data.Where(a => idsSucursales.Contains(a.Sucursal)),
              data => data.Where(a => a.CreadoPorId == usuarioLogeado.Id));

            return Json(await model.GetPaginatedForDataTable(dataTable,
                    x => x.Id == int.Parse(dataTable.Search) || x.TipodeTransaccion.Contains(dataTable.Search),
                    filterSummary: x => x.IdMoneda == 2 ? x.MontoTransaccion : 0,
                    filterSummary2: x => x.IdMoneda == 1 ? x.MontoTransaccion : 0));

        }
        public async Task<IActionResult> ObtenerTransaccionesInactivas(DataTableAjaxRequest dataTableRequest, DateTime? fecInicio, DateTime? fecFinal, int tipoTransa, int sucursal)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            var dataTable = dataTableRequest.GetProcessed();
            IQueryable<TransaccionesAnuladasV> model = _context.TransaccionesAnuladasV.Where(a => a.FechaTransaccion.Date >= fecInicio.Value.Date && a.FechaTransaccion.Date <= fecFinal.Value.Date);

            model = RestriccionesHelper.AplicarRestricciones(
                model,
                _applicationUser.UsuarioLogeado,
                model => model.Where(m => m.IdSucursal == _applicationUser.UsuarioLogeado.IdSucursal),
                model => model.Where(m => idsSucursales.Contains(m.IdSucursal)));

            if (sucursal != 0)
                model = model.Where(a => a.IdSucursal == sucursal);

            if (tipoTransa != 0)
                model = model.Where(a => a.TipoTransaccionId == tipoTransa);

            return Json(await model.GetPaginatedForDataTable(dataTable,
                        x => x.IdBitacora == int.Parse(dataTable.Search) || x.NombreColaborador.Contains(dataTable.Search)));
        }


        public async Task<IActionResult> ExcelHistorialTransaccionesActivas(int sucursalId, int tipoTransaccionId, DateTime? fecInicio, DateTime? fecFinal)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            List<TransaccionV> cordoba;
            List<TransaccionV> dolares;

            using var package = new ExcelPackage();

            var query = _context.TransaccionV
                .Where(a => a.FechaTransaccion.Date >= fecInicio.Value.Date && a.FechaTransaccion.Date <= fecFinal.Value.Date && a.Estado == 0)
                .AsQueryable();

            query = RestriccionesHelper.AplicarRestricciones(
                query,
                _applicationUser.UsuarioLogeado,
                query => query.Where(q => q.Sucursal == _applicationUser.UsuarioLogeado.IdSucursal),
                query => query.Where(q => idsSucursales.Contains(q.Sucursal)),
                query => query.Where(q => q.IdColaborador == _applicationUser.UsuarioLogeado.Id));

            if (sucursalId != 0)
                query = query.Where(a => a.Sucursal == sucursalId);

            if (tipoTransaccionId != 0)
                query = query.Where(a => a.TipoTransaccionId == tipoTransaccionId);

            var data = await query
                .OrderBy(a => a.FechaTransaccion.Date)
                .ThenBy(a => a.NombreSucursal)
                .ToListAsync();

            cordoba = data.Where(x => x.IdMoneda == 2).ToList();
            dolares = data.Where(x => x.IdMoneda == 1).ToList();

            // Crear la primera hoja (montos en córdobas)
            using ExcelWorksheet sheet = package.Workbook.Worksheets.Add("Transacciones en cordobas");
            using ExcelWorksheet sheet1 = package.Workbook.Worksheets.Add("Transacciones en dolares");

            sheet.Cells["A2"].Value = $"REPORTE DE TRANSACCIONES ACTIVAS - GENERADO EL {DateTime.Now:dd/MM/yyyy hh:mm tt}";
            var range = sheet.Cells["A4"].LoadFromCollection(cordoba, true, TableStyles.Light20);
            var table = sheet.Tables.FirstOrDefault();

            sheet1.Cells["A2"].Value = $"REPORTE DE TRANSACCIONES ACTIVAS - GENERADO EL {DateTime.Now:dd/MM/yyyy hh:mm tt}";
            var range1 = sheet1.Cells["A4"].LoadFromCollection(dolares, true, TableStyles.Light20);
            var table1 = sheet1.Tables.FirstOrDefault();

            if (table is not null)
            {
                int[] numberColumns = new[] { 10 };
                int[] dateColumns = new[] { 11, 19 };
                table.ShowTotal = true;

                ExcelHelper.SetColumnsFormat(sheet, table, numberColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheet, table, dateColumns, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
            }
            int horaColumnIndex = 12; // Columna de la hora

            foreach (var cell in sheet.Cells[4, horaColumnIndex])
            {
                if (DateTime.TryParse(cell.Text, out DateTime hora))
                {
                    cell.Value = hora;
                    cell.Style.Numberformat.Format = "hh:mm AM/PM";
                }
            }
            if (table1 is not null)
            {
                int[] numberColumns = new[] { 10 };
                int[] dateColumns = new[] { 11, 19 };
                table1.ShowTotal = true;

                ExcelHelper.SetColumnsFormat(sheet1, table1, numberColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheet1, table1, dateColumns, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
            }
            int horaColumnIndex2 = 12; // Columna de la hora

            foreach (var cell in sheet1.Cells[4, horaColumnIndex2, 12, horaColumnIndex])
            {
                if (DateTime.TryParse(cell.Text, out DateTime hora))
                {
                    cell.Value = hora;
                    cell.Style.Numberformat.Format = "hh:mm AM/PM";
                }
            }
            sheet.Cells[range.Address].AutoFitColumns();
            sheet1.Cells[range1.Address].AutoFitColumns();
            return File(new MemoryStream(package.GetAsByteArray()), MimeType.EXCEL, $"Reporte_Transacciones_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");


        }
        public async Task<IActionResult> ExcelHistorialTransaccionesAnuladas(int sucursalId, int tipoTransaccionId, DateTime? fecInicio, DateTime? fecFinal)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            List<TransaccionesAnuladasV> inactivas = new();

            using var package = new ExcelPackage();

            var query = _context.TransaccionesAnuladasV
                .Where(a => a.FechaTransaccion.Date >= fecInicio.Value.Date && a.FechaTransaccion.Date <= fecFinal.Value.Date)
                .AsQueryable();

            query = RestriccionesHelper.AplicarRestricciones(
                query,
                _applicationUser.UsuarioLogeado,
               query => query.Where(q => q.IdSucursal == _applicationUser.UsuarioLogeado.IdSucursal),
               query => query.Where(q => idsSucursales.Contains(q.IdSucursal)));

            if (sucursalId != 0)
                query = query.Where(a => a.IdSucursal == sucursalId);

            if (tipoTransaccionId != 0)
                query = query.Where(a => a.TipoTransaccionId == tipoTransaccionId);

            inactivas = await query
                    .OrderBy(a => a.FechaTransaccion.Date)
                    .ThenBy(a => a.FechaAnulacion)
                    .ToListAsync();

            using ExcelWorksheet sheet2 = package.Workbook.Worksheets.Add("Transacciones Inactivas");

            sheet2.Cells["A2"].Value = $"REPORTE DE TRANSACCIONES INACTIVAS - GENERADO EL {DateTime.Now:dd/MM/yyyy hh:mm tt}";
            var range2 = sheet2.Cells["A4"].LoadFromCollection(inactivas, true, TableStyles.Light20);
            var table2 = sheet2.Tables.FirstOrDefault();

            if (table2 is not null)
            {
                int[] numberColumns = new[] { 8 }; // Monto
                int[] dateColumns = new[] { 9, 11 }; // Fecha Anulación y Fecha Transacción
                table2.ShowTotal = true;

                ExcelHelper.SetColumnsFormat(sheet2, table2, numberColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheet2, table2, dateColumns, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);

            }
            int horaColumnIndex = 8; // Columna de la hora

            foreach (var cell in sheet2.Cells[4, horaColumnIndex, 8 + inactivas.Count, horaColumnIndex])
            {
                if (DateTime.TryParse(cell.Text, out DateTime hora))
                {
                    cell.Value = hora;
                    cell.Style.Numberformat.Format = "hh:mm AM/PM";
                }
            }
            sheet2.Cells[range2.Address].AutoFitColumns();
            return File(new MemoryStream(package.GetAsByteArray()), MimeType.EXCEL, $"Reporte_Transacciones_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");

        }
        public async Task<IActionResult> GuardarTransaccion(int CajaOrigenId, int CajaDestinoId, decimal Monto, int Moneda, string Descripcion, string Referencia, DateTime FechaTransaccion)
        {
            FechaTransaccion = DateTime.Now;
            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                 .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower()))
                 .FirstOrDefaultAsync();
            try
            {
                var cajaOrigen = await _context.Cajas
                    .Where(c => c.Id == CajaOrigenId)
                    .FirstOrDefaultAsync();

                if (cajaOrigen == null)
                {
                    return Json(new { success = false, message = "La sucursal de origen no tiene una caja asociada." });
                }

                if (cajaOrigen == null || cajaOrigen.IdEstado != 1)
                {
                    return Json(new { success = false, message = "La caja de origen no está activa o esta cerrada." });
                }

                // Validar caja de destino
                var cajaDestino = await _context.Cajas
                    .Where(c => c.Id == CajaDestinoId)
                    .FirstOrDefaultAsync();

                if (cajaDestino == null || cajaDestino.IdEstado != 1)
                {
                    return Json(new { success = false, message = "La caja de destino no está activa o esta cerrada." });
                }

                // Verificar si el monto a transferir es mayor que el balance disponible
                decimal balanceDisponible = Moneda == 2
                  ? Convert.ToDecimal(cajaOrigen.Balance)
                  : Convert.ToDecimal(cajaOrigen.BalanceDolares);

                if (Monto > balanceDisponible)
                {
                    return Json(new { success = false, message = "El monto a transferir excede al disponible en la caja." });
                }

                var sqlParameters = new[]
                {

                    new Microsoft.Data.SqlClient.SqlParameter
                    {
                        ParameterName = "MontoTransaccion",
                        Value = Monto,
                        SqlDbType = System.Data.SqlDbType.Decimal
                    },
                     new Microsoft.Data.SqlClient.SqlParameter
                    {
                        ParameterName = "IdMoneda",
                        Value = Moneda,
                        SqlDbType = System.Data.SqlDbType.Int
                    },
                    new Microsoft.Data.SqlClient.SqlParameter
                    {
                        ParameterName = "Descripcion",
                        Value = Descripcion,
                        SqlDbType = System.Data.SqlDbType.VarChar
                    },
                    new Microsoft.Data.SqlClient.SqlParameter
                    {
                        ParameterName = "Referencia",
                        Value = Referencia,
                        SqlDbType = System.Data.SqlDbType.VarChar
                    },
                    new Microsoft.Data.SqlClient.SqlParameter
                    {
                        ParameterName = "FechaTransaccion",
                        Value = FechaTransaccion,
                        SqlDbType = System.Data.SqlDbType.DateTime
                    },
                    new Microsoft.Data.SqlClient.SqlParameter
                    {
                        ParameterName = "@IdOrigenCaja",
                        Value = CajaOrigenId,
                        SqlDbType = System.Data.SqlDbType.Int
                    },
                    new Microsoft.Data.SqlClient.SqlParameter
                    {
                        ParameterName = "@IdDestinoCaja",
                        Value = CajaDestinoId,
                        SqlDbType = System.Data.SqlDbType.Int
                    },
                    new Microsoft.Data.SqlClient.SqlParameter
                    {
                        ParameterName = "@UsuarioId",
                        Value = this._userLoggedId,
                        SqlDbType = System.Data.SqlDbType.UniqueIdentifier
                    }
                };
                var result = await _context.Database.ExecuteSqlRawAsync("EXEC [Caja].[CrearTransaccionEntreSucursales] @MontoTransaccion,@IdMoneda,@Descripcion,@Referencia,@FechaTransaccion,@IdOrigenCaja,@IdDestinoCaja,@UsuarioId", sqlParameters);
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al ejecutar la accion de usuario");
                return Json(new { success = false, message = "Ocurrio un error al guardar los datos" });
            }
        }
        public async Task<IActionResult> ObtenerInformacionCaja(int IdCaja)
        {
            Cajas cajas = new();
            cajas = await _context.Cajas.Where(x => x.Id == IdCaja).FirstOrDefaultAsync();
            return Json(new
            {
                success = true,
                data = cajas
            });
        }


        //[HttpPost]
        //public async Task<IActionResult> ObtenerCajerosPorSucursal(int SucursalId)
        //{
        //    var tipos = await _context.TipoTransaccion
        //    .Where(c => c.Id == SucursalId && c.Id == (int)EnumPuestos.Cajero)
        //    .Select(c => new { c.Id, NombreCompleto = c.Nombres + " " + c.Apellidos })
        //    .OrderBy(c => c.NombreCompleto)
        //    .ToListAsync();

        //    if (cajeros == null)
        //    {
        //        return Json(new { success = false, message = "No hay cajeros disponibles para esta sucursal." });
        //    }


        //    return Json(cajeros);
        //}

        public async Task<IActionResult> EliminarTransaccionCajaCaja(int id)
        {
            try
            {

                await _context.Procedures.sp_anularTransaccioncajacajaAsync(id, this._userLoggedId);


                return Json(new { success = true, message = "Transacción anulada correctamente." });
            }
            catch (SqlException ex) when (ex.Number == 50001)
            {
                return Json(new { success = false, message = "La transaccion debe ser del dia actual." }); // Mensaje: Solo transacciones del día actual
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al anular la transacción.");
                return Json(new { success = false, message = "La transaccion debe ser del dia actual." });
            }
        }

    }
}
