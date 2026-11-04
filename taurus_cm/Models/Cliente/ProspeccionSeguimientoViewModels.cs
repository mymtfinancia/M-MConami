namespace taurus_cm.Models.Cliente
{
    public class ProspeccionSeguimientoRowViewModel
    {
        public int Id { get; set; }

        public string Nombre { get; set; } = string.Empty;

        public string Cedula { get; set; } = string.Empty;

        public string Telefono { get; set; } = string.Empty;

        public string Sucursal { get; set; } = string.Empty;

        public string Gestor { get; set; } = string.Empty;

        public string TipoNegocio { get; set; } = string.Empty;

        public string TipoCliente { get; set; } = string.Empty;
        public string Direccion { get; set; } = string.Empty;

        public string ResultadoVisita { get; set; } = string.Empty;

        public DateTime? FechaProximaVisita { get; set; }

        public string EstadoProximaVisita { get; set; } = string.Empty;

        public DateTime? CreadoEn { get; set; }
    }

    public class ProspeccionComentarioRequest
    {
        public int Id { get; set; }

        public string Comentario { get; set; } = string.Empty;

        public DateTime? FechaProximaVisita { get; set; }
    }

    public class ProspeccionSeguimientoConteosViewModel
    {
        public int SinRevision { get; set; }

        public int ConComentarios { get; set; }

        public int Todos { get; set; }
    }

}
