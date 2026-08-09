using System.ComponentModel.DataAnnotations;

namespace taurus_cm.Models.RecursosHumanos.ViewModel
{
    public class BonificacionesIndexViewModel
    {
        public List<BonificacionEmpleadoListadoViewModel> Empleados { get; set; } = new();
        public List<ConceptoMovimientoRhViewModel> Conceptos { get; set; } = new();
        public bool PuedeCrearRegistro { get; set; }
        public bool PuedeSeleccionarEmpleado { get; set; }
        public int? EmpleadoActualId { get; set; }
        public bool TieneEmpleadoVinculado => EmpleadoActualId.HasValue;
        public int TotalBonificacionesActivas => Empleados.Sum(x => x.TotalBonificacionesActivas);
        public decimal MontoBonificacionesActivas => Empleados.Sum(x => x.MontoBonificacionesActivas);
    }

    public class BonificacionEmpleadoListadoViewModel
    {
        public int EmpleadoId { get; set; }
        public string NombreEmpleado { get; set; } = string.Empty;
        public string CodigoEmpleado { get; set; } = string.Empty;
        public string Cargo { get; set; } = string.Empty;
        public string Sucursal { get; set; } = string.Empty;
        public DateTime? FechaIngreso { get; set; }
        public decimal BonoFijo { get; set; }
        public decimal ViaticoExtra { get; set; }
        public int TotalBonificacionesActivas { get; set; }
        public decimal MontoBonificacionesActivas { get; set; }
        public DateTime? UltimoMovimiento { get; set; }
        public bool EsEmpleadoActual { get; set; }
    }

    public class BonificacionEmpleadoDetalleViewModel
    {
        public int EmpleadoId { get; set; }
        public string NombreEmpleado { get; set; } = string.Empty;
        public string CodigoEmpleado { get; set; } = string.Empty;
        public string Cargo { get; set; } = string.Empty;
        public string Sucursal { get; set; } = string.Empty;
        public DateTime? FechaIngreso { get; set; }
        public decimal SalarioBase { get; set; }
        public decimal BonoFijo { get; set; }
        public decimal ViaticoExtra { get; set; }
        public bool PuedeCrearRegistro { get; set; }
        public bool PuedeDescartarRegistro { get; set; }
        public List<BonificacionRegistroListadoViewModel> Bonificaciones { get; set; } = new();
        public List<ConceptoMovimientoRhViewModel> Conceptos { get; set; } = new();
        public int TotalBonificacionesActivas => Bonificaciones.Count(x => x.Activa);
        public decimal MontoBonificacionesActivas => Bonificaciones.Where(x => x.Activa).Sum(x => x.Monto);
    }

    public class BonificacionRegistroListadoViewModel
    {
        public int Id { get; set; }
        public DateTime Fecha { get; set; }
        public DateTime? FechaInicio { get; set; }
        public DateTime? FechaFin { get; set; }
        public decimal Monto { get; set; }
        public string Concepto { get; set; } = string.Empty;
        public string TipoAplicacion { get; set; } = string.Empty;
        public string TipoBonificacion { get; set; } = string.Empty;
        public string TipoNomina { get; set; } = "EMPLEADO";
        public bool AfectaInss { get; set; }
        public bool AfectaIr { get; set; }
        public bool AfectaPrestaciones { get; set; }
        public bool Aprobado { get; set; }
        public bool Activa { get; set; }
        public bool PuedeDescartar { get; set; }
        public string TipoBonificacionTexto =>
            TipoBonificacion switch
            {
                "UNICA" => "Unica",
                "CICLICA" => "Ciclica",
                _ => TipoBonificacion
            };

        public string TipoNominaTexto =>
            TipoNomina switch
            {
                "COMISION" => "Comision",
                "PERIODO_PRUEBA" => "Periodo de prueba",
                _ => "Empleado"
            };
    }

    public class BonificacionCreateViewModel
    {
        [Required]
        public int EmpleadoId { get; set; }

        [Required]
        public string TipoBonificacion { get; set; } = string.Empty;

        [Required]
        public string Concepto { get; set; } = string.Empty;

        [Range(0.01, double.MaxValue)]
        public decimal Monto { get; set; }

        [Required]
        public DateTime FechaInicio { get; set; }

        public DateTime? FechaFin { get; set; }
        public bool Habitual { get; set; }
        public bool AfectaINSS { get; set; }
        public bool AfectaIR { get; set; }
        public bool AfectaPrestaciones { get; set; } = true;
        public string TipoAplicacion { get; set; } = "BONO";
        public string TipoNomina { get; set; } = "EMPLEADO";
        public string? Observacion { get; set; }
        public List<EmpleadoSelectVM> Empleados { get; set; } = new();
    }

    public class ConceptoMovimientoRhViewModel
    {
        public int Id { get; set; }
        public string TipoMovimiento { get; set; } = string.Empty;
        public string Codigo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public int Orden { get; set; }
    }
}
