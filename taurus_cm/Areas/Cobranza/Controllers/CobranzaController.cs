using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Drawing;
using taurus_cm.Areas.Notificaciones.Controllers;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Utils;
using taurus_data.Interfaces;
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
        public async Task<IActionResult> ClientesEnMora(string tipo, int diasInicio = 0, int diasFinal = 0, string busqueda = "")
        {
            IQueryable<Cartera> carteraQuery = _context.Cartera;

            if (tipo == "En Mora")
            {
                carteraQuery = carteraQuery.Where(a => a.Estado == "En Mora");
            }
            else if (tipo == "Vencido")
            {
                carteraQuery = carteraQuery.Where(a => a.Estado == "Vencido");
            }

            if (diasInicio > 0 && diasFinal > 0)
            {
                carteraQuery = carteraQuery.Where(a => a.DiasMora >= diasInicio && a.DiasMora <= diasFinal);
            }
            else if (diasInicio > 0)
            {
                carteraQuery = carteraQuery.Where(a => a.DiasMora >= diasInicio);
            }
            else if (diasFinal > 0)
            {
                carteraQuery = carteraQuery.Where(a => a.DiasMora <= diasFinal);
            }

            if (!string.IsNullOrEmpty(busqueda))
            {
                carteraQuery = carteraQuery.Where(a =>
                    a.Nombres.Contains(busqueda) ||
                    a.Apellidos.Contains(busqueda) ||
                    a.Promotor.Contains(busqueda) ||
                    a.CodigoCredito.Contains(busqueda));
            }

            List<Cartera> carteraList = await carteraQuery.Take(50).ToListAsync();

            return PartialView("_ListadoMoraVigente", carteraList);
        }
        public async Task<IActionResult> RealizarCobro(string[] ids)
        {
            if (_context == null)
            {
                return BadRequest("El contexto de base de datos no está disponible.");
            }

            try
            {
                var datosEmpresa = await _context.DatosInstitucion.FirstOrDefaultAsync();

                if (datosEmpresa == null)
                {
                    return BadRequest("No se encontraron datos de la empresa.");
                }

                var consulta = from c in _context.Cartera
                               join i in _context.InformacionClienteV on c.IdCliente equals i.Id
                               where ids.Contains(c.CodigoCredito)
                               select new
                               {
                                   c.CodigoCredito,
                                   Nombre = i.Nombres + " " + i.Apellidos,
                                   c.Saldo,
                                   c.CuotasEnMora,
                                   i.Celular
                               };

                var resultados = await consulta.ToListAsync();

                foreach (var item in resultados)
                {
                    string celular = item.Celular.Replace("-", "");
                    string mensaje = $"Estimado cliente, desde {datosEmpresa.Nombre}, queremos informarle que actualmente tiene un saldo pendiente de C${item.Saldo}. Le animamos a realizar los pagos con nuestros asesores. {datosEmpresa.Eslogan}.";
                    await SendMessage(celular, mensaje);
                }
                return Json(new { success = true, message = "Mensajes enviados con éxito" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al realizar cobro y enviar mensajes.");
                return StatusCode(StatusCodes.Status500InternalServerError, "Ocurrió un error al realizar cobro y enviar mensajes.");
            }
        }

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
    }
}
