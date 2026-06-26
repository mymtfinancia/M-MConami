using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Component.RecursosHumanos;
using taurus_cm.DataAccess.RecursosHumanos;
using taurus_cm.Models.RecursosHumanos.ViewModel;
using taurus_cm.Utils;
using taurus_data.Models.Database;

namespace taurus_cm.Areas.RecursosHumanos.Controllers
{
    [SecurityFilter(actionName: "")]
    [Area("RecursosHumanos")]
    public class AguinaldoController : BaseController
    {
        private readonly credit_managerContext _context;
        private readonly IConfiguration _configuration;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly AguinaldoDataAccess _aguinaldoDataAccess;

        public AguinaldoController(credit_managerContext context, IConfiguration configuration, IHttpContextAccessor httpContextAccessor) : base(httpContextAccessor, configuration)
        {
            _context = context;
            _configuration = configuration;
            _httpContextAccessor = httpContextAccessor;
            _aguinaldoDataAccess = new AguinaldoDataAccess(context, httpContextAccessor);
        }
        public async Task<IActionResult> Index()
        {
            var vm = new AguinaldoIndexViewModel
            {
                Lista = await _aguinaldoDataAccess.ObtenerListadoAsync()
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [SecurityFilter("Index")]
        public async Task<IActionResult> Generar(int anio, string? observacion)
        {
            try
            {
                if (!PuedeEditarRecurso())
                    return JsonPermisoDenegado("generar aguinaldos");

                var usuarioId = this._userLoggedId;

                await _aguinaldoDataAccess.GenerarAsync(anio, usuarioId, observacion);

                return Json(new
                {
                    success = true,
                    message = "El aguinaldo fue generado correctamente."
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

        public async Task<IActionResult> Detalle(int id)
        {
            var lista = await _aguinaldoDataAccess.ObtenerDetalleAsync(id);

            return View(lista);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        [SecurityFilter("Index")]
        public async Task<IActionResult> Aprobar(int id)
        {
            try
            {
                if (!PuedeEditarRecurso())
                    return JsonPermisoDenegado("aprobar aguinaldos");

                var usuarioId = this._userLoggedId;
                await _aguinaldoDataAccess.AprobarAsync(id, usuarioId);

                return Json(new
                {
                    success = true,
                    message = "El aguinaldo fue aprobado correctamente."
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
        public async Task<IActionResult> Anular(int id)
        {
            try
            {
                if (!PuedeEliminarRecurso())
                    return JsonPermisoDenegado("anular aguinaldos");

                var usuarioId = this._userLoggedId;
                await _aguinaldoDataAccess.AnularAsync(id, usuarioId);

                return Json(new
                {
                    success = true,
                    message = "El aguinaldo fue anulado correctamente."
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
