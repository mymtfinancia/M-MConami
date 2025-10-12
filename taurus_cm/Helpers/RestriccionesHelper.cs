using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using taurus_data.Constants;
using taurus_data.Models.Database;

namespace taurus_cm.Helpers
{
    public static class RestriccionesHelper
    {
        public static IQueryable<T> AplicarRestricciones<T>(
        IQueryable<T> query,
        Usuarios usuarioLogeado,
        Func<IQueryable<T>, IQueryable<T>> accionSucursal,
        Func<IQueryable<T>, IQueryable<T>>? accionGerenteRegional = null,
        Func<IQueryable<T>, IQueryable<T>>? accionPromotor = null
        )
        {
            if (!(usuarioLogeado.IdPuesto == (int)EnumPuestos.GerenteGeneral || usuarioLogeado.IdPuesto == (int)EnumPuestos.SuperAdministrador))
            {
                if (usuarioLogeado.IdPuesto == (int)EnumPuestos.GerenteRegional)
                {
                    if (accionGerenteRegional != null)
                        return accionGerenteRegional(query);
                }
                if (usuarioLogeado.IdPuesto == (int)EnumPuestos.SupervisorDeCreditos 
                    || usuarioLogeado.IdPuesto == (int)EnumPuestos.Desembolsador 
                    || usuarioLogeado.IdPuesto == (int)EnumPuestos.GerenteOperativa
                    || usuarioLogeado.IdPuesto == (int)EnumPuestos.Cajero
                    )
                    return accionSucursal(query);

                if (accionPromotor != null)
                    return accionPromotor(query);
            }

            return query;
        }
        public static List<T> AplicarRestricciones_SP<T>(
            List<T> lista,
            Usuarios usuarioLogeado,
            Func<List<T>, List<T>> accionSucursal,
            Func<List<T>, List<T>>? accionGerenteRegional = null,
            Func<List<T>, List<T>>? accionPromotor = null
        )
        {
            //int puesto = obtenerPuesto(usuarioLogeado);

            // Aplicar restricciones según el puesto del usuario
            if (!(usuarioLogeado.IdPuesto == (int)EnumPuestos.GerenteGeneral || usuarioLogeado.IdPuesto == (int)EnumPuestos.SuperAdministrador))
            {
                if (usuarioLogeado.IdPuesto == (int)EnumPuestos.GerenteRegional)
                {
                    if (accionGerenteRegional != null)
                        return accionGerenteRegional(lista);
                }
                if (usuarioLogeado.IdPuesto == (int)EnumPuestos.SupervisorDeCreditos
                    || usuarioLogeado.IdPuesto == (int)EnumPuestos.Desembolsador
                    || usuarioLogeado.IdPuesto == (int)EnumPuestos.GerenteOperativa
                    || usuarioLogeado.IdPuesto == (int)EnumPuestos.Cajero
                    )
                {
                    lista = accionSucursal(lista); // Aplica el filtro de sucursal
                }
                else if (accionPromotor != null)
                {
                    lista = accionPromotor(lista); // Aplica el filtro de promotor
                }
            }

            return lista; // Devuelve la lista filtrada
        }
    }
}
