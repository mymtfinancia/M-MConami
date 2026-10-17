namespace taurus_data.Models.Reporte.UI.DTO;

public sealed class ComiteInactivosGuardarDto
{
    public int ClienteId { get; set; }
    public int CreditoId { get; set; }
    public string Descripcion { get; set; } = string.Empty;
}

public sealed class ComiteInactivosEditarDto
{
    public int Id { get; set; }
    public string Descripcion { get; set; } = string.Empty;
}
