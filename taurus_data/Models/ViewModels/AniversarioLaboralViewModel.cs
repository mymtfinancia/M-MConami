namespace taurus_data.Models.ViewModels;

public class AniversarioLaboralViewModel
{
    public int ColaboradorId { get; set; }
    public string NombreCompleto { get; set; }
    public int AniosCumplidos { get; set; }
}

public class MarcarAniversariosLaboralesRequest
{
    public List<int> ColaboradorIds { get; set; } = new();
}
