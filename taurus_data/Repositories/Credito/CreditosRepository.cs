using Azure.Core;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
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
using taurus_data.Interfaces;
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
        private IApplicationUser _applicationUser;
        public CreditosRepository(credit_managerContext _dbContext, IHttpContextAccessor accessor, ILogger logger,IApplicationUser applicationUser) : base(_dbContext, accessor)
        {
            _logger = logger;
            _applicationUser = applicationUser;
        }

        public static IQueryable<T> AplicarRestricciones<T>(
        IQueryable<T> query,
        DatosGeneralesColaborador usuarioLogeado,
        Func<IQueryable<T>, IQueryable<T>> accionSucursal,
          Func<IQueryable<T>, IQueryable<T>>? accionGerenteRegional = null,
        Func<IQueryable<T>, IQueryable<T>>? accionPromotor = null
        )
        {
            if (!(usuarioLogeado.Puesto == (int)EnumPuestos.GerenteGeneral || usuarioLogeado.Puesto == (int)EnumPuestos.SuperAdministrador))
            {
                if (usuarioLogeado.Puesto == (int)EnumPuestos.GerenteRegional)
                {
                    if (accionGerenteRegional != null)
                        return accionGerenteRegional(query);
                }
                else if (usuarioLogeado.Puesto == (int)EnumPuestos.SupervisorDeCreditos
                    || usuarioLogeado.Puesto == (int)EnumPuestos.Desembolsador
                    || usuarioLogeado.Puesto == (int)EnumPuestos.GerenteOperativa
                    || usuarioLogeado.Puesto == (int)EnumPuestos.Cajero
                    )
                    return accionSucursal(query);

                if (accionPromotor != null)
                    return accionPromotor(query);
            }

            return query;
        }
        public async Task<DataTableAjaxResult<SolicitudCreditoV>> ObtenerCreditosForDataTable(EstadoCredito estado, DataTableAjaxRequest dataTableRequest, int filtroSucursal = 0)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            //Consulta completa.
            int state = (int)estado;

            DatosGeneralesColaborador colaborador = _dbContext.DatosGeneralesColaborador
                .Where(a => a.UserId.ToLower().Equals(this._userId + "".ToLower())).FirstOrDefault();

            var query = _dbContext.SolicitudCreditoV.Where(x => x.IdEstado == state && x.Devuelta == false);

            if (filtroSucursal != 0)
            {
                query = query.Where(a => a.IdSucursal == filtroSucursal);
            }

            //Aplicando seguridad por sucursal
            query = AplicarRestricciones(
               query,
               colaborador,
               data => data.Where(a => a.IdSucursal == colaborador.Sucursal),
                data => data.Where(a => idsSucursales.Contains(a.IdSucursal.Value)),
               data => data.Where(a => a.IdPromotor == colaborador.Id));

            //Devolviendo modelo para DataTable.
            return await ObtenerCreditosForDataTableComun(query, dataTableRequest);
        }

        public async Task<DataTableAjaxResult<SolicitudCreditoV>> ObtenerCreditosDevueltosForDataTable(DataTableAjaxRequest dataTableRequest, int filtroSucursal = 0)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            DatosGeneralesColaborador colaborador = _dbContext.DatosGeneralesColaborador
                .Where(a => a.UserId.ToLower().Equals(this._userId + "".ToLower())).FirstOrDefault();

            //Consulta completa.
            var query = _dbContext.SolicitudCreditoV.Where(a => a.Devuelta == true);

            if (filtroSucursal != 0)
            {
                query = query.Where(a => a.IdSucursal == filtroSucursal);
            }

            //Aplicando seguridad por sucursal
            query = AplicarRestricciones(
               query,
               colaborador,
               data => data.Where(a => a.IdSucursal == colaborador.Sucursal),
                data => data.Where(a => idsSucursales.Contains(a.IdSucursal.Value)),
               data => data.Where(a => a.IdPromotor == colaborador.Id));

            //Devolviendo modelo para DataTable.
            return await ObtenerCreditosForDataTableComun(query, dataTableRequest);
        }

        public async Task<DataTableAjaxResult<SolicitudCreditoV>> ObtenerCreditosForDataTable(DataTableAjaxRequest dataTableRequest, int filtroSucursal = 0)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            DatosGeneralesColaborador colaborador = _dbContext.DatosGeneralesColaborador
                .Where(a => a.UserId.ToLower().Equals(this._userId + "".ToLower())).FirstOrDefault();

            var query = _dbContext.SolicitudCreditoV.Where(a => a.IdEstado == dataTableRequest.IdEstado);

            if (filtroSucursal != 0)
            {
                query = query.Where(a => a.IdSucursal == filtroSucursal);
            }
            //Aplicando seguridad por sucursal
            query = AplicarRestricciones(
               query,
               colaborador,
               data => data.Where(a => a.IdSucursal == colaborador.Sucursal),
                data => data.Where(a => idsSucursales.Contains(a.IdSucursal.Value)),
               data => data.Where(a => a.IdPromotor == colaborador.Id));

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
                    || x.CodCredito.Contains(dataTable.Search),
                filterSummary : x => x.MontoSolicitado > 0 ? x.MontoSolicitado : 0);
        }
    }
}
