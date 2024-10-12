using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Utils;

namespace taurus_cm.Areas.Notificaciones.Controllers
{
    [SecurityFilter]
    [Area("Notificaciones")]
    public class HomeController : BaseController
    {
        private readonly ILogger<HomeController> _logger;
        private readonly string _server;
        private readonly string _apikey;
        private readonly string _defaultSender;

        public HomeController(IHttpContextAccessor accessor, IConfiguration configuration, ILogger<HomeController> logger) : base(accessor, configuration)
        {
            _server = "https://api.httpsms.com/v1/messages/send";
            _apikey = "gGOlUTsNJK14vRvJUJGL0ousqISrTaG9gBjYFbfuiJPOhcvy7KBYTlBzBpjtiLeP";
            _defaultSender = "+50586246725";
            _logger = logger;
        }

        // GET: HomeController
        public ActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> SendMessage(string number, string message)
        {
            try
            {
                SecurityFilterModel securityModel = ViewData["ModeloAcceSistema"] as SecurityFilterModel;

                if (securityModel.PerfilEmpresa.SmsHabilitado && !string.IsNullOrEmpty(number))
                {
                    number = number.Replace("-", "");
                    var client = new HttpClient();
                    client.DefaultRequestHeaders.Add("x-api-key", _apikey);

                    var response = await client.PostAsync(_server, new StringContent(
                        JsonSerializer.Serialize(new
                        {
                            from = _defaultSender,
                            To = number,
                            Content = message,
                        }),
                        Encoding.UTF8, "application/json"));

                    return Json(new { success = true, message = response.StatusCode });
                }

                return Json(new { success = true, message = "Los SMS no estan habilitados" });


                //if (securityModel.PerfilEmpresa.SmsHabilitado && !string.IsNullOrEmpty(number))
                //{
                //    number = number.Replace("-", "");
                //    string url = $"{_server}/services/send.php?key={_apikey}&number={number}&message={message}&devices=11|1&type=sms&prioritize=1";
                //    var httpClient = new HttpClient();
                //    HttpResponseMessage response = await httpClient.GetAsync(url);
                //    response.EnsureSuccessStatusCode();
                //    string responseBody = await response.Content.ReadAsStringAsync();

                //    _logger.LogInformation(responseBody);
                //    return Json(new { success = true, message = responseBody });
                //}

                //return Json(new { success = true, message = "Los SMS no estan habilitados" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error al enviar SMS. Numero ({number})");
                return Json(new { success = false, message = ex.Message });
            }
        }
        
    }
}
