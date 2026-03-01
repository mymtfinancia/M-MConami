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
        public int IdModalidad { get; set; }

        // Nuevo: detalle con monto
        public List<ArregloCobroDiaPagoItemVm> DiasPago { get; set; } = new();
        public List<ArregloCobroFechaPagoItemVm> PagosFecha { get; set; } = new();

        public DateTime? InactivadoEn { get; set; }
        public int? InactivadoPor { get; set; }
    }

    public sealed class ArregloCobroDiaPagoItemVm
    {
        public byte DiaSemana { get; set; }
        public decimal Monto { get; set; }
    }

    public sealed class ArregloCobroFechaPagoItemVm
    {
        public DateTime FechaPago { get; set; }
        public decimal Monto { get; set; }
    }
}
