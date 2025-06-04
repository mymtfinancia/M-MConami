using DocumentFormat.OpenXml.Office2010.Excel;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Utils;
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

        public BandejasController(IUnitOfWork unitOfWork, credit_managerContext context, 
            IHttpContextAccessor accessor, IConfiguration configuration) : base(accessor, configuration)
        {
            _context = context;
            _unitOfWork = unitOfWork;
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

        public IActionResult Reestructuracion()
        {
            return View();
        }

        //Bandejas de estados.
        public IActionResult Pendientes()
        {
            return View();
        }

        public IActionResult Aprobados()
        {
            return View();
        }

        public IActionResult Rechazados()
        {
            return View();
        }
        public IActionResult Devueltos()
        {
            return View();
        }
        public async Task<IActionResult> ObtenerCreditosDevueltos(DataTableAjaxRequest request)
        {
            return Json(await _unitOfWork.Creditos.ObtenerCreditosDevueltosForDataTable(request));
        }
        public async Task<IActionResult> ObtenerPorEstado(EstadoCredito id, DataTableAjaxRequest dataTable)
        {
            return Json(await _unitOfWork.Creditos.ObtenerCreditosForDataTable(id, dataTable));
        }
        

        public async Task<IActionResult> ObtenerCreditos(DataTableAjaxRequest request)
        {
            request.IdEstado = 4; //Activo
            return Json(await _unitOfWork.Creditos.ObtenerCreditosForDataTable(request));
        }
        public async Task<IActionResult> CreditosInactivos(DataTableAjaxRequest request)
        {
            request.IdEstado = 7; //Cancelado
            return Json(await _unitOfWork.Creditos.ObtenerCreditosForDataTable(request));
        }
        public async Task<IActionResult> CreditosSaneados(DataTableAjaxRequest request)
        {
            request.IdEstado = 8; //Saneado
            return Json(await _unitOfWork.Creditos.ObtenerCreditosForDataTable(request));
        }

    }
}
