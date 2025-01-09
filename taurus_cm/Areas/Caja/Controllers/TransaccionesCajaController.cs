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
            List<Sucursal> Sucursales = _context.Sucursal.ToList();
            //var usuario = _context.DatosGeneralesColaborador.ToListAsync();
            this.ViewBag.Sucursal = Sucursales;
            //this.ViewBag.DatosGeneralesColaborador = usuario.Result;

            return View();
        }
       public async Task<IActionResult> RepTransaccionesEntreSucursalesTable(DataTableAjaxRequest dataTableRequest, DateTime? fecInicio, DateTime? fecFinal,int cajeros, int sucursal, string nombreSucursal)
       {
            var dataTable = dataTableRequest.GetProcessed();
            IQueryable<TransaccionV> model = _context.TransaccionV.Where(t => t.Estado == 0);
            
            //IQueryable<DatosGeneralesColaborador>  = _context.DatosGeneralesColaborador;
            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            
            //Filtros personalizados
            if (sucursal != 0 && cajeros != 0)
            {
            //    Si tanto sucursal como cajero están seleccionados
                model = model.Where(a => a.Sucursal == sucursal && a.CreadoPorId == cajeros);
            }
            if (sucursal != 0 && cajeros == 0)
            {
                // Solo filtrar por sucursal
                model = model.Where(a =>a.Sucursal  == sucursal);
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
                
            var dataTableResult = await model.GetPaginatedForDataTable(dataTable,
                    (x => x.Id == int.Parse(dataTable.Search) || x.TipodeTransaccion.Contains(dataTable.Search)));

                return Json(dataTableResult);
    
       }

        public async Task<IActionResult> ExcelListadoTransaccionesEntreSucursales(int sucursal, int cajeros, DateTime? fecInicio, DateTime? fecFinal)
        {
            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
              .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower()))
              .FirstOrDefaultAsync();

            using var package = new ExcelPackage();
            var query = _context.TransaccionV
                 .Where(a => a.FechaTransaccion.Date >= fecInicio.Value.Date && a.FechaTransaccion.Date <= fecFinal.Value.Date).AsQueryable();


            if (!(usuarioLogeado.Puesto == (int)EnumPuestos.GerenteGeneral || usuarioLogeado.Puesto == (int)EnumPuestos.SuperAdministrador))
            {
                if (usuarioLogeado.Puesto == (int)EnumPuestos.SupervisorDeCreditos)
                {
                    //Aplicar restriccion por sucursal.                   
                    query = query.Where(a => a.Sucursal == usuarioLogeado.Sucursal);
                }
                else
                {
                    //Solo puede ver su cartera.
                    query = query.Where(a => a.CreadoPorId == usuarioLogeado.Id);
                }
            }

            // Aplicar filtros adicionales
            if (sucursal != 0 && cajeros > 0)
            {
                query = query.Where(a => a.Sucursal == sucursal && a.IdColaborador == cajeros);
            }
            if (sucursal != 0)
            {
                query = query.Where(a => a.Sucursal == sucursal && a.IdColaborador == cajeros);
            }
            if (cajeros != 0)
            {
                query = query.Where(a => a.IdColaborador == cajeros);
            }

            var data = await query
                        .OrderBy(a => a.FechaTransaccion.Date)
                        .ThenBy(a => a.NombreSucursal)
                        .ToListAsync();

            //Nombre de la hoja excel
            using ExcelWorksheet sheet = package.Workbook.Worksheets.Add("Transacciones entre Caja-Sucursales");

            //Columna y Fila donde se escribe el Titulo del Reporte.
            sheet.Cells["A2"].Value = $"REPORTE DE TRANSACCIONES - GENERADO EL {DateTime.Now:dd/MM/yyyy hh:mm tt}";

            var range = sheet.Cells["A4"].LoadFromCollection(data, true, TableStyles.Light20);
            var table = sheet.Tables.FirstOrDefault();
     
            //Formato de columnas de tabla.
            if (table is not null)
            {
                //Columnas para sumatoria
                int[] numberColumns = new[] {9 };
                int[] dateColumns = new[] { 10,18};
                table.ShowTotal = true;

                ExcelHelper.SetColumnsFormat(sheet, table, numberColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheet, table, dateColumns, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
            }
            //Ajustando todas las columnas.
            range.AutoFitColumns();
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
            return Json(new { 
                success = true,
                data = cajas
            });
        }

        [HttpPost]
        public async Task<IActionResult> ObtenerCajerosPorSucursal( int SucursalId)
        { 
            var cajeros = await _context.DatosGeneralesColaborador
            .Where(c => c.Sucursal == SucursalId && c.Puesto == 8)
            .Select(c => new { c.Id, NombreCompleto = c.Nombres + " " + c.Apellidos })
            .OrderBy(c => c.NombreCompleto)
            .ToListAsync();

            if (cajeros == null)
            {
                return Json(new { success = false, message = "No hay cajeros disponibles para esta sucursal." });
            }
        

            return Json( cajeros );
        }

        public async Task<IActionResult> EliminarTransaccionCajaCaja(int id)
        {
            try
            {
                await _context.Procedures.sp_anularTransaccioncajacajaAsync(id, this._userLoggedId);

                return Json(new { success = true, message = "Transacción anulada correctamente." });
            }
            catch (SqlException ex) when (ex.Number == 50001)
            {
                return Json(new { success = false, message = ex.Message }); // Mensaje: Solo transacciones del día actual
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al anular la transacción.");
                return Json(new { success = false, message = "Ocurrió un error al anular la transacción." });
            }
        }


    }
}
