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
    public class GeoDataRepository : Repository<GeoData>, IGeoDataRepository
    {
        private readonly ILogger _logger;
        public GeoDataRepository(credit_managerContext _dbContext, IHttpContextAccessor _accessor, ILogger logger)
            : base(_dbContext, _accessor)
        {
            _logger = logger;
        }

        public async Task Create(GeoData data)
        {
            try
            {
                data.CreadoEn = DateTime.Now;
                data.IdCreadoPor = _userId;

                await _dbContext.GeoData.AddAsync(data);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al crear un registro de geolocalizacion");
                throw;
            }
        }

        public async Task<GeoData> FindByProcessId(int idReferencia)
        {
            try
            {
                return await _dbContext.GeoData.Where(a => a.IdReferencia == idReferencia).OrderByDescending(a => a.CreadoEn).FirstOrDefaultAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener la informacion de un GeoData");
                throw;
            }            
        }
    }
}
