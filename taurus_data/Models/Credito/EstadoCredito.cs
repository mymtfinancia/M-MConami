using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace taurus_data.Models.Credito
{
    public enum EstadoCredito
    {
        Pendiente = 1,
        Aprobado,
        Desembolsado,
        Activo,
        Rechazado,
        EnComite
    }
}
