namespace taurus_cm.Models.RecursosHumanos.ViewModel
{
    public class MainEmpleadoListadoViewModel
    {
        public int Id { get; set; }
        public string CodigoEmpleado { get; set; } = string.Empty;
        public string NombreEmpleado { get; set; } = string.Empty;
        public string Cedula { get; set; } = string.Empty;
        public string Correo { get; set; } = string.Empty;
        public string Sucursal { get; set; } = "N/A";
        public string Cargo { get; set; } = "N/A";
        public DateTime FechaIngreso { get; set; }
        public int EstadoId { get; set; }
        public string EstadoNombre { get; set; } = string.Empty;
    }
}
