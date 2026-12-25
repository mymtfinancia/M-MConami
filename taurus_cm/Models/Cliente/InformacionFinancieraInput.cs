using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace taurus_cm.Models.Cliente
{
    public sealed class InformacionFinancieraInput : IValidatableObject
    {
        [Required]
        public DatosFinancierosInput Datos { get; set; } = new();
        [Required]
        public EstacionalidadVentasInput Estacionalidad { get; set; } = new();
        [Required]
        public FrecuenciaComprasInput Compras { get; set; } = new();
        [Required]
        public List<DetalleVentaMensualInput> Ventas { get; set; } = [];

        [JsonIgnore]
        public TotalesFinancierosResult Resultados { get; set; } = new();

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Ventas is not null && Ventas.Any(venta => venta is null))
                yield return new ValidationResult("El detalle de ventas contiene una fila inválida.", [nameof(Ventas)]);
        }
    }

    // SQL devuelve estos resultados de solo lectura como decimales exactos en texto.
    public sealed class TotalesFinancierosResult
    {
        public string? VentasMensualesNegocio { get; set; }
        public string? ComprasMensualesMercaderia { get; set; }
        public string? TotalActivos { get; set; }
        public string? TotalIngresos { get; set; }
        public string? TotalPasivos { get; set; }
        public string? TotalEgresos { get; set; }
        public string? ResultadoIngresosEgresos { get; set; }
        public string? CuotaProyectadaMensual { get; set; }
        public string? DisponibilidadResultadoReal { get; set; }
        public string? Capital { get; set; }
        public string? TotalPasivoCapital { get; set; }
    }

    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public sealed class DatosFinancierosInput : IValidatableObject
    {
        [ImporteFinanciero]
        public decimal? EfectivoCaja { get; set; }

        [ImporteFinanciero]
        public decimal? CuentasAhorro { get; set; }

        [ImporteFinanciero]
        public decimal? CuentasCobrar { get; set; }

        [ImporteFinanciero]
        public decimal? Inventarios { get; set; }

        [ImporteFinanciero]
        public decimal? BienesMuebles { get; set; }

        [ImporteFinanciero]
        public decimal? EquiposTrabajo { get; set; }

        [ImporteFinanciero]
        public decimal? VehiculosMaquinaria { get; set; }

        [ImporteFinanciero]
        public decimal? Terrenos { get; set; }

        [ImporteFinanciero]
        public decimal? Edificios { get; set; }

        [ImporteFinanciero]
        public decimal? Ganado { get; set; }

        [ImporteFinanciero]
        public decimal? OtrosActivos { get; set; }

        [ImporteFinanciero]
        public decimal? PrestamosBancos { get; set; }

        [ImporteFinanciero]
        public decimal? PrestamosInstituciones { get; set; }

        [ImporteFinanciero]
        public decimal? PrestamosFamiliares { get; set; }

        [ImporteFinanciero]
        public decimal? AdeudosCasasComerciales { get; set; }

        [ImporteFinanciero]
        public decimal? CuentasPagarProveedores { get; set; }

        [ImporteFinanciero]
        public decimal? AnticiposClientes { get; set; }

        [ImporteFinanciero]
        public decimal? PasivoLaboral { get; set; }

        [ImporteFinanciero]
        public decimal? GastosAcumulados { get; set; }

        [ImporteFinanciero]
        public decimal? OtrosPasivos { get; set; }

        [ImporteFinanciero]
        public decimal? AportesConyuge { get; set; }

        [ImporteFinanciero]
        public decimal? AportesFamiliares { get; set; }

        [ImporteFinanciero]
        public decimal? RemesasFamiliares { get; set; }

        [ImporteFinanciero]
        public decimal? PensionJubilacion { get; set; }

        [ImporteFinanciero]
        public decimal? IngresosOtrosNegocios { get; set; }

        [ImporteFinanciero]
        public decimal? SueldosSalarios { get; set; }

        [ImporteFinanciero]
        public decimal? IngresosAlquiler { get; set; }

        [ImporteFinanciero]
        public decimal? RemesasMesada { get; set; }

        [ImporteFinanciero]
        public decimal? GastosFamiliares { get; set; }

        [ImporteFinanciero]
        public decimal? ServiciosBasicos { get; set; }

        [ImporteFinanciero]
        public decimal? CuotasPrestamosVigentes { get; set; }

        [ImporteFinanciero]
        public decimal? PagoEmpleados { get; set; }

        [ImporteFinanciero]
        public decimal? EgresosAlquiler { get; set; }

        [ImporteFinanciero]
        public decimal? PagoImpuestos { get; set; }

        [ImporteFinanciero]
        public decimal? PagoInssInatec { get; set; }

        [ImporteFinanciero]
        public decimal? PagoInssInatecEmpleado { get; set; }

        [ImporteFinanciero]
        public decimal? OtrosEgresos { get; set; }

        [StringLength(300)]
        public string? DescripcionOtrosEgresos { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (OtrosEgresos > 0 && string.IsNullOrWhiteSpace(DescripcionOtrosEgresos))
                yield return new ValidationResult("Describa los otros egresos.", [nameof(DescripcionOtrosEgresos)]);
        }
    }

    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public sealed class EstacionalidadVentasInput
    {
        [ImporteFinanciero]
        public decimal? MontoNormal { get; set; }

        [ImporteFinanciero]
        public decimal? MontoAlta { get; set; }

        [ImporteFinanciero]
        public decimal? MontoBaja { get; set; }

        [Range(1, 4)]
        public int? Lunes { get; set; }

        [Range(1, 4)]
        public int? Martes { get; set; }

        [Range(1, 4)]
        public int? Miercoles { get; set; }

        [Range(1, 4)]
        public int? Jueves { get; set; }

        [Range(1, 4)]
        public int? Viernes { get; set; }

        [Range(1, 4)]
        public int? Sabado { get; set; }

        [Range(1, 4)]
        public int? Domingo { get; set; }
    }

    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public sealed class FrecuenciaComprasInput
    {
        [ImporteFinanciero]
        public decimal? Contado { get; set; }

        [ImporteFinanciero]
        public decimal? Credito { get; set; }

        [ImporteFinanciero]
        public decimal? Consignacion { get; set; }
    }

    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public sealed class DetalleVentaMensualInput
    {
        [Required, StringLength(200)]
        public string Producto { get; set; } = string.Empty;

        [ImporteFinanciero]
        public decimal? CantidadMensual { get; set; }

        [ImporteFinanciero]
        public decimal? PrecioUnitario { get; set; }

        [ImporteFinanciero]
        public decimal? CostoUnitario { get; set; }
    }

    [AttributeUsage(AttributeTargets.Property)]
    public sealed class ImporteFinancieroAttribute : ValidationAttribute
    {
        public ImporteFinancieroAttribute()
            : base("Ingrese un valor entre 0 y 9999999999999999.99 con hasta dos decimales.")
        {
        }

        public override bool IsValid(object? value) =>
            value is null || value is decimal importe
                && importe >= 0 && importe <= 9999999999999999.99m
                && decimal.Round(importe, 2) == importe;
    }
}
