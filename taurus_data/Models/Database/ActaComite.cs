using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace taurus_data.Models.Database
{
    public partial class ActaComite
    {
        
        public long No { get; set; }                        

        public int Ciclos { get; set; }
        [MaxLength(200)]
        public string Nombre { get; set; }
        [MaxLength(100)]
        public string Promotor { get; set; }
        [Column("F_Aprobación")]
        public DateTime F_Aprobacion { get; set; }
        [Column(TypeName = "decimal(18, 2)")]
        public decimal Monto { get; set; }
        [Column(TypeName = "decimal(18, 2)")]
        public decimal NC { get; set; }

        [Column(TypeName = "decimal(18, 2)")]
        public decimal Entregar { get; set; }

        [Column(TypeName = "decimal(18, 2)")]
        public decimal Plazo { get; set; }

        [Column(TypeName = "decimal(18, 2)")]
        public decimal Cuota { get; set; }
        [Column(TypeName = "decimal(18, 2)")]
        public decimal Saldo_Total { get; set; }

        [MaxLength(50)]
        public string Tipo_Desem { get; set; }
        [MaxLength(200)]
        public string Sucursal { get; set; }
    }
}
    