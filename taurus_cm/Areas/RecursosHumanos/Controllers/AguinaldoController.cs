using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using OfficeOpenXml.Table;
using DrawingColor = System.Drawing.Color;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Component.RecursosHumanos;
using taurus_cm.DataAccess.RecursosHumanos;
using taurus_cm.Models.RecursosHumanos.ViewModel;
using taurus_cm.Utils;
using taurus_data.Models.Database;

using System.IO.Compression;

namespace taurus_cm.Areas.RecursosHumanos.Controllers
{
    [SecurityFilter(actionName: "")]
    [Area("RecursosHumanos")]
    public class AguinaldoController : BaseController
    {
        private const decimal SalarioMinimoAguinaldo = 13848.23m;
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
                return await DescargarExcelDetalle(lista, id, sucursalId);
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

        private async Task<IActionResult> DescargarExcelDetalle(List<AguinaldoDetalleViewModel> lista, int aguinaldoId, int? sucursalId)
        {
            var institucion = await _context.DatosInstitucion
                .AsNoTracking()
                .Select(x => new { x.Logo })
                .FirstOrDefaultAsync();

            var logo = institucion?.Logo;
            var gruposSucursal = lista
                .GroupBy(x => string.IsNullOrWhiteSpace(x.Sucursal) ? "Sin sucursal" : x.Sucursal)
                .OrderBy(x => x.Key)
                .ToList();

            using var zipStream = new MemoryStream();
            using (var zip = new ZipArchive(zipStream, ZipArchiveMode.Create, leaveOpen: true))
            {
                foreach (var grupo in gruposSucursal)
                {
                    var filas = grupo.OrderBy(x => x.NombreEmpleado).ToList();
                    using var package = CrearPaqueteAguinaldoSucursal(filas, grupo.Key, aguinaldoId, logo);
                    var entry = zip.CreateEntry(CrearNombreArchivo($"{grupo.Key}.xlsx"), System.IO.Compression.CompressionLevel.Fastest);
                    using var entryStream = entry.Open();
                    var contenido = package.GetAsByteArray();
                    entryStream.Write(contenido, 0, contenido.Length);
                }

                if (gruposSucursal.Count == 0)
                {
                    using var package = new ExcelPackage();
                    CrearHojaSinDatos(package, "Sin datos", "No hay registros disponibles para exportar.");
                    ExcelProtectionHelper.ProtegerLibroSoloLectura(package);
                    var entry = zip.CreateEntry($"Detalle_Aguinaldo_{aguinaldoId}.xlsx", System.IO.Compression.CompressionLevel.Fastest);
                    using var entryStream = entry.Open();
                    var contenido = package.GetAsByteArray();
                    entryStream.Write(contenido, 0, contenido.Length);
                }
            }

            var sufijoSucursal = sucursalId.HasValue ? $"_Sucursal_{sucursalId.Value}" : string.Empty;
            return File(zipStream.ToArray(), "application/zip", $"Detalle_Aguinaldo_{aguinaldoId}{sufijoSucursal}.zip");
        }

        private static ExcelPackage CrearPaqueteAguinaldoSucursal(
            List<AguinaldoDetalleViewModel> filas,
            string sucursal,
            int aguinaldoId,
            byte[]? logo)
        {
            var package = new ExcelPackage();
            var filasSalarioBase = filas.Where(x => x.SalarioBase >= SalarioMinimoAguinaldo).ToList();
            var filasSalarioMenor = filas.Where(x => x.SalarioBase < SalarioMinimoAguinaldo).ToList();

            CrearHojaAguinaldoBase(package, filasSalarioBase, sucursal, aguinaldoId, logo);
            CrearHojaAguinaldoBase(package, filasSalarioMenor, sucursal, aguinaldoId, logo, true);
            CrearHojaAguinaldoCompleto(package, filas, sucursal, aguinaldoId, logo);

            if (!package.Workbook.Worksheets.Any())
                CrearHojaSinDatos(package, "Sin datos", "No hay registros disponibles para exportar.");

            ExcelProtectionHelper.ProtegerLibroSoloLectura(package);
            return package;
        }

