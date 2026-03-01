using System;
using System.Collections.Generic;

namespace taurus_data.Models.Credito.ArreglosCredito.DTO
{
    public sealed class ArregloCobroSaveRequest
    {
        public int? IdArreglo { get; set; }
        public int IdCliente { get; set; }
        public int IdCredito { get; set; }
        public string CodigoCredito { get; set; } = null!;
        public string? Telefono { get; set; }

        public decimal? MontoAtraso { get; set; }
        public int? CuotasPendientes { get; set; }
        public int? DiasEnAtraso { get; set; } // Ojo: DiasEnAtraso (no diasAtraso)
        public decimal? SaldoActual { get; set; }

        public DateTime? FechaUltimoPago { get; set; }

        public DateTime? FechaArreglo { get; set; }
        public string? MotivoAtraso { get; set; }
        public byte? IdModalidad { get; set; }

        /// <summary>
        /// Modalidad 1 (Día): cada día seleccionado debe llevar su monto.
        /// </summary>
        public List<ArregloCobroDiaPagoItem>? DiasPago { get; set; }

        /// <summary>
        /// Modalidad 2 (Fecha(s)): cada fecha debe llevar su monto.
        /// La suma de montos debe ser igual a MontoAtraso.
        /// </summary>
        public List<ArregloCobroFechaPagoItem>? PagosFecha { get; set; }
    }

}