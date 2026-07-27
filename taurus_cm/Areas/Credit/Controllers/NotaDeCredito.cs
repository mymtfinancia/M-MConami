using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using taurus_cm.Areas.Core.Controllers;
using taurus_data.Models.Database;
using taurus_cm.Utils;
using taurus_data.Constants;
using Microsoft.CodeAnalysis.FlowAnalysis;
using SinRiesgoServices;
using taurus_data.Models.Vendor;
using taurus_data.Extensions;
using System.Linq;
using OfficeOpenXml.Table;
using OfficeOpenXml;
using taurus_cm.Helpers;
using taurus_data.Interfaces;

namespace taurus_cm.Areas.Credit.Controllers
{
    [SecurityFilter(actionName: "")]
    [Area("Credit")]
    public class NotaDeCreditoController : BaseController
    {
        private readonly credit_managerContext _context;
        private readonly ILogger _logger;
        private readonly IApplicationUser _applicationUser;

        public NotaDeCreditoController(IHttpContextAccessor accessor, IConfiguration configuration, credit_managerContext context, ILogger<NotaDeCreditoController> logger,
            IApplicationUser applicationUser)
            : base(accessor, configuration)
        {
            _context = context;
            _logger = logger;
            _applicationUser = applicationUser;
        }

        public async Task<IActionResult> Index()
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            // Obtener el usuario logeado
            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower()))
                .FirstOrDefaultAsync();

            // Obtener la lista completa de notas de crédito
            IQueryable<NotaCreditoV> notaCreditoList = _context.NotaCreditoV;
            
            notaCreditoList = RestriccionesHelper.AplicarRestricciones(
                notaCreditoList,
                _applicationUser.UsuarioLogeado,
                data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal),
                data => data.Where(a => idsSucursales.Contains( a.IdSucursal )),
                data => data.Where(a => a.IdPromotor == usuarioLogeado.Id));

            // Convertir a lista y cerrar el contexto
            var list = await notaCreditoList.OrderByDescending(a => a.Id).ToListAsync();
            List<Sucursal> suc = await _context.Sucursal.ToListAsync();
            ViewBag.Sucursal = suc;
            await _context.DisposeAsync();

            return View(list);
        }
        [HttpPost]
        public async Task<ActionResult> GetNCConfirmadas(int IdEstado, DataTableAjaxRequest dataTableRequest, int Sucursal, DateTime FechaInicio, DateTime FechaFin)
        {
            var dataTable = dataTableRequest.GetProcessed();

            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();

            // Convertimos a lista de IDs
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
               .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower()))
               .FirstOrDefaultAsync();

            IQueryable<NotaCreditoV> notaCreditoList = _context.NotaCreditoV.Where(a => a.IdEstado == IdEstado);

            notaCreditoList = RestriccionesHelper.AplicarRestricciones(
               notaCreditoList,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal),
               data => data.Where(a => idsSucursales.Contains(a.IdSucursal)),
               data => data.Where(a => a.IdPromotor == usuarioLogeado.Id));

            if (Sucursal != 0)
            {
                notaCreditoList = notaCreditoList.Where(nc => nc.IdSucursal == Sucursal);
            }

            notaCreditoList = notaCreditoList.Where(a => a.FechaNotaCredito.Date >= FechaInicio.Date && a.FechaNotaCredito.Date <= FechaFin.Date);

            return Json(await notaCreditoList.GetPaginatedForDataTable(dataTable,
            //Filtro que se aplicara si es necesario hacer una busqueda.
                x => x.NombreCliente.Contains(dataTable.Search)
                    || x.Id.ToString().Contains(dataTable.Search)
                    || x.Promotor.Contains(dataTable.Search)
                    || x.Sucursal.Contains(dataTable.Search)
                    || x.Cedula.Contains(dataTable.Search), 
                x => x.MontoTotal));

        }
        public async Task<IActionResult> DescargarNCConfirmadasExcel(int IdEstado, int Sucursal, DateTime FechaInicio, DateTime FechaFin)
        {
            using var package = new ExcelPackage();
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();

            // Convertimos a lista de IDs
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            var usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower()))
                .FirstOrDefaultAsync();

            IQueryable<NotaCreditoV> notaCreditoList = _context.NotaCreditoV.Where(a => a.IdEstado == IdEstado);

            notaCreditoList = RestriccionesHelper.AplicarRestricciones(
               notaCreditoList,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal),
               data => data.Where(a => idsSucursales.Contains(a.IdSucursal)),
               data => data.Where(a => a.IdPromotor == usuarioLogeado.Id));

            if (Sucursal != 0)
            {
                notaCreditoList = notaCreditoList.Where(nc => nc.IdSucursal == Sucursal);
            }

            notaCreditoList = notaCreditoList.Where(a => a.FechaNotaCredito.Date >= FechaInicio.Date && a.FechaNotaCredito.Date <= FechaFin.Date);

            var notasCredito = await notaCreditoList.ToListAsync();

            var sheet = package.Workbook.Worksheets.Add("Notas de Crédito");
            sheet.Cells["A1"].Value = "Reporte de Notas de Crédito Confirmadas";
            sheet.Cells["A2"].Value = "Fecha de Inicio:";
            sheet.Cells["B2"].Value = FechaInicio.ToString("dd/MM/yyyy");
            sheet.Cells["A3"].Value = "Fecha de Fin:";
            sheet.Cells["B3"].Value = FechaFin.ToString("dd/MM/yyyy");
            var range = sheet.Cells["A5"].LoadFromCollection(notasCredito, true, TableStyles.Light20);

            // Formato de columnas para Dólares
            var NCConfirmadas = sheet.Tables.FirstOrDefault();
            if (NCConfirmadas is not null)
            {
                NCConfirmadas.ShowTotal = true;

                // Formatos personalizados
                int[] numberColumns = new[] { 11 };
                int[] dateColumns = new[] { 10, 12 };

                ExcelHelper.SetColumnsFormat(sheet, NCConfirmadas, numberColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheet, NCConfirmadas, dateColumns, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
            }
            range.AutoFitColumns();

            return File(
                new MemoryStream(package.GetAsByteArray()),
                MimeType.EXCEL,
                $"Notas_Credito_{DateTime.Now:yyyyMMddHHmmss}.xlsx"
            );

        }
        public async Task<IActionResult> BuscarCartera(string termino)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();

            // Convertimos a lista de IDs
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();
            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
               .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower()))
               .FirstOrDefaultAsync();

            List<CarteraV> carteras = await _context.CarteraV
                .Where(a => a.Cedula.Contains(termino)
                    || a.Nombres.Contains(termino)
                    || a.Apellidos.Contains(termino)
                    || a.CodigoCredito.Contains(termino))
                .OrderBy(a => a.Nombres)
                .ToListAsync();

            carteras = carteras.Where(a => a.Saldo > 0).ToList();

            carteras = RestriccionesHelper.AplicarRestricciones_SP(
               carteras,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal).ToList(),
               data => data.Where(a => idsSucursales.Contains(a.IdSucursal)).ToList(),
               data => data.Where(a => a.IdPromotor == usuarioLogeado.Id).ToList());

            if (carteras.Count == 0)
            {
                return Json(new
                {
                    success = false,
                    message = "Este usuario no pertenece a su sucursal."
                });
            }
           
            return PartialView("_DetalleCreditos", carteras);
        }

        public async Task<IActionResult> ConfirmarNotaCredito(int idCredito)
        {
            Cartera cartera = _context.Cartera.Where(a => a.IdCredito == idCredito).FirstOrDefault();

            if (cartera == null)
                return Json(new { success = false, message = "No existe el credito enviado como parametro" });

            try
            {
                int idGestion = 0;

                //Aplicar el abono
                var sqlParameters = new[]
                {
                    new SqlParameter
                    {
                        ParameterName = "IdCredito",
                        Value = idCredito,
                        SqlDbType = System.Data.SqlDbType.Int
                    },
                    new SqlParameter
                    {
                        ParameterName = "MontoRecibido",
                        Value = cartera.Saldo,
                        SqlDbType = System.Data.SqlDbType.Decimal
                    },
                    new SqlParameter
                    {
                        ParameterName = "UserId",
                        Value = this._userLoggedId,
                        SqlDbType = System.Data.SqlDbType.UniqueIdentifier
                    },
                    new SqlParameter
                    {
                        ParameterName = "IdGestion",
                        Value = idGestion,
                        SqlDbType = System.Data.SqlDbType.Int
                    },
                    new SqlParameter
                    {
                        ParameterName = "NotaCredito",
                        Value = true,
                        SqlDbType = System.Data.SqlDbType.Bit
                    }
                };

                var result = await _context.SqlQueryAsync<ObtenerDatosParaAbonoPagoResult>("EXEC Credito.RealizarAbono @IdCredito, @MontoRecibido, @UserId, @IdGestion, @NotaCredito", sqlParameters);
                var resultUpdate = await _context.SqlQueryAsync<ActualizarNotaCreditoResult>("EXEC Credito.ActualizarNotaCredito @IdCredito,@UserId", new[]
                {
                    new SqlParameter
                    {
                        ParameterName = "IdCredito",
                        Value = idCredito,
                        SqlDbType = System.Data.SqlDbType.Int
                    },
                     new SqlParameter
                    {
                        ParameterName = "UserId",
                        Value = this._userLoggedId,
                        SqlDbType = System.Data.SqlDbType.UniqueIdentifier
                    },
                });
                await _context.Procedures.SincronizarDesembolsosDelDiaAsync();
                await _context.DisposeAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al crear la nota de credito");
                return Json(new { success = false, message = ex.Message });
            }

            return Json(new { success = true, message = "OK" });
        }

        public async Task<IActionResult> CrearNota(int idCredito, string tipoNota)
        {
            if (string.IsNullOrEmpty(tipoNota))
                return Json(new { success = false, message = "El tipo de nota de credito esta vacio" });
            
            try
            {
                Cartera cartera = _context.Cartera.Where(a => a.IdCredito == idCredito).FirstOrDefault();

                if (cartera == null)
                    return Json(new { success = false, message = "No existe el credito enviado como parametro" });

                NotaCredito notaCredito = new NotaCredito()
                {
                    Concepto = this.ConceptoNotaCredito(tipoNota.ToUpper()),
                    CreadoEn = DateTime.Now,
                    Fecha = DateTime.Now,
                    IdCreadoPor = this._userLoggedId,
                    IdReferencia = idCredito,
                    MontoTotal = cartera.Saldo,
                    ReferenciaNombre = cartera.Nombres + " " + cartera.Apellidos,
                    TipoNota = tipoNota.ToUpper(),
                    IdEstado = 1
                };

                _context.NotaCredito.Add(notaCredito);
                await _context.SaveChangesAsync();
                await _context.DisposeAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al crear la nota de credito");
                return Json(new { success = false, message = ex.Message });
            }

            return Json(new { success = true, message = "OK" });
        }

        private string ConceptoNotaCredito(string tipoNota)
        {
            string concepto = string.Empty;
            switch (tipoNota)
            {
                case "REPRESTAMO":
                    concepto = "Cancelación de Saldo de Crédito por Represtamo";
                    break;
                case "REESTRUCTURACIONES":
                    concepto = "Cancelación de Saldo de Crédito por Reestructuración";
                    break;
                case "DISPENSA":
                    concepto = "Cancelación de Saldo de Crédito por dispensa de intereses";
                    break;
                case "OTROS":
                    concepto = "Cancelación de Saldo de Crédito - Otros";
                    break;
                default: 
                    concepto = "N/A";
                    break;
            }

            return concepto;
        }

        public async Task<IActionResult> EliminarNotaCredito(int idNota)
        {
            try
            {
                NotaCredito notaCredito = await _context.NotaCredito.Where(x => x.Id == idNota).FirstOrDefaultAsync();
                if (notaCredito != null)
                {
                    await _context.Procedures.BitacoraEliminarNCPendienteAsync(idNota, this._userLoggedId);
                    _context.NotaCredito.Remove(notaCredito);
                    await _context.SaveChangesAsync();             
                    await _context.DisposeAsync();
                }
                return Json(new { success = true, message = "Nota de crédito eliminada correctamente" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al eliminar la nota de crédito");
                return Json(new { success = false, message = "Error al eliminar la nota de crédito" });
            }
        }

        public async Task<IActionResult> EliminarConfirmada(int idNota)
        {
            try
            {
                NotaCredito notaCredito = await _context.NotaCredito.Where(x => x.Id == idNota).FirstOrDefaultAsync();
                if (notaCredito != null)
                {
                    await _context.Procedures.EliminarNotaConfirmadaAsync(idNota, this._userLoggedId);                    
                }

                await _context.DisposeAsync();
                return Json(new { success = true, message = "Nota de crédito eliminada correctamente" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al eliminar la nota de crédito confirmada");
                return Json(new { success = false, message = "Error al eliminar la nota de crédito" });
            }
        }
    }
}
