using Microsoft.AspNetCore.Mvc;
using System.Globalization;
using System.Xml.Serialization;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Areas.Reports.Models;
using taurus_cm.Utils;
using taurus_reports.Service;
using Telerik.Reporting;
using Telerik.Reporting.Processing;
using Telerik.Reporting.Services.AspNetCore;

namespace taurus_cm.Areas.Reports.Controllers
{
    [SecurityFilter(actionName: "")]
    [Area("Reports")]
    public class CreditoController : BaseController
    {
        public CreditoController(IHttpContextAccessor accessor, IConfiguration configuration) : base(accessor, configuration)
        {
            
        }

        public IActionResult EstadoDeCuenta(int id)
        {
            return View("Template", new ReportRecord("Credito/EstadoDeCuenta", new
            {
                IdSolicitud = id
            }));
        }

        public IActionResult EstadoDeCuentaInterno(int id)
        {
            return View("Template", new ReportRecord("Credito/EstadoDeCuentaInterno", new
            {
                IdSolicitud = id
            }));
        }

        public IActionResult PlanDePago(int id)
        {
            return View("Template", new ReportRecord("Credito/PlanDePago", new
            {
                IdSolicitud = id
            }));
        }

        public IActionResult Pagos() => View("Template", new ReportRecord("Credito/Pagos", new { }));

        public IActionResult PagosPorPromotor() => View("Template", new ReportRecord("Credito/PagosPorPromotor", new { }));

        public IActionResult CobrosDelDia() => View("Template", new ReportRecord("Credito/CobrosDelDia", new { }));

        public IActionResult PrimerasCuotas() => View("Template", new ReportRecord("Credito/PrimerasCuotas", new { }));

        public IActionResult ClientesParaReprestamo() => View("Template", new ReportRecord("Credito/ClientesParaReprestamo", new { }));

        public IActionResult NotaCredito(int idNota) => View("Template", new ReportRecord("Credito/RepNotaCredito", new { IdReferencia = idNota }));
    }
}
