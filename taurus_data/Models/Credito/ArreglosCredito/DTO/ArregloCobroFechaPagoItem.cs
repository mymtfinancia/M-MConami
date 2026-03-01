using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace taurus_data.Models.Credito.ArreglosCredito.DTO
{
    public sealed class ArregloCobroFechaPagoItem
    {
        public DateTime fecha { get; set; }

        public decimal monto { get; set; }
    }
}
