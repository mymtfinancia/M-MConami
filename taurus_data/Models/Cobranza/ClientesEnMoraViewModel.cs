using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace taurus_data.Models.Cobranza
{
    public class ClientesEnMoraViewModel
    {
        public List<CarteraViewModel>? CarteraViewModel { get; set; }
        public int TotalCount { get; set; }
    }
}
