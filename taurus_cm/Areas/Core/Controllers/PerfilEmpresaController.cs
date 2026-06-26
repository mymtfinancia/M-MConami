using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using taurus_cm.Utils;
using taurus_cm.Utils.Injections;
using taurus_data.Models.Database;
using taurus_data.Models.PerfilEmpresa;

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

        public async Task<IActionResult> SaveChanges(PerfilDatosEmpresa data)
        {
            try
            {
                DatosInstitucion model = await _context.DatosInstitucion.FirstOrDefaultAsync();
                if (model == null) 
                    return NotFound();

                model.Eslogan = data.slogan;
                model.Nombre = data.nombreEmpresa;
                model.Acronimo = data.nombreEmpresa;
                model.Celular = data.celular;
                model.SinRiesgo = data.sinRiesgo;
                model.TipoEntidad = data.tipoEntidad;
                model.NumeroEntidad = data.numEntidad;
                model.NumeroCorrelativo = data.numCorrelativo;
                model.SmsHabilitado = data.smsHabilitado;
                model.SmsNuevaSolicitud = data.smsnuevasol;
                model.SmsConfirmacionPago = data.smsconfirpago;
                model.CelSmsNuevaSol = data.celnuevasol ??= "";
                model.TipoCalculoCuoa = data.tipocalcuota;
                model.FrecuenciaDeRastreo = data.frecrastreo;
                model.Geolocalizacion = data.geolocal;
                model.PorcentageReprestamos = data.porcentageReprestamo;
                model.PorMetaMora = data.porcentageMetaMora;
                model.PorMetaMoraVencida = data.porcentageMetaMoraVencida;
                model.PorMetaMoraDia = data.porcentageMetaMoraDia;
                model.RecuperacionGestor100Clientes = data.RecuperacionGestor100Clientes;
                model.RecuperacionGestor130Clientes = data.RecuperacionGestor130Clientes;
                model.RecuperacionSupervisor = data.RecuperacionSupervisor;
                model.MetaSucursal400Clientes = data.MetaSucursal400Clientes;
                model.MetaSucursal700Clientes = data.MetaSucursal700Clientes;
                model.PorcentageActivo = data.porcentageActivo;
                model.PorcentageMinimoNomina = Math.Clamp(data.porcentageMinimoNomina, 0, 100);
                model.MandarColillaInterna = data.mandarColillaInterna;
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
