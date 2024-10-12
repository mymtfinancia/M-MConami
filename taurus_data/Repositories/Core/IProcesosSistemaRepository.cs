using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using taurus_data.Models.Database;

namespace taurus_data.Repositories.Core
{
    public interface IProcesosSistemaRepository : IRepository<ProcesoSistema>
    {
        public Task<List<AsignacPermisoUsuarioV>> ObtenerPermisosDeUsuario(int userId);

        public Task ActualizarPermisoDeUsuario(PermisosUsuario entry);
    }
}