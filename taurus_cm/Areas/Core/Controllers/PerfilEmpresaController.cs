using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using taurus_cm.Utils;
using taurus_cm.Utils.Injections;
using taurus_data.Models.Database;

namespace taurus_cm.Areas.Core.Controllers
{
    [SecurityFilter]
    [Area("Core")]
    public class PerfilEmpresaController : BaseController
    {
        private readonly credit_managerContext _context;
        private readonly IImageSharpDependency _imageSharp;
        private readonly ILogger _logger;

        public PerfilEmpresaController(IHttpContextAccessor accessor, IConfiguration configuration, credit_managerContext context, 
            ILogger<PerfilEmpresaController> logger, IImageSharpDependency imageSharp) : base(accessor, configuration)
        {
            _context = context;
            _logger = logger;
            _imageSharp = imageSharp;
        }

        public async Task<IActionResult> Index()
        {
            DatosInstitucion institucion = await _context.DatosInstitucion.FirstOrDefaultAsync();
            await _context.DisposeAsync();
            bool sinRiesgo = institucion != null && (institucion.SinRiesgo ?? false);
            ViewBag.SinRiesgo = sinRiesgo;
            return View(institucion);
        }

        public async Task<IActionResult> SaveChanges(string nombreEmpresa, string slogan, string celular, bool sinRiesgo, string tipoEntidad, string numCorrelativo, string numEntidad, bool smsHabilitado, bool smsnuevasol, bool smsconfirpago, string celnuevasol, string tipocalcuota, int frecrastreo, bool geolocal)
        {
            try
            {
                DatosInstitucion model = await _context.DatosInstitucion.FirstOrDefaultAsync();
                if (model == null)
                    return NotFound();

                model.Eslogan = slogan;
                model.Nombre = nombreEmpresa;
                model.Acronimo = nombreEmpresa;
                model.Celular = celular;
                model.SinRiesgo = sinRiesgo;
                model.TipoEntidad = tipoEntidad;
                model.NumeroEntidad = numEntidad;
                model.NumeroCorrelativo = numCorrelativo;
                model.SmsHabilitado = smsHabilitado;
                model.SmsNuevaSolicitud = smsnuevasol;
                model.SmsConfirmacionPago = smsconfirpago;
                model.CelSmsNuevaSol = celnuevasol ??= "";
                model.TipoCalculoCuoa = tipocalcuota;
                model.FrecuenciaDeRastreo = frecrastreo;
                model.Geolocalizacion = geolocal;
                await _context.SaveChangesAsync();
                await _context.DisposeAsync();
                return Json(new { Success = true, Message = "OK" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al guardar la info de la empresa");
                return Json(new { Success = false, ex.Message });
            }
        }
        public async Task<IActionResult> GetLogo()
        {
            var file = await _context.DatosInstitucion.FirstOrDefaultAsync();

            if (file == null)
                return NotFound();

            byte[] fileBytes = file.Logo;
            return File(fileBytes, "image/png", "slogan");
        }
        public async Task<IActionResult> UploadLogo()
        {
            try
            {
                foreach (var file in Request.Form.Files)
                {
                    if (file.Length > 0)
                    {
                        DatosInstitucion datosInstitucion = await _context.DatosInstitucion.FirstOrDefaultAsync();

                        if (datosInstitucion == null)
                            return NotFound();

                        using Stream stream = file.OpenReadStream();
                        using MemoryStream imageStream = (MemoryStream)await _imageSharp.GetStreamAsync(stream);
                        datosInstitucion.Logo = imageStream.ToArray();

                        await _context.SaveChangesAsync();
                        await _context.DisposeAsync();
                    }
                }

                return Json(new { Success = true });
            }
            catch
            {
                Response.StatusCode = StatusCodes.Status500InternalServerError;
                return Json(new { Success = false });
            }
        }
    }
}
