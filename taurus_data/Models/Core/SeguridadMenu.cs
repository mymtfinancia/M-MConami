using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace taurus_data.Models.Core
{
    public class SeguridadMenu
    {
        public int IdUsuario { get; set; }
        public int IdProcesoSistema { get; set; }
        public bool DescargaReportes { get; set; }
        public bool PuedeEditar { get; set; }
        public bool PuedeEliminar { get; set; }
    }
}
