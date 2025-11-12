using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using taurus_data.Models.Database;
using taurus_data.Repositories;
using taurus_data.Repositories.Colaborador;
using taurus_data.Repositories.Core;
using taurus_data.Repositories.Credito;

namespace taurus_data.Interfaces
{
    public class UnitOfWork : IUnitOfWork
    {
        protected readonly credit_managerContext _dbContext;
        private readonly IHttpContextAccessor _accessor;
        private readonly ILogger<UnitOfWork> _logger;
        private readonly IApplicationUser _applicationUser;

        private DatosGeneralesClienteRepository _datosGeneralesClienteRepository;
        private GestionarColaboradorRepository _gestionarColaboradorRepository;
        private ProcesosSistemaRepository _procesosSistemaRepository;
        private FileDataRepository _FileDataRepository;
        private GeoDataRepository _GeoDataRepository;
        private CatalogRepository _catalogRepository;
        private CreditosRepository _creditosRepository;

        public UnitOfWork(credit_managerContext context, IHttpContextAccessor accessor, ILogger<UnitOfWork> logger, IApplicationUser applicationUser)
        {
            this._dbContext = context;
            this._accessor = accessor;
            this._logger = logger;
            this._applicationUser = applicationUser;
        }
        public IDatosGeneralesClienteRepository DatosGeneralesCliente => _datosGeneralesClienteRepository ??= new DatosGeneralesClienteRepository(_dbContext, _accessor, _logger);
        public IGestionarColaboradorRepository DatosGeneralesColaborador => _gestionarColaboradorRepository ??= new GestionarColaboradorRepository(_dbContext, _accessor, _logger);
        public IProcesosSistemaRepository ProcesosSistema => _procesosSistemaRepository ??= new ProcesosSistemaRepository(_dbContext, _accessor, _logger);
        public IFileDataRepository FileData => _FileDataRepository ??= new FileDataRepository(_dbContext, _accessor, _logger);
        public IGeoDataRepository GeoData => _GeoDataRepository ??= new GeoDataRepository(_dbContext, _accessor, _logger);
        public ICatalogRepository Catalogs => _catalogRepository ??= new CatalogRepository(_dbContext, _accessor, _logger);
        public ICreditosRepository Creditos => _creditosRepository ??= new CreditosRepository(_dbContext, _accessor, _logger,_applicationUser);

        public async Task<int> SaveChangesAsync()
        {
            return await _dbContext.SaveChangesAsync();
        }
        public void Dispose()
        {
            _dbContext.Dispose();
        }
    }
}
