using Azure.Core;
using Microsoft.AspNetCore.Mvc;
using taurus_cm.Utils;
using taurus_data.Extensions;
using taurus_data.Interfaces;
using taurus_data.Models.Database;
using taurus_data.Models.Vendor;
using taurus_data.Records;
using static taurus_data.Repositories.Core.CatalogRepository;

namespace taurus_cm.Areas.Core.Controllers
{
    [SecurityFilter]
    [Area("Core")]
    public class CatalogController : BaseController
    {
        private readonly credit_managerContext _context;
        private readonly ILogger _logger;
        public CatalogController(credit_managerContext context, ILogger<CatalogController> logger, 
            IHttpContextAccessor accessor, IConfiguration configuration) : base(accessor, configuration)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<PaginationResponse<Sucursal>?> Sucursales([FromQuery] PaginationRequest request)
        {
            try
            {
                request.Order ??= new PaginationRequest.PaginationOrder("Nombre", true);
                return await _context.Sucursal.GetPaginated(request);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener el catalogo de sucursales: {@request}", request);
                Response.StatusCode = StatusCodes.Status500InternalServerError;
                return null;
            }
        }

        public async Task<PaginationResponse<Puesto>?> Puestos([FromQuery] PaginationRequest request)
        {
            try
            {
                request.Order ??= new PaginationRequest.PaginationOrder("Nombre", true);
                return await _context.Puesto.GetPaginated(request);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener el catalogo de puestos: {@request}", request);
                Response.StatusCode = StatusCodes.Status500InternalServerError;
                return null;
            }
        }

       
    }
}
