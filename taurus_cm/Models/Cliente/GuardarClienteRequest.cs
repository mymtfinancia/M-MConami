using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace taurus_cm.Models.Cliente
{
    public sealed class GuardarClienteRequest
    {
        public Guid SolicitudGuardado { get; init; }

        [StringLength(20)]
        public string? Accion { get; init; }

        [Required]
        public DatosClienteInput Cliente { get; init; } = null!;

        public DatosSolicitudInput? Credito { get; init; }
        public CoordenadasClienteInput? GeoData { get; init; }
    }

    public enum OperacionGuardadoCliente
    {
        CrearCliente = 1,
        CrearSolicitud = 2,
        ActualizarCliente = 3
    }

    public sealed record GuardarClienteResult(int Codigo, string Message, int Id, int IdSolicitud, bool Reintento);

    public sealed class CoordenadasClienteInput
    {
        [Range(-90d, 90d)]
        public decimal Latitud { get; init; }

        [Range(-180d, 180d)]
        public decimal Longitud { get; init; }
    }

    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public sealed class DatosClienteInput
    {
        [Range(0, int.MaxValue)]
        public int Id { get; init; }

        [Required]
        [StringLength(100)]
        public string Nombres { get; init; } = null!;

        [StringLength(100)]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? SegundoNombre { get; init; }

        [Required]
        [StringLength(100)]
        public string Apellidos { get; init; } = null!;

        [StringLength(100)]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? SegundoApellido { get; init; }

        [Required]
        [StringLength(50)]
        public string Cedula { get; init; } = null!;

        [Range(1, int.MaxValue)]
        public int IdEstadoCivil { get; init; }

        [StringLength(16)]
        public string? TelefonoCasa { get; init; }

        [Required]
        [StringLength(16)]
        public string Celular { get; init; } = null!;

        public int? IdCompaniaCelular { get; init; }

        public int? IdProfesionOficio { get; init; }

        public int? IdTipoCasa { get; init; }

        [StringLength(50)]
        public string? TiempoResidir { get; init; }

        public bool RequiereFiador { get; init; }

        [Required]
        [StringLength(500)]
        public string DireccionDomicilio { get; init; } = null!;

        public int? IdMunicipio { get; init; }

        [Range(1, int.MaxValue)]
        public int IdPromotor { get; init; }

        [StringLength(300)]
        public string? BarrioComarca { get; init; }

        public int? IdNacionalidad { get; init; }

        public int? IdDepartamento { get; init; }

        [StringLength(200)]
        public string? ExperienciaCredito { get; init; }

        public int? IdGenero { get; init; }

        public int? NumeroDependientes { get; init; }

        [StringLength(450)]
        public string? UrlUbicacion { get; set; }

        public ConyugueInput Conyugue { get; init; } = new();
    }

    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public sealed class DatosSolicitudInput
    {
        [Range(0, int.MaxValue)]
        public int Id { get; init; }

        public DateOnly? FechaSolicitud { get; init; }

        [Required]
        public decimal? MontoSolicitado { get; init; }

        [Required]
        public decimal? PlazoMeses { get; init; }

        [Required]
        public decimal? TasaMensual { get; init; }

        [Required]
        public decimal? MontoDeSeguro { get; init; }

        public int? IdFormaPago { get; init; }

        [Required]
        public decimal? CuotaCalculada { get; init; }

        [StringLength(500)]
        public string? Observaciones { get; init; }

        public int? NumeroCuotas { get; init; }

        public DateOnly? FecPrimeraCuotaSolicitada { get; init; }

        public int? DiasCredito { get; init; }

        public int? IdConsultaCdr { get; init; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public InformacionFinancieraInput? InformacionFinanciera { get; init; }

        public FiadorInput Fiador { get; init; } = new();
        public NegocioInput Negocio { get; init; } = new();
        public IReadOnlyList<GarantiaInput> Garantias { get; init; } = [];
        public IReadOnlyList<ConsultaCrediticiaInput> ConsultaCrediticia { get; init; } = [];
        public IReadOnlyList<ReferenciaPersonalInput> ReferenciasPersonales { get; init; } = [];
    }

    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public sealed class ConyugueInput
    {
        [StringLength(100)]
        public string? Nombres { get; init; }

        [StringLength(100)]
        public string? Apellidos { get; init; }

        [StringLength(20)]
        public string? Cedula { get; init; }

        [StringLength(200)]
        public string? LugarTrabajo { get; init; }

        public decimal? IngresosMensuales { get; init; }

        [StringLength(100)]
        public string? Puesto { get; init; }

        [StringLength(16)]
        public string? Celular { get; init; }
    }

    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public sealed class FiadorInput
    {
        [StringLength(100)]
        public string? Nombres { get; init; }

        [StringLength(100)]
        public string? Apellidos { get; init; }

        [StringLength(50)]
        public string? Cedula { get; init; }

        [StringLength(100)]
        public string? LugarTrabajo { get; init; }

        public decimal? IngresosMensuales { get; init; }

        [StringLength(100)]
        public string? Puesto { get; init; }

        [StringLength(500)]
        public string? DireccionDomiciliar { get; init; }

        public int? IdEstadoCivil { get; init; }

        public int? IdMunicipio { get; init; }

        public int? IdDepartamento { get; init; }

        [StringLength(16)]
        public string? Celular { get; init; }
    }

    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public sealed class NegocioInput
    {
        public int? IdTipoNegocio { get; init; }

        [StringLength(50)]
        public string? Antiguedad { get; init; }

        public int? IdActividadEconomica { get; init; }

        [StringLength(500)]
        public string? DireccionNegocio { get; init; }
    }

    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public sealed class GarantiaInput
    {
        [StringLength(300)]
        public string? Descripcion { get; init; }

        [StringLength(300)]
        public string? Marca { get; init; }

        [StringLength(100)]
        public string? Modelo { get; init; }

        [StringLength(100)]
        public string? Serie { get; init; }

        [StringLength(50)]
        public string? Color { get; init; }

        public decimal? ValorCliente { get; init; }

        public decimal? ValorInstitucion { get; init; }
    }

    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public sealed class ConsultaCrediticiaInput
    {
        [StringLength(300)]
        public string? Entidad { get; init; }

        [StringLength(50)]
        public string? Departamento { get; init; }

        [StringLength(50)]
        public string? TipoDeCredito { get; init; }

        public DateOnly? FechaDesembolso { get; init; }

        public decimal? MontoAprobado { get; init; }

        public int? PlazoEnMeses { get; init; }

        [StringLength(50)]
        public string? FormaDePago { get; init; }

        public decimal? SaldoActual { get; init; }

        [StringLength(50)]
        public string? EstadoDelCredito { get; init; }

        [StringLength(50)]
        public string? TipoDeObligacion { get; init; }

        public decimal? MontoVencido { get; init; }

        public int? DiasMora { get; init; }
    }

    public sealed class ReferenciaPersonalInput
    {
        [StringLength(200)]
        public string? Nombres { get; init; }

        [StringLength(200)]
        public string? Apellidos { get; init; }

        [StringLength(20)]
        public string? Celular { get; init; }

        [StringLength(310)]
        public string? Direccion { get; init; }
    }
}
