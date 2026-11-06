namespace taurus_cm.Models.RecursosHumanos.ViewModel
{
    public class LiquidacionIndexViewModel
    {
        public List<LiquidacionListadoViewModel> Lista { get; set; } = new();
        public List<LiquidacionEmpleadoSelectorViewModel> Empleados { get; set; } = new();
        public List<LiquidacionTipoSalidaSelectorViewModel> TiposSalida { get; set; } = new();
        public List<LiquidacionConceptoNominaSelectorViewModel> ConceptosAjuste { get; set; } = new();
    }

    public class LiquidacionListadoViewModel
    {
        public int Id { get; set; }
        public int EmpleadoId { get; set; }
        public string NombreEmpleado { get; set; } = string.Empty;
        public string CodigoEmpleado { get; set; } = string.Empty;
        public DateTime? FechaLiquidacion { get; set; }
        public DateTime? FechaSalida { get; set; }
        public string TipoSalidaNombre { get; set; } = string.Empty;
        public decimal TotalIngresos { get; set; }
        public decimal TotalDeducciones { get; set; }
        public decimal NetoPagar { get; set; }
        public int EstadoProcesoId { get; set; }
        public string EstadoNombre =>
            EstadoProcesoId == 3 ? "APROBADO" :
            EstadoProcesoId == 5 ? "ANULADO" :
            "GENERADO";
    }

    public class LiquidacionDetalleViewModel
    {
        public int Id { get; set; }
        public int EmpleadoId { get; set; }
        public string NombreEmpleado { get; set; } = string.Empty;
        public string CodigoEmpleado { get; set; } = string.Empty;
        public string Cargo { get; set; } = string.Empty;
        public string TipoSalidaNombre { get; set; } = string.Empty;
        public string Motivo { get; set; } = string.Empty;
        public string ObservacionCalculo { get; set; } = string.Empty;
        public string EmpresaNombre { get; set; } = string.Empty;
        public string EmpresaEslogan { get; set; } = string.Empty;
        public string EmpresaLogoDataUri { get; set; } = string.Empty;
        public DateTime? FechaLiquidacion { get; set; }
        public DateTime? FechaIngreso { get; set; }
        public DateTime? FechaSalida { get; set; }
        public decimal SalarioPromedio { get; set; }
        public int DiasAntiguedad =>
            FechaIngreso.HasValue && FechaSalida.HasValue
                ? Math.Max(0, (FechaSalida.Value.Date - FechaIngreso.Value.Date).Days)
                : 0;
        public decimal DiasVacacionesPendientes { get; set; }
        public decimal DiasAguinaldoPendiente { get; set; }
        public decimal Preaviso { get; set; }
        public int DiasPreaviso { get; set; }
        public decimal DiasIndemnizacion { get; set; }
        public decimal AntiguedadAnios { get; set; }
        public int DiasSalarioPendiente { get; set; }
        public decimal SalarioPendiente { get; set; }
        public decimal VacacionesPendientes { get; set; }
        public decimal Aguinaldo { get; set; }
        public decimal Indemnizacion { get; set; }
        public decimal SaldoPrestamos { get; set; }
        public decimal TotalIngresos { get; set; }
        public decimal TotalDeducciones { get; set; }
        public decimal NetoPagar { get; set; }
        public int EstadoProcesoId { get; set; }
        public List<LiquidacionConceptoViewModel> Ingresos { get; set; } = new();
        public List<LiquidacionConceptoViewModel> Deducciones { get; set; } = new();

        public string EstadoNombre =>
            EstadoProcesoId == 3 ? "APROBADO" :
            EstadoProcesoId == 5 ? "ANULADO" :
            "GENERADO";
    }

    public class LiquidacionConceptoViewModel
    {
        public string Nombre { get; set; } = string.Empty;
        public decimal Monto { get; set; }
        public string Tipo { get; set; } = string.Empty;
    }

    public class LiquidacionAjusteManualViewModel
    {
        public int ConceptoNominaId { get; set; }
        public string Tipo { get; set; } = string.Empty;
        public string Concepto { get; set; } = string.Empty;
        public decimal Monto { get; set; }
    }

    public class LiquidacionConceptoNominaSelectorViewModel
    {
        public int Id { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string Tipo { get; set; } = string.Empty;
        public string Texto => $"{Nombre} ({Codigo})";
    }

    public class LiquidacionEmpleadoSelectorViewModel
    {
        public int Id { get; set; }
        public string NombreCompleto { get; set; } = string.Empty;
        public string CodigoEmpleado { get; set; } = string.Empty;
        public string Cargo { get; set; } = string.Empty;
        public string Texto => $"{CodigoEmpleado} - {NombreCompleto} ({Cargo})";
    }

    public class LiquidacionTipoSalidaSelectorViewModel
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public string Texto => string.IsNullOrWhiteSpace(Descripcion) ? Nombre : $"{Nombre} - {Descripcion}";
    }

    public class LiquidacionPreviewViewModel
    {
        public int EmpleadoId { get; set; }
        public int TipoSalidaId { get; set; }
        public string TipoSalidaNombre { get; set; } = string.Empty;
        public DateTime? FechaIngreso { get; set; }
        public DateTime? FechaSalida { get; set; }
        public decimal SalarioPromedio { get; set; }
        public decimal SalarioDiario { get; set; }
        public int DiasAntiguedad { get; set; }
        public decimal AntiguedadAnios { get; set; }
        public decimal DiasVacacionesPendientes { get; set; }
        public decimal Vacaciones { get; set; }
        public decimal DiasAguinaldo { get; set; }
        public decimal Aguinaldo { get; set; }
        public decimal DiasIndemnizacion { get; set; }
        public decimal Indemnizacion { get; set; }
        public decimal Preaviso { get; set; }
        public int DiasSalarioPendiente { get; set; }
        public decimal SalarioProporcional { get; set; }
        public bool AplicaSalarioProporcional { get; set; }
        public decimal INSSVacaciones { get; set; }
        public decimal TotalINSS { get; set; }
        public decimal TotalIR { get; set; }
        public decimal SaldoPrestamos { get; set; }
        public decimal OtrasDeducciones { get; set; }
        public decimal TotalIngresos { get; set; }
        public decimal TotalDeducciones { get; set; }
        public decimal NetoPagar { get; set; }
        public string Observacion { get; set; } = string.Empty;
        public List<LiquidacionConceptoViewModel> Ingresos { get; set; } = new();
        public List<LiquidacionConceptoViewModel> Deducciones { get; set; } = new();
    }
}
