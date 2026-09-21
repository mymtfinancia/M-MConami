namespace taurus_cm.Models.RecursosHumanos.ViewModel
{
    public class MainEmpleadoListadoViewModel
    {
        public int Id { get; set; }
        public string CodigoEmpleado { get; set; } = string.Empty;
        public string NombreEmpleado { get; set; } = string.Empty;
        public string Cedula { get; set; } = string.Empty;
        public string Correo { get; set; } = string.Empty;
        public string TiempoLaborado { get; set; } = string.Empty;
        public string Sucursal { get; set; } = "N/A";
        public string Cargo { get; set; } = "N/A";
        public DateTime FechaIngreso { get; set; }
        public int EstadoId { get; set; }
        public string EstadoNombre { get; set; } = string.Empty;
        public bool TieneSubsidioActivo { get; set; }
        public string SubsidioTipo { get; set; } = string.Empty;
        public DateTime? SubsidioFechaInicio { get; set; }
        public DateTime? SubsidioFechaFin { get; set; }
    }

    public class ContratoEmpleadoViewModel
    {
        public int EmpleadoId { get; set; }
        public string EmpresaNombre { get; set; } = string.Empty;
        public string EmpresaLogoDataUri { get; set; } = string.Empty;
        public string EmpresaTelefono { get; set; } = string.Empty;
        public string NombreEmpleado { get; set; } = string.Empty;
        public string CedulaEmpleado { get; set; } = string.Empty;
        public string EstadoCivilEmpleado { get; set; } = string.Empty;
        public string ProfesionEmpleado { get; set; } = string.Empty;
        public string CargoEmpleado { get; set; } = string.Empty;
        public decimal SalarioBase { get; set; }
        public string SalarioLetras { get; set; } = string.Empty;
        public DateTime FechaContrato { get; set; }
    }

    public class SubsidioEmpleadoFormViewModel
    {
        public int Id { get; set; }
        public int EmpleadoId { get; set; }
        public int TipoSubsidioId { get; set; }
        public DateTime FechaInicio { get; set; }
        public DateTime FechaFin { get; set; }
        public string? Observacion { get; set; }
    }

    public class SubsidioEmpleadoListadoItem
    {
        public int EmpleadoId { get; set; }
        public string Tipo { get; set; } = string.Empty;
        public DateTime FechaInicio { get; set; }
        public DateTime FechaFin { get; set; }
    }
}
