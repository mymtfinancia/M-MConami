using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using taurus_data.Models.Database;

namespace taurus_data.Repositories.Core
{
    public class ProcesosSistemaRepository : Repository<ProcesoSistema>, IProcesosSistemaRepository
    {
        private readonly ILogger _logger;
        public ProcesosSistemaRepository(credit_managerContext _dbContext, IHttpContextAccessor accessor, ILogger logger) : base(_dbContext, accessor)
        {
            _logger = logger;
        }

        public async Task<List<AsignacPermisoUsuarioV>> ObtenerPermisosDeUsuario(int colaboradorId)
        {
            try
            {
                return await _dbContext.AsignacPermisoUsuarioV.Where(x => x.IdUsuario == colaboradorId).ToListAsync();
            }catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener los permisos del usuario {colaboradorId}", colaboradorId);
                throw;
            }
        }

        public async Task ActualizarPermisoDeUsuario(PermisosUsuario entry)
        {
            try
            {
                //Obteniendo permiso.
                var item = await _dbContext.PermisosUsuario
                    .Where(x => x.IdUsuario == entry.IdUsuario && x.IdProcesoSistema == entry.IdProcesoSistema).FirstOrDefaultAsync();

                //Si no existe el permiso, crearlo.
                if (item is null)
                {
                    await _dbContext.PermisosUsuario.AddAsync(new PermisosUsuario()
                    {
                        IdProcesoSistema = entry.IdProcesoSistema,
                        IdUsuario = entry.IdUsuario
                    });
                }
                
                await _dbContext.SaveChangesAsync();

            }
            
            catch(Exception ex)
            {
                _logger.LogError(ex, "Error al agregar o actualizar el permiso del usuario: {@entry}", entry);
                throw;
            }
        }
    }
}
