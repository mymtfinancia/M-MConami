using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using taurus_data.Models.Database;

namespace taurus_data.Models.ViewModels
{
    public class ReglasComisionesVM
    {
        public List<ReglasMora> ReglasMora { get; set; } = new List<ReglasMora>();

        public List<ReglasClientes> ReglasClientesGestores { get; set; } = new List<ReglasClientes>();

        public List<ReglasClientesSucursal> ReglasClientesSucursal { get; set; } = new List<ReglasClientesSucursal>();

        public decimal RecuperacionGestor100Clientes { get; set; } = 1.0m; 
        public decimal RecuperacionGestor130Clientes { get; set; } = 1.3m;  
        public decimal RecuperacionSupervisor { get; set; } = 0.5m;  // 0.5%
        public decimal MetaSucursal400Clientes { get; set; } = 1000m;  // C$ 1,000 por cada 100 clientes al llegar a 400
        public decimal MetaSucursal700Clientes { get; set; } = 1500m;
    }
}
