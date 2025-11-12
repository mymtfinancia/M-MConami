using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using taurus_data.Models.Database;
using taurus_data.Models.ModelDTO;

namespace taurus_data.Interfaces
{
    public interface IApplicationUser
    {
        ClaimsPrincipal GetUser();
        Guid SystemUserId { get; }
        Usuarios UsuarioLogeado { get; }
        Task<List<SucursalAsignadaDto>> ObtenerSucursalesAsignadasAsync(bool forceRefresh = false);
        void InvalidarCacheSucursales(Guid userId);
    }
}
