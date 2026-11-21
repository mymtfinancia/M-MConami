using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using OfficeOpenXml.Table;
using System.IO.Compression;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.DataAccess.RecursosHumanos;
using taurus_cm.Models.RecursosHumanos.ViewModel;
using taurus_cm.Utils;
using taurus_data.Interfaces;
using taurus_data.Models.Database;

namespace taurus_cm.Areas.RecursosHumanos.Controllers
{
    [SecurityFilter(actionName: "")]
    [Area("RecursosHumanos")]
    public class AdelantoAguinaldoController : BaseController
    {
        private readonly AdelantoAguinaldoDataAccess _adelantoAguinaldoDataAccess;
        private readonly credit_managerContext _context;

        public AdelantoAguinaldoController(
            credit_managerContext context,
            IConfiguration configuration,
            IHttpContextAccessor httpContextAccessor,
            IApplicationUser applicationUser) : base(httpContextAccessor, configuration)
        {
            _context = context;
            _adelantoAguinaldoDataAccess = new AdelantoAguinaldoDataAccess(context, applicationUser);
        }

        public async Task<IActionResult> Index(int? anio = null, int? sucursalTrabajoId = null)
        {
            ViewBag.Title = "Adelanto de aguinaldo";
            ViewBag.SucursalTrabajoId = sucursalTrabajoId;

            var modelo = await _adelantoAguinaldoDataAccess.ObtenerIndexAsync(anio, sucursalTrabajoId);
            return View(modelo);
        }

        [HttpGet]
        [SecurityFilter("Index")]
        public async Task<IActionResult> ExportarAprobadas(int anio, int? sucursalTrabajoId = null)
        {
            if (!PuedeDescargarRecurso())
                return Forbid();

            var filas = await _adelantoAguinaldoDataAccess
                .ObtenerSolicitudesAprobadasExportAsync(anio, sucursalTrabajoId);

            var logo = await _context.DatosInstitucion
                .AsNoTracking()
                .Select(x => x.Logo)
                .FirstOrDefaultAsync();
            var grupos = filas
                .GroupBy(x => string.IsNullOrWhiteSpace(x.Sucursal) ? "Sin sucursal" : x.Sucursal)
                .OrderBy(x => x.Key)
                .ToList();

            byte[] CrearExcelSucursal(IGrouping<string, AdelantoAguinaldoSolicitudViewModel> grupo)
            {
                using var package = new ExcelPackage();
                var nombreHoja = CrearNombreHoja(grupo.Key, package);
                var hoja = package.Workbook.Worksheets.Add(nombreHoja);
                hoja.Cells[2, 3].Value = $"ADELANTO DE AGUINALDO - {anio}";
                hoja.Cells[3, 3].Value = $"Sucursal: {grupo.Key}";
                if (logo is { Length: > 0 })
                {
                    using var stream = new MemoryStream(logo);
                    var imagen = hoja.Drawings.AddPicture("LogoInstitucion", stream);
                    imagen.SetPosition(0, 5, 0, 5);
                    imagen.SetSize(125, 55);
                }
                var encabezados = new[]
                {
                    "Nombre", "Codigo empleado", "Codigo INSS", "Fecha solicitud",
                    "Monto aprobado", "Aprobado por", "Recibido por"
                };

                for (var columna = 0; columna < encabezados.Length; columna++)
                    hoja.Cells[5, columna + 1].Value = encabezados[columna];

                var fila = 6;
                foreach (var item in grupo)
                {
                    hoja.Cells[fila, 1].Value = item.NombreEmpleado;
                    hoja.Cells[fila, 2].Value = item.CodigoEmpleado;
                    hoja.Cells[fila, 3].Value = item.CodigoInss;
                    hoja.Cells[fila, 4].Value = item.FechaSolicitud;
                    hoja.Cells[fila, 5].Value = item.MontoSolicitado;
                    hoja.Cells[fila, 6].Value = item.AprobadoPor;
                    fila++;
                }

                hoja.Cells[2, 3, 2, 7].Merge = true;
                hoja.Cells[3, 3, 3, 7].Merge = true;
                hoja.Cells[2, 3, 3, 7].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                hoja.Cells[2, 3].Style.Font.Bold = true;
                hoja.Cells[2, 3].Style.Font.Size = 16;
                hoja.Cells[3, 3].Style.Font.Italic = true;
                using (var encabezado = hoja.Cells[5, 1, 5, 7])
                {
                    encabezado.Style.Font.Bold = true;
                    encabezado.Style.Fill.PatternType = ExcelFillStyle.Solid;
                    encabezado.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(13, 110, 253));
                    encabezado.Style.Font.Color.SetColor(System.Drawing.Color.White);
                }

                hoja.Cells[6, 4, Math.Max(6, fila - 1), 4].Style.Numberformat.Format = "dd/mm/yyyy";
                hoja.Cells[6, 5, Math.Max(6, fila - 1), 5].Style.Numberformat.Format = "C$ #,##0.00";
                var tabla = hoja.Tables.Add(hoja.Cells[5, 1, fila - 1, 7], "TablaAdelantoAguinaldo");
                tabla.TableStyle = TableStyles.Medium2;
                hoja.Cells.AutoFitColumns();
                hoja.View.FreezePanes(6, 1);
                return package.GetAsByteArray();
            }

