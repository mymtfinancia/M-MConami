using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace taurus_data.Models.Credito.ArreglosCredito.VM
{
    public sealed class ArregloCobroDetalleVm
    {
        public ArregloCobroFormVm Actual { get; set; } = new();

        public List<ArregloCobroHistItemVm> Historial { get; set; } = new();
    }

    public sealed class ArregloCobroHistItemVm
    {
        public int IdArreglo { get; set; }
        public bool Activo { get; set; }

        public DateTime FechaArreglo { get; set; }
        public decimal MontoArreglo { get; set; }
        public int IdModalidad { get; set; }

        public List<byte> DiasSemana { get; set; } = new();
        public List<DateTime> FechasPago { get; set; } = new();

        public DateTime? InactivadoEn { get; set; }
        public int? InactivadoPor { get; set; }
    }
}
