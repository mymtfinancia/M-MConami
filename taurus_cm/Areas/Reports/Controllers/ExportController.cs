using Microsoft.AspNetCore.Mvc;
using Microsoft.CodeAnalysis.Editing;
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
            catch (FileNotFoundException)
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
                //SolicitudCreditoV infoCredito = _context.SolicitudCreditoV.Where(a => a.IdSolicitudCredito == idCredito).FirstOrDefault();
                DatosCliente informacion = _context.DatosCliente.Where(a => a.IdSolicitudCredito == idCredito).FirstOrDefault();

                if (informacion == null)
                    return NotFound();

                Document document = new Document();
                var newFile = new MemoryStream();
                string templateFile = Path.Combine(_env.ContentRootPath, "Templates\\Pagare-Plantilla.docx");

                document.LoadFromFile(templateFile);
                this.ReplaceTagPagare(document, informacion);
                document.SaveToStream(newFile, FileFormat.Docx);
                newFile.Seek(0, SeekOrigin.Begin);

                var fsr = new FileStreamResult(newFile, "application/vnd.openxmlformats-officedocument.wordprocessingml.document");
                fsr.FileDownloadName = $"Pagare_{(informacion.Cliente)}.docx";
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
                DatosCliente informacion = _context.DatosCliente.Where(a => a.IdSolicitudCredito == idCredito).FirstOrDefault();
                DatosFiador fiador = _context.DatosFiador.Where(a => a.IdCredito == idCredito).FirstOrDefault();

                if (informacion == null)
                    return NotFound();

                Document document = new Document();
                var newFile = new MemoryStream();
                string templateFile = Path.Combine(_env.ContentRootPath, "Templates\\Formato-Fianza.docx");

                document.LoadFromFile(templateFile);
                this.ReplaceTagFianza(document, informacion, fiador);
                document.SaveToStream(newFile, FileFormat.Docx);
                newFile.Seek(0, SeekOrigin.Begin);

                var fsr = new FileStreamResult(newFile, "application/vnd.openxmlformats-officedocument.wordprocessingml.document");
                fsr.FileDownloadName = $"Fianza_{(fiador.Fiador)}.docx";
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


        private void ReplaceTagPagare(Document document, DatosCliente informacion)
        {
            if (informacion != null)
            {
                string profesion = informacion.Profesion ?? "Sin profesión asignada";

                document.Replace("{cliente}", informacion.Cliente, false, true);
                document.Replace("{cedula}", informacion.Cedula, false, true);
                document.Replace("{municipio}", informacion.NombreMunicipio + "", false, true);
                document.Replace("{departamento}", (informacion.NombreDepartamento) + "", false, true);
                document.Replace("{estadocivil}", informacion.EstadoCivilDescripcion, false, true);
                document.Replace("{profesion}", profesion, false, true);

                document.Replace("{monto}", informacion.MontoTotalDelCredito?.ToString("N"), false, true);
                document.Replace("{plazo}", informacion.PlazoMeses?.ToString(), false, true);
                document.Replace("{numerocuotas}", informacion.NumeroCuotas?.ToString(), false, true);
                document.Replace("{frecuencia}", this.Frecuencia(informacion.FormaPago), false, true);
                document.Replace("{montocuota}", informacion.CuotaCalculada?.ToString("N"), false, true);
                document.Replace("{direccion}", (informacion.DireccionDomicilio) + "", false, true);

                DateTime fecha = informacion.FechaDesembolso.Value;

                string dia = fecha.Day.ToString();
                string mes = fecha.ToString("MMMM");
                string ano = fecha.Year.ToString();

                document.Replace("{dia}", dia, false, true);
                document.Replace("{mes}", mes, false, true);
                document.Replace("{año}", ano, false, true);

                DateTime fechaCreacion = DateTime.Now;

                string diaCreacion = fechaCreacion.Day.ToString();
                string mesCreacion = fechaCreacion.ToString("MMMM");
                string anoCreacion = fechaCreacion.Year.ToString();

                document.Replace("{diaCreacion}", diaCreacion, false, true);
                document.Replace("{mesCreacion}", mesCreacion, false, true);
                document.Replace("{añoCreacion}", anoCreacion, false, true);
            }
        }
        private void ReplaceTagFianza(Document document, DatosCliente informacion, DatosFiador fiador)
        {
            if (informacion != null && fiador.EsIncompleto == 0)
            {
                document.Replace("{cliente}", informacion.Cliente, false, true);
                document.Replace("{fiador}", (fiador.Fiador), false, true);
                document.Replace("{cedulafiador}", (fiador.CedulaFiador), false, true);
                document.Replace("{monto}", informacion.MontoTotalDelCredito?.ToString("N"), false, true);
                document.Replace("{numeroletras}", WordFromNumber.ConvertirMontoALetras(informacion.MontoTotalDelCredito.Value), false, true);
                document.Replace("{numeroletrasFiador}", WordFromNumber.ConvertirMontoALetras(fiador.IngresosMensualesFiador.Value), false, true);
                document.Replace("{puestoFiador}", (fiador.PuestoFiador), false, true);
                document.Replace("{lugartrabjoFiador}", (fiador.LugarTrabajoFiador), false, true);
                document.Replace("{direccionDomiciliarFiador}", fiador.DireccionDomiciliarFiador, false, true);
                document.Replace("{estadoCivil}", fiador.EstadoCivilFiador, false, true);
                document.Replace("{municipio}", fiador.EstadoCivilFiador, false, true);
                DateTime fechaCreacion = DateTime.Now;

                string diaCreacion = fechaCreacion.Day.ToString();
                string mesCreacion = fechaCreacion.ToString("MMMM");
                string anoCreacion = fechaCreacion.Year.ToString();

                document.Replace("{diaCreacion}", diaCreacion, false, true);
                document.Replace("{mesCreacion}", mesCreacion, false, true);
                document.Replace("{añoCreacion}", anoCreacion, false, true);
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
