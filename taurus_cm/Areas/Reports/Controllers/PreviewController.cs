using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Utils;
using taurus_data.Constants;
using taurus_data.Models.Database;
using taurus_data.Repositories.Reports;

namespace taurus_cm.Areas.Reports.Controllers
{
    [SecurityFilter(actionName: "")]
    [Area("Reports")]
    public class PreviewController : BaseController
    {
        private readonly credit_managerContext _context;

        public PreviewController(credit_managerContext context, IHttpContextAccessor accessor, IConfiguration configuration) : base(accessor, configuration)
        {
            _context = context;
        }

        public async Task<IActionResult> IndicadoresPorPromotor()
        {
            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            var data = await _context.Procedures.IndicadoresPromotorAsync();

            if (!(usuarioLogeado.Puesto == (int)EnumPuestos.GerenteGeneral || usuarioLogeado.Puesto == (int)EnumPuestos.SuperAdministrador))
            {
                if (usuarioLogeado.Puesto == (int)EnumPuestos.SupervisorDeCreditos)
                {
                    //Aplicar restriccion por sucursal.
                    data = data.Where(a => a.Sucursal.Equals(usuarioLogeado.NombreSucursal)).ToList();
                }
                else
                {
                    //Solo puede ver su cartera.
                    string promotor = (usuarioLogeado.Nombres + usuarioLogeado.Apellidos).Replace(" ", "");
                    data = data.Where(a => a.Analista.Replace(" ", "").Equals(promotor)).ToList();
                }
            }

            
            return PartialView(data);
        }

        [HttpPost]
        public async Task<IActionResult> Desembolsos(DateTime? start, DateTime? end, int? promotorId, string sucursal, [FromServices] IReportsRepository _reports)
        {
            
            if (start.HasValue && end.HasValue)
            {
                DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                  .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();
                var data = await _reports.GetDesembolsosAsync(start.Value, end.Value, promotorId, sucursal);
                
                if (!(usuarioLogeado.Puesto == (int)EnumPuestos.GerenteGeneral || usuarioLogeado.Puesto == (int)EnumPuestos.SuperAdministrador))
                {
                    if (usuarioLogeado.Puesto == (int)EnumPuestos.SupervisorDeCreditos)
                    {
                        //Aplicar restriccion por sucursal.                    
                        data = data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal).ToList();
                    }
                    else
                    {
                        //Solo puede ver su cartera.
                        data = data.Where(a => a.IdPromotor == usuarioLogeado.Id).ToList();
                    }
                }

                return PartialView(data);
            }

            return PartialView(new List<Desembolsos>());
        }
        [HttpPost]
        public async Task<IActionResult> ActaComite(DateTime? start, DateTime? end, string sucursal, [FromServices] IReportsRepository _reports)
        {
            if (start.HasValue && end.HasValue)
            {
                var data = await _reports.GetActaComiteAsync(start.Value, end.Value, sucursal);
                return PartialView(data);
            }

            return PartialView(new List<ActaComite>());
        }
    }
}
