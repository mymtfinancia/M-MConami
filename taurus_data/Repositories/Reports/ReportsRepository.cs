using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using taurus_data.Models.Database;

namespace taurus_data.Repositories.Reports
{
    public interface IReportsRepository : IRepository<ReportsRepository>
    {
        public Task<List<Desembolsos>> GetDesembolsosAsync(DateTime start, DateTime end, int? promotorId);
    }

    public class ReportsRepository : Repository<ReportsRepository>, IReportsRepository
    {
        public ReportsRepository(credit_managerContext _dbContext, IHttpContextAccessor accessor) : base(_dbContext, accessor)
        {
        }

        public async Task<List<Desembolsos>> GetDesembolsosAsync(DateTime start, DateTime end, int? promotorId)
        {
            var query = _dbContext.Desembolsos.Where(d => d.FechaDesembolso.Date >= start.Date && d.FechaDesembolso.Date <= end.Date);
            if (promotorId.HasValue)
                query = query.Where(d => d.IdPromotor == promotorId);

            return await query.OrderBy(d => d.FechaDesembolso).ToListAsync();
        }
    }
}
