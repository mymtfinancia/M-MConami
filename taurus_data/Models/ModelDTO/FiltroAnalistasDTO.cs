using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace taurus_data.Models.ModelDTO
{
    public class FiltroAnalistasDTO
    {
        public string Sucursal { get; set; }
        public List<int> Analistas { get; set; }
        public DateTime FechaIndicador { get; set; }
    }
}
