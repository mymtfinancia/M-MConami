using Microsoft.AspNetCore.Mvc;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.DataAccess.RecursosHumanos;
using taurus_cm.Models.RecursosHumanos.ViewModel;
using taurus_cm.Utils;
using taurus_data.Interfaces;
using taurus_data.Models.Database;

namespace taurus_cm.Areas.RecursosHumanos.Controllers
{
    [SecurityFilter(actionName: "")]
    [Area("RecursosHumanos")]
    public class AdelantoAguinaldoController : BaseController
    {
        private readonly AdelantoAguinaldoDataAccess _adelantoAguinaldoDataAccess;

        public AdelantoAguinaldoController(
            credit_managerContext context,
            IConfiguration configuration,
            IHttpContextAccessor httpContextAccessor,
            IApplicationUser applicationUser) : base(httpContextAccessor, configuration)
        {
            _adelantoAguinaldoDataAccess = new AdelantoAguinaldoDataAccess(context, applicationUser);
        }

        public async Task<IActionResult> Index(int? anio = null, int? sucursalTrabajoId = null)
        {
            ViewBag.Title = "Adelanto de aguinaldo";
            ViewBag.SucursalTrabajoId = sucursalTrabajoId;

            var modelo = await _adelantoAguinaldoDataAccess.ObtenerIndexAsync(anio, sucursalTrabajoId);
            return View(modelo);
        }

        [HttpGet]
        [SecurityFilter("Index")]
        public async Task<IActionResult> Crear(int? anio = null, int? sucursalTrabajoId = null)
        {
            ViewBag.Title = "Nueva solicitud de adelanto de aguinaldo";
            ViewBag.SucursalTrabajoId = sucursalTrabajoId;

            var modelo = await _adelantoAguinaldoDataAccess.ObtenerIndexAsync(anio, sucursalTrabajoId);
            return View(modelo);
        }

        [HttpGet]
        [SecurityFilter("Index")]
        public async Task<IActionResult> Calcular(int empleadoId, int anio, string tipoCalculo, DateTime? fechaReferencia = null)
        {
            try
            {
                var calculo = await _adelantoAguinaldoDataAccess.CalcularAsync(
                    empleadoId,
                    anio,
                    "AL_DIA",
                    null);

                return Json(new
                {
                    success = true,
                    data = calculo
                });
            }
            catch (Exception ex)
            {
                Response.StatusCode = 500;
                return Json(new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [SecurityFilter("Index")]
        public async Task<IActionResult> Crear(CrearAdelantoAguinaldoViewModel vm)
        {
            try
            {
                if (!PuedeEditarRecurso())
                    return JsonPermisoDenegado("crear adelantos de aguinaldo");

                vm.TipoCalculo = "AL_DIA";
                vm.FechaReferencia = null;

                if (vm.MontoSolicitado <= 0)
                    return Json(new
                    {
                        success = false,
                        message = "Debe ingresar un monto mayor a cero."
                    });

                await _adelantoAguinaldoDataAccess.CrearAsync(vm, _userLoggedId);

                return Json(new
                {
                    success = true,
                    message = "La solicitud de adelanto de aguinaldo fue registrada correctamente."
                });
            }
            catch (Exception ex)
            {
                Response.StatusCode = 500;
                return Json(new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [SecurityFilter("Index")]
        public async Task<IActionResult> Aprobar(RevisarAdelantoAguinaldoViewModel vm)
        {
            try
            {
                if (!PuedeEditarRecurso())
                    return JsonPermisoDenegado("aprobar adelantos de aguinaldo");

                await _adelantoAguinaldoDataAccess.AprobarAsync(vm, _userLoggedId);

                return Json(new
                {
                    success = true,
                    message = "La solicitud fue aprobada correctamente. El monto sera descontado del aguinaldo final de ese periodo."
                });
            }
            catch (Exception ex)
            {
                Response.StatusCode = 500;
                return Json(new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [SecurityFilter("Index")]
        public async Task<IActionResult> Rechazar(RevisarAdelantoAguinaldoViewModel vm)
        {
            try
            {
                if (!PuedeEliminarRecurso())
                    return JsonPermisoDenegado("rechazar adelantos de aguinaldo");

                await _adelantoAguinaldoDataAccess.RechazarAsync(vm, _userLoggedId);

                return Json(new
                {
                    success = true,
                    message = "La solicitud fue rechazada correctamente."
                });
            }
            catch (Exception ex)
            {
                Response.StatusCode = 500;
                return Json(new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }
    }
}
