using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using taurus_data.Constants;

namespace taurus_cm.Helpers
{
    public static class RestriccionesHelper
    {
        public static IQueryable<T> AplicarRestricciones<T, U>(
        IQueryable<T> query,
        U usuarioLogeado,
        Func<U, int> ObtenerPuesto,
        Func<IQueryable<T>, IQueryable<T>> accionSucursal,
        Func<IQueryable<T>, IQueryable<T>>? accionPromotor = null
        )
        {
            int Puesto = ObtenerPuesto(usuarioLogeado);

            if (!(Puesto == (int)EnumPuestos.GerenteGeneral || Puesto == (int)EnumPuestos.SuperAdministrador))
            {
                if (Puesto == (int)EnumPuestos.SupervisorDeCreditos)
                    return accionSucursal(query);

                if (accionPromotor != null)
                    return accionPromotor(query);
            }

            return query;
        }
        public static List<T> AplicarRestricciones_SP<T, U>(
            List<T> lista,
            U usuarioLogeado,
            Func<U, int> obtenerPuesto,
            Func<List<T>, List<T>> accionSucursal,
            Func<List<T>, List<T>>? accionPromotor = null
        )
        {
            int puesto = obtenerPuesto(usuarioLogeado);

            // Aplicar restricciones según el puesto del usuario
            if (!(puesto == (int)EnumPuestos.GerenteGeneral || puesto == (int)EnumPuestos.SuperAdministrador))
            {
                if (puesto == (int)EnumPuestos.SupervisorDeCreditos)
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
