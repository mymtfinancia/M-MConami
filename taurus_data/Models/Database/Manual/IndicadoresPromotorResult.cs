using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace taurus_data.Models.Database
{
    public partial class IndicadoresPromotorResult
    {
        public string Analista { get; set; } = string.Empty;
        public string Sucursal { get; set; } = string.Empty;
        
        [Column(name: "CLIENTES_TOTALES")]
        public int ClientesTotales { get; set; }        
        
        [Column(name: "PRESTAMOS_TOTALES")]
        public int PrestamosTotales { get; set; }        
        
        [Column(name: "SALDO_CARTERA")]
        public decimal SaldoCartera { get; set; }        
        
        [Column(name: "MONTO_RECUPERADO_MES")]
        public decimal MontoRecuperadoMes { get; set; }


        [Column(name: "CLIENTES_EN_MORA")]
        public decimal ClientesEnMora { get; set; }
        
        [Column(name: "MORA_TOTAL")]
        public decimal MoraTotal { get; set; }                       
        
        [Column(name: "POR_ENMORA")]
        public decimal PorEnMora { get; set; }


        [Column(name: "NUM_CLIENTE_MORA_VIGENTE")]
        public int NumClienteMoraVigente { get; set; }
        
        [Column(name: "MORA_VIGENTE")]
        public decimal MoraVigente { get; set; }
        
        [Column(name: "POR_MORA_VIGENTE")]
        public decimal PorMoraVigente { get; set; }



        [Column(name: "NUM_CLIENTE_MORA_VENCIDA")]
        public decimal NumClienteMoraVencida { get; set; }
        
        [Column(name: "MORA_VENCIDA")]
        public decimal MoraVencida { get; set; }
        
        [Column(name: "POR_MORA_VENCIDA")]
        public decimal PorMoraVencida { get; set; }
        
        
        
        [Column(name: "CLIENTE_AL_DIA")]
        public int ClienteAlDia { get; set; }
        
        [Column(name: "CLIENTE_ADELANTADOS")]
        public int ClienteAdelantados { get; set; }
        
        [Column(name: "POR_CLIENTE_AL_DIA")]
        public decimal PorClienteAlDia { get; set; }

        [Column(name: "CREDITOPROMEDIO")]
        public decimal CreditoPromedio { get; set; }
    }
}
