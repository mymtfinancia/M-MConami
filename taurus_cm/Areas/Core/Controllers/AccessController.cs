using Microsoft.AspNetCore.Mvc;
using taurus_cm.Utils;

namespace taurus_cm.Areas.Core.Controllers
{
    [SecurityFilter]
    [Area("Core")]
    public class AccessController : BaseController
    {
        public AccessController(IHttpContextAccessor accessor, IConfiguration configuration) : base(accessor, configuration)
        {
            
        }

        public IActionResult Index()
        {
            return View();
        }

        public IActionResult NoAccessView()
        {
            return View();
        }
    }
}
