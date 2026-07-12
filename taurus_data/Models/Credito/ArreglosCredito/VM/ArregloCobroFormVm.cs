using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using taurus_data.Models.Credito.ArreglosCredito.DTO;

namespace taurus_data.Models.Credito.ArreglosCredito.VM
{
    public sealed class ArregloCobroFormVm
    {
        public int IdArreglo { get; set; }

        [Required]
        public int IdCliente { get; set; }

        // Datos cliente (solo para mostrar, no se reescriben desde cliente en el POST)
        public string? ClienteNombre { get; set; }
        public string? ClienteCedula { get; set; }
        public string? Sucursal { get; set; }
        public decimal? SaldoCliente { get; set; }
        public string? FechaVencimientoTexto { get; set; }
        public string? Telefono { get; set; }

        // Datos de crédito (autocompletados, solo lectura en UI pero se envían en POST)
        public int? IdCredito { get; set; }
        public string? CodigoCredito { get; set; }
        public decimal? SaldoActual { get; set; }

        [Display(Name = "Fecha último pago")]
        public DateTime? FechaUltimoPago { get; set; }

        [Display(Name = "Monto en mora")]
        public decimal? MontoAtraso { get; set; }

        [Display(Name = "# Ctas pendientes")]
        public int? CuotasPendientes { get; set; }

        [Display(Name = "Días en atraso")]
        public int? DiasEnAtraso { get; set; }

        // Campos del arreglo (editable)
        [Display(Name = "Fecha del arreglo")]
        [DataType(DataType.Date)]
        public DateTime FechaArreglo { get; set; } = DateTime.Today;

        /// <summary>1 = Día, 2 = Fecha</summary>
        [Display(Name = "Modalidad")]
        public byte IdModalidad { get; set; } = 1;

        [Display(Name = "Motivo del atraso")]
        public string? MotivoAtraso { get; set; }

        // Modalidad Día => 1..6 (L..S)
        public List<ArregloCobroDiaPagoItem>? DiasPago { get; set; }

        /// <summary>
        /// Modalidad 2 (Fecha(s)): cada fecha debe llevar su monto.
        /// La suma de montos debe ser igual a MontoAtraso.
        /// </summary>
        public List<ArregloCobroFechaPagoItem>? PagosFecha { get; set; }
    }

}
