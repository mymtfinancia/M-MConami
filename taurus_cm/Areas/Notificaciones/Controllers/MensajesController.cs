using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Areas.Reports.Controllers;
using taurus_cm.Helpers;
using taurus_cm.Utils;
using taurus_data.Interfaces;
using taurus_data.Models.Database;

namespace taurus_cm.Areas.Notificaciones.Controllers
{
    [SecurityFilter]
    [Area("Notificaciones")]
    public class MensajesController : BaseController
    {
        private readonly credit_managerContext _context;
        private readonly IConfiguration _configuration;
        private readonly ILogger<MensajesController> _logger;
        private readonly ICompositeViewEngine _viewEngine;
        private readonly IApplicationUser _applicationUser;

        public MensajesController(credit_managerContext context, ICompositeViewEngine viewEngine, IHttpContextAccessor accessor, IConfiguration configuration,
            ILogger<MensajesController> logger, IApplicationUser applicationUser)
            : base(accessor, configuration)
        {
            _context = context;
            _configuration = configuration;
            _logger = logger;
            _viewEngine = viewEngine;
            _applicationUser = applicationUser;
        }
        public sealed class WhatsAppMassiveRequest
        {
            public string PhoneNumber { get; set; } = string.Empty;
            public string Body { get; set; } = string.Empty;
            public string ReferenceId { get; set; } = string.Empty;
            public string NumeroOrigen { get; set; } = string.Empty;
        }

        public sealed class EnvioMasivoRequest
        {
            public int IdSucursal { get; set; }
            public int? IdGestor { get; set; }
            public string Mensaje { get; set; } = string.Empty;
        }

        public sealed class EnvioMasivoResult
        {
            public bool Success { get; set; }
            public string Message { get; set; } = string.Empty;
            public int TotalClientes { get; set; }
            public int TotalConCelular { get; set; }
            public int TotalEncolados { get; set; }
        }

        [HttpGet]
        public async Task<IActionResult> MensajesMasivos()
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();

            var sucursales = await _context.Sucursal.ToListAsync();
            sucursales = RestriccionesHelper.AplicarRestricciones_SP(
              sucursales,
              _applicationUser.UsuarioLogeado,
              data => data.Where(a => a.Nombre == _applicationUser.UsuarioLogeado.Sucursal).ToList(),
              data => data.Where(a => sucursalesAsignadas.Any(s => s.Nombre.Equals(a.Nombre))).ToList(),
              data => data.Where(a => a.Id == _applicationUser.UsuarioLogeado.Id).ToList());

            // Gestores inicial vacío (hasta que seleccionen sucursal)
            ViewBag.Sucursal = sucursales;
            ViewBag.Gestores = new List<ObtenerUsuariosConCarteraResult>();
            return View();
        }

        [HttpGet]
        public async Task<JsonResult> GestoresConCreditosPorSucursal(int idSucursal)
        {
            // Usa el SP existente que ya trae "usuarios con cartera"
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            var gestores = await _context.Procedures.ObtenerUsuariosConCarteraAsync(this._userLoggedId);

            // Aplicar restricciones del usuario logeado (misma idea que otros reportes)
            gestores = RestriccionesHelper.AplicarRestricciones_SP(
                gestores,
                _applicationUser.UsuarioLogeado,
                data => data.Where(a => a.IdSucursal == _applicationUser.UsuarioLogeado.IdSucursal).ToList(),
                data => data.Where(a => idsSucursales.Contains(a.IdSucursal)).ToList(),
                data => data.Where(a => a.Id == _applicationUser.UsuarioLogeado.Id).ToList());

            // Filtrar por sucursal seleccionada
            gestores = gestores.Where(g => g.IdSucursal == idSucursal).ToList();

            var result = gestores
                .OrderBy(g => g.Nombre)
                .ThenBy(g => g.Apellido)
                .Select(g => new { id = g.Id, nombre = $"{g.Nombre} {g.Apellido}" })
                .ToList();

            return Json(result);
        }

