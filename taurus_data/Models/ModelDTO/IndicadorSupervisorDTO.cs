using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace taurus_data.Models.ModelDTO
{
    public class IndicadorSupervisorDTO
    {
        // Supervisor
        public int? IdSupervisor { get; set; }
        public string NombreSupervisor { get; set; }

        // Información del gestor (analista)
        public int IdAnalista { get; set; }
        public string Analista { get; set; }
        public string Sucursal { get; set; }

        // Indicadores
        public int? ClientesTotales { get; set; }
        public int? PrestamosTotales { get; set; }
        public decimal? SaldoCartera { get; set; }
        public decimal? MontoRecuperadoMes { get; set; }
        public int? ClientesEnMora { get; set; }
        public decimal? MoraTotal { get; set; }
        public decimal? PorEnmora { get; set; }
        public int? NumClienteMoraVigente { get; set; }
        public decimal? MoraVigente { get; set; }
        public decimal? PorMoraVigente { get; set; }
        public int? NumClienteMoraVencida { get; set; }
        public decimal? MoraVencida { get; set; }
        public decimal? PorMoraVencida { get; set; }
        public int? ClienteAlDia { get; set; }
        public int? ClienteAdelantados { get; set; }
        public decimal? PorClienteAlDia { get; set; }
        public decimal? CreditoPromedio { get; set; }

        public DateTime? FechaCreacion { get; set; }
        public DateTime? FechaHoraCreacion { get; set; }
    }

}
