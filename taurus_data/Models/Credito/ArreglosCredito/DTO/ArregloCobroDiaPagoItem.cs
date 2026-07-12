using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace taurus_data.Models.Credito.ArreglosCredito.DTO
{
    public sealed class ArregloCobroDiaPagoItem
    {
        /// <summary>1..6 (L..S)</summary>
        public byte diaSemana { get; set; }

        public decimal monto { get; set; }
    }
}
