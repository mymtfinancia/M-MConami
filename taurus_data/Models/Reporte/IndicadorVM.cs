using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using taurus_data.Models.Database;

namespace taurus_data.Models.Reporte
{
    public class IndicadorVM
    {
        public List<IndicadoresPorSucursalResult> IndicadoresPorSucursalResults { get; set; }
        public List<IndicadoresPromotorResult> IndicadoresPromotorResults { get; set; }
    }
}
