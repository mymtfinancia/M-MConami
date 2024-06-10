using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace taurus_data.Models.Reporte
{
    public class ModeloRecupUsuario
    {
        public int IdUsuario { get; set; }
        public Guid UserId { get; set; }
        public string Usuario { get; set; } = string.Empty;
        public int TotalCobros { get; set; }
        public decimal TotalRecibido { get; set; }
        public decimal TotalPrincipal { get; set; }
        public decimal TotalInteres { get; set; }
        public decimal TotalOtrosGastos { get; set; }
    }
}