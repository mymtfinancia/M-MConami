using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace taurus_data.Models.Credito.ArreglosCredito.DTO
{
    public sealed class ArregloCobroSaveRequest
    {
        public int? IdArreglo { get; set; }
        public int IdCliente { get; set; }
        public int IdCredito { get; set; }
        public string CodigoCredito { get; set; }
        public string? Telefono { get; set; }

        public decimal? MontoAtraso { get; set; }
        public int? CuotasPendientes { get; set; }
        public int? DiasEnAtraso { get; set; } // Ojo: DiasEnAtraso (no diasAtraso)
        public decimal? SaldoActual { get; set; }

        public DateTime? FechaUltimoPago { get; set; }

        public DateTime? FechaArreglo { get; set; }
        public decimal? MontoArreglo { get; set; }
        public string? MotivoAtraso { get; set; }
        public byte? IdModalidad { get; set; }

        public List<byte>? DiasSemana { get; set; }          // modalidad 1
        public List<DateTime>? FechasPago { get; set; }      // modalidad 2
    }

}
