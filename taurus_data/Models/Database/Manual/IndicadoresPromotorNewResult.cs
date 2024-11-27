using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace taurus_data.Models.Database
{
    public partial class IndicadoresPromotorNewResult
    {
        public string Analista { get; set; }
        public string Sucursal { get; set; }
        public int ClientesTotales { get; set; }
        public int PrestamosTotales { get; set; }
        public decimal SaldoCartera { get; set; }
        public int PrestamosAlDia { get; set; }
        public int PrestamosAdelantados { get; set; }
        public decimal PorPrestamosAlDia { get; set; }
        public decimal CreditoPromedio { get; set; }
        public decimal PrestamosEnMora { get; set; }
        public decimal MoraTotal { get; set; }
        public decimal PorMora { get; set; }
        public int NumPrestamosMoraVigente { get; set; }
        public decimal MoraVigente { get; set; }
        public decimal PorMoraVigente { get; set; }
        public decimal NumPrestamosMoraVencida { get; set; }
        public decimal MoraVencida { get; set; }
        public decimal PorMoraVencida { get; set; }
    }
}
