using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using taurus_data.Models.Database;
using static taurus_data.Repositories.Core.CatalogRepository;

namespace taurus_data.Repositories.Core
{
    public interface ICatalogRepository : IRepository<Sucursal>
    {
    }
}
