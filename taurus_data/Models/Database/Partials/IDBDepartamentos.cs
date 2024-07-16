using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace taurus_data.Models.Database.Partials
{
    public  interface IDBDepartamentos
    {
        public int Id { get; set; }
        public string Nombre { get; set; }
        public string IdEstado { get; set; }
        public string CodSinRiesgo { get; set; }
    }
}
