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
        public Task<List<DesembolsoV>> GetDesembolsosAsync(DateTime start, DateTime end, int? promotorId, string sucursal,int IdDesembolsador); 
        public Task<List<ActaComite>> GetActaComiteAsync(DateTime start, DateTime end, string sucursal, int IdDesembolsador);
    }

    public class ReportsRepository : Repository<ReportsRepository>, IReportsRepository
    {
        public ReportsRepository(credit_managerContext _dbContext, IHttpContextAccessor accessor) : base(_dbContext, accessor)
        {
        }

        public async Task<List<DesembolsoV>> GetDesembolsosAsync(DateTime start, DateTime end, int? promotorId, string sucursal,int IdDesembolsador)
        {
            var query = _dbContext.DesembolsoV.Where(d => d.FechaDesembolso.Value.Date >= start.Date && d.FechaDesembolso.Value.Date <= end.Date);
            if (promotorId.HasValue)
                query = query.Where(d => d.IdOficial == promotorId);

            if (sucursal != "0")
                query = query.Where(d => d.Sucursal == sucursal);

            if(IdDesembolsador != 0)
                query = query.Where(d => d.IdDesembolsador == IdDesembolsador);

            return await query.OrderBy(d => d.FechaDesembolso).ToListAsync();
        }
        public async Task<List<ActaComite>> GetActaComiteAsync(DateTime start, DateTime end, string sucursal,int IdDesembolsador)
        {
            var query = _dbContext.ActaComite
                .Where(a => a.FechaAprobacion >= start.Date && a.FechaAprobacion <= end.Date);

            if (sucursal != "0")
                query = query.Where(a => a.Sucursal == sucursal);

            if (IdDesembolsador != 0)
                query = query.Where(d => d.IdDesembolsador == IdDesembolsador);

            return await query.OrderBy(a => a.FechaAprobacion).ToListAsync();

        }
    }
}
