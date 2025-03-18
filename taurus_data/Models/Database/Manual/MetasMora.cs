using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace taurus_data.Models.Database.Manual
{
    public class MetasMora
    {
        public int Id { get; set; }
        public string Nombre { get; set; }
        public decimal MoraCorriente { get; set; }
        public int CantidadCreditosCorriente { get; set; }
        public decimal  MoraVencida { get; set; }
        public int  CantidadCreditosVencida { get; set; }
        public int CobrosHechosMora { get; set; }
        public decimal TotalRecuperarMora { get; set; }
        public decimal TotalRecuperadoMora { get; set; }
        public int CobrosHechosMoraVencida { get; set; }
        public decimal TotalRecuperarMoraVencida { get; set; }
        public decimal TotalRecuperadoMoraVencida { get; set; }

        public decimal PorCentajeMetaMora { get; set; }
        public decimal PorCentajeMetaMoraVencida { get; set; }
        public int PorMetaMora { get; set; }
        public int PorMetaMoraVencida { get; set; }
    }
}
