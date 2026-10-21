using System;

namespace taurus_data.Models.Database;

public partial class NotificacionAniversarioLaboral
{
    public int Id { get; set; }
    public int ColaboradorId { get; set; }
    public Guid UsuarioId { get; set; }
    public int AnioAniversario { get; set; }
    public DateTime VistoEn { get; set; }
}
