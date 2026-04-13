using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using taurus_cm.Helpers;
using taurus_data.Constants;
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
            public int? idSucursal { get; init; }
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
            public bool VerificoFechaPago { get; init; }

            [StringLength(500)]
            public string? Comentario { get; init; }
            [Required]
            public Guid userId { get; init; }
        }

        public sealed class ActualizarEvidenciaLlamadaRequest
        {
            [Required]
            public int Id { get; init; }

            [Required]
            public string CodigoCredito { get; init; } = string.Empty;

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
            public bool VerificoFechaPago { get; init; }

            [StringLength(500)]
            public string? Comentario { get; init; }

            [Required]
            public Guid userId { get; init; }

        }

        [HttpPost("Desembolsos")]
        public async Task<List<DesembolsoClienteDto>> Desembolsos([FromBody] Request request)
        {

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

            IQueryable<Desembolso> query = _context.Desembolso
                .AsNoTracking()
                .Where(d =>
                    d.IdEstado == 2 && // aprobado
                    d.FechaDesembolso.HasValue &&
                    d.FechaDesembolso.Value.Date >= request.fechaInicio.Date &&
                    d.FechaDesembolso.Value.Date <= request.fechaFin.Date);

            //si existe cualquier validación para ese código, NO mostrar
            query = query.Where(d =>
                d.CodigoCredito != null &&
                !_context.ValidacionLlamadas.Any(v => v.CodigoCredito == d.CodigoCredito)
            );

            if (request.idSucursal != null && request.idSucursal > 0)
            {

                query = query.Where(d => d.IdSucursal == request.idSucursal);
            }

            query = RestriccionesHelper.AplicarRestricciones(
            query,
            usuarioLogeado,
            data => data.Where(d => d.IdSucursal == usuarioLogeado.IdSucursal),
            data => data.Where(d => d.IdSucursal.HasValue && idsSucursales.Contains(d.IdSucursal.Value)),
            data => data.Where(d => d.IdOficial == usuarioLogeado.Id));

            var result = await query
                .OrderBy(c => c.FechaDesembolso)
                .Select(d => new DesembolsoClienteDto
                {
                    CodigoCredito = d.CodigoCredito ?? string.Empty,
                    Nombres = d.Nombres ?? string.Empty,
                    Apellidos = d.Apellidos ?? string.Empty,
                    Celular = d.Celular ?? string.Empty,
                    DireccionDomicilio = d.DireccionDomicilio ?? string.Empty,

                    IdSucursal = d.IdSucursal,
                    Sucursal = d.Sucursal ?? string.Empty,

                    IdOficial = d.IdOficial ?? 0,
                    OficialCredito = d.OficialCredito ?? string.Empty,

                    IdPromotor = d.IdPromotor,
                    Promotor = d.Promotor ?? string.Empty,

                    TipoCredito = d.TipoCredito ?? string.Empty,
                    Capital = d.Capital ?? 0,
                    MontoNc = d.MontoNc ?? 0,
                    MontoEntregar = d.MontoEntregar,
                    MontoCuota = d.MontoCuota ?? 0,
                    NumeroDeCuotas = d.NumeroDeCuotas ?? 0,
                    Plazo = d.Plazo ?? 0,

                    FechaDesembolso = d.FechaDesembolso!.Value,
                    FechaCancelacion = d.FechaCancelacion ?? DateTime.MinValue,

                    NombresDesembolsador = d.NombresDesembolsador ?? string.Empty,
                    ApellidosDesembolsador = d.ApellidosDesembolsador ?? string.Empty,
                    NombresElaborador = d.NombresElaborador ?? string.Empty,
                    ApellidosElaborador = d.ApellidosElaborador ?? string.Empty
                })
                .ToListAsync();

            return result;
        }
        [HttpGet("Sucursales")]
        public async Task<List<Sucursal>> Sucursales()
        {
            return await _context.Sucursal
                .AsNoTracking()
                .OrderBy(s => s.Nombre)
                .ToListAsync();
        }
        [HttpGet("DesembolsoPorCodigo")]
        public async Task<IActionResult> DesembolsoPorCodigo([FromQuery] string codigoCredito)
        {
            if (string.IsNullOrWhiteSpace(codigoCredito))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Debe especificar el código de crédito."
                });
            }

            codigoCredito = codigoCredito.Trim();

            var evidencia = await _context.ValidacionLlamadas
                .AsNoTracking()
                .Where(v =>
                    v.CodigoCredito == codigoCredito &&
                    v.DiaLlamada.HasValue)
                .FirstOrDefaultAsync();

            if (evidencia == null || evidencia.Contesto == true) {

                return BadRequest(new
                {
                    success = false,
                    message = "Solo se permite editar evidencias que el cliente no haya contestado."
                });
            }

            var desembolso = await _context.Desembolso
                .AsNoTracking()
                .Where(d =>
                    d.CodigoCredito == codigoCredito && d.IdEstado == 2)// aprobado
                .Select(d => new DesembolsoClienteDto
                {
                    CodigoCredito = d.CodigoCredito ?? string.Empty,
                    Nombres = d.Nombres ?? string.Empty,
                    Apellidos = d.Apellidos ?? string.Empty,
                    Celular = d.Celular ?? string.Empty,
                    DireccionDomicilio = d.DireccionDomicilio ?? string.Empty,

                    IdSucursal = d.IdSucursal,
                    Sucursal = d.Sucursal ?? string.Empty,

                    IdOficial = d.IdOficial.Value,
                    OficialCredito = d.OficialCredito ?? string.Empty,

                    IdPromotor = d.IdPromotor,
                    Promotor = d.Promotor ?? string.Empty,

                    TipoCredito = d.TipoCredito ?? string.Empty,
                    Capital = d.Capital ?? 0,
                    MontoNc = d.MontoNc ?? 0,
                    MontoEntregar = d.MontoEntregar,
                    MontoCuota = d.MontoCuota ?? 0,
                    NumeroDeCuotas = d.NumeroDeCuotas ?? 0,
                    Plazo = d.Plazo ?? 0,

                    FechaDesembolso = d.FechaDesembolso.Value,
                    FechaCancelacion = d.FechaCancelacion.Value,

                    NombresDesembolsador = d.NombresDesembolsador ?? string.Empty,
                    ApellidosDesembolsador = d.ApellidosDesembolsador ?? string.Empty,
                    NombresElaborador = d.NombresElaborador ?? string.Empty,
                    ApellidosElaborador = d.ApellidosElaborador ?? string.Empty
                })
                .FirstOrDefaultAsync();

            if (desembolso is null)
            {
                return NotFound(new
                {
                    success = false,
                    message = "No se encontró el desembolso o no pertenece al día de hoy/ayer."
                });
            }

            return Ok(new
            {
                success = true,
                data = desembolso
            });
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

            // Solo permitir registrar evidencias si el desembolso es de HOY o AYER
            var desembolso = await _context.Desembolsos
                .AsNoTracking()
                .FirstOrDefaultAsync(d =>
                    d.CodigoCredito == request.CodigoCredito);

            if (desembolso is null)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Credito no encontrado"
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

            // No permitir duplicado para el mismo código y día
            var yaExiste = await _context.ValidacionLlamadas
                .AsNoTracking()
                .AnyAsync(v =>
                    v.CodigoCredito == request.CodigoCredito
                    && v.DiaLlamada.HasValue
                    && v.DiaLlamada.Value.Date == desembolso.FechaDesembolso.Date);

            if (yaExiste)
            {
                return Conflict(new
                {
                    success = false,
                    message = "Ya existe un registro de llamada para este crédito en la fecha del desembolso."
                });
            }

            var entity = new ValidacionLlamadas
            {
                CodigoCredito = request.CodigoCredito.Trim(),
                NumeroMarcado = request.NumeroMarcado.Trim(),
                FechaHoraInicio = request.FechaHoraInicio,
                FechaHoraFin = request.FechaHoraFin,
                DuracionSegundos = request.DuracionSegundos,
                Contesto = request.Contesto,
                VerificoFechaPago = request.VerificoFechaPago,
                Comentario = request.Comentario ?? string.Empty,

                CreadoEn = DateTime.Now,
                IdCreadoPor = request.userId,

                DiaLlamada = desembolso.FechaDesembolso.Date
            };

            _context.ValidacionLlamadas.Add(entity);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                success = true,
                message = "Evidencia guardada.",
                data = new { entity.Id, entity.CodigoCredito, entity.DiaLlamada }
            });
        }

        [HttpPost("ActualizarEvidenciaLlamada")]
        [Consumes("application/json")]
        public async Task<IActionResult> ActualizarEvidenciaLlamada([FromBody] ActualizarEvidenciaLlamadaRequest request)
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

            // Validar desembolso 
            var desembolso = await _context.Desembolsos
                .AsNoTracking()
                .FirstOrDefaultAsync(d =>
                    d.CodigoCredito == request.CodigoCredito);

            if (desembolso is null)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Desembolso no encontrado."
                });
            }

            // Buscar evidencia existente por Id + código (seguridad)
            var evidencia = await _context.ValidacionLlamadas
                .FirstOrDefaultAsync(v => v.CodigoCredito == request.CodigoCredito);

            if (evidencia is null)
            {
                return NotFound(new
                {
                    success = false,
                    message = "No se encontró el registro de evidencia."
                });
            }

            if (evidencia.Contesto == true)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Solo se permite editar evidencias a llamadas que no fueron contestadas."
                });
            }

            var telSistema = NormalizarTelefono(desembolso.Celular);
            var telMarcado = NormalizarTelefono(request.NumeroMarcado);

            if (!string.Equals(telSistema, telMarcado, StringComparison.Ordinal))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Por favor revisa el número marcado ya que no coincide con el número en sistema."
                });
            }

            evidencia.NumeroMarcado = request.NumeroMarcado.Trim();
            evidencia.FechaHoraInicio = request.FechaHoraInicio;
            evidencia.FechaHoraFin = request.FechaHoraFin;
            evidencia.DuracionSegundos = request.DuracionSegundos;
            evidencia.Contesto = request.Contesto;
            evidencia.VerificoFechaPago = request.VerificoFechaPago;
            evidencia.Comentario = request.Comentario ?? string.Empty;
            evidencia.ModificadoEn = DateTime.Now;
            evidencia.IdModificadoPor = request.userId;

            // Mantener DiaLlamada alineado a la fecha del desembolso
            evidencia.DiaLlamada = desembolso.FechaDesembolso.Date;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                success = true,
                message = "Evidencia actualizada.",
                data = new { evidencia.Id, evidencia.CodigoCredito, evidencia.DiaLlamada }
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