            if (grupos.Count == 0)
            {
                using var package = new ExcelPackage();
                var hoja = package.Workbook.Worksheets.Add("Sin datos");
                hoja.Cells[1, 1].Value = "No hay solicitudes aprobadas para los filtros seleccionados.";
                return File(
                    package.GetAsByteArray(),
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"Adelantos_Aguinaldo_Aprobados_{anio}.xlsx");
            }

            if (grupos.Count == 1)
                return File(
                    CrearExcelSucursal(grupos[0]),
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"Adelanto_Aguinaldo_{grupos[0].Key}_{anio}.xlsx");

            using var zipStream = new MemoryStream();
            using (var archivoZip = new ZipArchive(zipStream, ZipArchiveMode.Create, true))
            {
                foreach (var grupo in grupos)
                {
                    var nombreArchivo = $"Adelanto_Aguinaldo_{LimpiarNombreArchivo(grupo.Key)}_{anio}.xlsx";
                    var entrada = archivoZip.CreateEntry(nombreArchivo, System.IO.Compression.CompressionLevel.Fastest);
                    using var entradaStream = entrada.Open();
                    var contenido = CrearExcelSucursal(grupo);
                    entradaStream.Write(contenido, 0, contenido.Length);
                }
            }

            return File(zipStream.ToArray(), "application/zip", $"Adelantos_Aguinaldo_{anio}.zip");
        }

