using Microsoft.AspNetCore.Mvc;
using taurus_cm.Utils;
using taurus_data.Interfaces;

namespace taurus_cm.Areas.Core.Controllers
{
    [SecurityFilter]
    [Area("Core")]
    public class GeoDataController : BaseController
    {
        private readonly IUnitOfWork _unitOfWork;

        public GeoDataController(IUnitOfWork unitOfWork,
            IHttpContextAccessor accessor, IConfiguration configuration) : base(accessor, configuration)
        {
            _unitOfWork = unitOfWork;
        }

        public IActionResult Index()
        {
            return View();
        }

        public IActionResult SinUbicacion()
        {
            return View();
        }

        public async Task<IActionResult> VerUbicacion(int idReferencia)
        {
            var geoData = await _unitOfWork.GeoData.FindByProcessId(idReferencia);

            if (geoData != null && geoData.Id > 0)
            {
                return Redirect("https://www.google.com/maps/search/?api=1&query=" + geoData.Latitud + "," + geoData.Longitud);                
            }

            return RedirectToAction("SinUbicacion");
        }
    }
}
