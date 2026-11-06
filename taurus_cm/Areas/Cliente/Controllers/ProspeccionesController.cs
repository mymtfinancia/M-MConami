using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using OfficeOpenXml.Table;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.DataAccess.Cliente;
using taurus_cm.Helpers;
using taurus_cm.Models.Cliente;
using taurus_cm.Utils;
using taurus_data.Constants;
using taurus_data.Interfaces;
using taurus_data.Models.Database;
using taurus_data.Models.Vendor;

namespace taurus_cm.Areas.Cliente.Controllers
{
    [SecurityFilter]
    [Area("Cliente")]
    public class ProspeccionesController : BaseController
    {
        private readonly credit_managerContext _context;
        private readonly IApplicationUser _applicationUser;
        private readonly ProspeccionesDataAccess _prospeccionesDataAccess;

        public ProspeccionesController(
            credit_managerContext context,
            IApplicationUser applicationUser,
            IHttpContextAccessor accessor,
            IConfiguration configuration) : base(accessor, configuration)
        {
            _context = context;
            _applicationUser = applicationUser;
            _prospeccionesDataAccess = new ProspeccionesDataAccess(context, applicationUser);
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var usuario = _applicationUser.UsuarioLogeado;
            var model = new ProspeccionFormViewModel
            {
                Fecha = DateTime.Now.Date,
                SucursalId = usuario?.IdSucursal,
                SucursalNombre = usuario?.Sucursal ?? "Sin sucursal",
                TiposNegocio = await _context.TipoNegocio
                    .Where(x => x.Estado)
                    .OrderBy(x => x.Nombre)
                    .ToListAsync(),
                UltimasProspecciones = await ObtenerProspeccionesDelDiaAsync()
            };

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Seguimiento()
        {
            ViewBag.Sucursales = await _context.Sucursal
                .AsNoTracking()
                .OrderBy(x => x.Nombre)
                .ToListAsync();

            ViewBag.Gestores = await _context.Procedures.ObtenerUsuariosConCarteraAsync(_userLoggedId);

            ViewBag.ComentariosProspeccion = await _context.ComentariosProspeccion
                .AsNoTracking()
                .Where(x => x.Activo)
                .OrderBy(x => x.Orden)
                .ThenBy(x => x.Descripcion)
                .ToListAsync();

            return View();
        }

        [HttpPost]
        [SecurityFilter("Seguimiento")]
        public async Task<IActionResult> SeguimientoTabla(
            DataTableAjaxRequest dataTableRequest,
            DateTime fechaInicio,
            DateTime fechaFin,
            int sucursalId = 0,
            int gestorId = 0,
            int filtroComentario = 0)
        {
            var result = await _prospeccionesDataAccess.ObtenerSeguimientoDatatableAsync(
                dataTableRequest,
                fechaInicio,
                fechaFin,
                sucursalId,
                gestorId,
                filtroComentario);

            return Json(result);
        }

        [HttpGet]
        [SecurityFilter("Seguimiento")]
        public async Task<IActionResult> DescargarExcelSeguimiento(
            DateTime fechaInicio,
            DateTime fechaFin,
            int sucursalId = 0,
            int gestorId = 0)
        {
            var inicio = fechaInicio == default ? DateTime.Now.Date : fechaInicio.Date;
            var fin = fechaFin == default ? DateTime.Now.Date : fechaFin.Date;
            var registros = await _prospeccionesDataAccess.ObtenerSeguimientoExcelAsync(inicio, fin, sucursalId, gestorId);

            var detalle = registros.Select(x => new
            {
                Prospecto = x.Nombre,
                Telefono = x.Telefono,
                Cedula = x.Cedula,
                Sucursal = x.Sucursal,
                Gestor = x.Gestor,
                Direccion = x.Direccion,
                TipoNegocio = x.TipoNegocio,
                TipoCliente = x.TipoCliente,
                Comentario = x.ResultadoVisita,
                ProximaVisita = x.FechaProximaVisita,
                Creado = x.CreadoEn
            }).ToList();

            var resumenSucursal = registros
                .GroupBy(x => string.IsNullOrWhiteSpace(x.Sucursal) ? "Sin sucursal" : x.Sucursal)
                .Select(g =>
                {
                    var total = g.Count();
                    var conComentario = g.Count(x => !string.IsNullOrWhiteSpace(x.ResultadoVisita));
                    return new
                    {
                        Sucursal = g.Key,
                        TotalProspectos = total,
                        ConComentarios = conComentario,
                        SinRevision = total - conComentario,
                        Cumplimiento = total == 0 ? 0 : Math.Round((decimal)conComentario / total, 4)
                    };
                })
                .OrderBy(x => x.Sucursal)
                .ToList();

            var resumenGestor = registros
                .GroupBy(x => string.IsNullOrWhiteSpace(x.Gestor) ? "Sin gestor" : x.Gestor)
                .Select(g =>
                {
                    var total = g.Count();
                    var conComentario = g.Count(x => !string.IsNullOrWhiteSpace(x.ResultadoVisita));
                    return new
                    {
                        Gestor = g.Key,
                        Sucursales = string.Join(", ", g.Select(x => x.Sucursal).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().OrderBy(x => x)),
                        TotalProspectos = total,
                        ConComentarios = conComentario,
                        SinRevision = total - conComentario,
                        Cumplimiento = total == 0 ? 0 : Math.Round((decimal)conComentario / total, 4)
                    };
                })
                .OrderBy(x => x.Gestor)
                .ToList();

            using var package = new ExcelPackage();

            var detalleSheet = package.Workbook.Worksheets.Add("Detalle Seguimiento");
            detalleSheet.Cells["A2"].Value = "SEGUIMIENTO DE PROSPECCIONES";
            detalleSheet.Cells["A2"].Style.Font.Bold = true;
            detalleSheet.Cells["A2"].Style.Font.Size = 14;
            detalleSheet.Cells["C1"].Value = "Rango seleccionado:";
            detalleSheet.Cells["C2"].Value = $"{inicio:dd/MM/yyyy} - {fin:dd/MM/yyyy}";

            var detalleRange = detalleSheet.Cells["A4"].LoadFromCollection(detalle, true, TableStyles.Light20);
            var detalleTable = detalleSheet.Tables.FirstOrDefault();
            if (detalleTable != null)
                detalleTable.ShowTotal = true;

            if (detalle.Any())
            {
                detalleSheet.Column(10).Style.Numberformat.Format = "dd/mm/yyyy";
                detalleSheet.Column(11).Style.Numberformat.Format = "dd/mm/yyyy hh:mm";
            }
            detalleRange.AutoFitColumns();

            var sucursalSheet = package.Workbook.Worksheets.Add("Resumen por Sucursal");
            sucursalSheet.Cells["A1"].Value = "Seguimiento de Prospecciones por Sucursal";
            sucursalSheet.Cells["A1:E1"].Merge = true;
            sucursalSheet.Cells["A1"].Style.Font.Bold = true;
            sucursalSheet.Cells["A1"].Style.Font.Size = 14;
            sucursalSheet.Cells["A2"].Value = "Rango:";
            sucursalSheet.Cells["B2"].Value = $"{inicio:dd/MM/yyyy} - {fin:dd/MM/yyyy}";

            var sucursalRange = sucursalSheet.Cells["A4"].LoadFromCollection(resumenSucursal, true, TableStyles.Light15);
            var sucursalTable = sucursalSheet.Tables.FirstOrDefault();
            if (sucursalTable != null)
            {
                sucursalTable.ShowTotal = true;
                sucursalTable.Columns[1].TotalsRowFunction = RowFunctions.Sum;
                sucursalTable.Columns[2].TotalsRowFunction = RowFunctions.Sum;
                sucursalTable.Columns[3].TotalsRowFunction = RowFunctions.Sum;
            }
            FormatearCumplimiento(sucursalSheet, 5, resumenSucursal.Count, 5);
            if (resumenSucursal.Any())
            {
                var totalSucursal = resumenSucursal.Sum(x => x.TotalProspectos);
                var realizadosSucursal = resumenSucursal.Sum(x => x.ConComentarios);
                sucursalSheet.Cells[5 + resumenSucursal.Count, 5].Value =
                    totalSucursal == 0 ? 0 : (decimal)realizadosSucursal / totalSucursal;
            }
            sucursalRange.AutoFitColumns();

            var gestorSheet = package.Workbook.Worksheets.Add("Resumen por Gestor");
            gestorSheet.Cells["A1"].Value = "Seguimiento de Prospecciones por Gestor";
            gestorSheet.Cells["A1:F1"].Merge = true;
            gestorSheet.Cells["A1"].Style.Font.Bold = true;
            gestorSheet.Cells["A1"].Style.Font.Size = 14;
            gestorSheet.Cells["A2"].Value = "Rango:";
            gestorSheet.Cells["B2"].Value = $"{inicio:dd/MM/yyyy} - {fin:dd/MM/yyyy}";

            var gestorRange = gestorSheet.Cells["A4"].LoadFromCollection(resumenGestor, true, TableStyles.Light15);
            var gestorTable = gestorSheet.Tables.FirstOrDefault();
            if (gestorTable != null)
            {
                gestorTable.ShowTotal = true;
                gestorTable.Columns[2].TotalsRowFunction = RowFunctions.Sum;
                gestorTable.Columns[3].TotalsRowFunction = RowFunctions.Sum;
                gestorTable.Columns[4].TotalsRowFunction = RowFunctions.Sum;
            }
            FormatearCumplimiento(gestorSheet, 5, resumenGestor.Count, 6);
            if (resumenGestor.Any())
            {
                var totalGestor = resumenGestor.Sum(x => x.TotalProspectos);
                var realizadosGestor = resumenGestor.Sum(x => x.ConComentarios);
                gestorSheet.Cells[5 + resumenGestor.Count, 6].Value =
                    totalGestor == 0 ? 0 : (decimal)realizadosGestor / totalGestor;
            }
            gestorRange.AutoFitColumns();

            var seguimientoSucursal = await _prospeccionesDataAccess
                .ObtenerSeguimientoSolicitudSucursalAsync(inicio, fin, sucursalId);
            var seguimientoGestor = await _prospeccionesDataAccess
                .ObtenerSeguimientoSolicitudGestorAsync(inicio, fin, sucursalId, gestorId);
            var nombresSucursales = await _context.Sucursal
                .AsNoTracking()
                .ToDictionaryAsync(x => x.Id, x => x.Nombre ?? $"Sucursal {x.Id}");

            var solicitudSucursalSheet = package.Workbook.Worksheets.Add("Solicitudes por Sucursal");
            solicitudSucursalSheet.Cells["A1"].Value = "Seguimiento de solicitudes por sucursal";
            solicitudSucursalSheet.Cells["A1:F1"].Merge = true;
            solicitudSucursalSheet.Cells["A1"].Style.Font.Bold = true;
            solicitudSucursalSheet.Cells["A1"].Style.Font.Size = 14;
            solicitudSucursalSheet.Cells["A2"].Value = "Rango:";
            solicitudSucursalSheet.Cells["B2"].Value = $"{inicio:dd/MM/yyyy} - {fin:dd/MM/yyyy}";
            var reporteSucursal = seguimientoSucursal.Select(x => new
            {
                Sucursal = x.Sucursal,
                Prospecciones = x.Prospecciones ?? 0,
                Nuevos = x.Nuevos ?? 0,
                Reactivaciones = x.Reactivaciones ?? 0,
                TotalSolicitudes = x.TotalColocaciones ?? 0,
                PorcentajeColocacion = (x.PorcentajeColocacion ?? 0) / 100m
            }).ToList();
            var solicitudSucursalRange = solicitudSucursalSheet.Cells["A4"].LoadFromCollection(reporteSucursal, true, TableStyles.Medium2);
            if (reporteSucursal.Any())
                solicitudSucursalSheet.Column(6).Style.Numberformat.Format = "0.00%";
            solicitudSucursalRange.AutoFitColumns();

            var solicitudGestorSheet = package.Workbook.Worksheets.Add("Solicitudes por Gestor");
            solicitudGestorSheet.Cells["A1"].Value = "Seguimiento de solicitudes por gestor";
            solicitudGestorSheet.Cells["A1:F1"].Merge = true;
            solicitudGestorSheet.Cells["A1"].Style.Font.Bold = true;
            solicitudGestorSheet.Cells["A1"].Style.Font.Size = 14;
            solicitudGestorSheet.Cells["A2"].Value = "Rango:";
            solicitudGestorSheet.Cells["B2"].Value = $"{inicio:dd/MM/yyyy} - {fin:dd/MM/yyyy}";
            var reporteGestor = seguimientoGestor.Select(x => new
            {
                Gestor = x.Gestor,
                Sucursal = nombresSucursales.TryGetValue(x.SucursalId, out var nombreSucursal) ? nombreSucursal : $"Sucursal {x.SucursalId}",
                Prospecciones = x.Prospecciones,
                Nuevos = x.Nuevos,
                Reactivaciones = x.Reactivaciones,
                TotalSolicitudes = x.TotalColocaciones ?? 0,
                PorcentajeColocacion = (x.PorcentajeColocacion ?? 0) / 100m
            }).ToList();
            var solicitudGestorRange = solicitudGestorSheet.Cells["A4"].LoadFromCollection(reporteGestor, true, TableStyles.Medium2);
            if (reporteGestor.Any())
                solicitudGestorSheet.Column(7).Style.Numberformat.Format = "0.00%";
            solicitudGestorRange.AutoFitColumns();

            return File(
                new MemoryStream(package.GetAsByteArray()),
                MimeType.EXCEL,
                $"Seguimiento_Prospecciones_{DateTime.Now:yyyyMMddHHmmss}.xlsx");
        }

        [HttpGet]
        [SecurityFilter("Seguimiento")]
        public async Task<IActionResult> SeguimientoConteos(
            DateTime fechaInicio,
            DateTime fechaFin,
            int sucursalId = 0,
            int gestorId = 0)
        {
            var conteos = await _prospeccionesDataAccess.ObtenerSeguimientoConteosAsync(
                fechaInicio,
                fechaFin,
                sucursalId,
                gestorId);

            return Json(conteos);
        }

        [HttpPost]
        [SecurityFilter("Seguimiento")]
        public async Task<IActionResult> SeguimientoResumenTabla(
            DataTableAjaxRequest dataTableRequest,
            int sucursalId = 0,
            int gestorId = 0)
        {
            var result = await _prospeccionesDataAccess.ObtenerResumenProspeccionesAsync(
                dataTableRequest, sucursalId, gestorId);
            return Json(result);
        }

        [HttpGet]
        [SecurityFilter("Seguimiento")]
        public async Task<IActionResult> DescargarExcelResumenProspecciones(
            int sucursalId = 0,
            int gestorId = 0)
        {
            var registros = await _prospeccionesDataAccess.ObtenerResumenProspeccionesExcelAsync(
                sucursalId, gestorId);

            var reporte = registros.Select(x => new
            {
                PromotorGestor = x.Gestor,
                Prospeccion = x.Prospecciones,
                Nuevo = x.Nuevo,
                MontoNuevo = x.MontoNuevo,
                Represtamo = x.Represtamo,
                MontoReprestamo = x.MontoReprestamo,
                Reactivacion = x.Reactivacion,
                MontoReactivacion = x.MontoReactivacion,
                Total = x.Total,
                MontoTotal = x.MontoTotal,
                UltimoRegistro = x.UltimaProspeccion,
                UltimaSolicitud = x.UltimaSolicitud
            }).ToList();

            using var package = new ExcelPackage();
            var sheet = package.Workbook.Worksheets.Add("Avance de ventas");
            sheet.Cells["A1"].Value = registros.FirstOrDefault()?.Sucursal ?? "Todas las sucursales";
            sheet.Cells["A1:L1"].Merge = true;
            sheet.Cells["A1"].Style.Font.Bold = true;
            sheet.Cells["A1"].Style.Font.Size = 16;
            var range = sheet.Cells["A3"].LoadFromCollection(reporte, true, TableStyles.Medium2);
            range.AutoFitColumns();
            if (reporte.Any())
                sheet.Column(11).Style.Numberformat.Format = "hh:mm:ss";
                sheet.Column(12).Style.Numberformat.Format = "dd/mm/yyyy hh:mm";

            return File(new MemoryStream(package.GetAsByteArray()), MimeType.EXCEL,
                $"Avance_Prospecciones_{DateTime.Now:yyyyMMddHHmmss}.xlsx");
        }

        [HttpGet]
        [SecurityFilter("Seguimiento")]
        public async Task<IActionResult> GestoresPorSucursal(int sucursalId)
        {
            var gestores = await _context.Procedures.ObtenerUsuariosConCarteraAsync(_userLoggedId);

            if (sucursalId > 0)
                gestores = gestores.Where(x => x.IdSucursal == sucursalId).ToList();

            return Json(gestores
                .OrderBy(x => x.Nombre)
                .ThenBy(x => x.Apellido)
                .Select(x => new
                {
                    id = x.Id,
                    nombre = $"{x.Nombre} {x.Apellido}"
                }));
        }

        [HttpGet]
        [SecurityFilter("Seguimiento")]
        public async Task<IActionResult> ObtenerComentarioSeguimiento(int id)
        {
            var permitido = await _prospeccionesDataAccess.ExisteProspeccionPermitidaAsync(id);
            if (!permitido)
                return NotFound();

            var comentario = await _context.Prospecciones
                .AsNoTracking()
                .Where(x => x.Id == id)
                .Select(x => new { x.ResultadoVisita, x.FechaProximaVisita })
                .FirstOrDefaultAsync();

            return Json(new
            {
                comentario = comentario?.ResultadoVisita ?? string.Empty,
                fechaProximaVisita = comentario?.FechaProximaVisita
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [SecurityFilter("Seguimiento")]
        public async Task<IActionResult> GuardarComentarioSeguimiento([FromBody] ProspeccionComentarioRequest request)
        {
            if (request == null || request.Id <= 0)
                return BadRequest(new { success = false, message = "Solicitud invalida." });

            var permitido = await _prospeccionesDataAccess.ExisteProspeccionPermitidaAsync(request.Id);
            if (!permitido)
                return NotFound(new { success = false, message = "No se encontro la prospeccion o no tiene permiso para actualizarla." });

            var prospeccion = await _context.Prospecciones.FirstOrDefaultAsync(x => x.Id == request.Id);
            if (prospeccion == null)
                return NotFound(new { success = false, message = "No se encontro la prospeccion." });

            prospeccion.ResultadoVisita = string.IsNullOrWhiteSpace(request.Comentario) ? null : request.Comentario.Trim();
            prospeccion.FechaProximaVisita = request.FechaProximaVisita?.Date;
            prospeccion.ModificadoPor = _userLoggedId;
            prospeccion.ModificadoEn = DateTime.Now;

            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Comentario actualizado correctamente." });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [SecurityFilter("Index")]
        public async Task<IActionResult> Guardar([FromBody] ProspeccionFormViewModel model)
        {
            var usuario = _applicationUser.UsuarioLogeado;
            if (usuario == null)
            {
                return Json(new
                {
                    success = false,
                    message = "No se pudo identificar el colaborador logueado."
                });
            }

            var errores = ValidarProspeccion(model);
            if (errores.Any())
            {
                return Json(new
                {
                    success = false,
                    message = "Revise los datos del formulario.",
                    errors = errores
                });
            }

            Prospecciones prospeccion;
            var esEdicion = model.Id > 0;

            if (esEdicion)
            {
                prospeccion = await _context.Prospecciones
                    .FirstOrDefaultAsync(x =>
                        x.Id == model.Id &&
                        x.CreadoPor == _userLoggedId &&
                        x.SucursalId == usuario.IdSucursal &&
                        x.CreadoEn.HasValue &&
                        x.CreadoEn.Value.Date == DateTime.Now.Date);

                if (prospeccion == null)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Solo se puede editar el registro creado hoy desde esta pantalla."
                    });
                }
            }
            else
            {
                prospeccion = new Prospecciones
                {
                    SucursalId = usuario.IdSucursal,
                    GestorId = usuario.Id,
                    CreadoPor = _userLoggedId,
                    CreadoEn = DateTime.Now
                };

                _context.Prospecciones.Add(prospeccion);
            }

            prospeccion.Nombre = model.Nombre.Trim().ToUpper();
            prospeccion.Cedula = string.IsNullOrWhiteSpace(model.Cedula) ? null : model.Cedula.Trim();
            prospeccion.Telefono = string.IsNullOrWhiteSpace(model.Telefono) ? string.Empty : model.Telefono.Trim();
            prospeccion.Direccion = string.IsNullOrWhiteSpace(model.Direccion) ? null : model.Direccion.Trim();
            prospeccion.TipoNegocioId = model.TipoNegocioId;
            prospeccion.TipoCliente = model.TipoCliente;
            prospeccion.ResultadoVisita = string.IsNullOrWhiteSpace(model.ResultadoVisita) ? null : model.ResultadoVisita.Trim();
            prospeccion.FechaProximaVisita = model.FechaProximaVisita;
            prospeccion.ModificadoPor = esEdicion ? _userLoggedId : null;
            prospeccion.ModificadoEn = esEdicion ? DateTime.Now : null;

            await _context.SaveChangesAsync();

            var itemGuardado = await ObtenerProspeccionItemAsync(prospeccion.Id);
            itemGuardado ??= new ProspeccionListItemViewModel
            {
                Id = prospeccion.Id,
                Nombre = prospeccion.Nombre,
                Telefono = prospeccion.Telefono,
                TipoCliente = prospeccion.TipoCliente,
                TipoNegocio = "Sin tipo",
                CreadoEn = prospeccion.CreadoEn
            };

            string? solicitudUrl = null;
            var cedula = prospeccion.Cedula?.Trim();

            if (!string.IsNullOrWhiteSpace(cedula))
            {
                var cedulaNormalizada = cedula.Replace("-", string.Empty).ToUpper();
                var clienteExistente = await _context.DatosGeneralesCliente
                    .AsNoTracking()
                    .Where(x => x.Cedula != null)
                    .Where(x => x.Cedula == cedula ||
                                x.Cedula.Replace("-", string.Empty).ToUpper() == cedulaNormalizada)
                    .Select(x => new { x.Id })
                    .FirstOrDefaultAsync();

                solicitudUrl = clienteExistente != null
                    ? Url.Action("Represtar", "Datos", new
                    {
                        area = "Credit",
                        Id = clienteExistente.Id,
                        idSolicitud = 0,
                        pageAction = "represtamo",
                        puedeEditar = true
                    })
                    : Url.Action("Edit", "Home", new
                    {
                        area = "Cliente",
                        id = 0,
                        idSolicitud = 0,
                        pageAction = "prospeccion",
                        idProspeccion = prospeccion.Id
                    });
            }

            return Json(new
            {
                success = true,
                message = esEdicion ? "Prospeccion actualizada correctamente." : "Prospeccion registrada correctamente.",
                item = itemGuardado,
                tieneCedula = !string.IsNullOrWhiteSpace(cedula),
                clienteExistente = !string.IsNullOrWhiteSpace(solicitudUrl) && solicitudUrl.Contains("Represtar", StringComparison.OrdinalIgnoreCase),
                solicitudUrl
            });
        }

        private async Task<List<ProspeccionListItemViewModel>> ObtenerProspeccionesDelDiaAsync()
        {
            var usuario = _applicationUser.UsuarioLogeado;
            var hoy = DateTime.Now.Date;

            if (usuario == null)
                return new List<ProspeccionListItemViewModel>();

            return await _context.ProspeccionesV
                .AsNoTracking()
                .Where(p =>
                    p.SucursalId == usuario.IdSucursal &&
                    p.CreadoPor == _userLoggedId &&
                    p.CreadoEn.HasValue &&
                    p.CreadoEn.Value.Date == hoy)
                .OrderByDescending(p => p.CreadoEn)
                .ThenByDescending(p => p.Id)
                .Select(p => new ProspeccionListItemViewModel
                {
                    Id = p.Id,
                    Nombre = p.Nombre,
                    Telefono = p.Telefono,
                    TipoCliente = p.TipoCliente,
                    TipoNegocio = p.TipoNegocio ?? "Sin tipo",
                    CreadoEn = p.CreadoEn
                })
                .ToListAsync();
        }

        private async Task<ProspeccionListItemViewModel?> ObtenerProspeccionItemAsync(int id)
        {
            return await _context.ProspeccionesV
                .AsNoTracking()
                .Where(p => p.Id == id)
                .Select(p => new ProspeccionListItemViewModel
                {
                    Id = p.Id,
                    Nombre = p.Nombre,
                    Telefono = p.Telefono,
                    TipoCliente = p.TipoCliente,
                    TipoNegocio = p.TipoNegocio ?? "Sin tipo",
                    CreadoEn = p.CreadoEn
                })
                .FirstOrDefaultAsync();
        }

        private static Dictionary<string, string> ValidarProspeccion(ProspeccionFormViewModel model)
        {
            var errores = new Dictionary<string, string>();

            if (model == null)
            {
                errores["formulario"] = "No se recibieron datos para guardar.";
                return errores;
            }

            if (string.IsNullOrWhiteSpace(model.Nombre))
                errores[nameof(model.Nombre)] = "Ingrese el nombre del prospecto.";

            if (string.IsNullOrWhiteSpace(model.Telefono))
                errores[nameof(model.Telefono)] = "Ingrese el celular del prospecto.";

            if (!model.TipoNegocioId.HasValue)
                errores[nameof(model.TipoNegocioId)] = "Seleccione el tipo de negocio.";

            if (!EsTipoClienteValido(model.TipoCliente))
                errores[nameof(model.TipoCliente)] = "Seleccione un tipo de cliente valido.";

            if (!string.IsNullOrWhiteSpace(model.Nombre) && model.Nombre.Length > 100)
                errores[nameof(model.Nombre)] = "El nombre no puede superar 100 caracteres.";

            if (!string.IsNullOrWhiteSpace(model.Direccion) && model.Direccion.Length > 250)
                errores[nameof(model.Direccion)] = "La direccion no puede superar 250 caracteres.";

            if (!string.IsNullOrWhiteSpace(model.ResultadoVisita) && model.ResultadoVisita.Length > 250)
                errores[nameof(model.ResultadoVisita)] = "La observacion no puede superar 250 caracteres.";

            return errores;
        }

        private static bool EsTipoClienteValido(string tipoCliente)
        {
            return tipoCliente == "NUEVOS" || tipoCliente == "REACTIVACIONES";
        }

        private static void FormatearCumplimiento(ExcelWorksheet sheet, int filaInicio, int cantidadFilas, int columna)
        {
            if (cantidadFilas <= 0)
                return;

            var filaFin = filaInicio + cantidadFilas - 1;

            for (int fila = filaInicio; fila <= filaFin; fila++)
            {
                var celda = sheet.Cells[fila, columna];
                celda.Style.Numberformat.Format = "0.00%";

                var valor = celda.Value == null ? 0 : Convert.ToDecimal(celda.Value);

                if (valor == 0)
                    celda.Style.Font.Color.SetColor(System.Drawing.Color.Red);
                else if (valor < 0.5m)
                    celda.Style.Font.Color.SetColor(System.Drawing.Color.DarkOrange);
                else
                    celda.Style.Font.Color.SetColor(System.Drawing.Color.DarkGreen);
            }

            var totalCell = sheet.Cells[filaFin + 1, columna];
            totalCell.Style.Numberformat.Format = "0.00%";
        }
    }
}
