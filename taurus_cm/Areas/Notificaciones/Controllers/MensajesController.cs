using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using System.Text.RegularExpressions;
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
            public string EstadoCliente { get; set; } = string.Empty;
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

        private static string LimpiarNumeroTelefono(string numero)
        {
            if (string.IsNullOrWhiteSpace(numero))
                return string.Empty;

            return Regex.Replace(numero, @"[^\d]", string.Empty);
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

            if (string.IsNullOrWhiteSpace(request.Mensaje))
                return BadRequest(new { success = false, message = "Debe escribir un mensaje." });

            var estadoCliente = (request.EstadoCliente ?? string.Empty).Trim();

            if (!string.IsNullOrWhiteSpace(estadoCliente)
                && !estadoCliente.Equals("Activo", StringComparison.OrdinalIgnoreCase)
                && !estadoCliente.Equals("Inactivo", StringComparison.OrdinalIgnoreCase))
                return BadRequest(new { success = false, message = "Estado de cliente inválido." });

            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            var usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower()))
                .FirstOrDefaultAsync();

            IQueryable<Clientes> query = _context.Clientes;

            query = RestriccionesHelper.AplicarRestricciones(
                query,
                _applicationUser.UsuarioLogeado,
                data => usuarioLogeado == null ? data : data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal),
                data => data.Where(a => idsSucursales.Contains(a.IdSucursal)),
                data => usuarioLogeado == null ? data : data.Where(a => a.IdPromotor == usuarioLogeado.Id));

            if (request.IdSucursal > 0)
                query = query.Where(c => c.IdSucursal == request.IdSucursal);

            if (request.IdGestor.HasValue && request.IdGestor.Value > 0)
                query = query.Where(c => c.IdPromotor == request.IdGestor.Value);

            if (!string.IsNullOrWhiteSpace(estadoCliente))
                query = query.Where(c => c.EstadoDelCliente == estadoCliente);

            var clientesRaw = await query
                .Select(c => new
                {
                    c.IdCliente,
                    c.Cliente,
                    c.Cedula,
                    c.Celular,
                    c.IdSucursal
                })
                .ToListAsync();

            var clientes = clientesRaw
                .GroupBy(c => c.IdCliente)
                .Select(g => g.First())
                .ToList();

            var enviadosHoy = await _context.MensajesEnviados
                .Where(x => x.FechaEnviado == DateTime.Today && x.IdCliente.HasValue)
                .Select(x => x.IdCliente!.Value)
                .ToListAsync();

            var idsEnviadosHoy = enviadosHoy.ToHashSet();

            var telefonosSucursal = await _context.Sucursal
                .Where(s => clientes.Select(c => c.IdSucursal).Distinct().Contains(s.Id))
                .Select(s => new { s.Id, s.TelefonoSucursal })
                .ToDictionaryAsync(s => s.Id, s => LimpiarNumeroTelefono(s.TelefonoSucursal ?? string.Empty));

            var conCelular = clientes
                .Where(c => !idsEnviadosHoy.Contains(c.IdCliente))
                .Where(c => !string.IsNullOrWhiteSpace(c.Celular))
                .Select(c => new
                {
                    c.IdCliente,
                    CodigoReferencia = string.IsNullOrWhiteSpace(c.Cedula)
                        ? c.IdCliente.ToString()
                        : c.Cedula.Trim(),
                    Celular = LimpiarNumeroTelefono(c.Celular!),
                    c.IdSucursal
                })
                .Where(c => !string.IsNullOrWhiteSpace(c.Celular))
                .ToList();

            var messages = new List<WhatsAppMassiveRequest>();

            foreach (var cliente in conCelular)
            {
                telefonosSucursal.TryGetValue(cliente.IdSucursal, out var numeroOrigen);

                if (string.IsNullOrWhiteSpace(numeroOrigen))
                    continue;

                messages.Add(new WhatsAppMassiveRequest
                {
                    PhoneNumber = cliente.Celular,
                    Body = request.Mensaje,
                    ReferenceId = cliente.IdCliente.ToString(),
                    NumeroOrigen = numeroOrigen
                });
            }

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

            var idsEncolados = messages
                .Select(x => int.Parse(x.ReferenceId))
                .ToHashSet();

            var enviados = conCelular
                .Where(c => idsEncolados.Contains(c.IdCliente))
                .Select(c => new MensajesEnviados
                {
                    IdCredito = 0,
                    IdCliente = c.IdCliente,
                    CodigoCredito = c.CodigoReferencia.Length > 20
                        ? c.CodigoReferencia.Substring(0, 20)
                        : c.CodigoReferencia,
                    Celular = c.Celular,
                    MensajeEnviado = request.Mensaje,
                    FechaEnviado = ahora,
                    CreadoEn = ahora,
                    ModificadoEn = ahora,
                    IdCreadoPor = _userLoggedId,
                    IdModificadoPor = _userLoggedId
                })
                .ToList();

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