        private static string CrearNombreArchivo(string nombre)
        {
            var invalidos = Path.GetInvalidFileNameChars();
            var limpio = string.Join(" ", (nombre ?? "Sucursal.xlsx")
                .Split(invalidos, StringSplitOptions.RemoveEmptyEntries))
                .Trim();

            return string.IsNullOrWhiteSpace(limpio) ? "Sucursal.xlsx" : limpio;
        }

        private static bool CrearHojaAguinaldoBase(
            ExcelPackage package,
            List<AguinaldoDetalleViewModel> filas,
            string sucursal,
            int aguinaldoId,
            byte[]? logo,
            bool salarioMenorMinimo = false)
        {
            if (!filas.Any())
                return false;

            const int totalColumns = 12;
            var prefijoHoja = salarioMenorMinimo ? "Salario menor minimo" : "Base";
            var titulo = salarioMenorMinimo
                ? "PAGO DE AGUINALDO - SALARIO MENOR AL MINIMO"
                : "PAGO DE AGUINALDO CORRESPONDIENTE AL AÑO";
            var sheet = package.Workbook.Worksheets.Add(CrearNombreHoja(package, $"{prefijoHoja} - {sucursal}"));
            CrearEncabezadoAguinaldo(sheet, logo, $"{titulo} {ObtenerAnioAguinaldo(filas, aguinaldoId)} - {sucursal}", totalColumns);

            var headers = new[]
            {
                "Nombres y Apellidos",
                "Codigo",
                "Codigo INSS",
                "Cargo",
                "Sucursal",
                "Fecha de Ingreso",
                "Dia de Corte",
                "Salario Basico",
                "Adelantos",
                "Aguinaldo",
                "Neto a Recibir",
                "Firma"
            };

            EscribirEncabezados(sheet, headers, 5);

            var row = 6;
            foreach (var item in filas)
            {
                var totalBase = CalcularBaseAguinaldo(item);
                var adelantoBase = Math.Min(item.AdelantoAguinaldo, totalBase);
                var netoBase = Math.Max(totalBase - adelantoBase, 0);

                sheet.Cells[row, 1].Value = item.NombreEmpleado;
                sheet.Cells[row, 2].Value = item.CodigoEmpleado;
                sheet.Cells[row, 3].Value = item.CodigoInss;
                sheet.Cells[row, 4].Value = item.Cargo;
                sheet.Cells[row, 5].Value = item.Sucursal;
                sheet.Cells[row, 6].Value = item.FechaIngreso;
                sheet.Cells[row, 7].Value = item.FechaCorte;
                sheet.Cells[row, 8].Value = item.SalarioBase;
                sheet.Cells[row, 9].Value = adelantoBase;
                sheet.Cells[row, 10].Value = totalBase;
                sheet.Cells[row, 11].Value = netoBase;
                sheet.Cells[row, 12].Value = string.Empty;
                row++;
            }

            CrearTablaAguinaldo(package, sheet, row - 1, totalColumns, salarioMenorMinimo ? "TablaSalarioMenorAguinaldo" : "TablaBaseAguinaldo");
            AplicarFormatoAguinaldo(sheet, row, totalColumns, new[] { 8, 9, 10, 11 }, 11);
            CrearFirmasAguinaldo(sheet, row + 5, totalColumns);
            return true;
        }

