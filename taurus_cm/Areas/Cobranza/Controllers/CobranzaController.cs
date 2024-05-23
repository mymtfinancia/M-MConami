using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Drawing;
using taurus_cm.Areas.Notificaciones.Controllers;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Utils;
using taurus_data.Interfaces;
using taurus_data.Models.Database;
using taurus_data.Models.Cobranza;

namespace taurus_cm.Areas.Cobranza.Controllers
{
    [SecurityFilter]
    [Area("Cobranza")]
    public class CobranzaController : BaseController
    {
        private readonly ILogger<CobranzaController> _logger;
        private readonly IUnitOfWork _unitOfWork;
        private readonly credit_managerContext _context;
        private readonly string _server;
        private readonly string _apikey;
        public CobranzaController(ILogger<CobranzaController> logger, IUnitOfWork unitOfWork, credit_managerContext context, IHttpContextAccessor accessor, IConfiguration configuration) : base(accessor, configuration)
        {
            _unitOfWork = unitOfWork;
            _context = context;
            _logger = logger;
            _server = "http://198.38.92.82:1999";
            _apikey = "85fec05a6bb0d1c4d7f676fdaf1b48ee8ecc04ff";
        }

        public IActionResult MoraVigente()
        {

            return View("MoraVigente");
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
        public async Task<IActionResult> ClientesEnMora(int tipo, int diasInicio = 0, int diasFinal = 0, string busqueda = "")
        {
            var query = from c in _context.Cartera
                        join i in _context.InformacionClienteV on c.IdCliente equals i.Id
                        where i.Celular != null && i.Celular != ""
                        select new CarteraViewModel
                        {
                            Id = c.Id,
                            IdCredito = c.IdCredito,
                            IdCliente = c.IdCliente,
                            CodigoCredito = c.CodigoCredito,
                            Nombre = c.Nombres + " " + c.Apellidos,
                            MontoEnMora = c.MontoEnMora,
                            Saldo = c.Saldo,
                            DiasMora = c.DiasMora,
                            Estado = c.Estado,
                            IdEstado = c.IdEstado,
                            FechaDelUltimoPago = c.FechaDelUltimoPago,
                            Promotor = c.Promotor,
                            Celular = i.Celular.Replace("-", "")
                        };

            query = query.Where(c => c.IdEstado == tipo);

            if (diasInicio > 0 && diasFinal > 0)
            {
                query = query.Where(c => c.DiasMora >= diasInicio && c.DiasMora <= diasFinal);
            }
            else if (diasInicio > 0)
            {
                query = query.Where(c => c.DiasMora >= diasInicio);
            }
            else if (diasFinal > 0)
            {
                query = query.Where(c => c.DiasMora <= diasFinal);
            }

            if (!string.IsNullOrEmpty(busqueda))
            {
                query = query.Where(c =>
                    c.Nombre.Contains(busqueda) ||
                    c.Promotor.Contains(busqueda) ||
                    c.CodigoCredito.Contains(busqueda));
            }

            var carteraList = await query.ToListAsync();
            var total = carteraList.Count();
            var model = new ClientesEnMoraViewModel
            {
                CarteraViewModel = carteraList,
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

        //public async Task<IActionResult> RealizarCobro(string[] ids)
        //{
        //    if (_context == null)
        //    {
        //        return BadRequest("El contexto de base de datos no está disponible.");
        //    }

        //    try
        //    {
        //        var datosEmpresa = await _context.DatosInstitucion.FirstOrDefaultAsync();

        //        if (datosEmpresa == null)
        //        {
        //            return BadRequest("No se encontraron datos de la empresa.");
        //        }

        //        var consulta = from c in _context.Cartera
        //                       join i in _context.InformacionClienteV on c.IdCliente equals i.Id
        //                       where ids.Contains(c.CodigoCredito)
        //                       select new
        //                       {
        //                           c.CodigoCredito,
        //                           Nombre = i.Nombres + " " + i.Apellidos,
        //                           c.Saldo,
        //                           c.CuotasEnMora,
        //                           i.Celular
        //                       };

        //        var resultados = await consulta.ToListAsync();

        //        foreach (var item in resultados)
        //        {
        //            string celular = item.Celular.Replace("-", "");
        //            var plantillaSms = await _context.PlantillaSms.FirstOrDefaultAsync();
        //            string mensaje;
        //            if (plantillaSms != null) {
        //                mensaje = plantillaSms.Plantilla;
        //                mensaje = mensaje.Replace("#Nombres_cliente", item.Nombre);
        //                mensaje = mensaje.Replace("#Saldo", item.Saldo.ToString());
        //                mensaje = mensaje.Replace("#Cuotas_mora", item.CuotasEnMora.ToString());
        //                mensaje = mensaje.Replace("#Nombre_empresa", datosEmpresa.Nombre);
        //                mensaje = mensaje.Replace("#Eslogan_empresa", datosEmpresa.Eslogan);
        //                await SendMessage(celular, mensaje);
        //            }                    
        //        }
        //        return Json(new { success = true, message = "Mensajes enviados con éxito" });
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "Error al realizar cobro y enviar mensajes.");
        //        return StatusCode(StatusCodes.Status500InternalServerError, "Ocurrió un error al realizar cobro y enviar mensajes.");
        //    }
        //}

        [HttpPost]
        public async Task<IActionResult> SendMessage(string number, string message)
        {
            try
            {
                SecurityFilterModel securityModel = ViewData["ModeloAcceSistema"] as SecurityFilterModel;

                if (securityModel.PerfilEmpresa.SmsHabilitado)
                {
                    string url = $"{_server}/services/send.php?key={_apikey}&number={number}&message={message}&devices=11|1&type=sms&prioritize=1";
                    var httpClient = new HttpClient();
                    HttpResponseMessage response = await httpClient.GetAsync(url);
                    response.EnsureSuccessStatusCode();
                    string responseBody = await response.Content.ReadAsStringAsync();

                    return Json(new { success = true, message = responseBody });
                }

                return Json(new { success = true, message = "Los SMS no estan habilitados" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error al enviar SMS. Numero ({number})");
                return Json(new { success = false, message = ex.Message });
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
    }
}