        [HttpGet]
        [SecurityFilter("Index")]
        public async Task<IActionResult> ExportarHistorial(int anio, int? sucursalTrabajoId = null)
        {
            if (!PuedeDescargarRecurso())
                return Forbid();

            var filas = await _adelantoAguinaldoDataAccess
                .ObtenerHistorialExportAsync(anio, sucursalTrabajoId);

            using var package = new ExcelPackage();
            var hoja = package.Workbook.Worksheets.Add("Adelantos aguinaldo");
            hoja.Cells[1, 1].Value = $"HISTORIAL DE ADELANTOS DE AGUINALDO - {anio}";
            hoja.Cells[2, 1].Value = sucursalTrabajoId.HasValue
                ? $"Sucursal filtrada: {filas.FirstOrDefault()?.Sucursal ?? "Sin registros"}"
                : "Todas las sucursales";

            var encabezados = new[]
            {
                "Solicitud", "Fecha solicitud", "Colaborador", "Codigo empleado", "Codigo INSS",
                "Sucursal", "Cargo", "Fecha corte", "Monto aprobado", "Estado"
            };

            for (var columna = 0; columna < encabezados.Length; columna++)
                hoja.Cells[4, columna + 1].Value = encabezados[columna];

            var fila = 5;
            foreach (var item in filas.OrderBy(x => x.Sucursal).ThenBy(x => x.FechaSolicitud).ThenBy(x => x.NombreEmpleado))
            {
                hoja.Cells[fila, 1].Value = item.Id;
                hoja.Cells[fila, 2].Value = item.FechaSolicitud;
                hoja.Cells[fila, 3].Value = item.NombreEmpleado;
                hoja.Cells[fila, 4].Value = item.CodigoEmpleado;
                hoja.Cells[fila, 5].Value = item.CodigoInss;
                hoja.Cells[fila, 6].Value = item.Sucursal;
                hoja.Cells[fila, 7].Value = item.Cargo;
                hoja.Cells[fila, 8].Value = item.FechaCorteCalculo;
                hoja.Cells[fila, 9].Value = item.MontoSolicitado;
                hoja.Cells[fila, 10].Value = item.EstadoNombre;
                fila++;
            }

            hoja.Cells[1, 1, 1, encabezados.Length].Merge = true;
            hoja.Cells[2, 1, 2, encabezados.Length].Merge = true;
            hoja.Cells[1, 1, 2, encabezados.Length].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            hoja.Cells[1, 1].Style.Font.Bold = true;
            hoja.Cells[1, 1].Style.Font.Size = 15;
            hoja.Cells[2, 1].Style.Font.Italic = true;

            using (var encabezado = hoja.Cells[4, 1, 4, encabezados.Length])
            {
                encabezado.Style.Font.Bold = true;
                encabezado.Style.Fill.PatternType = ExcelFillStyle.Solid;
                encabezado.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(13, 110, 253));
                encabezado.Style.Font.Color.SetColor(System.Drawing.Color.White);
            }

            if (fila > 5)
            {
                hoja.Cells[5, 2, fila - 1, 2].Style.Numberformat.Format = "dd/mm/yyyy";
                hoja.Cells[5, 9, fila - 1, 9].Style.Numberformat.Format = "dd/mm/yyyy";
                hoja.Cells[5, 9, fila - 1, 9].Style.Numberformat.Format = "C$ #,##0.00";
                var tabla = hoja.Tables.Add(hoja.Cells[4, 1, fila - 1, encabezados.Length], "TablaHistorialAdelantoAguinaldo");
                tabla.TableStyle = TableStyles.Medium2;
            }
            else
            {
                hoja.Cells[5, 1].Value = "No hay solicitudes para los filtros seleccionados.";
            }

