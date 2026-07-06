using taurus_data.Models.Database;

namespace taurus_data.Models.Cliente
{
    public class ConsultaClienteViewModel
    {
        public string Cedula { get; set; } = string.Empty;

        public bool BusquedaRealizada { get; set; }

        public InformacionClienteV? Cliente { get; set; }

        public List<SolicitudCreditoV> Solicitudes { get; set; } = new();

        public List<SolicitudCreditoV> SolicitudesDevueltas { get; set; } = new();

        public List<EstadoCuentaCartera> Creditos { get; set; } = new();

        public List<HistorialCreditos> HistorialCreditos { get; set; } = new();

        public List<HistorialPagos> HistorialPagos { get; set; } = new();

        public bool TieneResultados =>
            Cliente is not null ||
            Solicitudes.Count > 0 ||
            Creditos.Count > 0 ||
            HistorialCreditos.Count > 0 ||
            HistorialPagos.Count > 0;
    }
}
