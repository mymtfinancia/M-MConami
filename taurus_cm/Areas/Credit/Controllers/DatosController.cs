using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Helpers;
using taurus_cm.Utils;
using taurus_data.Constants;
using taurus_data.Interfaces;
using taurus_data.Models.Database;

namespace taurus_cm.Areas.Credit.Controllers
{
    [SecurityFilter(actionName: "")]
    [Area("Credit")]
    public class DatosController : BaseController
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly credit_managerContext _context;
        private readonly IApplicationUser _applicationUser;
        public DatosController(IUnitOfWork unitOfWork, credit_managerContext context,
            IHttpContextAccessor accessor, IConfiguration configuration, IApplicationUser applicationUser) : base(accessor, configuration)
        {
            _unitOfWork = unitOfWork;
            _context = context;
            _applicationUser = applicationUser;
        }

        /*public IActionResult ObtenerFotos(Guid cliente)
        {
            return Json(_unitOfWork);
        }*/

        public async Task<JsonResult> BuscarClientes(string query)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();

            // Convertimos a lista de IDs
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();
            DatosGeneralesColaborador usuarioLogeado = await _context.DatosGeneralesColaborador
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            IQueryable<InformacionClienteV> clientes = _context.InformacionClienteV;

            clientes = RestriccionesHelper.AplicarRestricciones(
               clientes,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal),
               data => data.Where(a => idsSucursales.Contains(a.IdSucursal)),
               data => data.Where(a => a.IdPromotor == usuarioLogeado.Id));

            clientes = clientes.Where(x => (x.Nombres + " " + x.Apellidos).Contains(query) || x.Cedula == query);
            var data = await clientes.ToListAsync();

            return Json(data);
        }
        public async Task<JsonResult> BuscarClientesInactivos(string query)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();

            // Convertimos a lista de IDs
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();
            DatosGeneralesColaborador usuarioLogeado = await _context.DatosGeneralesColaborador
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            IQueryable<ClientesInactivos> clientes = _context.ClientesInactivos;

            clientes = RestriccionesHelper.AplicarRestricciones(
               clientes,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal),
               data => data.Where(a => idsSucursales.Contains(a.IdSucursal)),
               data => data.Where(a => _applicationUser.UsuarioLogeado.IdPuesto == (int)EnumPuestos.Promotor ? a.IdSucursal == usuarioLogeado.Sucursal : a.IdPromotor == usuarioLogeado.Id));

            clientes = clientes.Where(x => (x.Nombres + " " + x.Apellidos).Contains(query) || x.Cedula == query);
            var data = await clientes.ToListAsync();

            return Json(data);
        }
        public async Task<JsonResult> BuscarReestruc(string query)
        {
            List<Cartera> cartera = await _context.Cartera
                .Where(x => (x.Nombres + " " + x.Apellidos).Contains(query) || x.Cedula == query)
                .ToListAsync();
            cartera = cartera.Where(a => a.Saldo > 0).ToList();

            return Json(cartera);
        }
        public async Task<IActionResult> BuscarCodigoSaneado(string term)
        {
            if (!string.IsNullOrEmpty(term))
            {
                var data = await _context.Cartera
                    .Where(x => x.CodigoCredito.ToUpper().Contains(term.ToUpper()))
                    .ToListAsync();
                data = data.Where(x => x.Saldo > 0).ToList();
                data = data.Where(x => x.IdEstado != 5).ToList();

                return Ok(data);
            }
            else
            {
                return Ok();
            }
        }
        public async Task<IActionResult> Represtar(int Id, int idSolicitud, string pageAction, bool puedeEditar)
        {
            var usuarioLogeado = await _context.DatosGeneralesColaborador
                .FirstOrDefaultAsync(a => a.UserId.ToLower() == _userLoggedId.ToString().ToLower());

            var credito = await _context.Cartera
                .Where(c => c.IdCliente == Id && c.Saldo > 0)
                .OrderByDescending(c => c.IdCredito)
                .FirstOrDefaultAsync();

            if (credito == null)
            {
                // No tiene crédito activo
                return RedirectToAction("Edit", "Home", new { area = "Cliente", Id, idSolicitud, pageAction });
            }

            // Si el crédito está vigente
            if (credito.IdEstado == 1)
            {
                // Consultar si hay cuota programada para hoy
                var cuotaHoy = await _context.PlanDePago
                    .FirstOrDefaultAsync(p => p.IdCredito == credito.IdCredito && p.FechaPago.Date == DateTime.Today);

                if (cuotaHoy != null && cuotaHoy.IdEstadoCuota == 1) // Pendiente
                {
                    // Validar si el usuario tiene permisos
                    if (!(usuarioLogeado.Puesto == (int)EnumPuestos.GerenteGeneral ||
                          usuarioLogeado.Puesto == (int)EnumPuestos.SuperAdministrador ||
                          puedeEditar))
                    {
                        TempData["SwalError"] = "El cliente tiene una cuota pendiente para hoy. Debe pagarla antes de solicitar el represtamo.";
                        return RedirectToAction("Represtamo", "Bandejas");
                    }
                    // Si tiene permisos, continúa con el represtamo
                }

                // Si no hay cuota programada para hoy, también puede continuar
            }

            // Si el crédito está en mora o vencido, aplicar validaciones según el rol
            if (credito.IdEstado == 2 || credito.IdEstado == 4)
            {
                if (!(usuarioLogeado.Puesto == (int)EnumPuestos.GerenteGeneral || usuarioLogeado.Puesto == (int)EnumPuestos.SuperAdministrador))
                {
                    if (!puedeEditar)
                    {
                        TempData["SwalError"] = "El cliente tiene un credito en mora o vencido y usted no tiene permisos para represtar.";
                        return RedirectToAction("Represtamo", "Bandejas");
                    }
                }
            }

            // Todas las validaciones pasaron
            return RedirectToAction("Edit", "Home", new { area = "Cliente", Id, idSolicitud, pageAction });
        }

    }
}