using DocumentFormat.OpenXml.Office2010.Excel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Utils;
using taurus_data.Constants;
using taurus_data.Extensions;
using taurus_data.Interfaces;
using taurus_data.Models.Credito;
using taurus_data.Models.Database;
using taurus_data.Models.Vendor;

namespace taurus_cm.Areas.Credit.Controllers
{
    [SecurityFilter]
    [Area("Credit")]
    public class BandejasController : BaseController
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly credit_managerContext _context;
        private readonly IApplicationUser _applicationUser;

        public BandejasController(IUnitOfWork unitOfWork, credit_managerContext context,
            IHttpContextAccessor accessor, IConfiguration configuration, IApplicationUser applicationUser) : base(accessor, configuration)
        {
            _context = context;
            _unitOfWork = unitOfWork;
            _applicationUser = applicationUser;
        }

        public IActionResult Index()
        {
            return View();
        }

        [SecurityFilter]
        //Bandejas de operaciones.
        public IActionResult Represtamo()
        {
            return View();
        }
        [SecurityFilter]
        public IActionResult ReprestamoInactivo()
        {
            return View();
        }
        public IActionResult Reestructuracion()
        {
            return View();
        }

        //Bandejas de estados.
        public async Task<IActionResult> Pendientes()
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            var sucursales = await _context.Sucursal.ToListAsync();

            if (_applicationUser.UsuarioLogeado.IdPuesto == (int)EnumPuestos.GerenteRegional)
            {
                sucursales = sucursales.Where(s => idsSucursales.Contains(s.Id)).ToList();
            }

            ViewBag.Sucursal = sucursales;

            await _context.DisposeAsync();
            return View();
        }
        [SecurityFilter("")]
        public async Task<IActionResult> Aprobados()
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            var sucursales = await _context.Sucursal.ToListAsync();

            if (_applicationUser.UsuarioLogeado.IdPuesto == (int)EnumPuestos.GerenteRegional)
            {
                sucursales = sucursales.Where(s => idsSucursales.Contains(s.Id)).ToList();
            }
            ViewBag.Sucursal = sucursales;

            await _context.DisposeAsync();
            return View();
        }
        [SecurityFilter("")]
        public async Task<IActionResult> Rechazados()
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            var sucursales = await _context.Sucursal.ToListAsync();

            if (_applicationUser.UsuarioLogeado.IdPuesto == (int)EnumPuestos.GerenteRegional)
            {
                sucursales = sucursales.Where(s => idsSucursales.Contains(s.Id)).ToList();
            }
            ViewBag.Sucursal = sucursales;

            await _context.DisposeAsync();
            return View();
        }
        [SecurityFilter("")]
        public async Task<IActionResult> Devueltos()
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            var sucursales = await _context.Sucursal.ToListAsync();

            if (_applicationUser.UsuarioLogeado.IdPuesto == (int)EnumPuestos.GerenteRegional)
            {
                sucursales = sucursales.Where(s => idsSucursales.Contains(s.Id)).ToList();
            }
            ViewBag.Sucursal = sucursales;

            await _context.DisposeAsync();
            return View();
        }
        public async Task<IActionResult> ObtenerCreditosDevueltos(DataTableAjaxRequest request, int filtroSucursal = 0)
        {
            return Json(await _unitOfWork.Creditos.ObtenerCreditosDevueltosForDataTable(request, filtroSucursal));
        }
        public async Task<IActionResult> ObtenerPorEstado(EstadoCredito id, DataTableAjaxRequest dataTable, int filtroSucursal = 0)
        {
            return Json(await _unitOfWork.Creditos.ObtenerCreditosForDataTable(id, dataTable, filtroSucursal));
        }


        public async Task<IActionResult> ObtenerCreditos(DataTableAjaxRequest request, int filtroSucursal = 0)
        {
            request.IdEstado = 4; //Activo
            return Json(await _unitOfWork.Creditos.ObtenerCreditosForDataTable(request, filtroSucursal));
        }
        public async Task<IActionResult> CreditosInactivos(DataTableAjaxRequest request, int filtroSucursal = 0)
        {
            request.IdEstado = 7; //Cancelado
            return Json(await _unitOfWork.Creditos.ObtenerCreditosForDataTable(request, filtroSucursal));
        }
        public async Task<IActionResult> CreditosSaneados(DataTableAjaxRequest request, int filtroSucursal = 0)
        {
            request.IdEstado = 8; //Saneado
            return Json(await _unitOfWork.Creditos.ObtenerCreditosForDataTable(request, filtroSucursal));
        }

    }
}
