using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;
using taurus_data.Models.Database;
using taurus_data.Models.Credito;
using taurus_data.Models.Vendor;

namespace taurus_data.Repositories.Credito
{
    public interface ICreditosRepository : IRepository<SolicitudCreditoV>
    {
        public Task<DataTableAjaxResult<SolicitudCreditoV>> ObtenerCreditosForDataTable(EstadoCredito estado, DataTableAjaxRequest dataTable, int filtroSucursal);
        public Task<DataTableAjaxResult<SolicitudCreditoV>> ObtenerCreditosDevueltosForDataTable(DataTableAjaxRequest dataTableRequest, int filtroSucursal);
        public Task<DataTableAjaxResult<SolicitudCreditoV>> ObtenerCreditosForDataTable(DataTableAjaxRequest dataTableRequest, int filtroSucursal = 0);
    }
}