            hoja.Cells.AutoFitColumns();
            hoja.View.FreezePanes(5, 1);
            return File(
                package.GetAsByteArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"Historial_Adelantos_Aguinaldo_{anio}.xlsx");
        }

        private static string LimpiarNombreArchivo(string nombre)
        {
            var caracteresInvalidos = Path.GetInvalidFileNameChars();
            var limpio = new string(nombre.Select(c => caracteresInvalidos.Contains(c) ? '_' : c).ToArray());
            return string.IsNullOrWhiteSpace(limpio) ? "Sucursal" : limpio.Trim();
        }

        private static string CrearNombreHoja(string nombre, ExcelPackage package)
        {
            var baseNombre = new string(nombre.Where(char.IsLetterOrDigit).ToArray());
            if (string.IsNullOrWhiteSpace(baseNombre))
                baseNombre = "Sucursal";

            baseNombre = baseNombre[..Math.Min(baseNombre.Length, 25)];
            var nombreHoja = baseNombre;
            var consecutivo = 1;
            while (package.Workbook.Worksheets.Any(x => x.Name.Equals(nombreHoja, StringComparison.OrdinalIgnoreCase)))
                nombreHoja = $"{baseNombre[..Math.Min(baseNombre.Length, 22)]}_{consecutivo++}";

            return nombreHoja;
        }

        [HttpGet]
        [SecurityFilter("Index")]
        public async Task<IActionResult> Crear(int? anio = null, int? sucursalTrabajoId = null)
        {
            ViewBag.Title = "Nueva solicitud de adelanto de aguinaldo";
            ViewBag.SucursalTrabajoId = sucursalTrabajoId;

            var modelo = await _adelantoAguinaldoDataAccess.ObtenerIndexAsync(anio, sucursalTrabajoId);
            return View(modelo);
        }

        [HttpGet]
        [SecurityFilter("Index")]
        public async Task<IActionResult> Calcular(int empleadoId, int anio, string tipoCalculo, DateTime? fechaReferencia = null)
        {
            try
            {
                var calculo = await _adelantoAguinaldoDataAccess.CalcularAsync(
                    empleadoId,
                    anio,
                    "AL_DIA",
                    null);

                return Json(new
                {
                    success = true,
                    data = calculo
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
        public async Task<IActionResult> Crear(CrearAdelantoAguinaldoViewModel vm)
        {
            try
            {
                if (!PuedeEditarRecurso())
                    return JsonPermisoDenegado("crear adelantos de aguinaldo");

                vm.TipoCalculo = "AL_DIA";
                vm.FechaReferencia = null;

                if (vm.MontoSolicitado <= 0)
                    return Json(new
                    {
                        success = false,
                        message = "Debe ingresar un monto mayor a cero."
                    });

                await _adelantoAguinaldoDataAccess.CrearAsync(vm, _userLoggedId);

                return Json(new
                {
                    success = true,
                    message = "La solicitud de adelanto de aguinaldo fue registrada correctamente."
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
        public async Task<IActionResult> Aprobar(RevisarAdelantoAguinaldoViewModel vm)
        {
            try
            {
                if (!PuedeEditarRecurso())
                    return JsonPermisoDenegado("aprobar adelantos de aguinaldo");

                await _adelantoAguinaldoDataAccess.AprobarAsync(vm, _userLoggedId);

                return Json(new
                {
                    success = true,
                    message = "La solicitud fue aprobada correctamente. El monto sera descontado del aguinaldo final de ese periodo."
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
        public async Task<IActionResult> ConfirmarCaja(ConfirmarCajaAdelantoAguinaldoViewModel vm)
        {
            try
            {
                await _adelantoAguinaldoDataAccess.ConfirmarCajaAsync(vm, _userLoggedId);
                return Json(new
                {
                    success = true,
                    message = "El adelanto fue entregado y confirmado por caja correctamente.",
                    comprobanteUrl = Url.Action(nameof(Comprobante), "AdelantoAguinaldo", new { area = "RecursosHumanos", id = vm.SolicitudId })
                });
            }
            catch (Exception ex)
            {
                Response.StatusCode = 500;
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpGet]
        [SecurityFilter("Index")]
        public async Task<IActionResult> Comprobante(int id)
        {
            try
            {
                if (id <= 0)
                    return RedirectToAction(nameof(Index));

                var modelo = await _adelantoAguinaldoDataAccess.ObtenerComprobanteAsync(id);
                ViewBag.Title = "Comprobante de adelanto de aguinaldo";
                ViewBag.TipoComprobante = "AGUINALDO";
                return View("~/Areas/RecursosHumanos/Views/AdelantoSalario/Comprobante.cshtml", modelo);
            }
            catch (Exception ex)
            {
                TempData["error"] = ex.Message;
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [SecurityFilter("Index")]
        public async Task<IActionResult> Rechazar(RevisarAdelantoAguinaldoViewModel vm)
        {
            try
            {
                if (!PuedeEliminarRecurso())
                    return JsonPermisoDenegado("rechazar adelantos de aguinaldo");

                await _adelantoAguinaldoDataAccess.RechazarAsync(vm, _userLoggedId);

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
    }
}
