using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using taurus_data.Interfaces;
using taurus_data.Models.Database;

namespace taurus_data.Repositories
{
    public class Repository<TEntity> : IRepository<TEntity> where TEntity : class
    {
        protected readonly credit_managerContext _dbContext;
        protected readonly IHttpContextAccessor _accessor;
        protected Guid _userId;

        public Repository(credit_managerContext _dbContext, IHttpContextAccessor accessor)
        {
            this._dbContext = _dbContext;
            this._accessor = accessor;
            this._userId = new Guid(_accessor.HttpContext.User.FindFirst(ClaimTypes.NameIdentifier).Value);
        }

        public async Task<IEnumerable<TEntity>> GetAllAsync()
        {
            return await _dbContext.Set<TEntity>().ToListAsync();
        }

        public ValueTask<TEntity?> GetByIdAsync(int id)
        {
            return _dbContext.Set<TEntity>().FindAsync(id);
        }
    }
}
