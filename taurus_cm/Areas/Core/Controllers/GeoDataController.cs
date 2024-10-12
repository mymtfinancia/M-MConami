using Microsoft.AspNetCore.Mvc;
using taurus_cm.Utils;
using taurus_data.Interfaces;
using taurus_data.Models.Database;

namespace taurus_cm.Areas.Core.Controllers
{
    [SecurityFilter]
    [Area("Core")]
    public class GeoDataController : BaseController
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger _logger;

        public GeoDataController(IUnitOfWork unitOfWork, IHttpContextAccessor accessor, 
            IConfiguration configuration, ILogger<GeoDataController> logger) : base(accessor, configuration)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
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

        public async Task<IActionResult> UbicacionPorCliente(int idReferencia)
        {
            var geoData = await _unitOfWork.GeoData.FindByProcessId(idReferencia);
            return PartialView("_UbicacionPorCliente", geoData);
        }

        public async Task<IActionResult> SaveGeoData(string latitude, string longitude, string resource)
        {
            try
            {
                GeoData geoData = new()
                {
                    Latitud = latitude,
                    Longitud = longitude,
                    Recurso = resource,
                    IdProcesoSistema = 0,
                    IdReferenciaEstado = 0
                };

                await _unitOfWork.GeoData.Create(geoData);
                await _unitOfWork.SaveChangesAsync();
                _unitOfWork.Dispose();

                return Json(new { success = true, message = "OK" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al guardar la geolocalizacion");
                return Json(new { success = false, message = ex.Message });
            }            
        }
    }
}
