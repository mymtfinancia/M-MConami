using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Helpers;
using taurus_cm.Utils;
using taurus_data.Constants;
using taurus_data.Interfaces;
using taurus_data.Models.Database;

namespace taurus_cm.Areas.Reports.Controllers
{
    [SecurityFilter(actionName: "")]
    [Area("Reports")]
    public class ArregloReporteController : BaseController
    {
        private readonly credit_managerContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IConfiguration _configuration;
        private readonly IApplicationUser _applicationUser;

        public ArregloReporteController(credit_managerContext credit_ManagerContext, 
            IHttpContextAccessor httpContextAccessor, IConfiguration configuration, IApplicationUser applicationUser) : base(httpContextAccessor,configuration)
        {
            _context = credit_ManagerContext;
            _httpContextAccessor = httpContextAccessor;
            _configuration = configuration;
            _applicationUser = applicationUser;
        }

        public async Task<IActionResult> Index()
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            var sucursales = await _context.Sucursal.ToListAsync();


            sucursales = RestriccionesHelper.AplicarRestricciones_SP(
              sucursales,
              _applicationUser.UsuarioLogeado,
              data => data.Where(a => a.Id == usuarioLogeado.Sucursal).ToList(),
              data => data.Where(a => idsSucursales.Contains(a.Id)).ToList(),
              data => data.Where(a => a.Id == usuarioLogeado.Id).ToList());

            var sucursalesPermitidasIds = sucursales
            .Select(s => s.Id)
            .ToList();

            List<ObtenerUsuariosConCarteraResult> oficial = await _context.Procedures.ObtenerUsuariosConCarteraAsync(this._userLoggedId);

            oficial = oficial.Where(c => sucursalesPermitidasIds.Contains(c.IdSucursal)).ToList();

            var supervisores = await _context.DatosGeneralesColaboradorV
                .Where(s => s.Puesto == (int)EnumPuestos.SupervisorDeCreditos && s.Estado == true)
                .ToListAsync();

            supervisores = supervisores.Where(c => sucursalesPermitidasIds.Contains(c.Sucursal)).ToList();

            ViewBag.Sucursal = sucursales;
            ViewBag.oficiales = oficial;
            ViewBag.Supervisores = supervisores;
            return View();
        }

        public async Task<IActionResult> FiltroArreglosDelDia(DateTime start, int sucursal,int idgestor,int idsupervisor)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            var data = await _context.Procedures.SP_ArreglosCobro_FechaPagoAsync(start.Date);

            data = RestriccionesHelper.AplicarRestricciones_SP(
               data,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal).ToList(),
               data => data.Where(a => idsSucursales.Contains(a.IdSucursal)).ToList(),
               data => data.Where(a => a.IdPromotor == usuarioLogeado.Id).ToList());

            data = data.OrderBy(c => c.Cliente).ToList();

            if (sucursal != 0)
            {
                data = data.Where(a => a.IdSucursal == sucursal).ToList();
            }
            if(idsupervisor != 0)
            {
                //obtener infomacion de supervisor los gestores
                var listaGestores = _context.GrupoSupervisoresV.Where(c => c.IdSupervisor == idsupervisor).ToList().Select(c => c.IdGestor);
                data = data.Where(a => listaGestores.Contains(a.IdPromotor)).ToList();
            }
            if (idgestor != 0)
            {
                data = data.Where(a => a.IdPromotor == idgestor).ToList();
            }

            return PartialView("_ArreglosFechaPago", data);
        }
    }
}
