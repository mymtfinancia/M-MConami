using Microsoft.AspNetCore.Mvc;
using System.Drawing.Printing;
using System.Globalization;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Utils;
using taurus_reports.Service;
using Telerik.Reporting;
using Telerik.Reporting.Processing;
using Parameter = Telerik.Reporting.Parameter;

namespace taurus_cm.Areas.Reports.Controllers
{
    [SecurityFilter(actionName: "")]
    [Area("Reports")]
    public class ExportController : BaseController
    {
        private readonly IWebHostEnvironment _env;
        private readonly ILogger _logger;

        public ExportController(IWebHostEnvironment env, ILogger<ExportController> logger, 
            IHttpContextAccessor accessor, IConfiguration configuration) : base(accessor, configuration)
        {
            _env = env;
            _logger = logger;
        }

        public IActionResult ToPDF(string report)
        {
            try
            {
                var parameters = Request.Query.Where(x => x.Key != "report").Select(x => new Parameter(x.Key, x.Value)).ToArray();
                var file = GetReport("PDF", report, parameters);
                return File(file.DocumentBytes, "application/pdf", $"{file.DocumentName}.{file.Extension}");
            }
            catch(FileNotFoundException)
            {
                return NotFound();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ha ocurrido un error al exportar el reporte {id} en pdf", report);
                return Problem();
            }
        }

        public IActionResult ToExcel(string report)
        {
            try
            {
                var parameters = Request.Query.Where(x => x.Key != " report").Select(x => new Parameter(x.Key, x.Value)).ToArray();
                var file = GetReport("Xlsx", report, parameters);
                return File(
                    file.DocumentBytes,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"{file.DocumentName} . {file.Extension}"
                    );
            }
            catch (FileNotFoundException)
            {
                return NotFound();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ha ocurrido un error al exportar el reporte {id} en excel", report);
                return Problem();
            }
        }

        public IActionResult ToWord(string report)
        {
            try
            {
                var parameters = Request.Query.Where(x => x.Key != " report").Select(x => new Parameter(x.Key, x.Value)).ToArray();
                var file = GetReport("Docx", report, parameters);
                return File(
                    file.DocumentBytes,
                    "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                    $"{file.DocumentName} . {file.Extension}"
                    );
            }
            catch (FileNotFoundException)
            {
                return NotFound();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ha ocurrido un error al exportar el reporte {id} en word", report);
                return Problem();
            }
        }

        private RenderingResult GetReport(string format, string report, Parameter[] parameters)
        {
            //Verificando ruta.
            report = report.Replace("..", "");
            if (Path.IsPathFullyQualified(report) || Path.IsPathRooted(report))
                throw new FileNotFoundException(report);

            // Configurar el formato de fecha
            CultureInfo culture = new("es-ES"); // Utilizar la cultura española para el formato de fecha
            culture.DateTimeFormat.ShortDatePattern = "dd/MM/yyyy";
            Thread.CurrentThread.CurrentCulture = culture;

            //Obteniendo ruta completa del reporte.
            var reportPath = Path.Combine(TelerikHelper.GetReportSourceDirectory(_env), $"{report}.trdp");

            if (!System.IO.File.Exists(reportPath))
                throw new FileNotFoundException(report);

            // Carga el archivo .trdp en un objeto ReportSource.
            var reportSource = new UriReportSource
            {
                Uri = reportPath
            };

            if (parameters is not null)
                reportSource.Parameters.AddRange(parameters);

            var processor = new ReportProcessor();
            return processor.RenderReport(format, reportSource, null);
        }
    }
}
