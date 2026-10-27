namespace taurus_cm.Models.RecursosHumanos.ViewModel;

public class SolicitudVacacionEmpleadoViewModel
{
    public int Id { get; set; }
    public DateTime? FechaSolicitud { get; set; }
    public DateTime? FechaInicio { get; set; }
    public DateTime? FechaFin { get; set; }
    public decimal? DiasSolicitados { get; set; }
    public decimal SaldoDias { get; set; }
    public string? EstadoCodigo { get; set; }
    public string? EstadoNombre { get; set; }
    public string? ObservacionEmpleado { get; set; }
    public string? ObservacionRevision { get; set; }
    public DateTime? FechaResolucion { get; set; }
}
