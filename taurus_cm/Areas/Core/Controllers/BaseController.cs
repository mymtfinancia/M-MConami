using Microsoft.AspNetCore.Mvc;
using System.Globalization;
using System.Security.Claims;
using taurus_cm.Utils;

namespace taurus_cm.Areas.Core.Controllers
{
    public class BaseController : Controller
    {
        public Guid _userLoggedId { get; set; }
        public string SecurityKey { get; set; } = "ModeloAcceSistema";

        public BaseController(IHttpContextAccessor accessor, IConfiguration configuration)
        {
            var cultureInfo = new CultureInfo("en-US");
            CultureInfo.DefaultThreadCurrentCulture = cultureInfo;
            CultureInfo.DefaultThreadCurrentUICulture = cultureInfo;

            if (accessor.HttpContext != null)
            {
                accessor.HttpContext.Request.Headers.Add("ConnString", configuration.GetConnectionString("DefaultConnection"));

                if(accessor.HttpContext.User.FindFirst(ClaimTypes.NameIdentifier) != null)
                    _userLoggedId = new Guid(accessor.HttpContext.User.FindFirst(ClaimTypes.NameIdentifier).Value);
            }                
        }

        protected SecurityFilterModel? ObtenerModeloSeguridad()
        {
            return ViewData[SecurityKey] as SecurityFilterModel;
        }

        protected bool PuedeEditarRecurso()
        {
            return ObtenerModeloSeguridad()?.PermisoPorRecurso.PuedeEditar == true;
        }

        protected bool PuedeEliminarRecurso()
        {
            return ObtenerModeloSeguridad()?.PermisoPorRecurso.PuedeEliminar == true;
        }

        protected bool PuedeDescargarRecurso()
        {
            return ObtenerModeloSeguridad()?.PermisoPorRecurso.DescargaReportes == true;
        }

        protected JsonResult JsonPermisoDenegado(string accion)
        {
            Response.StatusCode = StatusCodes.Status403Forbidden;
            return Json(new
            {
                success = false,
                message = $"No tienes permiso para {accion} en este modulo."
            });
        }
    }
}
