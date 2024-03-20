using Microsoft.AspNetCore.Mvc;
using Spire.Doc;
using System.Drawing.Printing;
using System.Globalization;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Utils;
using taurus_data.Models.Database;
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
        private readonly credit_managerContext _context;

        public ExportController(IWebHostEnvironment env, ILogger<ExportController> logger, 
            IHttpContextAccessor accessor, IConfiguration configuration, credit_managerContext context) : base(accessor, configuration)
        {
            _env = env;
            _logger = logger;
            _context = context;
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

        public IActionResult GenerarPagare(int idCredito) 
        {
            try
            {
                SolicitudCreditoV infoCredito = _context.SolicitudCreditoV.Where(a => a.IdSolicitudCredito == idCredito).FirstOrDefault();

                if(infoCredito == null)
                    return NotFound();

                Document document = new Document();
                var newFile = new MemoryStream();
                string templateFile = Path.Combine(_env.ContentRootPath, "Templates\\Pagare-Plantilla.docx");

                document.LoadFromFile(templateFile);
                this.ReplaceTagPagare(document, infoCredito);
                document.SaveToStream(newFile, FileFormat.Docx);
                newFile.Seek(0, SeekOrigin.Begin);

                var fsr = new FileStreamResult(newFile, "application/vnd.openxmlformats-officedocument.wordprocessingml.document");
                fsr.FileDownloadName = $"Pagare_{(infoCredito.Nombres + "" + infoCredito.Apellidos)}.docx";
                return fsr;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ha ocurrido un error al exportar el pagare");
                return Problem();
            }            
        }
        public IActionResult GenerarFianza(int idCredito)
        {
            try
            {   
                SolicitudCreditoV infoCredito = _context.SolicitudCreditoV.Where(a => a.IdSolicitudCredito == idCredito).FirstOrDefault();
                DatosDelFiador fiador = _context.DatosDelFiador.Where(a => a.IdSolicitudCredito == idCredito).FirstOrDefault();

                if (infoCredito == null || fiador == null)
                    return NotFound();

                Document document = new Document();
                var newFile = new MemoryStream();
                string templateFile = Path.Combine(_env.ContentRootPath, "Templates\\Formato-Fianza.docx");

                document.LoadFromFile(templateFile);
                this.ReplaceTagFianza(document, infoCredito, fiador);
                document.SaveToStream(newFile, FileFormat.Docx);
                newFile.Seek(0, SeekOrigin.Begin);

                var fsr = new FileStreamResult(newFile, "application/vnd.openxmlformats-officedocument.wordprocessingml.document");
                fsr.FileDownloadName = $"Fianza_{(infoCredito.Nombres + "" + infoCredito.Apellidos)}.docx";
                return fsr;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ha ocurrido un error al exportar el pagare");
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


        private void ReplaceTagPagare(Document document, SolicitudCreditoV infoCredito)
        {
            if (infoCredito != null)
            {
                document.Replace("{cliente}", (infoCredito.Nombres + " " + infoCredito.Apellidos), false, true);
                document.Replace("{cedula}", infoCredito.Cedula, false, true);
                document.Replace("{municipio}", (infoCredito.MunicipioCliente) + "", false, true);
                document.Replace("{departamento}", (infoCredito.DepartamentoCliente) + "", false, true);

                document.Replace("{monto}", infoCredito.MontoTotalDelCredito?.ToString("N"), false, true);
                document.Replace("{plazo}", infoCredito.PlazoMeses?.ToString(), false, true);
                document.Replace("{numerocuotas}", infoCredito.NumeroCuotas?.ToString(), false, true);
                document.Replace("{frecuencia}", this.Frecuencia(infoCredito.FormaPago), false, true);
                document.Replace("{montocuota}", infoCredito.CuotaCalculada?.ToString("N"), false, true);
            }            
        }
        private void ReplaceTagFianza(Document document, SolicitudCreditoV infoCredito, DatosDelFiador fiador)
        {
            if (infoCredito != null && fiador != null)
            {
                document.Replace("{cliente}", (infoCredito.Nombres + " " + infoCredito.Apellidos), false, true);
                document.Replace("{fiador}", (fiador.Nombres + " " + fiador.Apellidos), false, true);
                document.Replace("{cedulafiador}", (fiador.Cedula + ""), false, true);
                document.Replace("{monto}", infoCredito.MontoTotalDelCredito?.ToString("N"), false, true);
                document.Replace("{numeroletras}", WordFromNumber.ConvertirMontoALetras(infoCredito.MontoTotalDelCredito.Value), false, true);
            }            
        }
        private string Frecuencia(string frecuencia)
        {
            string diaSemana = string.Empty;
            switch (frecuencia)
            {
                case "Diario":
                    diaSemana = "Diarias";
                    break;
                case "Semanal":
                    diaSemana = "Semanales";
                    break;
                case "Quincenal":
                    diaSemana = "Quincenales";
                    break;
                case "Mensual":
                    diaSemana = "Mensuales";
                    break;
            }

            return diaSemana;
        }        
    }
}
