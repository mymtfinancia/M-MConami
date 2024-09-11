using Microsoft.AspNetCore.Mvc;
using taurus_cm.Utils;
using Microsoft.Data.SqlClient;
using taurus_data.Interfaces;
using taurus_data.Models.Database;
using taurus_cm.Areas.Core.Controllers;
using Microsoft.EntityFrameworkCore;
using taurus_cm.Models.Cliente;
using DocumentFormat.OpenXml.Office2010.Excel;
using Dapper;
using System.Data;
using DocumentFormat.OpenXml.InkML;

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


        public async Task<IActionResult> PlandePagoCalculadora(int modalidad, decimal capital, decimal interesMensual, decimal plazoMeses)
        {
            try
            {
                // Llamada al procedimiento almacenado 
                var planDePagos = await _context.Procedures.GenerarPlanDePagosCalculadoraAsync(
                    modalidad,
                    capital,
                    interesMensual,
                    plazoMeses
                );
                _unitOfWork.Dispose();
                // Verificar si el plan de pagos tiene datos
                if (planDePagos == null)
                {
                    return NotFound("No se generaron cuotas para el plan de pagos.");
                }

                // Retornar el plan de pagos al cliente en formato JSON
                return Ok(new
                {
                    success = true,
                    message = "Plan de pagos generado correctamente.",
                    data = planDePagos
                });
            }
            catch (Exception ex)
            {
                // Manejo de errores
                return StatusCode(500, $"Error al generar el plan de pagos: {ex.Message}");
            }
        }
    }


}


    