        private static bool CrearHojaAguinaldoCompleto(
            ExcelPackage package,
            List<AguinaldoDetalleViewModel> filas,
            string sucursal,
            int aguinaldoId,
            byte[]? logo)
        {
            if (!filas.Any())
                return false;

            const int totalColumns = 15;
            var sheet = package.Workbook.Worksheets.Add(CrearNombreHoja(package, $"Completo - {sucursal}"));
            CrearEncabezadoAguinaldo(sheet, logo, $"PAGO DE AGUINALDO CORRESPONDIENTE AL AÑO {ObtenerAnioAguinaldo(filas, aguinaldoId)} - {sucursal}", totalColumns);

            var headers = new[]
            {
                "Nombres y Apellidos",
                "Codigo",
                "Codigo INSS",
                "Cargo",
                "Sucursal",
                "Fecha de Ingreso",
                "Dia de Corte",
                "Salario Basico",
                "Viatico",
                "Comision Mas Alta",
                "Aguinaldo",
                "Salario Mas Alto",
                "Adelanto",
                "Neto a Recibir",
                "Firma"
            };

            EscribirEncabezados(sheet, headers, 5);

            var row = 6;
            foreach (var item in filas)
            {
                sheet.Cells[row, 1].Value = item.NombreEmpleado;
                sheet.Cells[row, 2].Value = item.CodigoEmpleado;
                sheet.Cells[row, 3].Value = item.CodigoInss;
                sheet.Cells[row, 4].Value = item.Cargo;
                sheet.Cells[row, 5].Value = item.Sucursal;
                sheet.Cells[row, 6].Value = item.FechaIngreso;
                sheet.Cells[row, 7].Value = item.FechaCorte;
                sheet.Cells[row, 8].Value = item.SalarioBase;
                sheet.Cells[row, 9].Value = item.Viatico;
                sheet.Cells[row, 10].Value = item.ComisionMasAlta;
                sheet.Cells[row, 11].Value = item.MontoAguinaldo;
                sheet.Cells[row, 12].Value = item.SalarioPromedio;
                sheet.Cells[row, 13].Value = item.AdelantoAguinaldo;
                sheet.Cells[row, 14].Value = item.NetoPagar;
                sheet.Cells[row, 15].Value = string.Empty;
                row++;
            }

            CrearTablaAguinaldo(package, sheet, row - 1, totalColumns, "TablaCompletoAguinaldo");
            AplicarFormatoAguinaldo(sheet, row, totalColumns, new[] { 8, 9, 10, 11, 12, 13, 14 }, 14);
            CrearFirmasAguinaldo(sheet, row + 5, totalColumns);
            return true;
        }

        private static decimal CalcularBaseAguinaldo(AguinaldoDetalleViewModel item)
        {
            return Math.Round((item.SalarioBase / 12m) * item.MesesLaborados, 2);
        }

        private static int ObtenerAnioAguinaldo(List<AguinaldoDetalleViewModel> filas, int aguinaldoId)
        {
            var fechaCorte = filas.Select(x => x.FechaCorte).FirstOrDefault();
            return fechaCorte == default ? aguinaldoId : fechaCorte.Year;
        }

        private static void CrearEncabezadoAguinaldo(ExcelWorksheet sheet, byte[]? logo, string titulo, int totalColumns)
        {
            sheet.Row(1).Height = 34;
            sheet.Row(2).Height = 34;
            sheet.Row(3).Height = 24;

            if (logo != null && logo.Length > 0)
            {
                try
                {
                    using var stream = new MemoryStream(logo);
                    var picture = sheet.Drawings.AddPicture("LogoEmpresa", stream);
                    picture.SetPosition(0, 6, 0, 6);
                    picture.SetSize(180, 60);
                }
                catch
                {
                    sheet.Cells[1, 1].Value = "LOGO";
                }
            }

            sheet.Cells[2, 2, 3, totalColumns].Merge = true;
            sheet.Cells[2, 2].Value = titulo.ToUpperInvariant();
            sheet.Cells[2, 2].Style.Font.Bold = true;
            sheet.Cells[2, 2].Style.Font.Size = 13;
            sheet.Cells[2, 2].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            sheet.Cells[2, 2].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
            sheet.Cells[1, 1, 3, totalColumns].Style.Fill.PatternType = ExcelFillStyle.Solid;
            sheet.Cells[1, 1, 3, totalColumns].Style.Fill.BackgroundColor.SetColor(DrawingColor.FromArgb(252, 228, 214));
        }

        private static void EscribirEncabezados(ExcelWorksheet sheet, string[] headers, int row)
        {
            for (var i = 0; i < headers.Length; i++)
                sheet.Cells[row, i + 1].Value = headers[i];
        }

        private static void CrearTablaAguinaldo(ExcelPackage package, ExcelWorksheet sheet, int lastDataRow, int totalColumns, string prefijoTabla)
        {
            var table = sheet.Tables.Add(sheet.Cells[5, 1, lastDataRow, totalColumns], CrearNombreTablaAguinaldo(package, prefijoTabla, sheet.Name));
            table.TableStyle = TableStyles.Medium2;
            table.ShowFilter = true;
            table.ShowTotal = true;

            if (table.Columns.Count == 0)
                return;

            table.Columns[0].TotalsRowLabel = "TOTAL";
            foreach (var column in table.Columns)
            {
                if (column.Name.Contains("Salario", StringComparison.OrdinalIgnoreCase)
                    || column.Name.Contains("Viatico", StringComparison.OrdinalIgnoreCase)
                    || column.Name.Contains("Comision", StringComparison.OrdinalIgnoreCase)
                    || column.Name.Equals("Total", StringComparison.OrdinalIgnoreCase)
                    || column.Name.Equals("Aguinaldo", StringComparison.OrdinalIgnoreCase)
                    || column.Name.Contains("Adelantos", StringComparison.OrdinalIgnoreCase)
                    || column.Name.Contains("Neto", StringComparison.OrdinalIgnoreCase))
                {
                    column.TotalsRowFunction = RowFunctions.Sum;
                }
            }
        }

