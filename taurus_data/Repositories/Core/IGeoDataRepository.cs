using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using taurus_data.Models.Database;

namespace taurus_data.Repositories.Core
{
    public interface IGeoDataRepository : IRepository<GeoData>
    {
        Task Create(GeoData data);
        Task<GeoData> FindByProcessId(int idReferencia);
    }
}
