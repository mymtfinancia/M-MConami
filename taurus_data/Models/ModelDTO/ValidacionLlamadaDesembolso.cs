using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace taurus_data.Models.ModelDTO
{
    public sealed class ValidacionLlamadaDesembolso
    {
        // Desembolso
        public int IdDesembolso { get; init; }
        public string CodigoCredito { get; init; } = string.Empty;
        public DateTime FechaDesembolso { get; init; }
        public string Cliente { get; init; } = string.Empty;
        public string Sucursal { get; init; } = string.Empty;
        public int? IdSucursal { get; init; }
        public string Oficial { get; init; } = string.Empty;
        public int? IdOficial { get; init; }
        public decimal? Capital { get; init; }
        public string Telefono { get; init; } = string.Empty;

        // Validación (puede ser null)
        public int? IdValidacion { get; init; }
        public bool? Contesto { get; init; }
        public DateTime? FechaHoraInicio { get; init; }
        public DateTime? FechaHoraFin { get; init; }
        public int? DuracionSegundos { get; init; }
        public string? Comentario { get; init; }
        public string? NumeroMarcado { get; init; }

        // Estado para pintar
        public string EstadoValidacion { get; init; } = "Sin validación"; // "Contestó" / "No contestó" / "Sin validación"
    }
}
