using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;
using System.Security.Claims;
using taurus_cm.Utils;
using Telerik.Reporting.Services;
using Telerik.Reporting.Services.AspNetCore;

namespace taurus_cm.Controllers
{
    [SecurityFilter]
    [Route("api/[controller]")]
    [ApiController]
    public class ReportsController : ReportsControllerBase
    {
        public ReportsController(IReportServiceConfiguration reportServiceConfiguration, IHttpContextAccessor accessor, IConfiguration configuration) : base(reportServiceConfiguration)
        {
            // Configurar el formato de fecha
            //CultureInfo culture = new("es-ES"); // Utilizar la cultura española para el formato de fecha
            //culture.DateTimeFormat.ShortDatePattern = "dd/MM/yyyy";
            //Thread.CurrentThread.CurrentCulture = culture;

            Telerik.Reporting.Processing.Data.DbProviderFactories.RegisterFactory("Microsoft.Data.SqlClient",
            Microsoft.Data.SqlClient.SqlClientFactory.Instance);

            if (accessor.HttpContext != null)
            {
                accessor.HttpContext.Request.Headers.Add("ConnString", configuration.GetConnectionString("DefaultConnection"));
            }
        }
    }
}
