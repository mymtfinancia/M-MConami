using Microsoft.AspNetCore.Mvc;
using System.Globalization;
using System.Security.Claims;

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
    }
}
