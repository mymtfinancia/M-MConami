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
        public IActionResult TransaccionesCaja()
        {
            List<Cajas> saldoinicial = _context.Cajas.ToList();
            List<Sucursal> Sucursales = _context.Sucursal.ToList();
            this.ViewBag.Sucursal = Sucursales;
            this.ViewBag.Cajas = saldoinicial;
            return View();
           
        }

        [HttpGet]
        public IActionResult ListadodeTransacciones()
        {
            List<Sucursal> Sucursales = _context.Sucursal.ToList();                 
            this.ViewBag.Sucursal = Sucursales;      

            return View();
        }
       public async Task<IActionResult> RepTransaccionesEntreSucursalesTable(DataTableAjaxRequest dataTableRequest, DateTime? fecInicio, DateTime? fecFinal,int cajeros, int sucursal)
       {
            var dataTable = dataTableRequest.GetProcessed();
            IQueryable<TransaccionV> model = _context.TransaccionV;
            //IQueryable<DatosGeneralesColaborador>  = _context.DatosGeneralesColaborador;
            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            if (sucursal != 0)
            {
                model = model.Where(a => a.Sucursal == sucursal);
            }
            if (cajeros > 0)
            {
                model = model.Where(a => a.CreadoPorId == cajeros);
            }

            //Filtros personalizados
            //if (sucursal != 0 && cajeros != 0)
            //{
            //    // Si tanto sucursal como cajero están seleccionados
            //    model = model.Where(a => a.Sucursal == sucursal && a.IdColaborador == cajeros);
            //}
            //else if (sucursal != 0)
            //{
            //    // Solo filtrar por sucursal
            //    model = model.Where(a => a.Sucursal == sucursal);
            //}
            //else if (cajeros != 0)
            //{
            //    // Solo filtrar por cajero
            //    model = model.Where(a => a.IdColaborador == cajeros);
            //}
            //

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
                    (x => x.Descripcion.Contains(dataTable.Search) || x.Referencia.Contains(dataTable.Search)),
                    x => x.MontoTransaccion);

                return Json(dataTableResult);
    
       }

        public async Task<IActionResult> ExcelListadoTransaccionesEntreSucursales()
        {
            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();
            IQueryable<TransaccionV> data = _context.TransaccionV;

            //Aplicar filtro por sucursal
            if (!(usuarioLogeado.Puesto == (int)EnumPuestos.GerenteGeneral || usuarioLogeado.Puesto == (int)EnumPuestos.SuperAdministrador))
            {
                if (usuarioLogeado.Puesto == (int)EnumPuestos.SupervisorDeCreditos)
                {
                    //Aplicar restriccion por sucursal.                    
                    data = data.Where(a => a.Sucursal == usuarioLogeado.Sucursal);
                }
                else
                {
                    //Solo puede ver su cartera.
                    data = data.Where(a => a.CreadoPorId == usuarioLogeado.Id);
                }
            }
            using var package = new ExcelPackage();
            using ExcelWorksheet sheet = package.Workbook.Worksheets.Add("Transacciones entre Caja-Sucursales");

            sheet.Cells["B2"].Value = $"REPORTE DE TRANSACCIONES ENTRE SUCURSALES - GENERADO EL {DateTime.Now:dd/MM/yyyy hh:mm tt}";

            //Cargando tabla.
            var range = sheet.Cells["A4"].LoadFromCollection(data.OrderBy(a => a.FechaTransaccion).ToList(), true, TableStyles.Light20);
            var table = sheet.Tables.FirstOrDefault();

            //Formato de columnas de tabla.
            if (table is not null)
            {
                //Columnas para sumatoria             
                table.ShowTotal = true;
            }

            //Ajustando todas las columnas.
            range.AutoFitColumns();
            return File(new MemoryStream(package.GetAsByteArray()), MimeType.EXCEL, $"Reporte_Transaccione_Caja_Sucursales {DateTime.Now}.xlsx");
        }

        public async Task<IActionResult> GuardarTransaccion(int SucuralOrigenId, int SucursalDestinoId, decimal Monto, int Moneda, string Descripcion, string Referencia, DateTime FechaTransaccion)
        {
           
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
                decimal balanceDisponible = Moneda == 1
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
            .Where(c => c.Sucursal == SucursalId)
            .Select(c => new { c.Id, NombreCompleto = c.Nombres + " " + c.Apellidos })
            .OrderBy(c => c.NombreCompleto)
            .ToListAsync();

            if (cajeros == null)
            {
                return Json(new { success = false, message = "No hay cajeros disponibles para esta sucursal." });
            }
        

            return Json( cajeros );
        }
    }
}
