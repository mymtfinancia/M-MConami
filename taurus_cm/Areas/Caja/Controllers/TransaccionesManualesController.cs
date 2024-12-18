using DocumentFormat.OpenXml.Office2010.Excel;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Utils;
using taurus_data.Models.Database;

namespace taurus_cm.Areas.Caja.Controllers
{
    [SecurityFilter]
    [Area("Caja")]
    public class TransaccionesManualesController : BaseController
    {

        private readonly ILogger<TransaccionesManualesController> _logger;
        private readonly credit_managerContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public TransaccionesManualesController(credit_managerContext context, UserManager<IdentityUser> userManager, ILogger<TransaccionesManualesController> logger,
            IHttpContextAccessor accessor, IConfiguration configuration)
            : base(accessor, configuration)
        {
            _logger = logger;
            _context = context;
            _userManager = userManager;
        }

        // GET: TransaccionesManualesController
        public async Task<ActionResult> TransaccionesManuales()
        {
            try
            {
                Cajas caja = new();
                
                DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

                List<TipoTransaccion> tipoTransaccion = _context.TipoTransaccion.ToList();

                caja = await _context.Cajas.Where(x => x.IdSucursal == usuarioLogeado.Sucursal).FirstOrDefaultAsync();

                this.ViewBag.TipoTransaccion = tipoTransaccion;

                this.ViewBag.Cajas = caja;

                return View();
            }
            catch (Exception ex)
            {
                return Json(new {MessagePack = ex.Message});
            }

        }

        [HttpPost]
        public async Task<ActionResult> CrearTransaccion(int TipoTransaccion, int movimiento,decimal monto, int Moneda, string descripcion, string referencia)
        {
            try
            {
               
                DateTime fechaActual = DateTime.Now;

                if (monto <= 0 )
                {
                    return Json(new
                    {
                        Success = false,
                        Message = "El monto es invalido."
                    });
                }
                
                var respuesta = await _context.Procedures.CrearTransaccionAsync(monto, movimiento, Moneda, descripcion, referencia, fechaActual, TipoTransaccion, this._userLoggedId);

                // Validar respuesta del procedimiento
                if (respuesta == null )
                {
                    return Json(new
                    {
                        Success = false,
                        Message = "No se pudo crear la transacción. Por favor, inténtelo de nuevo."
                    });
                }

                return Json(new
                {
                    Success = true,
                    Message = "Transacción creada exitosamente."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener los montos a arquear.");
                return Json(new { MessagePack = ex.Message });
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

        // GET: TransaccionesManualesController/Details/5
        public ActionResult Details(int id)
        {
            return View();
        }

        // GET: TransaccionesManualesController/Create
        public ActionResult Create()
        {
            return View();
        }

        // POST: TransaccionesManualesController/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(IFormCollection collection)
        {
            try
            {
                return RedirectToAction(nameof(Index));
            }
            catch
            {
                return View();
            }
        }

        // GET: TransaccionesManualesController/Edit/5
        public ActionResult Edit(int id)
        {
            return View();
        }

        // POST: TransaccionesManualesController/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(int id, IFormCollection collection)
        {
            try
            {
                return RedirectToAction(nameof(Index));
            }
            catch
            {
                return View();
            }
        }

        // GET: TransaccionesManualesController/Delete/5
        public ActionResult Delete(int id)
        {
            return View();
        }

        // POST: TransaccionesManualesController/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id, IFormCollection collection)
        {
            try
            {
                return RedirectToAction(nameof(Index));
            }
            catch
            {
                return View();
            }
        }
    }
}
