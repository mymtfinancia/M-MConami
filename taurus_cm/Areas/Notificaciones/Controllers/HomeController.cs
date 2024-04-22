using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Text.RegularExpressions;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Utils;

namespace taurus_cm.Areas.Notificaciones.Controllers
{
    [SecurityFilter]
    [Area("Notificaciones")]
    public class HomeController : BaseController
    {
        //private readonly ILogger _logger;
        private readonly string _server;
        private readonly string _apikey;

        public HomeController(IHttpContextAccessor accessor, IConfiguration configuration) : base(accessor, configuration)
        {
            _server = "http://198.38.92.82:1999";
            _apikey = "85fec05a6bb0d1c4d7f676fdaf1b48ee8ecc04ff";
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
                string url = $"{_server}/services/send.php?key={_apikey}&number={number}&message={message}&devices=11|0&type=sms&prioritize=1";
                var httpClient = new HttpClient();
                HttpResponseMessage response = await httpClient.GetAsync(url);
                response.EnsureSuccessStatusCode();
                string responseBody = await response.Content.ReadAsStringAsync();

                return Json(new { success = true, message = responseBody });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
        
    }
}
