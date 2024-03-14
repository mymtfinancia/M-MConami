using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using taurus_data.Repositories.Colaborador;
using taurus_data.Repositories.Core;
using taurus_data.Repositories.Credito;

namespace taurus_data.Interfaces
{
    public interface IUnitOfWork : IDisposable
    {
        IDatosGeneralesClienteRepository DatosGeneralesCliente { get; }
        IGestionarColaboradorRepository DatosGeneralesColaborador { get; }
        IProcesosSistemaRepository ProcesosSistema { get; }
        IFileDataRepository FileData { get; }
        IGeoDataRepository GeoData { get; }
        ICatalogRepository Catalogs { get; }
        ICreditosRepository Creditos { get; }

        Task<int> SaveChangesAsync();
    }
}
