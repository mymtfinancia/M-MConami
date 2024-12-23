using Microsoft.AspNetCore.Mvc;
using taurus_data.Models.Vendor;
using taurus_cm.Areas.Core.Controllers;
using taurus_data.Interfaces;
using taurus_data.Extensions;
using taurus_data.Models.Database;
using taurus_cm.Utils;

namespace taurus_cm.Areas.Catalogo.Controllers
{
    [SecurityFilter]
    [Area("Catalogo")]
    public class DataTableController : BaseController
    {
        private readonly credit_managerContext _context;
        private readonly ILogger _logger;
        public DataTableController(credit_managerContext context, ILogger<CatalogController> logger,
            IHttpContextAccessor accessor, IConfiguration configuration) : base(accessor, configuration)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<DataTableAjaxResult<Profesiones>?> Profesiones(DataTableAjaxRequest request)
        {
            try
            {
                var dataTable = request.GetProcessed();
                return await _context.Profesiones.GetPaginatedForDataTable(dataTable, x => x.Nombre.Contains(dataTable.Search));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener el catalogo de profesiones: {@request}", request);
                Response.StatusCode = StatusCodes.Status500InternalServerError;
                return null;
            }
        }
        public async Task<DataTableAjaxResult<TipoTransaccion>?> TiposDeTransacciones(DataTableAjaxRequest request)
        {
            try
            {
                var dataTable = request.GetProcessed();
                return await _context.TipoTransaccion.GetPaginatedForDataTable(dataTable, x => x.Nombre.Contains(dataTable.Search));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener el catalogo de Tipos de Transacciones: {@request}", request);
                Response.StatusCode = StatusCodes.Status500InternalServerError;
                return null;
            }
        }

        public async Task<DataTableAjaxResult<TipoNegocio>?> TipoNegocio(DataTableAjaxRequest request)
        {
            try
            {
                var dataTable = request.GetProcessed();
                return await _context.TipoNegocio.GetPaginatedForDataTable(dataTable, x => x.Nombre.Contains(dataTable.Search));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener el catalogo de tipos de negocio: {@request}", request);
                Response.StatusCode = StatusCodes.Status500InternalServerError;
                return null;
            }
        }

        public async Task<DataTableAjaxResult<TasaDeCambio>?> TasaCambio(DataTableAjaxRequest request)
        {
            try
            {
                var dataTable = request.GetProcessed();
                return await _context.TasaDeCambio.GetPaginatedForDataTable(dataTable, x => x.FechaAdicionado.ToString().Contains(dataTable.Search));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener el catalogo de tasas de cambio: {@request}", request);
                Response.StatusCode = StatusCodes.Status500InternalServerError;
                return null;
            }
        }

        public async Task<DataTableAjaxResult<FeriadosV>?> DiasFeriados(DataTableAjaxRequest request)
        {
            try
            {
                var dataTable = request.GetProcessed();
                return await _context.FeriadosV.GetPaginatedForDataTable(dataTable, x =>
                    x.FechaFeriado.ToString().Contains(dataTable.Search) || x.Comentario.Contains(dataTable.Search)
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener el catalogo de dias feriados: {@request}", request);
                Response.StatusCode = StatusCodes.Status500InternalServerError;
                return null;
            }
        }
    }
}
