using DocumentFormat.OpenXml.Drawing.Charts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using System.Drawing;
using System.Globalization;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Areas.Notificaciones.Controllers;
using taurus_cm.Helpers;
using taurus_cm.Utils;
using taurus_data.Interfaces;
using taurus_data.Models.Cobranza;
using taurus_data.Models.Database;

namespace taurus_cm.Areas.Cobranza.Controllers
{
    [SecurityFilter]
    [Area("Cobranza")]
    public class CobranzaController : BaseController
    {
        private readonly ILogger<CobranzaController> _logger;
        private readonly IUnitOfWork _unitOfWork;
        private readonly credit_managerContext _context;
        private readonly IApplicationUser _applicationUser;
        public CobranzaController(ILogger<CobranzaController> logger, IUnitOfWork unitOfWork, credit_managerContext context, IHttpContextAccessor accessor,
            IConfiguration configuration, IApplicationUser applicationUser) : base(accessor, configuration)
        {
            _unitOfWork = unitOfWork;
            _context = context;
            _logger = logger;
            _applicationUser = applicationUser;
        }

        public async Task<IActionResult> MoraVigente()
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();

            List<ObtenerUsuariosConCarteraResult> colaboradores = await _context.Procedures.ObtenerUsuariosConCarteraAsync(this._userLoggedId);

            colaboradores = RestriccionesHelper.AplicarRestricciones_SP(
              colaboradores,
              _applicationUser.UsuarioLogeado,
              data => data.Where(a => a.Sucursal == _applicationUser.UsuarioLogeado.Sucursal).ToList(),
              data => data.Where(a => sucursalesAsignadas.Any(s => s.Nombre.Equals(a.Sucursal))).ToList(),
              data => data.Where(a => a.Id == _applicationUser.UsuarioLogeado.Id).ToList());

            var sucursales = await _context.Sucursal.ToListAsync();

            IQueryable<DatosParaCobranza> query = _context.DatosParaCobranza;

            List<DatosParaCobranza> cobranzaList = await query.OrderByDescending(a => a.MontoEnMora).Take(100).ToListAsync();
            var total = cobranzaList.Count();
            var model = new ClientesEnMoraViewModel
            {
                CarteraViewModel = cobranzaList,
                TotalCount = total
            };

            ViewBag.Sucursal = sucursales;
            ViewBag.Colaborador = colaboradores;

            return View(model);
        }
        public IActionResult MoraVencida()
        {
            return View("MoraVencida");
        }
        public IActionResult PlantillaSMS()
        {
            var plantilla = _context.PlantillaSms.FirstOrDefault();
            ViewBag.Plantilla = plantilla.Plantilla;
            return View();
        }
        public async Task<IActionResult> ClientesEnMora(int sucursalId,int gestorId, int diasInicio = 0, int diasFinal = 0, string busqueda = "", int top = 50)
        {
            IQueryable<DatosParaCobranza> query = _context.DatosParaCobranza;

            if (diasInicio > 0 && diasFinal > 0)
            {
                query = query.Where(c => c.DiasMora >= diasInicio && c.DiasMora <= diasFinal);
            }
            if(gestorId != 0)
            {
                query = query.Where(c => c.IdPromotor == gestorId);
            }
            if (sucursalId != 0)
            {
                query = query.Where(c => c.IdSucursal == sucursalId);
            }
            if (!string.IsNullOrEmpty(busqueda))
            {
                query = query.Where(c =>
                    c.Nombre.Contains(busqueda) ||
                    c.Promotor.Contains(busqueda) ||
                    c.CodigoCredito.Contains(busqueda));
            }

            List<DatosParaCobranza> cobranzaList = await query.OrderByDescending(a => a.MontoEnMora).Take(top).ToListAsync();
            var total = cobranzaList.Count();
            var model = new ClientesEnMoraViewModel
            {
                CarteraViewModel = cobranzaList,
                TotalCount = total
            };

            return PartialView("_ListadoMoraVigente", model);
        }
        public async Task<IActionResult> obtenerPlantilla()
        {
            try
            {
                var datosEmpresa = await _context.DatosInstitucion.FirstOrDefaultAsync();
                var plantillaSms = await _context.PlantillaSms.FirstOrDefaultAsync();
                if (datosEmpresa == null || plantillaSms == null)
                {
                    return BadRequest("No se encontraron datos de la empresa.");
                }
                var response = new PlantillaResponse
                {
                    DatosInstitucion = datosEmpresa,
                    PlantillaSms = plantillaSms
                };
                return Ok(response);

            }
            catch (Exception)
            {
                return StatusCode(500, "Ocurrió un error interno en el servidor.");
            }
        }     
        [HttpPost]
        public async Task<IActionResult> ActualizarPlantilla(string plantilla)
        {
            try
            {
                var result = await _context.PlantillaSms.FirstOrDefaultAsync();
                if (result != null)
                {
                    result.Plantilla = plantilla;
                    result.ModificadoEn = DateTime.Now;
                    result.IdModificadoPor = this._userLoggedId;
                    _context.SaveChanges();
                }
                return Json(new { success = true, message = "Plantilla actualizada correctamente" });
            }
            catch (Exception)
            {

                return Json(new { success = false, message = "Ha ocurrido un error actualizando la plantilla" });
            }
        }
        [HttpPost]
        public async Task<IActionResult> guardarMensajesEnviados([FromBody] IEnumerable<MensajesEnviados> mensajes)
        {
            if (mensajes == null)
            {
                return BadRequest("No se recibieron mensajes.");
            }
            try
            {
                foreach (var item in mensajes)
                {
                    item.IdCreadoPor = this._userLoggedId;
                    item.IdModificadoPor = this._userLoggedId;
                    var fechaActual = DateTime.Now;
                    item.FechaEnviado = fechaActual;  
                    item.CreadoEn = fechaActual;
                    item.ModificadoEn = fechaActual;
                }
                var settings = new JsonSerializerSettings
                {
                    DateFormatString = "yyyy-MM-dd HH:mm:ss"
                };

                string jsonMensajes = JsonConvert.SerializeObject(mensajes, settings);
                var parameters = new List<SqlParameter>
                {
                    new SqlParameter("@Mensajes", jsonMensajes)
                };
                await _context.Database.ExecuteSqlRawAsync("EXEC Cobranza.SP_InsertarMensajesEnviados @Mensajes", parameters.ToArray());
            }
            catch (Exception)
            {

                return BadRequest("Ocurrió un error guardando los mensajes.");
            }

            return Ok(new { mensaje = "Los mensajes fueron guardados exitosamente." });
        }

    }
}