        private static void AplicarFormatoAguinaldo(ExcelWorksheet sheet, int totalRow, int totalColumns, int[] moneyColumns, int netoColumn)
        {
            sheet.Cells[5, 1, 5, totalColumns].Style.Font.Bold = true;
            sheet.Cells[5, 1, 5, totalColumns].Style.Font.Color.SetColor(DrawingColor.Black);
            sheet.Cells[5, 1, 5, totalColumns].Style.Fill.PatternType = ExcelFillStyle.Solid;
            sheet.Cells[5, 1, 5, totalColumns].Style.Fill.BackgroundColor.SetColor(DrawingColor.FromArgb(221, 235, 247));
            sheet.Cells[5, 1, totalRow, totalColumns].Style.Border.Top.Style = ExcelBorderStyle.Thin;
            sheet.Cells[5, 1, totalRow, totalColumns].Style.Border.Left.Style = ExcelBorderStyle.Thin;
            sheet.Cells[5, 1, totalRow, totalColumns].Style.Border.Right.Style = ExcelBorderStyle.Thin;
            sheet.Cells[5, 1, totalRow, totalColumns].Style.Border.Bottom.Style = ExcelBorderStyle.Thin;

            sheet.Cells[6, 6, totalRow, 7].Style.Numberformat.Format = "dd/mm/yyyy";
            foreach (var column in moneyColumns)
                sheet.Cells[6, column, totalRow, column].Style.Numberformat.Format = "#,##0.00";

            sheet.Cells[totalRow, 1, totalRow, totalColumns].Style.Font.Bold = true;
            sheet.Cells[totalRow, 1, totalRow, totalColumns].Style.Fill.PatternType = ExcelFillStyle.Solid;
            sheet.Cells[totalRow, 1, totalRow, totalColumns].Style.Fill.BackgroundColor.SetColor(DrawingColor.FromArgb(221, 235, 247));
            sheet.Cells[6, netoColumn, totalRow - 1, netoColumn].Style.Fill.PatternType = ExcelFillStyle.Solid;
            sheet.Cells[6, netoColumn, totalRow - 1, netoColumn].Style.Fill.BackgroundColor.SetColor(DrawingColor.FromArgb(226, 239, 218));
            sheet.Cells[6, netoColumn, totalRow - 1, netoColumn].Style.Font.Color.SetColor(DrawingColor.FromArgb(0, 97, 0));
            sheet.Cells[6, 1, totalRow, totalColumns].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            sheet.Cells[6, 1, totalRow, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Left;
            sheet.Cells[1, 1, totalRow, totalColumns].Style.VerticalAlignment = ExcelVerticalAlignment.Center;

            sheet.Column(1).Width = 34;
            sheet.Column(totalColumns).Width = 28;
            for (var column = 2; column < totalColumns; column++)
                sheet.Column(column).AutoFit();
        }

        private static void CrearFirmasAguinaldo(ExcelWorksheet sheet, int row, int totalColumns)
        {
            var primeraFirma = Math.Max(2, totalColumns / 4);
            var segundaFirma = Math.Max(primeraFirma + 3, totalColumns / 2);
            var terceraFirma = Math.Max(segundaFirma + 3, totalColumns - 2);

            sheet.Cells[row, primeraFirma, row, primeraFirma + 1].Style.Border.Top.Style = ExcelBorderStyle.Thin;
            sheet.Cells[row, segundaFirma, row, segundaFirma + 1].Style.Border.Top.Style = ExcelBorderStyle.Thin;
            sheet.Cells[row, terceraFirma, row, terceraFirma + 1].Style.Border.Top.Style = ExcelBorderStyle.Thin;
            sheet.Cells[row + 1, primeraFirma, row + 1, primeraFirma + 1].Merge = true;
            sheet.Cells[row + 1, segundaFirma, row + 1, segundaFirma + 1].Merge = true;
            sheet.Cells[row + 1, terceraFirma, row + 1, terceraFirma + 1].Merge = true;
            sheet.Cells[row + 1, primeraFirma].Value = "ELABORADO POR RRHH";
            sheet.Cells[row + 1, segundaFirma].Value = "REVISADO POR CONTABILIDAD";
            sheet.Cells[row + 1, terceraFirma].Value = "AUTORIZADO POR GERENTE GENERAL";
            sheet.Cells[row + 1, primeraFirma, row + 1, terceraFirma + 1].Style.Font.Bold = true;
            sheet.Cells[row + 1, primeraFirma, row + 1, terceraFirma + 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            AgregarFirmaAguinaldo(sheet, row, 3, "firma3-Karlita.png", "FirmaKarlita");
            AgregarFirmaAguinaldo(sheet, row, 6, "firma2-Valeska.png", "FirmaValeska");
            AgregarFirmaAguinaldo(sheet, row, 10, "firma1-Wilfredo.png", "FirmaWilfredo");
        }

        private static void AgregarFirmaAguinaldo(
            ExcelWorksheet sheet,
            int filaFirma,
            int columnaFirma,
            string nombreArchivo,
            string nombre)
        {
            var ruta = Path.Combine(Directory.GetCurrentDirectory(), "Templates", "Firmas", nombreArchivo);
            if (!System.IO.File.Exists(ruta))
                return;

            using var stream = System.IO.File.OpenRead(ruta);
            var picture = sheet.Drawings.AddPicture(nombre, stream);
            picture.SetPosition(Math.Max(0, filaFirma - 4), 0, Math.Max(0, columnaFirma - 1), 2);
            picture.SetSize(165, 70);
        }

        private static string CrearNombreHoja(ExcelPackage package, string nombreBase)
        {
            var nombre = SanitizarNombreHoja(nombreBase);
            var candidato = nombre;
            var contador = 2;

            while (package.Workbook.Worksheets.Any(x => x.Name.Equals(candidato, StringComparison.OrdinalIgnoreCase)))
            {
                var sufijo = $" {contador}";
                var longitudBase = Math.Min(nombre.Length, 31 - sufijo.Length);
                candidato = nombre[..longitudBase] + sufijo;
                contador++;
            }

            return candidato;
        }

        private static string SanitizarNombreHoja(string nombre)
        {
            var invalidos = new[] { '[', ']', '*', '?', '/', '\\', ':' };
            var limpio = string.Join(" ", (nombre ?? "Hoja")
                .Split(invalidos, StringSplitOptions.RemoveEmptyEntries))
                .Trim();

            if (string.IsNullOrWhiteSpace(limpio))
                limpio = "Hoja";

            return limpio.Length > 31 ? limpio[..31] : limpio;
        }

        private static string CrearNombreTablaAguinaldo(ExcelPackage package, string prefijo, string nombreHoja)
        {
            var nombre = new string($"{prefijo}_{nombreHoja}"
                .Select(ch => char.IsLetterOrDigit(ch) ? ch : '_')
                .ToArray());

            if (char.IsDigit(nombre[0]))
                nombre = "T_" + nombre;

            nombre = nombre.Length > 60 ? nombre[..60] : nombre;
            var candidato = nombre;
            var contador = 2;

            while (package.Workbook.Worksheets
                .SelectMany(x => x.Tables)
                .Any(x => x.Name.Equals(candidato, StringComparison.OrdinalIgnoreCase)))
            {
                candidato = $"{nombre}_{contador}";
                contador++;
            }

            return candidato;
        }

        private static void CrearHojaSinDatos(ExcelPackage package, string nombreHoja, string mensaje)
        {
            var sheet = package.Workbook.Worksheets.Add(CrearNombreHoja(package, nombreHoja));
            sheet.Cells["A1"].Value = mensaje;
            sheet.Cells["A1"].Style.Font.Bold = true;
            sheet.Cells["A1"].Style.Font.Size = 14;
            sheet.Cells["A1"].AutoFitColumns();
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
