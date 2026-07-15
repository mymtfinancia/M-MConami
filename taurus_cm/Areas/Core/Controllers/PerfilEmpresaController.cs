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
            var rangosAdelanto = institucion == null
                ? new List<RangoFechaSoliAdelanto>()
                : await _context.RangoFechaSoliAdelanto
                    .AsNoTracking()
                    .Where(x => x.PerfilEmpresaId == institucion.Id)
                    .OrderBy(x => x.DiaInicio)
                    .ThenBy(x => x.Id)
                    .Take(2)
                    .ToListAsync();

            bool sinRiesgo = institucion != null && (institucion.SinRiesgo ?? false);
            ViewBag.SinRiesgo = sinRiesgo;
            ViewBag.RangosAdelanto = rangosAdelanto;
            await _context.DisposeAsync();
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
                model.RestringirFechaSoliAdelanto = data.restringirFechaSoliAdelanto;

                await GuardarRangosAdelantoAsync(model.Id, data);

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

        private async Task GuardarRangosAdelantoAsync(int perfilEmpresaId, PerfilDatosEmpresa data)
        {
            var rangos = await _context.RangoFechaSoliAdelanto
                .Where(x => x.PerfilEmpresaId == perfilEmpresaId)
                .OrderBy(x => x.Id)
                .ToListAsync();

            while (rangos.Count < 2)
            {
                var nuevo = new RangoFechaSoliAdelanto
                {
                    PerfilEmpresaId = perfilEmpresaId
                };

                _context.RangoFechaSoliAdelanto.Add(nuevo);
                rangos.Add(nuevo);
            }

            var diaInicio1 = NormalizarDia(data.rangoAdelanto1DiaInicio, 1);
            var diaFin1 = NormalizarDia(data.rangoAdelanto1DiaFin, 15);
            var diaInicio2 = NormalizarDia(data.rangoAdelanto2DiaInicio, 16);
            var diaFin2 = NormalizarDia(data.rangoAdelanto2DiaFin, 31);

            if (diaFin1 < diaInicio1)
                throw new InvalidOperationException("El primer rango de adelanto no es valido.");

            if (diaFin2 < diaInicio2)
                throw new InvalidOperationException("El segundo rango de adelanto no es valido.");

            rangos[0].DiaInicio = diaInicio1;
            rangos[0].DiaFin = diaFin1;
            rangos[0].Estado = data.restringirFechaSoliAdelanto;
            rangos[0].PerfilEmpresaId = perfilEmpresaId;

            rangos[1].DiaInicio = diaInicio2;
            rangos[1].DiaFin = diaFin2;
            rangos[1].Estado = data.restringirFechaSoliAdelanto;
            rangos[1].PerfilEmpresaId = perfilEmpresaId;

            foreach (var rangoExtra in rangos.Skip(2))
                rangoExtra.Estado = false;
        }

        private static byte NormalizarDia(byte valor, byte valorPorDefecto)
        {
            if (valor < 1 || valor > 31)
                return valorPorDefecto;

            return valor;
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
