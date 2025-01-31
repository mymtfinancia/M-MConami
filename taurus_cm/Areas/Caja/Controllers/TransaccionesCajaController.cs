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

namespace taurus_cm.Areas.Caja.Controllers
{
    [SecurityFilter]
    [Area("Caja")]
    public class TransaccionesCajaController : BaseController
    {
        private readonly ILogger<TransaccionesCajaController> _logger;
        private readonly credit_managerContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public TransaccionesCajaController(credit_managerContext context, UserManager<IdentityUser> userManager, ILogger<TransaccionesCajaController> logger,
            IHttpContextAccessor accessor, IConfiguration configuration)
            : base(accessor, configuration)
        {
            _logger = logger;
            _context = context;
            _userManager = userManager;
        }
        public IActionResult TransaccionesEntreSucursales()
        {

            List<Sucursal> Sucursales = _context.Sucursal.ToList();         
            this.ViewBag.Sucursal = Sucursales;   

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
        public async Task<IActionResult> RepTransaccionesEntreSucursalesTable(DataTableAjaxRequest dataTableRequest, DateTime? fecInicio, DateTime? fecFinal, int tipoTransa, int sucursal, string nombreSucursal)
        {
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
            if (!(usuarioLogeado.Puesto == (int)EnumPuestos.GerenteGeneral || usuarioLogeado.Puesto == (int)EnumPuestos.SuperAdministrador))
            {
                if (usuarioLogeado.Puesto == (int)EnumPuestos.SupervisorDeCreditos)
                {
                    //Aplicar restriccion por sucursal.                    
                    model = model.Where(a => a.Sucursal == usuarioLogeado.Sucursal);
                }
                else
                {
                    //Solo puede ver su cartera.
                    model = model.Where(a => a.CreadoPorId == usuarioLogeado.Id);
                }
            }

            return Json( await model.GetPaginatedForDataTable(dataTable,
                    x => x.Id == int.Parse(dataTable.Search) || x.TipodeTransaccion.Contains(dataTable.Search),
                    filterSummary: x => x.IdMoneda == 2 ? x.MontoTransaccion : 0,
                    filterSummary2: x => x.IdMoneda == 1 ? x.MontoTransaccion : 0));

        }
        public async Task<IActionResult> ObtenerTransaccionesInactivas(DataTableAjaxRequest dataTableRequest, DateTime? fecInicio, DateTime? fecFinal)
        {
            var dataTable = dataTableRequest.GetProcessed();
            IQueryable<TransaccionesAnuladasV> model = _context.TransaccionesAnuladasV.Where(a => a.FechaTransaccion.Date >= fecInicio.Value.Date && a.FechaTransaccion.Date <= fecFinal.Value.Date);          
                if (fecInicio != null && fecFinal != null)
                {
                    model = model.Where(a => a.FechaTransaccion.Date >= fecInicio && a.FechaTransaccion.Date <= fecFinal);
                }          
                return Json(await model.GetPaginatedForDataTable(dataTable,
                        x => x.IdBitacora == int.Parse(dataTable.Search) || x.NombreColaborador.Contains(dataTable.Search)));
        }

        public async Task<IActionResult> ExcelListadoTransaccionesEntreSucursales(int sucursalId, int tipoTransaccionId, DateTime? fecInicio, DateTime? fecFinal, int estado)
        {
            List<TransaccionV> cordoba = new();
            List<TransaccionV> dolares = new();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower()))
                .FirstOrDefaultAsync();

            using var package = new ExcelPackage();
            var query = _context.TransaccionV
                .Where(a => a.FechaTransaccion.Date >= fecInicio.Value.Date && a.FechaTransaccion.Date <= fecFinal.Value.Date)
                .AsQueryable();

            if (!(usuarioLogeado.Puesto == (int)EnumPuestos.GerenteGeneral || usuarioLogeado.Puesto == (int)EnumPuestos.SuperAdministrador))
            {
                if (usuarioLogeado.Puesto == (int)EnumPuestos.SupervisorDeCreditos)
                {
                    query = query.Where(a => a.Sucursal == usuarioLogeado.Sucursal);
                }
                else
                {
                    query = query.Where(a => a.CreadoPorId == usuarioLogeado.Id);
                }
            }
            if (sucursalId != 0)
            {
                //    Si tanto sucursal como cajero están seleccionados
                query = query.Where(a => a.Sucursal == sucursalId);
            }

