using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Data.SqlClient;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Utils;
using taurus_data.Constants;
using taurus_data.Models.Database;

namespace taurus_cm.Areas.Caja.Controllers
{
    [SecurityFilter]
    [Area("Caja")]
    public class ListaCajasController : BaseController
    {

        private readonly ILogger<ListaCajasController> _logger;
        private readonly credit_managerContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public ListaCajasController(credit_managerContext context, UserManager<IdentityUser> userManager, ILogger<ListaCajasController> logger,
            IHttpContextAccessor accessor, IConfiguration configuration)
            : base(accessor, configuration)
        {
            _logger = logger;
            _context = context;
            _userManager = userManager;
        }
        // GET: ListaCajasController
        public async Task<ActionResult> Index()
        {
            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            IQueryable<ListaCajas> model = _context.ListaCajas;

            if (!(usuarioLogeado.Puesto == (int)EnumPuestos.GerenteGeneral || usuarioLogeado.Puesto == (int)EnumPuestos.SuperAdministrador))
            {
                if (usuarioLogeado.Puesto == (int)EnumPuestos.SupervisorDeCreditos)
                {
                    //Aplicar restriccion por sucursal.
                    model = model.Where(a => a.IdSucursal.Equals(usuarioLogeado.Sucursal));
                }
            }
            var data = model.OrderByDescending(a => a.Id).ToList();
            var sucursales = await _context.Sucursal.ToListAsync();
            var datosColaboradores = await _context.DatosGeneralesColaborador.ToListAsync();

            ViewBag.DatosGeneralesColaborador = datosColaboradores;
            ViewBag.Sucursal = sucursales;
            return View(data);
        }
        [HttpPost]
        public async Task<ActionResult> RegistrarCaja(int IdSucursal, int IdCajero)
        {
            try
            {
                var CajeroMismaSucursal = _context.DatosGeneralesColaborador
                   .FirstOrDefault(d => d.Sucursal == IdSucursal && d.Id == IdCajero);

                if (CajeroMismaSucursal == null)
                {
                    return Json(new
                    {
                        Success = false,
                        Message = "El cajero no pertenece a esta sucursal. Seleccione un cajero válido."
                    });
                }

                var cajaExistente = _context.Cajas
                    .Where(c => c.IdSucursal == IdSucursal) 
                    .OrderByDescending(c => c.FechaCreacion) 
                    .FirstOrDefault(); 

                if (cajaExistente != null && cajaExistente.IdEstado != 2) 
                {
                    return Json(new
                    {
                        Success = false,
                        Message = "La sucursal ya tiene una caja activa. La caja anterior debe estar Inactiva para crear una nueva."
                    });
                }

                var cajaCajero = _context.Cajas
                    .Where(c => c.IdCajero == IdCajero && c.IdSucursal == IdSucursal) 
                    .OrderByDescending(c => c.FechaCreacion) 
                    .FirstOrDefault(); 

                if (cajaCajero != null && cajaCajero.IdEstado != 2) 
                {
                    return Json(new
                    {
                        Success = false,
                        Message = "Este cajero ya tiene una caja activa en esta sucursal. La caja anterior debe estar Inactiva para crear una nueva."
                    });
                }

               
                var nuevaCaja = new Cajas
                {
                    FechaCreacion = DateTime.Now,
                    IdSucursal = IdSucursal,
                    IdEstado = 1,
                    IdCajero = IdCajero,
                    MontoInicial = 0,
                    MontoTotalDolares=0,
                    TotalEgresosDolares=0,
                    TotalIngresosDolares = 0,
                    TotalIngresos = 0,
                    TotalEgresos = 0,
                    Balance = 0,
                    BalanceDolares=0
                };

                _context.Cajas.Add(nuevaCaja);
                await _context.SaveChangesAsync();
                await _context.DisposeAsync();

                // Retornar respuesta en caso de éxito
                return Json(new
                {
                    Success = true,
                    Message = "Caja creada exitosamente."
                });
            }
            catch (Exception ex)
            {

                _logger.LogError(ex, "Error al crear la Caja. Excepción: {ExceptionMessage}, StackTrace: {StackTrace}", ex.Message, ex.StackTrace);


                return Json(new
                {
                    Success = false,
                    Message = ex.Message,
                    StackTrace = ex.StackTrace
                });
            }
        }
        [HttpGet]
        public JsonResult ObtenerCajerosPorSucursal(int idSucursal)
        {
            var cajeros = _context.DatosGeneralesColaborador
                .Where(c => c.Sucursal == idSucursal)
                .Select(c => new { c.Id, c.Nombres ,c.Apellidos })
                .ToList();

            return Json(cajeros);
        }

       
        [HttpGet]
        public async Task<ActionResult> Caja(int id)
        {
            var caja = await _context.ListaCajas
                .Where(c => c.Id == id)
                .FirstOrDefaultAsync();

            // Obtener las transacciones asociadas a la caja
            var cajaTransacciones = await _context.Procedures.sp_TransaccionesPorCajaAsync(id);

            // Filtrar las transacciones por la fecha actual
            cajaTransacciones = cajaTransacciones
                .Where(a => a.FechaTransaccion.Date == DateTime.Now.Date)
                .ToList();  // Asegúrate de convertirlo a lista si necesitas hacerlo

            if (cajaTransacciones == null || caja == null)
            {
                return Json(new { success = false });
            }

            ViewBag.sp_TransaccionesPorCajaResult = cajaTransacciones;

            return View(caja);
        }
        [HttpPost]
        public async Task<JsonResult> InactivarCaja(int IdCaja)
        {
            try
            {
                // Buscar la caja
                var caja = await _context.Cajas.FirstOrDefaultAsync(c => c.Id == IdCaja);

                // Validar si la caja existe
                if (caja == null)
                {
                    return Json(new
                    {
                        success = false,
                        message = "La caja no existe o ya fue eliminada."
                    });
                }

                if (caja.IdEstado == 2)
                {
                    return Json(new
                    {
                        success = false,
                        message = "No se puede inactivar una caja que esta Inactiva."
                    });
                }

                caja.IdEstado = 2;

                await _context.SaveChangesAsync();

                await _context.DisposeAsync();

                return Json(new
                {
                    success = true,
                    message = "Esta caja se ha inactivado correctamente."
                });
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = "Ocurrió un error al intentar inactivar la caja. Inténtalo de nuevo.",
                    error = ex.Message 
                });
            }
        }

        [HttpPost]
        public async Task<JsonResult> iniciarCaja(int IdCaja)
        {
            try
            {
                var caja = _context.Procedures.AbrirCajaAsync(IdCaja);

                return Json(new
                {
                    success = true,
                    message = "Esta caja se ha iniciado correctamente."
                });
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = "Ocurrió un error al intentar iniciar la caja. Inténtalo de nuevo.",
                    error = ex.Message
                });
            }
        }


        public ActionResult HistorialCaja(int id)
        {
            return View();
        }
      

        // POST: ListaCajasController/Create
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

        // GET: ListaCajasController/Edit/5
        public ActionResult Edit(int id)
        {
            return View();
        }

        // POST: ListaCajasController/Edit/5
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

        // GET: ListaCajasController/Delete/5
        public ActionResult Delete(int id)
        {
            return View();
        }

        // POST: ListaCajasController/Delete/5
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
