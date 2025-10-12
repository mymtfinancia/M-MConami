using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace taurus_data.Models.ModelDTO
{
    public class SucursalAsignadaDto
    {
        public int Id { get; set; }       
        public int IdSucursal { get; set; } 
        public string Nombre { get; set; }  
        public bool Activo { get; set; }    
    }

}
