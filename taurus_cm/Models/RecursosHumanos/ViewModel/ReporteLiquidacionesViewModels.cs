using taurus_data.Models.Database;

namespace taurus_cm.Models.RecursosHumanos.ViewModel;

public class ReporteLiquidacionesViewModel
{
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    public int? SucursalId { get; set; }
    public List<Sucursal> Sucursales { get; set; } = new();
    public List<sp_ConsolidadoLiquidacionesResult> Consolidado { get; set; } = new();
}
