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