using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using taurus_data.Models.Database;

namespace taurus_data.Models.ViewModels
{
    public class ComparativaSupervisorViewModel
    {
        public List<IndicadoresPorSupervisorResult> DatosFecha1 { get; set; }
        public List<IndicadoresPorSupervisorResult> DatosFecha2 { get; set; }
    }
}
