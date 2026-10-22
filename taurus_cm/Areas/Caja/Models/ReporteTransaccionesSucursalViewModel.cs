using taurus_data.Models.Database;

namespace taurus_cm.Areas.Caja.Models;

public class ReporteTransaccionesSucursalViewModel
{
    public List<ReporteTransaccionesSucursal_SPResult> Transacciones { get; set; } = new();
    public List<ReportePagosSucursal_SPResult> Pagos { get; set; } = new();
    public List<ReportePagosPersonalesSucursal_SPResult> PagosPersonales { get; set; } = new();
    public List<ReporteDesembolsosSucursal_SPResult> Desembolsos { get; set; } = new();
}
