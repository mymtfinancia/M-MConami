using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using taurus_data.Models.Database;

namespace taurus_data.Models.Cobranza
{
    public class ClientesEnMoraViewModel
    {
        public List<DatosParaCobranza> CarteraViewModel { get; set; } = new List<DatosParaCobranza>();
        public int TotalCount { get; set; }
    }
}
