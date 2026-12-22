#nullable enable
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace taurus_data.Models.Database;

public partial class DatosGeneralesCliente
{
    [MaxLength(100)]
    [Column(TypeName = "varchar(100)")]
    public string? SegundoNombre { get; set; }

    [MaxLength(100)]
    [Column(TypeName = "varchar(100)")]
    public string? SegundoApellido { get; set; }

    public int? Edad { get; set; }
}
