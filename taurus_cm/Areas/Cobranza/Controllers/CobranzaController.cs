using DocumentFormat.OpenXml.Drawing.Charts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using System.Net.Http.Json;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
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
        public async Task<IActionResult> ClientesEnMora(int sucursalId,int gestorId, string estadoMora = "", int diasInicio = 0, int diasFinal = 0, string busqueda = "", int top = 50)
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
            if (!string.IsNullOrWhiteSpace(estadoMora))
            {
                var estadoFiltro = estadoMora.Trim().ToUpper();

                if (estadoFiltro == "MORA")
                    query = query.Where(c => c.Estado.Contains("Mora"));
                else if (estadoFiltro == "VENCIDO")
                    query = query.Where(c => c.Estado.Contains("Venc"));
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

        public sealed class MensajeCobranzaQueueRequest
        {
            public int IdCredito { get; set; }
            public string CodigoCredito { get; set; } = string.Empty;
            public string Celular { get; set; } = string.Empty;
            public string MensajeEnviado { get; set; } = string.Empty;
        }

        public sealed class WhatsAppQueueRequest
        {
            public string PhoneNumber { get; set; } = string.Empty;
            public string Body { get; set; } = string.Empty;
            public string ReferenceId { get; set; } = string.Empty;
            public string NumeroOrigen { get; set; } = string.Empty;
        }

        public sealed class EncolarCobranzaResult
        {
            public bool Success { get; set; }
            public string Message { get; set; } = string.Empty;
            public int TotalSeleccionados { get; set; }
            public int TotalConCelular { get; set; }
            public int TotalEncolados { get; set; }
        }

        private static string LimpiarMensajeCobranza(string mensaje)
        {
            if (string.IsNullOrWhiteSpace(mensaje))
                return string.Empty;

            var texto = mensaje
                .Replace("<br>", "\n", StringComparison.OrdinalIgnoreCase)
                .Replace("<br/>", "\n", StringComparison.OrdinalIgnoreCase)
                .Replace("<br />", "\n", StringComparison.OrdinalIgnoreCase)
                .Replace("</div>", "\n", StringComparison.OrdinalIgnoreCase)
                .Replace("</p>", "\n", StringComparison.OrdinalIgnoreCase);

            texto = Regex.Replace(texto, "<.*?>", string.Empty, RegexOptions.Singleline);
            texto = WebUtility.HtmlDecode(texto);
            texto = Regex.Replace(texto, @"[ \t]+", " ");
            texto = Regex.Replace(texto, @"\s*\n\s*", "\n");
            texto = Regex.Replace(texto, @"\n{2,}", "\n");

            return texto.Trim();
        }

        private static string LimpiarNumeroTelefono(string numero)
        {
            if (string.IsNullOrWhiteSpace(numero))
                return string.Empty;

            return Regex.Replace(numero, @"[^\d]", string.Empty);
        }

        [HttpPost]
        public async Task<IActionResult> EncolarMensajesCobranza([FromBody] List<MensajeCobranzaQueueRequest> mensajes, [FromServices] IHttpClientFactory httpClientFactory)
        {
            if (mensajes == null || mensajes.Count == 0)
                return BadRequest(new { success = false, message = "Debe seleccionar al menos un cliente." });

            var idsCredito = mensajes.Select(x => x.IdCredito).Distinct().ToList();

            var datosCreditos = await _context.DatosParaCobranza
                .Where(x => idsCredito.Contains(x.IdCredito))
                .Select(x => new
                {
                    x.IdCredito,
                    x.CodigoCredito,
                    x.IdSucursal
                })
                .ToListAsync();

            var idsSucursales = datosCreditos
                .Where(x => x.IdSucursal.HasValue)
                .Select(x => x.IdSucursal!.Value)
                .Distinct()
                .ToList();

            var telefonosSucursal = await _context.Sucursal
                .Where(x => idsSucursales.Contains(x.Id))
                .Select(x => new { x.Id, x.TelefonoSucursal })
                .ToDictionaryAsync(x => x.Id, x => (x.TelefonoSucursal ?? string.Empty).Trim());

            foreach (var mensaje in mensajes)
            {
                mensaje.MensajeEnviado = LimpiarMensajeCobranza(mensaje.MensajeEnviado);
                mensaje.Celular = LimpiarNumeroTelefono(mensaje.Celular);
            }

            var mensajesValidos = mensajes
                .Where(x => x.IdCredito > 0 && !string.IsNullOrWhiteSpace(x.Celular) && !string.IsNullOrWhiteSpace(x.MensajeEnviado))
                .ToList();

            var payload = new List<WhatsAppQueueRequest>();

            foreach (var mensaje in mensajesValidos)
            {
                var credito = datosCreditos.FirstOrDefault(x => x.IdCredito == mensaje.IdCredito);
                var numeroOrigen = string.Empty;

                if (credito?.IdSucursal != null)
                    telefonosSucursal.TryGetValue(credito.IdSucursal.Value, out numeroOrigen);

                if (string.IsNullOrWhiteSpace(numeroOrigen))
                    continue;

                payload.Add(new WhatsAppQueueRequest
                {
                    PhoneNumber = mensaje.Celular.Trim(),
                    Body = mensaje.MensajeEnviado,
                    ReferenceId = mensaje.IdCredito.ToString(),
                    NumeroOrigen = numeroOrigen
                });
            }

            if (payload.Count == 0)
            {
                return Json(new EncolarCobranzaResult
                {
                    Success = false,
                    Message = "No hay mensajes válidos para encolar. Verifique celular y TelefonoSucursal.",
                    TotalSeleccionados = mensajes.Count,
                    TotalConCelular = mensajesValidos.Count,
                    TotalEncolados = 0
                });
            }

            var http = httpClientFactory.CreateClient();
            var url = "https://api.mymtfinancia.com/api/Message/QueueWhatsAppMessagesMassive";

            using var resp = await http.PostAsJsonAsync(url, payload, new JsonSerializerOptions
            {
                PropertyNamingPolicy = null
            });

            var body = await resp.Content.ReadAsStringAsync();

            if (!resp.IsSuccessStatusCode)
            {
                return Json(new EncolarCobranzaResult
                {
                    Success = false,
                    Message = body,
                    TotalSeleccionados = mensajes.Count,
                    TotalConCelular = mensajesValidos.Count,
                    TotalEncolados = 0
                });
            }

            var ahora = DateTime.Now;
            var enviados = mensajesValidos
                .Where(x => payload.Any(p => p.ReferenceId == x.IdCredito.ToString()))
                .Select(x => new MensajesEnviados
                {
                    IdCredito = x.IdCredito,
                    CodigoCredito = x.CodigoCredito ?? string.Empty,
                    Celular = x.Celular.Trim(),
                    MensajeEnviado = x.MensajeEnviado,
                    FechaEnviado = ahora,
                    CreadoEn = ahora,
                    ModificadoEn = ahora,
                    IdCreadoPor = _userLoggedId,
                    IdModificadoPor = _userLoggedId
                })
                .ToList();

            await GuardarMensajesEnviadosInternal(enviados);

            return Json(new EncolarCobranzaResult
            {
                Success = true,
                Message = $"OK - {payload.Count} mensajes encolados.",
                TotalSeleccionados = mensajes.Count,
                TotalConCelular = mensajesValidos.Count,
                TotalEncolados = payload.Count
            });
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

        private async Task GuardarMensajesEnviadosInternal(IEnumerable<MensajesEnviados> mensajes)
        {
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

    }
}
