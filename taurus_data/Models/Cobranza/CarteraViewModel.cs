using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace taurus_data.Models.Cobranza
{
    public class CarteraViewModel
    {
        public int Id { get; set; }
        public int IdCredito { get; set; }
        public int IdCliente { get; set; }
        public string CodigoCredito { get; set; }
        public string Nombre { get; set; }
        public decimal? MontoEnMora { get; set; }
        public string Estado { get; set; }
        public int IdEstado { get; set; }
        public decimal Saldo { get; set; }
        public int DiasMora { get; set; }
        public DateTime? FechaDelUltimoPago { get; set; }
        public string Promotor { get; set; }
        public string Celular { get; set; }
    }
}
