using Microsoft.AspNetCore.Mvc;
using taurus_cm.Utils;
using Microsoft.Data.SqlClient;
using taurus_data.Interfaces;
using taurus_data.Models.Database;
using taurus_cm.Areas.Core.Controllers;
using Microsoft.EntityFrameworkCore;
using taurus_cm.Models.Cliente;

namespace taurus_cm.Areas.Credit.Controllers
{
    [SecurityFilter(actionName: "")]
    [Area("Credit")]
    public class CalculadoraController : BaseController
    {
        private readonly ILogger<CalculadoraController> _logger;
        private readonly IUnitOfWork _unitOfWork;
        private readonly credit_managerContext _context;

        public CalculadoraController(ILogger<CalculadoraController> logger, IUnitOfWork unitOfWork, IHttpContextAccessor accessor,
            IConfiguration configuration, credit_managerContext context) : base(accessor, configuration)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
            _context = context;
        }
        public async Task<IActionResult> CalculadoraDePrestamo()
        {
           
            return View();  
        }

        public async Task<IActionResult> CalcularCuotas(int modalidad, decimal capital, decimal seguro, decimal interesMensual, decimal plazoMeses,
           decimal cuotaDigitada, int diasDeCredito)
        {
             try
            {
                SP_CalcularCuotaResult model = await _unitOfWork.DatosGeneralesCliente
                .CalcularCuota(modalidad, capital, seguro, interesMensual, plazoMeses, cuotaDigitada, diasDeCredito);

             _unitOfWork.Dispose();

                return Json(new
                {
                success = true,
                message = "OK",
                numeroCuotas = model.NumeroCuotas,
                totalCouta = model.Cuota.Value.ToString("N"),
                interesMensual = model.InteresMensual
                });
                }
             catch (Exception ex)
              {
                  return Json(new { success = false, message = ex.Message });
            }
        }

      
    }
}

