using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml;

namespace taurus_data.Models.Database
{
    public  partial class ProyeccionRecuperaciones
    {

        public int Id { get; set; }
        public int  IdCredito{ get; set; }
        public int IdCliente { get; set; }
        public String CodigoCredito { get; set; }
        public String Nombres { get; set; }
        public String Apellidos { get; set; }
        public String  Cedula { get; set; }
        public decimal? MontoTotalDelCredito { get; set; }
        public decimal? MontoDesembolsado { get; set; }
        public decimal? InteresDelCredito { get; set; }
        public decimal? Plazo { get; set; }
        public decimal? Taza { get; set; }
        public decimal? Seguro { get; set; }
        public string FormaDePago { get; set; }
        public string DiaPago { get; set; }
        public int NumeroDeCuotas { get; set; }
        public decimal? MontoDeCuota { get; set; }
        public decimal? Saldo { get; set; }
        public decimal? SaldoCpaital { get; set; }
        public decimal? SaldoInteresCorriente { get; set; }
        public decimal? SaldoOtrosGastos { get; set; }
        public decimal? SaldoFavor { get; set; }
        public DateTime FechaDesembolso { get; set; }
        public DateTime FechaDeCancelacion{ get; set; }

        public DateTime FechaDelUltimoPago { get; set; }
        public DateTime FechaPrimeraCuota { get; set; }

        public decimal? TasaInteresMora { get; set; }

        public int CuotasEnMora { get; set; }

     
        public decimal? MontoEnMora { get; set; }

        public decimal? MontoIntMora { get; set; }

        public int DiasMora { get; set; }

        public int? IdPromotor { get; set; }

        public string Promotor { get; set; }

        public int? IdEstado { get; set; }

        public int? Estado { get; set; }

        public int? IdSituacion { get; set; }

        public string Situacion { get; set; }

        public decimal PorcentajePagado { get; set; }

        public Guid DesembolsoPor { get; set; }

        public DateTime CanceladoEn { get; set; }

        public DateTime CreadoEn { get; set; }

        public Guid CreadoPorId { get; set; }

        public DateTime ModificadoEn { get; set; }

        public Guid ModificadoPorId { get; set; }

        public decimal MontoInteres { get; set; }

        public DateTime FechaDePago { get; set; }

      


    }

}
