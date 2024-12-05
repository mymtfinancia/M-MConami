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
            List<TipoTransaccion> tipoTransaccion = _context.TipoTransaccion.ToList();
            List<Sucursal> sucursales = _context.Sucursal.ToList();
            

            this.ViewBag.TipoTransaccion = tipoTransaccion;
            this.ViewBag.Sucursal = sucursales;

            return View();
        }

        [HttpGet]
        public IActionResult ListadodeTransacciones()
        {
            return View();
        }
        public async Task<IActionResult> GuardarTransaccion(int tipodetransaccion,int movimiento,decimal monto,int tipodemoneda,string descripcion, string referencia, int creadopor,DateTime fechadetransaccion)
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
                TransaccionesCaja model = new();

                model.Id = 1;
                model.IdCaja = 3;
                model.TipoTransaccionId = tipodetransaccion;
                model.MovimientoId = 1;
                model.MontoTransaccion = monto;
                model.IdMoneda = tipodemoneda;
                model.Descripcion = descripcion;
                model.Referencia = referencia;
                model.CreadoPorId = creadopor;
                model.FechaTransaccion = fechadetransaccion;
                await _context.AddAsync(model);
                await _context.SaveChangesAsync();
                await _context.DisposeAsync();
                return Json(new { Success = true, Message = "OK" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al guardar el departamento");
               
            }
            return View(transacciones);
        }
    }
}
