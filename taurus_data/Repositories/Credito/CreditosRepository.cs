using Azure.Core;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;
using taurus_data.Constants;
using taurus_data.Extensions;
using taurus_data.Models.Credito;
using taurus_data.Models.Database;
using taurus_data.Models.Vendor;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;
using static taurus_data.Extensions.LinqExtensions;
using static taurus_data.Models.Vendor.DataTableAjaxRequest;

namespace taurus_data.Repositories.Credito
{
    public class CreditosRepository : Repository<SolicitudCreditoV>, ICreditosRepository
    {
        private ILogger _logger;

        public CreditosRepository(credit_managerContext _dbContext, IHttpContextAccessor accessor, ILogger logger) : base(_dbContext, accessor)
        {
            _logger = logger;
        }

        public async Task<DataTableAjaxResult<SolicitudCreditoV>> ObtenerCreditosForDataTable(EstadoCredito estado, DataTableAjaxRequest dataTableRequest)
        {
            //Consulta completa.
            int state = (int)estado;

            DatosGeneralesColaborador colaborador = _dbContext.DatosGeneralesColaborador
                .Where(a => a.UserId.ToLower().Equals(this._userId + "".ToLower())).FirstOrDefault();

            var query = _dbContext.SolicitudCreditoV.Where(x => x.IdEstado == state && x.Devuelta == false);

            //Aplicando seguridad por sucursal
            if (!(colaborador.Puesto == (int)EnumPuestos.GerenteGeneral || colaborador.Puesto == (int)EnumPuestos.SuperAdministrador))
                query = query.Where(a => a.IdSucursal == colaborador.Sucursal);

            //Aplicando seguridad por puestos.
            if (colaborador.Puesto == (int)EnumPuestos.OficialDeCredito)
                query = query.Where(a => a.IdPromotor == colaborador.Id);

            //Devolviendo modelo para DataTable.
            return await ObtenerCreditosForDataTableComun(query, dataTableRequest);
        }

        public async Task<DataTableAjaxResult<SolicitudCreditoV>> ObtenerCreditosDevueltosForDataTable(DataTableAjaxRequest dataTableRequest)
        {
            DatosGeneralesColaborador colaborador = _dbContext.DatosGeneralesColaborador
                .Where(a => a.UserId.ToLower().Equals(this._userId + "".ToLower())).FirstOrDefault();

            //Consulta completa.
            var query = _dbContext.SolicitudCreditoV.Where(a => a.Devuelta == true);

            //Aplicando seguridad por sucursal
            if (!(colaborador.Puesto == (int)EnumPuestos.GerenteGeneral || colaborador.Puesto == (int)EnumPuestos.SuperAdministrador))
                query = query.Where(a => a.IdSucursal == colaborador.Sucursal);

            //Aplicando seguridad por puestos.
            if (colaborador.Puesto == (int)EnumPuestos.OficialDeCredito)
                query = query.Where(a => a.IdPromotor == colaborador.Id);
            

            //Devolviendo modelo para DataTable.
            return await ObtenerCreditosForDataTableComun(query, dataTableRequest);
        }

        public async Task<DataTableAjaxResult<SolicitudCreditoV>> ObtenerCreditosForDataTable(DataTableAjaxRequest dataTableRequest)
        {
            DatosGeneralesColaborador colaborador = _dbContext.DatosGeneralesColaborador
                .Where(a => a.UserId.ToLower().Equals(this._userId + "".ToLower())).FirstOrDefault();

            var query = _dbContext.SolicitudCreditoV.Where(a => a.IdEstado == dataTableRequest.IdEstado);

            //Aplicando seguridad por sucursal
            if (!(colaborador.Puesto == (int)EnumPuestos.GerenteGeneral || colaborador.Puesto == (int)EnumPuestos.SuperAdministrador))
                query = query.Where(a => a.IdSucursal == colaborador.Sucursal);

            //Aplicando seguridad por puestos.
            if (colaborador.Puesto == (int)EnumPuestos.OficialDeCredito)
                query = query.Where(a => a.IdPromotor == colaborador.Id);

            return await ObtenerCreditosForDataTableComun(query, dataTableRequest);
        }

        private async Task<DataTableAjaxResult<SolicitudCreditoV>> ObtenerCreditosForDataTableComun(IQueryable<SolicitudCreditoV> query, DataTableAjaxRequest dataTableRequest)
        {
            var dataTable = dataTableRequest.GetProcessed();

            //Devolviendo modelo para DataTable.
            return await query.GetPaginatedForDataTable(dataTable,
            //Filtro que se aplicara si es necesario hacer una busqueda.
                x => x.Nombres.Contains(dataTable.Search)
                    || x.Apellidos.Contains(dataTable.Search)
                    || x.Cedula.Contains(dataTable.Search)
                    || x.CodCredito.Contains(dataTable.Search));
        }
    }
}
