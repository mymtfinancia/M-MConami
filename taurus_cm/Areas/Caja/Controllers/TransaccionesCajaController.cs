using DocumentFormat.OpenXml.EMMA;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Models;
using taurus_cm.Utils;
using taurus_data.Constants;
using taurus_data.Models.Database;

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
        public async Task<IActionResult> ListadodeTransacciones(DateTime fecInicio, DateTime fecFinal, int cajeros, int sucursal)
        {
            List<Sucursal> Sucursales = _context.Sucursal.ToList();       
            List<ObtenerUsuariosResult> usuario = await _context.Procedures.ObtenerUsuariosAsync(this._userLoggedId);

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                 .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower()))
                 .FirstOrDefaultAsync();
            List<TransaccionV> transacciones = _context.TransaccionV.ToList();         

            var query = _context.TransaccionV
                      .Where(x => x.FechaTransaccion.Date >= fecInicio.Date && x.FechaTransaccion.Date <= fecFinal.Date)
                      .AsQueryable();

            if (!(usuarioLogeado.Puesto == (int)EnumPuestos.GerenteGeneral || usuarioLogeado.Puesto == (int)EnumPuestos.SuperAdministrador))
            {
                if (usuarioLogeado.Puesto == (int)EnumPuestos.SupervisorDeCreditos)
                {
                    query = query.Where(a => a.CreadoPorId == usuarioLogeado.Id);
                }
                else
                {
                    query = query.Where(a => a.Id == usuarioLogeado.Id);
                }
            }

            if (cajeros > 0)
                query = query.Where(a => a.CreadoPorId == cajeros);

            if (sucursal != 0)
            {
                var q = _context.Sucursal
                      .Where(x => x.Id == sucursal)
                      .AsQueryable();                
            }


            if (cajeros != 0)
            {
                var consul = _context.DatosGeneralesColaborador
                      .Where(x => x.Id == cajeros)
                      .AsQueryable();
            }

            this.ViewBag.Sucursal = Sucursales;
            ViewBag.oficiales = usuario;
            return View(transacciones.OrderBy(a => a.Id).ToList());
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
                return Json(new { success = false });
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
    }
}