        [HttpPost]
        public async Task<IActionResult> EnviarMensajesMasivos([FromBody] EnvioMasivoRequest request, [FromServices] IHttpClientFactory httpClientFactory)
        {
            if (request is null)
                return BadRequest(new { success = false, message = "Solicitud inválida." });

            if (request.IdSucursal <= 0)
                return BadRequest(new { success = false, message = "Debe seleccionar una sucursal." });

            if (string.IsNullOrWhiteSpace(request.Mensaje))
                return BadRequest(new { success = false, message = "Debe escribir un mensaje." });

            var sucursal = await _context.Sucursal.FirstOrDefaultAsync(s => s.Id == request.IdSucursal);
            if (sucursal is null)
                return BadRequest(new { success = false, message = "Sucursal no encontrada." });

            var telefonoOrigen = (sucursal.TelefonoSucursal ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(telefonoOrigen))
                return BadRequest(new { success = false, message = "La sucursal no tiene TelefonoSucursal configurado." });

            IQueryable<DatosClientesSms> query = _context.DatosClientesSms
                .Where(c => c.MensajesDeHoy == 0 && c.IdSucursal == request.IdSucursal);

            if (request.IdGestor.HasValue && request.IdGestor.Value > 0)
                query = query.Where(c => c.IdPromotor == request.IdGestor.Value);

            var clientes = await query
                .Select(c => new
                {
                    c.IdCredito,
                    c.CodigoCredito,
                    c.Celular
                })
                .ToListAsync();

            var conCelular = clientes
                .Where(c => !string.IsNullOrWhiteSpace(c.Celular))
                .Select(c => new
                {
                    c.IdCredito,
                    c.CodigoCredito,
                    Celular = c.Celular!.Trim()
                })
                .ToList();

            var messages = conCelular.Select(c => new WhatsAppMassiveRequest
            {
                PhoneNumber = c.Celular,
                Body = request.Mensaje,
                ReferenceId = c.IdCredito.ToString(),
                NumeroOrigen = telefonoOrigen
            }).ToList();

            if (messages.Count == 0)
            {
                return Ok(new EnvioMasivoResult
                {
                    Success = false,
                    Message = "No hay clientes con celular válido para enviar.",
                    TotalClientes = clientes.Count,
                    TotalConCelular = 0,
                    TotalEncolados = 0
                });
            }

            var http = httpClientFactory.CreateClient();
            var url = "https://api.mymtfinancia.com/api/Message/QueueWhatsAppMessagesMassive";

            using var resp = await http.PostAsJsonAsync(url, messages, new JsonSerializerOptions
            {
                PropertyNamingPolicy = null
            });

            var ok = resp.IsSuccessStatusCode;
            var body = await resp.Content.ReadAsStringAsync();

            if (!ok)
            {
                return Ok(new EnvioMasivoResult
                {
                    Success = false,
                    Message = body,
                    TotalClientes = clientes.Count,
                    TotalConCelular = conCelular.Count,
                    TotalEncolados = 0
                });
            }

            // 3) Guardar MensajesEnviados
            var ahora = DateTime.Now;

            var enviados = conCelular.Select(c => new MensajesEnviados
            {
                IdCredito = c.IdCredito,
                CodigoCredito = c.CodigoCredito ?? string.Empty,
                Celular = c.Celular,
                MensajeEnviado = request.Mensaje,
                FechaEnviado = ahora,
                CreadoEn = ahora,
                ModificadoEn = ahora,
                IdCreadoPor = _userLoggedId,
                IdModificadoPor = _userLoggedId
            }).ToList();

            await GuardarMensajesEnviadosInternal(enviados);

            return Ok(new EnvioMasivoResult
            {
                Success = true,
                Message = $"OK - {messages.Count} mensajes encolados.",
                TotalClientes = clientes.Count,
                TotalConCelular = conCelular.Count,
                TotalEncolados = messages.Count
            });
        }
        private async Task GuardarMensajesEnviadosInternal(IEnumerable<MensajesEnviados> mensajes)
        {
            var settings = new Newtonsoft.Json.JsonSerializerSettings
            {
                DateFormatString = "yyyy-MM-dd HH:mm:ss"
            };

            var jsonMensajes = Newtonsoft.Json.JsonConvert.SerializeObject(mensajes, settings);

            var parameters = new List<SqlParameter>
            {
                new SqlParameter("@Mensajes", jsonMensajes)
            };

            await _context.Database.ExecuteSqlRawAsync(
                "EXEC Cobranza.SP_InsertarMensajesEnviados @Mensajes",
                parameters.ToArray());
        }

    }
}
