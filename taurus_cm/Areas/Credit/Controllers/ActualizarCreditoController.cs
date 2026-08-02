using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SinRiesgoServices;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Areas.Reports.Controllers;
using taurus_cm.Utils;
using taurus_data.Interfaces;
using taurus_data.Models.Database;

namespace taurus_cm.Areas.Credit.Controllers
{
    [SecurityFilter]
    [Area("Credit")]
    public class ActualizarCreditoController : BaseController
    {
        private readonly ILogger<ActualizarCreditoController> _logger;
        private readonly credit_managerContext _context;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICompositeViewEngine _viewEngine;
        private readonly IApplicationUser _applicationUser;
        public ActualizarCreditoController(IHttpContextAccessor accessor, IConfiguration configuration, credit_managerContext context,
            IApplicationUser applicationUser, ILogger<ActualizarCreditoController> logger, IUnitOfWork unitOfWork) : base(accessor, configuration)
        {
            _context = context;
            _applicationUser = applicationUser;
            _logger = logger;
            _unitOfWork = unitOfWork;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> GetCreditCodeList(string search)
        {
            List<Cartera> Cartera = new();
            List<dynamic> result = new List<dynamic>();

            if (string.IsNullOrEmpty(search))
            {
                //Si no hay busqueda. Regresar los ultimos 10 creditos ingresados en cartera.
                Cartera = await _context
                    .Cartera
                    .OrderByDescending(a => a.Id)
                    .Take(10)
                    .ToListAsync();
            }
            else
            {
                Cartera = await _context.Cartera
                .Where(x => (x.CodigoCredito.Contains(search) || x.Nombres.Contains(search) || x.Apellidos.Contains(search)) &&
                    x.Saldo > 0 &&
                    x.IdEstado != 5)
                .ToListAsync();
            }

            foreach (var item in Cartera)
            {
                string cliente = item.CodigoCredito + " - " + item.Nombres + " " + item.Apellidos;
                result.Add(new { id = item.CodigoCredito, text = cliente });
            }

            return Json(result);
        }
        public async Task<IActionResult> ObtenerInformacionCredito(int idCredito)
        {
            var cartera = await _context.Cartera
                .FirstOrDefaultAsync(c => c.Saldo > 0 && c.IdCredito == idCredito);

            if (cartera == null)
                return Json(new { success = false, message = "No se encontró información en cartera." });

            var solicitud = await _context.SolicitudCredito
                .FirstOrDefaultAsync(a => a.Id == idCredito);

            if (solicitud == null)
                return Json(new { success = false, message = "No se encontró la solicitud de crédito." });

            var responseObject = new
            {
                success = true,
                credito = new
                {
                    solicitud.Id,
                    cartera.FechaDesembolso,
                    cartera.FechaPrimerCuota,
                    solicitud.MontoDeSeguro,
                    solicitud.DiasCredito,
                    solicitud.PlazoMeses,
                    solicitud.IdFormaPago,
                    solicitud.CuotaCalculada,
                    solicitud.TasaMensual,
                    solicitud.MontoSolicitado
                }
            };

            return Json(responseObject);
        }

        public async Task<IActionResult> CalcularCuota(int modalidad, decimal capital, decimal seguro, decimal interesMensual, decimal plazoMeses,
            decimal cuotaDigitada, int diasDeCredito)
        {
            try
            {
                SP_CalcularCuotaResult model = await _unitOfWork
                    .DatosGeneralesCliente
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
        public async Task<IActionResult> ActualizarCredito(
            int idCredito, int otrosGatos, int diasCredito, decimal plazo, decimal? nuevaCuota, int nuevaModalidad, DateTime desembolsoDate, DateTime? primeraCuota, decimal tasaMensual, decimal montoSolicitado)
        {
            try
            {
                var result = await _context.Procedures.SP_ActualizarCreditoAsync(idCredito, _applicationUser.UsuarioLogeado.UserId,
                                        desembolsoDate.Date, primeraCuota, otrosGatos, diasCredito, plazo, nuevaModalidad, nuevaCuota, tasaMensual, montoSolicitado);

                await _context.Procedures.SincronizarDesembolsosDelDiaAsync();
                return Json(new { success = true, message = "Crédito actualizado correctamente" });
            }
            catch (SqlException sqlEx)
            {
                _logger.LogError(sqlEx, "Error SQL al actualizar el crédito.");
                return StatusCode(StatusCodes.Status500InternalServerError, new
                {
                    success = false,
                    message = "Error al actualizar el crédito.",
                    error = sqlEx.Message
                });
            }
        }

    }
}
