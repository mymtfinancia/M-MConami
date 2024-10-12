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
    public class CatalogRepository : Repository<Sucursal>, ICatalogRepository
    {
        private readonly ILogger _logger;
        public CatalogRepository(credit_managerContext _dbContext, IHttpContextAccessor accessor, ILogger logger) : base(_dbContext, accessor)
        {
            _logger = logger;
        }

    }
}