            if (tipoTransaccionId != 0)
            {
                // Solo filtrar por tipo de transaccion
                query = query.Where(a => a.TipoTransaccionId == tipoTransaccionId);
            }
            if (estado == 0)
            {
                query = query.Where(a => a.Estado == estado);
              
                var data = await query
                    .OrderBy(a => a.FechaTransaccion.Date)
                    .ThenBy(a => a.NombreSucursal)
                    .ToListAsync();

                cordoba = data.Where(x => x.IdMoneda == 2).ToList();
                dolares = data.Where(x => x.IdMoneda == 1).ToList();

                // Crear la primera hoja (montos en córdobas)
                using ExcelWorksheet sheet = package.Workbook.Worksheets.Add("Transaccionesen cordobas");
                using ExcelWorksheet sheet1 = package.Workbook.Worksheets.Add("Transaccionesen dolares");


                //Columna y Fila donde se escribe el Titulo del Reporte.
                sheet.Cells["A2"].Value = $"REPORTE DE TRANSACCIONES - GENERADO EL {DateTime.Now:dd/MM/yyyy hh:mm tt}";

                var range = sheet.Cells["A4"].LoadFromCollection(cordoba, true, TableStyles.Light20);
                var table = sheet.Tables.FirstOrDefault();

                //Formato de columnas de tabla.
                if (table is not null)
                {
                    //Columnas para sumatoria
                    int[] numberColumns = new[] { 10 };
                    int[] dateColumns = new[] { 11, 19 };
                    table.ShowTotal = true;

                    ExcelHelper.SetColumnsFormat(sheet, table, numberColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                    ExcelHelper.SetColumnsFormat(sheet, table, dateColumns, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
                }

                //Columna y Fila donde se escribe el Titulo del Reporte de la segunda hoja.
                sheet1.Cells["A2"].Value = $"REPORTE DE TRANSACCIONES - GENERADO EL {DateTime.Now:dd/MM/yyyy hh:mm tt}";
                var range1 = sheet1.Cells["A4"].LoadFromCollection(dolares, true, TableStyles.Light20);
                var table1 = sheet1.Tables.FirstOrDefault();

                //Formato de columnas de tabla.
                if (table1 is not null)
                {
                    //Columnas para sumatoria
                    int[] numberColumns = new[] { 10 };
                    int[] dateColumns = new[] { 11, 19 };
                    table1.ShowTotal = true;

                    ExcelHelper.SetColumnsFormat(sheet1, table1, numberColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                    ExcelHelper.SetColumnsFormat(sheet1, table1, dateColumns, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
                }
                int horaColumnIndex = 12; // Cambia este valor según el índice real de la columna de la hora (1-based index)

                // Aplicar formato de hora a la hoja de Córdobas
                foreach (var cell in sheet.Cells[4, horaColumnIndex, 12 + cordoba.Count, horaColumnIndex])
                {
                    if (DateTime.TryParse(cell.Text, out DateTime hora))
                    {
                        cell.Value = hora;
                        cell.Style.Numberformat.Format = "hh:mm AM/PM";
                    }
                }

                // Aplicar formato de hora a la hoja de Dólares
                foreach (var cell in sheet1.Cells[4, horaColumnIndex, 12 + dolares.Count, horaColumnIndex])
                {
                    if (DateTime.TryParse(cell.Text, out DateTime hora))
                    {
                        cell.Value = hora;
                        cell.Style.Numberformat.Format = "hh:mm AM/PM";
                    }
                }
                //Ajustando todas las columnas.
                sheet.Cells[range.Address].AutoFitColumns();
                sheet1.Cells[range1.Address].AutoFitColumns();

                return File(new MemoryStream(package.GetAsByteArray()), MimeType.EXCEL, $"Reporte_Transaccione_Caja_Sucursales {DateTime.Now}.xlsx");
            }

            if (estado == 1)
            {
               var datos1 = _context.TransaccionesAnuladasV
              .Where(a => a.FechaTransaccion.Date >= fecInicio.Value.Date && a.FechaTransaccion.Date <= fecFinal.Value.Date)
              .AsQueryable();


                var datos = await datos1
                    .OrderBy(a => a.FechaTransaccion.Date)
                    .ThenBy(a => a.NombreColaborador)
                    .ToListAsync();              

                // Crear la primera hoja (montos en córdobas)
                using ExcelWorksheet sheet = package.Workbook.Worksheets.Add("Transacciones anuladas");
                
                //Columna y Fila donde se escribe el Titulo del Reporte.
                sheet.Cells["A2"].Value = $"REPORTE DE TRANSACCIONES ANULADAS - GENERADO EL {DateTime.Now:dd/MM/yyyy hh:mm tt}";

                var range = sheet.Cells["A4"].LoadFromCollection(datos, true, TableStyles.Light20);
                var table = sheet.Tables.FirstOrDefault();

                //Formato de columnas de tabla.
                if (table is not null)
                {
                    //Columnas para sumatoria
                    int[] numberColumns = new[] { 10 };
                    int[] dateColumns = new[] { 11, 19 };
                    table.ShowTotal = true;

                    ExcelHelper.SetColumnsFormat(sheet, table, numberColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                    ExcelHelper.SetColumnsFormat(sheet, table, dateColumns, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
                }
                int horaColumnIndex2 = 12;
                foreach (var cell in sheet.Cells[4, horaColumnIndex2, 12 + cordoba.Count, horaColumnIndex2])
                {
                    if (DateTime.TryParse(cell.Text, out DateTime hora))
                    {
                        cell.Value = hora;
                        cell.Style.Numberformat.Format = "hh:mm AM/PM";
                    }
                }                
                sheet.Cells[range.Address].AutoFitColumns();
            }
            return File(new MemoryStream(package.GetAsByteArray()), MimeType.EXCEL, $"Reporte_Transaccione_Caja_Sucursales {DateTime.Now}.xlsx");

        }

        public async Task<IActionResult> GuardarTransaccion(int SucuralOrigenId, int SucursalDestinoId, decimal Monto, int Moneda, string Descripcion, string Referencia, DateTime FechaTransaccion)
        {
            FechaTransaccion = DateTime.Now;
            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                 .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower()))
                 .FirstOrDefaultAsync();
            IQueryable<TransaccionesCaja> transacciones = _context.TransaccionesCaja;

            if (!(usuarioLogeado.Puesto == (int)EnumPuestos.GerenteGeneral || usuarioLogeado.Puesto == (int)EnumPuestos.SuperAdministrador))
            {
                if (usuarioLogeado.Puesto == (int)EnumPuestos.SupervisorDeCreditos)
                {
                    //Aplicar restriccion por sucursal.                    
                    transacciones = transacciones.Where(a => a.Id == usuarioLogeado.Id);
                }
                else
                {
                    //Solo puede ver su cartera.
                    transacciones = transacciones.Where(a => a.Id == usuarioLogeado.Id);
                }
            }

            try
            {
                var cajaOrigen = await _context.Cajas
                    .Where(c => c.IdSucursal == SucuralOrigenId)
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
                    .Where(c => c.IdSucursal == SucursalDestinoId)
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
                        ParameterName = "IdSucursalOrigen",
                        Value = SucuralOrigenId,
                        SqlDbType = System.Data.SqlDbType.Int
                    },
                    new Microsoft.Data.SqlClient.SqlParameter
                    {
                        ParameterName = "IdSucursalDestino",
                        Value = SucursalDestinoId,
                        SqlDbType = System.Data.SqlDbType.Int
                    },
                    new Microsoft.Data.SqlClient.SqlParameter
                    {
                        ParameterName = "@UsuarioId",
                        Value = this._userLoggedId,
                        SqlDbType = System.Data.SqlDbType.UniqueIdentifier
                    }
                };
                var result = await _context.Database.ExecuteSqlRawAsync("EXEC [Caja].[CrearTransaccionEntreSucursales] @MontoTransaccion,@IdMoneda,@Descripcion,@Referencia,@FechaTransaccion,@IdSucursalOrigen,@IdSucursalDestino,@UsuarioId", sqlParameters);
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al ejecutar la accion de usuario");
                return Json(new { success = false, message = "Ocurrio un error al guardar los datos" });
            }
        }
        public async Task<IActionResult> ObtenerInformacionCaja(int SucursalId)
        {
            Cajas cajas = new();
            cajas = await _context.Cajas.Where(x => x.IdSucursal == SucursalId).FirstOrDefaultAsync();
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