using System.ComponentModel.DataAnnotations;
using taurus_data.Models.Database;

namespace taurus_cm.Models.Cliente
{
    public class ProspeccionFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Ingrese el nombre del prospecto.")]
        [StringLength(100)]
        public string Nombre { get; set; } = string.Empty;

        [StringLength(50)]
        public string Cedula { get; set; } = string.Empty;

        [StringLength(50)]
        public string Telefono { get; set; } = string.Empty;

        [StringLength(250)]
        public string Direccion { get; set; } = string.Empty;

        public int? SucursalId { get; set; }

        public string SucursalNombre { get; set; } = string.Empty;

        public DateTime Fecha { get; set; } = DateTime.Now.Date;

        [Required(ErrorMessage = "Seleccione el tipo de negocio.")]
        public int? TipoNegocioId { get; set; }

        [Required(ErrorMessage = "Seleccione el tipo de cliente.")]
        public string TipoCliente { get; set; } = "NUEVOS";

        [StringLength(250)]
        public string ResultadoVisita { get; set; } = string.Empty;

        public DateTime? FechaProximaVisita { get; set; }

        public List<TipoNegocio> TiposNegocio { get; set; } = new List<TipoNegocio>();

        public List<ProspeccionListItemViewModel> UltimasProspecciones { get; set; } = new List<ProspeccionListItemViewModel>();
    }

    public class ProspeccionListItemViewModel
    {
        public int Id { get; set; }

        public string Nombre { get; set; } = string.Empty;

        public string Telefono { get; set; } = string.Empty;

        public string TipoCliente { get; set; } = string.Empty;

        public string TipoNegocio { get; set; } = string.Empty;

        public DateTime? CreadoEn { get; set; }
    }
}
