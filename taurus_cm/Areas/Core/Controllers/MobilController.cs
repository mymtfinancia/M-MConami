using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using taurus_cm.Helpers;
using taurus_data.Interfaces;
using taurus_data.Mobil.Desembolso.Dtos;
using taurus_data.Models.Database;

namespace taurus_cm.Areas.Core.Controllers
{
    [AllowAnonymous]
    [Area("Core")]
    [Route("Core/[controller]")]
    public class MobilController : BaseController
    {
        private readonly credit_managerContext _context;
        private readonly IConfiguration _configuration;
        private readonly ILogger<MobilController> _logger;
        private readonly IApplicationUser _applicationUser;

        public MobilController(
            credit_managerContext context,
            IHttpContextAccessor accessor,
            IConfiguration configuration,
            ILogger<MobilController> logger,
            IApplicationUser applicationUser)
            : base(accessor, configuration)
        {
            _context = context;
            _configuration = configuration;
            _logger = logger;
            _applicationUser = applicationUser;
        }

        public sealed class Request
        {
            [Required]
            public int idUsuario { get; init; }

            public DateTime fechaInicio { get; init; }

            public DateTime fechaFin { get; init; }
        }
        public sealed class EvidenciaLlamadaRequest
        {
            [Required]
            public string CodigoCredito { get; init; }

            [Required]
            [StringLength(30)]
            public string NumeroMarcado { get; init; } = string.Empty;

            [Required]
            public DateTime FechaHoraInicio { get; init; }

            [Required]
            public DateTime FechaHoraFin { get; init; }

            [Range(0, int.MaxValue)]
            public int DuracionSegundos { get; init; }

            public bool Contesto { get; init; }

            [StringLength(500)]
            public string? Comentario { get; init; }
        }

        [HttpPost("Desembolsos")]
        public async Task<List<DesembolsoClienteDto>> Desembolsos([FromBody] Request request)
        {
            var desde = request.fechaInicio.Date;
            var hastaExclusivo = request.fechaFin.Date.AddDays(1);

            // Sucursales asignadas del gerente regional
            var idsSucursales = await _context.SucursalesAsignadasGerenteRegional
                .AsNoTracking()
                .Where(x => x.IdGerente == request.idUsuario && x.Activo)
                .Select(x => x.IdSucursal)
                .ToListAsync();

            var usuarioLogeado = await _context.Usuarios
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == request.idUsuario);

            if (usuarioLogeado is null)
                return new List<DesembolsoClienteDto>();

            // Desembolsos
            IQueryable<Desembolsos> query = _context.Desembolsos
                .AsNoTracking()
                .Where(d => d.FechaDesembolso >= desde && d.FechaDesembolso < hastaExclusivo);

            query = RestriccionesHelper.AplicarRestricciones(
                query,
                usuarioLogeado,
                data => data.Where(d => d.IdSucursal == usuarioLogeado.IdSucursal),
                data => data.Where(d => d.IdSucursal.HasValue && idsSucursales.Contains(d.IdSucursal.Value)),
                data => data.Where(d => d.IdOficial == usuarioLogeado.Id));

            var result = await query
                .OrderByDescending(d => d.FechaDesembolso)
                .Select(d => new DesembolsoClienteDto
                {
                    CodigoCredito = d.CodigoCredito ?? string.Empty,
                    Nombres = d.Nombres ?? string.Empty,
                    Apellidos = d.Apellidos ?? string.Empty,
                    Celular = d.Celular ?? string.Empty,
                    DireccionDomicilio = d.DireccionDomicilio ?? string.Empty,

                    IdSucursal = d.IdSucursal,
                    Sucursal = d.Sucursal ?? string.Empty,

                    IdOficial = d.IdOficial,
                    OficialCredito = d.OficialCredito ?? string.Empty,

                    IdPromotor = d.IdPromotor,
                    Promotor = d.Promotor ?? string.Empty,

                    TipoCredito = d.TipoCredito ?? string.Empty,
                    Capital = d.Capital,
                    MontoNc = d.MontoNc,
                    MontoEntregar = d.MontoEntregar,
                    MontoCuota = d.MontoCuota,
                    NumeroDeCuotas = d.NumeroDeCuotas,
                    Plazo = d.Plazo,

                    FechaDesembolso = d.FechaDesembolso,
                    FechaCancelacion = d.FechaCancelacion,

                    NombresDesembolsador = d.NombresDesembolsador ?? string.Empty,
                    ApellidosDesembolsador = d.ApellidosDesembolsador ?? string.Empty,
                    NombresElaborador = d.NombresElaborador ?? string.Empty,
                    ApellidosElaborador = d.ApellidosElaborador ?? string.Empty
                })
                .OrderBy(c => c.FechaDesembolso)
                .ToListAsync();

            return result;
        }

        [HttpPost("EvidenciaLlamada")]
        [Consumes("application/json")]
        public async Task<IActionResult> EvidenciaLlamada([FromBody] EvidenciaLlamadaRequest request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Datos no válidos.",
                    errors = ModelState
                        .Where(x => x.Value?.Errors.Count > 0)
                        .SelectMany(kvp => kvp.Value!.Errors.Select(e => new { field = kvp.Key, error = e.ErrorMessage }))
                        .ToList()
                });
            }

            if (request.FechaHoraFin < request.FechaHoraInicio)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "La fechaHoraFin no puede ser menor que fechaHoraInicio."
                });
            }

            if (request.Contesto == false)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Por"
                });
            }

            var desembolso = await _context.Desembolsos.Where(c => c.CodigoCredito.Equals(request.CodigoCredito)).FirstOrDefaultAsync();

            if (desembolso == null)
            {
                return NotFound(new
                {
                    success = false,
                    message = "Cliente no encontrado."
                });
            }

            var telSistema = NormalizarTelefono(desembolso.Celular);
            var telMarcado = NormalizarTelefono(request.NumeroMarcado);

            if (!string.Equals(telSistema, telMarcado, StringComparison.Ordinal))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Por favor revisa el numero marcado ya que no coincide con el numero en sistema."
                });
            }

            _logger.LogInformation(
                "EvidenciaLlamada recibida. ClienteId={ClienteId}, Numero={Numero}, Inicio={Inicio}, Fin={Fin}, Duracion={Duracion}, Contesto={Contesto}, Comentario={Comentario}",
                request.CodigoCredito,
                request.NumeroMarcado,
                request.FechaHoraInicio,
                request.FechaHoraFin,
                request.DuracionSegundos,
                request.Contesto,
                request.Comentario);

            return Ok(new
            {
                success = true,
                message = "Evidencia recibida.",
                data = request
            });
        }
        private static string NormalizarTelefono(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;

            return new string(value.Where(char.IsDigit).ToArray());
        }
    }

}