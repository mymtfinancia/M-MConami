using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using SinRiesgoServices;
using System.Text.Json;
using taurus_cm.Areas.Core.Controllers;
using taurus_data.Models.Database;

namespace taurus_cm.Areas.Cdr.Controllers
{
    [Area("Cdr")]
    public class HomeController : BaseController
    {
        private readonly ILogger<HomeController> _logger;
        private readonly IConfiguration _configuration;
        private readonly credit_managerContext _context;

        public HomeController(ILogger<HomeController> logger, credit_managerContext context, IHttpContextAccessor accessor, IConfiguration configuration) 
            : base(accessor, configuration)
        {
            _configuration = configuration;
            _logger = logger;
            _context = context;
        }

        public IActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// Realiza las consultas a la central de riesgo SinRiesgo
        /// </summary>
        /// <param name="cedula">La cedula del cliente a consultar</param>
        /// <returns></returns>
        public async Task<IActionResult> ConsultarCliente(string cedula)
        {
            string user = _configuration.GetValue<string>("SinRiesgoUser");
            string password = _configuration.GetValue<string>("SinRiesgoPass");
            
            if (string.IsNullOrEmpty(user) || string.IsNullOrEmpty(password))
            {
                _logger.LogError("No se encuentran las credenciales para SINRIESGO");
                return NotFound();
            }
            if (string.IsNullOrEmpty(cedula))
            {
                _logger.LogError("No se ha enviado ninguna cedula como parametro");
                return NotFound();
            }

            cedula = cedula.Trim().Replace("-", "");

            try
            {
                WebServiceSoapClient soapClient = new WebServiceSoapClient(SinRiesgoServices.WebServiceSoapClient.EndpointConfiguration.WebServiceSoap);
                var soapResponse = await soapClient.ObtenerRecordCrediticioAsync(user, password, cedula, 1, false, "F");
                string responseString = JsonConvert.SerializeObject(soapResponse);

                //Guardar historico de consultas
                HistoricoConsultasCdr historico = new HistoricoConsultasCdr()
                {
                    CedulaConsultada = cedula,
                    FechaConsulta = DateTime.Now,
                    IdCentralConsultada = 1,
                    IdConsultaHechaPor = this._userLoggedId,
                    Respuesta = responseString
                };
                _context.HistoricoConsultasCdr.Add(historico);

                await _context.SaveChangesAsync();
                await _context.DisposeAsync();

                return Json(new {
                    success = true,
                    idCdr = historico.Id,
                    creditos = soapResponse.Body.ObtenerRecordCrediticioResult.CreditosVigentes
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error al consultar la central de riesgo con la cedula: {cedula}");
                return Json(new { success = false });
            }            
        }
    }
}
