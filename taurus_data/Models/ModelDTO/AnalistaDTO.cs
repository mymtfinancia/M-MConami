using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace taurus_data.Models.ModelDTO
{
    public class AnalistaDTO
    {
        public int? IdAnalista { get; set; }
        public string Analista { get; set; }
        public string Sucursal { get; set; }
        public int? IdSupervisor { get; set; }
        public string? NombreSupervisor { get; set; }
    }
}
