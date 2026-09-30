using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Razor.Language.Intermediate;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using OfficeOpenXml.Table;
using System.Data;
using System.Linq;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Helpers;
using taurus_cm.Utils;
using taurus_data.Constants;
using taurus_data.Interfaces;
using taurus_data.Models.Database;
using taurus_data.Models.ModelDTO;
using taurus_data.Repositories.Reports;

namespace taurus_cm.Areas.Reports.Controllers
{
    [SecurityFilter(actionName: "")]
    [Area("Reports")]
    public class ExcelController : BaseController
    {
        private readonly credit_managerContext _context;
        private readonly IApplicationUser _applicationUser;

        public ExcelController(credit_managerContext context, IHttpContextAccessor accessor, IConfiguration configuration, IApplicationUser applicationUser) : base(accessor, configuration)
        {
            _context = context;
            _applicationUser = applicationUser;
        }

        public async Task<IActionResult> CreditoIndicadoresPorPromotorAsync(string sucursal , string gestores,DateTime fechaIndicador)
        {
            if (ReporteCierreHelper.EstaEnVentanaCierreIndicadores(DateTime.Now))
                return StatusCode(StatusCodes.Status423Locked, ReporteCierreHelper.MensajeBloqueoIndicadores);

            //generar metas actuales y guardar en la tabla
            await _context.Procedures.IndicadoresPromotorAsync();

            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();

            //pasando de una cadena de caracteres a una lista de enteros
            List<int> listaGestores = new();
            if (!string.IsNullOrEmpty(gestores))
            {
                listaGestores = gestores
                    .Split(",", StringSplitOptions.RemoveEmptyEntries)
                    .Select(id => int.Parse(id))
                    .ToList();
            }

            List<IndicadoresColaborador> indicadoresSinSupervisor = new();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();
            var data = await _context.IndicadoresColaborador.Where(d => d.FechaCreacion == fechaIndicador.Date && listaGestores.Contains(d.IdAnalista.Value)).ToListAsync();

            var dataSucursal = await _context.Procedures.IndicadoresPorSucursalAsync(gestores, fechaIndicador.Date);

            var dataSupervisor = await _context.Procedures.IndicadoresPorSupervisorAsync(gestores, fechaIndicador.Date);

            List<IndicadoresGlobalesResult> dataGlobal = null;
            // TODO: restriccion manual
            if (!(usuarioLogeado.Puesto == (int)EnumPuestos.GerenteGeneral || usuarioLogeado.Puesto == (int)EnumPuestos.SuperAdministrador))
            {
                if(usuarioLogeado.Puesto  == (int)EnumPuestos.GerenteRegional){
                    var nombresSucursales = sucursalesAsignadas.Select(s => s.Nombre).ToList();

                    data = data.Where(a => nombresSucursales.Contains(a.Sucursal)).ToList();
                    dataSucursal = dataSucursal.Where(a => nombresSucursales.Contains(a.Sucursal)).ToList();
                    dataSupervisor = dataSupervisor.Where(a => nombresSucursales.Contains(a.Sucursal)).ToList();
                }
                else if (usuarioLogeado.Puesto == (int)EnumPuestos.SupervisorDeCreditos
                    || usuarioLogeado.Puesto == (int)EnumPuestos.Desembolsador
                    || usuarioLogeado.Puesto == (int)EnumPuestos.GerenteOperativa
                    || usuarioLogeado.Puesto == (int)EnumPuestos.Cajero)
                {
                    //Aplicar restriccion por sucursal.
                    data = data.Where(a => a.Sucursal.Equals(usuarioLogeado.NombreSucursal)).ToList();
                    dataSucursal = dataSucursal.Where(a => a.Sucursal.Equals(usuarioLogeado.NombreSucursal)).ToList();
                    dataSupervisor = dataSupervisor.Where(a => a.Sucursal.Equals(usuarioLogeado.NombreSucursal)).ToList();
                }
                else
                {
                    //Solo puede ver su cartera.
                    string promotor = (usuarioLogeado.Nombres + usuarioLogeado.Apellidos).Replace(" ", "");
                    data = data.Where(a => a.Analista.Replace(" ", "").Equals(promotor)).ToList();
                    dataSucursal = dataSucursal.Where(a => a.Sucursal.Equals(usuarioLogeado.NombreSucursal)).ToList();
                }
            }
            else
            {
                // Solo si es Gerente General o SuperAdministrador
                var gestoresSinSupervisor = await _context.DatosGeneralesColaboradorV
                    .Where(s => s.Puesto == (int)EnumPuestos.OficialDeCredito && s.Estado.Value && s.Idsupervisor == null)
                    .Select(s => s.Id)
                    .ToListAsync();

                indicadoresSinSupervisor = await _context.IndicadoresColaborador
                    .Where(d => d.FechaCreacion == DateTime.Now.Date &&
                                d.IdAnalista.HasValue &&
                                gestoresSinSupervisor.Contains(d.IdAnalista.Value))
                    .ToListAsync();

                 dataGlobal = await _context.Procedures.IndicadoresGlobalesAsync(gestores, fechaIndicador.Date);
            }
            //filtrando data por sucursal
            if (sucursal != "0")
            {
                data = data.Where(d => d.Sucursal.Equals(sucursal)).ToList();
                dataSucursal = dataSucursal.Where(a => a.Sucursal.Equals(sucursal)).ToList();
                dataSupervisor = dataSupervisor.Where(a => a.Sucursal.Equals(sucursal)).ToList();
            }

            var idsAnalistas = data.Select(d => d.IdAnalista).Distinct().ToList();

            var supervisores = await _context.GrupoSupervisoresV
                .Where(c => idsAnalistas.Contains(c.IdGestor))
                .ToListAsync();

            var indicadoresFinales = (
                from d in data
                join s in supervisores on d.IdAnalista equals s.IdGestor
                select new IndicadorSupervisorDTO
                {
                    IdSupervisor = s.IdSupervisor,
                    NombreSupervisor = s.NombreSupervisor,
                    IdAnalista = s.IdGestor,
                    Analista = d.Analista,
                    Sucursal = d.Sucursal,
                    ClientesTotales = d.ClientesTotales,
                    PrestamosTotales = d.PrestamosTotales,
                    SaldoCartera = d.SaldoCartera,
                    MontoRecuperadoMes = d.MontoRecuperadoMes,
                    ClientesEnMora = d.ClientesEnMora,
                    MoraTotal = d.MoraTotal,
                    PorEnmora = d.PorEnmora,
                    NumClienteMoraVigente = d.NumClienteMoraVigente,
                    MoraVigente = d.MoraVigente,
                    PorMoraVigente = d.PorMoraVigente,
                    NumClienteMoraVencida = d.NumClienteMoraVencida,
                    MoraVencida = d.MoraVencida,
                    PorMoraVencida = d.PorMoraVencida,
                    ClienteAlDia = d.ClienteAlDia,
                    ClienteAdelantados = d.ClienteAdelantados,
                    PorClienteAlDia = d.PorClienteAlDia,
                    CreditoPromedio = d.CreditoPromedio,
                    FechaCreacion = d.FechaCreacion,
                    FechaHoraCreacion = d.FechaHoraCreacion
                }).OrderBy(i => i.NombreSupervisor)  
                    .ThenBy(i => i.Sucursal)               
                    .ThenBy(i => i.Analista)               
                    .ToList();

            using var package = new ExcelPackage();
            using ExcelWorksheet sheet = package.Workbook.Worksheets.Add("Indicadores");
            using ExcelWorksheet sheet2 = package.Workbook.Worksheets.Add("Supervisores");
            using ExcelWorksheet sheet3 = package.Workbook.Worksheets.Add("Sucursal");

            sheet.Cells["A2"].Value = $"INDICADORES POR PROMOTOR - FECHA INDICADOR: {fechaIndicador.Date:dd/MM/yyy}";

            string lastSupervisor = null;
            foreach (var item in indicadoresFinales)
            {
                if (item.NombreSupervisor == lastSupervisor) {
                    item.NombreSupervisor = "";
                    item.IdSupervisor = null;
                }
                else
                    lastSupervisor = item.NombreSupervisor;
            }

            // Solo si hay indicadores sin supervisor
            if (indicadoresSinSupervisor.Any())
            {
                var sheet4 = package.Workbook.Worksheets.Add("CreditosPersonales");

                sheet4.Cells["A2"].Value = $"CRÉDITOS PERSONALES - FECHA INDICADOR: {fechaIndicador.Date:dd/MM/yyyy}";

                var range4 = sheet4.Cells["A4"].LoadFromCollection(indicadoresSinSupervisor, true, TableStyles.Light20);
                var table4 = sheet4.Tables.FirstOrDefault();

                int[] integerColumns4 = new[] { 4, 5, 8, 11, 14, 17, 18 };
                int[] numberColumns4 = new[] {6,7,9,12,15,20 };
                int[] porcentage4 = new[] { 10,13,16,19};
                int[] dateColumns4 = new[] { 21 };
                int[] dateColumnsHours4 = new[] { 23};

                // Formatos (usa los mismos que en la hoja principal)
                if (table4 is not null)
                {
                    table4.ShowTotal = true;
                    ExcelHelper.SetColumnsFormat(sheet4, table4, integerColumns4, ExcelHelper.NUMBER_PRECISION_0_FORMAT, RowFunctions.Sum);
                    ExcelHelper.SetColumnsFormat(sheet4, table4, numberColumns4, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                    ExcelHelper.SetColumnsFormat(sheet4, table4, porcentage4, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.None);
                    ExcelHelper.SetColumnsFormat(sheet4, table4, dateColumns4, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
                    ExcelHelper.SetColumnsFormat(sheet4, table4, dateColumnsHours4, ExcelHelper.HOURS_FORMAT, RowFunctions.None);
                }

                // Ajustar columnas
                range4.AutoFitColumns();
            }

            if (dataGlobal != null)
            {
                var sheet5 = package.Workbook.Worksheets.Add("Estadisticas Globales");

                sheet5.Cells["A2"].Value = $"ESTADISTICAS DE EMPRESA M&MT-FINANCIA: {fechaIndicador.Date:dd/MM/yyyy}";

                var range5 = sheet5.Cells["A4"].LoadFromCollection(dataGlobal, true, TableStyles.Light20);
                var table5 = sheet5.Tables.FirstOrDefault();

                int[] integerColumns5 = new[] { 2,3,4,7,10,13,16,17};
                int[] numberColumns5 = new[] { 5,6,8,9,11,12,14,15,18,19};
                int[] dateColumns5 = new[] { 1 };

                // Formatos (usa los mismos que en la hoja principal)
                if (table5 is not null)
                {
                    table5.ShowTotal = true;
                    ExcelHelper.SetColumnsFormat(sheet5, table5, integerColumns5, ExcelHelper.NUMBER_PRECISION_0_FORMAT, RowFunctions.Sum);
                    ExcelHelper.SetColumnsFormat(sheet5, table5, numberColumns5, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                    ExcelHelper.SetColumnsFormat(sheet5, table5, dateColumns5, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
                }

                // Ajustar columnas
                range5.AutoFitColumns();
            }

            //Cargando tabla.
            var range = sheet.Cells["A4"].LoadFromCollection(indicadoresFinales, true, TableStyles.Light20);
            var table = sheet.Tables.FirstOrDefault();

            var range2 = sheet2.Cells["A4"].LoadFromCollection(dataSupervisor, true, TableStyles.Light20);
            var table2 = sheet2.Tables.FirstOrDefault();

            var range3 = sheet3.Cells["A4"].LoadFromCollection(dataSucursal, true, TableStyles.Light20);
            var table3 = sheet3.Tables.FirstOrDefault();

            //Columnas.
            int[] integerColumns = new[] { 6,7,10,13,16,19,20 };
            int[] numberColumns = new[] { 8,9,11,14,17,22};
            int[] porcentage = new[] { 12,15,18,21 };
            int[] dateColumns = new[] { 23};
            int[] dateColumnsHours = new[] { 24 };

            int[] integerColumns2 = new[] { 3,4,7,10,13,16,17};
            int[] porcentage2 = new[] { 9,12,15,18 };
            int[] promedio = new[] { 19 };
            int[] numberColumns2 = new[] { 5,6,8,11,14};

            int[] integerColumns3 = new[] { 2, 3, 6, 9, 12, 15, 16 };
            int[] promedio2 = new[] { 18};
            int[] numberColumns3 = new[] { 4, 5, 7, 10, 13 };

            //Formato de columnas de tabla.
            if (table is not null)
            {
                table.ShowTotal = true;
                ExcelHelper.SetColumnsFormat(sheet, table, integerColumns, ExcelHelper.NUMBER_PRECISION_0_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheet, table, numberColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheet, table, porcentage, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.None);
                ExcelHelper.SetColumnsFormat(sheet, table, dateColumns, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
                ExcelHelper.SetColumnsFormat(sheet, table, dateColumnsHours, ExcelHelper.HOURS_FORMAT, RowFunctions.None);
            }

            //Formato de columnas de tabla.
            if (table2 is not null)
            {
                table2.ShowTotal = true;
                ExcelHelper.SetColumnsFormat(sheet2, table2, integerColumns2, ExcelHelper.NUMBER_PRECISION_0_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheet2, table2, numberColumns2, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheet2, table2, porcentage2, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.None);
                ExcelHelper.SetColumnsFormat(sheet2, table2, promedio, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Average);
            }
            //Formato de columnas de tabla.
            if (table3 is not null)
            {
                table3.ShowTotal = true;
                ExcelHelper.SetColumnsFormat(sheet3, table3, integerColumns3, ExcelHelper.NUMBER_PRECISION_0_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheet3, table3, numberColumns3, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheet3, table3, promedio2, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Average);
            }
            //Ajustando todas las columnas.
            range.AutoFitColumns();
            range2.AutoFitColumns();
            range3.AutoFitColumns();
            return File(new MemoryStream(package.GetAsByteArray()), MimeType.EXCEL, $"Indicadores por Promotor {DateTime.Now:dd/MM/yyyy}.xlsx");
        }

        public async Task<IActionResult> CreditoReporteMora(string sucursal, string gestores)
        {
            if (ReporteCierreHelper.EstaEnVentanaCierreIndicadores(DateTime.Now))
                return StatusCode(StatusCodes.Status423Locked, ReporteCierreHelper.MensajeBloqueoIndicadores);

            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();
            var data = await _context.Procedures.ReporteMoraAsync(gestores);

            string promotor = (usuarioLogeado.Nombres + usuarioLogeado.Apellidos).Replace(" ", "");
            data = RestriccionesHelper.AplicarRestricciones_SP(
               data,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.Sucursal.Equals(usuarioLogeado.NombreSucursal)).ToList(),
               data => data.Where(data => sucursalesAsignadas.Select(s => s.Nombre).Contains(data.Sucursal)).ToList(),
               data => data.Where(a => a.Colaborador.Replace(" ", "").Equals(promotor)).ToList());

            //filtrando data por sucursal
            if (sucursal != "0")
            {
                data = data.Where(d => d.Sucursal.Equals(sucursal)).ToList();
            }
            using var package = new ExcelPackage();
            using ExcelWorksheet sheet = package.Workbook.Worksheets.Add("Mora");

            sheet.Cells["A2"].Value = "REPORTE DE MORA";

            //Cargando tabla.
            var range = sheet.Cells["A4"].LoadFromCollection(data, true, TableStyles.Light20);
            var table = sheet.Tables.FirstOrDefault();

            //Columnas.
            int[] numberColumns = new[] { 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22 };
            int[] dateColumns = new[] { 9, 10 };

            //Formato de columnas de tabla.
            if (table is not null)
            {
                table.ShowTotal = true;

                ExcelHelper.SetColumnsFormat(sheet, table, numberColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheet, table, dateColumns, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
            }

            //Ajustando todas las columnas.
            range.AutoFitColumns();

            return File(new MemoryStream(package.GetAsByteArray()), MimeType.EXCEL, $"Report de Mora {DateTime.Now:dd/MM/yyyy}.xlsx");

        }


        public async Task<IActionResult> Desembolsos(DateTime start, DateTime end, int? promotorId, string sucursal, bool acta,int IdDesembolsador, [FromServices] IReportsRepository _reports)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();
            if (acta)
            {
                DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                  .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();
                var actaData = await _reports.GetActaComiteAsync(start, end, sucursal, IdDesembolsador);

                using var package = new ExcelPackage();
                using ExcelWorksheet sheet = package.Workbook.Worksheets.Add("Acta de Comité");

                sheet.Cells["C1"].Value = $"ACTA DE COMITÉ DE CRÉDITO {start:dd/MM/yyyy}";
                sheet.Cells["C2"].Value = $"{start:dd/MM/yyyy} - {end:dd/MM/yyyy}";

                var result = RestriccionesHelper.AplicarRestricciones_SP(
                    actaData,
                    _applicationUser.UsuarioLogeado,
                    data => data.Where(d => d.IdSucursal == _applicationUser.UsuarioLogeado.IdSucursal).ToList(),
                    data => data.Where(a => idsSucursales.Contains(a.IdSucursal)).ToList(),
                    data => data.Where(d => d.IdOficial == _applicationUser.UsuarioLogeado.Id).ToList()
                    );

                var range = sheet.Cells["A4"].LoadFromCollection(result, true, TableStyles.Light20);
                var table = sheet.Tables.FirstOrDefault();

                if (table is not null)
                {
                    table.ShowTotal = true;
                    int[] actaNumberColumns = new[] { 7, 8, 9, 11, 12 };
                    int[] actaDateColumns = new[] { 6 };
                    ExcelHelper.SetColumnsFormat(sheet, table, actaNumberColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                    ExcelHelper.SetColumnsFormat(sheet, table, actaDateColumns, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
                }

                range.AutoFitColumns();
                return File(new MemoryStream(package.GetAsByteArray()), MimeType.EXCEL, $"Acta de Comité {start:dd/MM/yyyy} - {end:dd/MM/yyyy}.xlsx");
            }
            else
            {
                var data = await _reports.GetDesembolsosAsync(start, end, promotorId, sucursal, IdDesembolsador);

                var result = RestriccionesHelper.AplicarRestricciones_SP(
                    data,
                    _applicationUser.UsuarioLogeado,
                    data => data.Where(d => d.IdSucursal == _applicationUser.UsuarioLogeado.IdSucursal).ToList(),
                     data => data.Where(a => idsSucursales.Contains(a.IdSucursal.Value)).ToList(),
                    data => data.Where(d => d.IdOficial == _applicationUser.UsuarioLogeado.Id).ToList()
                    );

                var filteredData = result.Select(d => new
                {
                    d.CodigoCredito,
                    d.Nombres,
                    d.Apellidos,
                    d.DireccionDomicilio,
                    d.TipoCredito,
                    d.IdSucursal,
                    d.Sucursal,
                    d.IdOficial,
                    d.OficialCredito,
                    d.Capital,
                    d.MontoNc,
                    d.MontoEntregar,
                    d.OtrosGastos,
                    d.InteresDelCredito,
                    d.Plazo,
                    d.MontoCuota,
                    d.NumeroDeCuotas,
                    d.FechaDesembolso,
                    d.FechaCancelacion,
                    d.NombresElaborador,
                    d.ApellidosElaborador,
                    d.IdPromotor,
                    d.Promotor,
                    d.FechaCreacion,
                    d.EntregadoEnCaja,
                    d.ComentarioDevolucion,
                    d.IdEstado,
                    d.FechaAccion,
                    d.ModificadoPor,
                }).ToList();
                //pendientes completados
                var desemPC = filteredData.Where(d => d.IdEstado != 3 && d.IdEstado != 4).ToList();
                var desemAnulados = filteredData.Where(d => d.IdEstado == 3 || d.IdEstado == 4).ToList();

                using var package = new ExcelPackage();
                using ExcelWorksheet sheet = package.Workbook.Worksheets.Add("Desembolsos");
                using ExcelWorksheet sheet2 = package.Workbook.Worksheets.Add("Desembolsos Anulados");

                sheet.Cells["A2"].Value = "DESEMBOLSOS";
                sheet.Cells["A3"].Value = $"{start:dd/MM/yyyy} - {end:dd/MM/yyyy}";

                sheet2.Cells["A2"].Value = "DESEMBOLSOS ANULADOS";
                sheet2.Cells["A3"].Value = $"{start:dd/MM/yyyy} - {end:dd/MM/yyyy}";

                //Cargando tabla.
                var range = sheet.Cells["A5"].LoadFromCollection(desemPC, true, TableStyles.Light20);
                var table = sheet.Tables.FirstOrDefault();

                var range2 = sheet2.Cells["A5"].LoadFromCollection(desemAnulados, true, TableStyles.Light20);
                var table2 = sheet2.Tables.FirstOrDefault();

                //Columnas.
                int[] numberColumns = new[] { 10, 11, 12, 13, 14,15, 16,17 };
                int[] dateColumns = new[] { 18, 19,24,28};

                //Formato de columnas de tabla.
                if (table is not null)
                {
                    table.ShowTotal = true;

                    ExcelHelper.SetColumnsFormat(sheet, table, numberColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                    ExcelHelper.SetColumnsFormat(sheet, table, dateColumns, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
                }
                //Columnas.
                int[] numberColumns2 = new[] { 10, 11, 12, 13, 14, 15, 16, 17 };
                int[] dateColumns2 = new[] { 18, 19, 24,28 };

                //Formato de columnas de tabla.
                if (table2 is not null)
                {
                    table2.ShowTotal = true;

                    ExcelHelper.SetColumnsFormat(sheet2, table2, numberColumns2, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                    ExcelHelper.SetColumnsFormat(sheet2, table2, dateColumns2, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
                }

                //Ajustando todas las columnas.
                range.AutoFitColumns();
                range2.AutoFitColumns();
                int headerRow = range.Start.Row; // La fila del encabezado
                int headerRow2 = range2.Start.Row; 
                int columnIndex = 26; // ComentarioDevolucion

                var headerCell = sheet.Cells[headerRow, columnIndex];
                headerCell.Style.Fill.PatternType = ExcelFillStyle.Solid;
                headerCell.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.Red);
                headerCell.Style.Font.Color.SetColor(System.Drawing.Color.White);
                headerCell.Style.Font.Bold = true;

                var headerCell2 = sheet2.Cells[headerRow2, columnIndex];
                headerCell2.Style.Fill.PatternType = ExcelFillStyle.Solid;
                headerCell2.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.Red);
                headerCell2.Style.Font.Color.SetColor(System.Drawing.Color.White);
                headerCell2.Style.Font.Bold = true;
                return File(new MemoryStream(package.GetAsByteArray()), MimeType.EXCEL, $"Desembolsos {start:dd/MM/yyyy} - {end:dd/MM/yyyy}.xlsx");
            }
        }

        public async Task<IActionResult> RepCreditosPorVencer(DateTime fecInicio, DateTime fecFinal, int sucursal)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            List<CreditosProximosVencer> data = await _context.CreditosProximosVencer
                .Where(a => a.FechaCancelacion >= fecInicio && a.FechaCancelacion <= fecFinal)
                .OrderBy(a => a.FechaCancelacion)
                .ToListAsync();

            data = RestriccionesHelper.AplicarRestricciones_SP(
               data,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal).ToList(),
                data => data.Where(a => idsSucursales.Contains(a.IdSucursal.Value)).ToList(),
               data => data = data.Where(a => a.IdPromotor == usuarioLogeado.Id).ToList());

            if (sucursal != 0)
            {
                data = data.Where(a => a.IdSucursal == sucursal).ToList();
            }
            using var package = new ExcelPackage();
            using ExcelWorksheet sheet = package.Workbook.Worksheets.Add("Creditos_Por_Vencer");

            sheet.Cells["A2"].Value = "CREDITOS POR VENCER";
            sheet.Cells["C1"].Value = "Rango seleccionado";
            sheet.Cells["C2"].Value = $"{fecInicio:dd/MM/yyyy} - {fecFinal:dd/MM/yyyy}";

            //Cargando tabla.
            var range = sheet.Cells["A4"].LoadFromCollection(data, true, TableStyles.Light20);
            var table = sheet.Tables.FirstOrDefault();

            //Formato de columnas de tabla.
            if (table is not null)
            {
                //Columnas para sumatoria
                int[] numberColumns = new[] { 8, 10, 11 };
                int[] dateColumns = new[] { 14, 15 };
                table.ShowTotal = true;

                ExcelHelper.SetColumnsFormat(sheet, table, numberColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheet, table, dateColumns, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
            }

            //Ajustando todas las columnas.
            range.AutoFitColumns();
            return File(new MemoryStream(package.GetAsByteArray()), MimeType.EXCEL, $"Reporte_Creditos_Por_Vencer {DateTime.Now}.xlsx");

        }

        public async Task<IActionResult> RepHistPagos(DateTime fecInicio, DateTime fecFinal, int sucursal, int IdOficial)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            IQueryable<HistorialPagosCompleto> data = _context.HistorialPagosCompleto;
            data = data.Where(a => a.Fecha.Date >= fecInicio.Date && a.Fecha.Date <= fecFinal.Date);

            data = RestriccionesHelper.AplicarRestricciones(
               data,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal),
               data => data.Where(a => idsSucursales.Contains(a.IdSucursal.Value)),
               data => data.Where(a => a.IdPromotor == usuarioLogeado.Id));

            if (sucursal != 0)
            {
                data = data.Where(a => a.IdSucursal == sucursal);
            }
            if (IdOficial != 0)
            {
                data = data.Where(a => a.IdPromotor == IdOficial);
            }
            data = data.OrderBy(a => a.Id);

            using var package = new ExcelPackage();
            using ExcelWorksheet sheet = package.Workbook.Worksheets.Add("Pagos_Normales");
            using ExcelWorksheet sheetNc = package.Workbook.Worksheets.Add("Pagos_NC");

            sheet.Cells["A2"].Value = "PAGOS NORMALES";
            sheet.Cells["C1"].Value = "Rango seleccionado";
            sheet.Cells["C2"].Value = $"{fecInicio:dd/MM/yyyy} - {fecFinal:dd/MM/yyyy}";

            sheetNc.Cells["A2"].Value = "PAGOS NC";
            sheetNc.Cells["C1"].Value = "Rango seleccionado";
            sheetNc.Cells["C2"].Value = $"{fecInicio:dd/MM/yyyy} - {fecFinal:dd/MM/yyyy}";

            //Cargando tabla.
            var range = sheet.Cells["A4"].LoadFromCollection(data.Where(a => a.TipoDePago.Equals("Normal")).ToList(), true, TableStyles.Light20);
            var table = sheet.Tables.FirstOrDefault();

            var rangeNc = sheetNc.Cells["A4"].LoadFromCollection(data.Where(a => a.TipoDePago.Equals("NC")).ToList(), true, TableStyles.Light20);
            var tableNc = sheetNc.Tables.FirstOrDefault();

            //Columnas para sumatoria
            int[] numberColumns = new[] { 14, 15, 16, 17, 18, 19, 20, 22 };
            int[] dateColumns = new[] { 9, 10, 23 };
            int[] hourColumns = new[] { 11 };

            //Formato de columnas de tabla.
            if (table is not null)
            {
                table.ShowTotal = true;

                ExcelHelper.SetColumnsFormat(sheet, table, numberColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheet, table, dateColumns, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
                ExcelHelper.SetColumnsFormat(sheet, table, hourColumns, ExcelHelper.HOURS_FORMAT, RowFunctions.None);
            }
            if (tableNc is not null)
            {
                tableNc.ShowTotal = true;

                ExcelHelper.SetColumnsFormat(sheetNc, tableNc, numberColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheetNc, tableNc, dateColumns, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
                ExcelHelper.SetColumnsFormat(sheetNc, tableNc, hourColumns, ExcelHelper.HOURS_FORMAT, RowFunctions.None);
            }

            //Ajustando todas las columnas.
            range.AutoFitColumns();
            rangeNc.AutoFitColumns();

            return File(new MemoryStream(package.GetAsByteArray()), MimeType.EXCEL, $"Reporte_Historial_Pagos {DateTime.Now}.xlsx");

        }
        public async Task<IActionResult> RepHistPagosNC(DateTime fecInicio, DateTime fecFinal)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();


            List<HistorialPagosNc> data = await _context.HistorialPagosNc
                .Where(a => a.Fecha.Date >= fecInicio.Date && a.Fecha.Date <= fecFinal.Date)
                .OrderBy(a => a.Id)
                .ToListAsync();

            data = RestriccionesHelper.AplicarRestricciones_SP(
               data,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal).ToList(),
                data => data.Where(a => idsSucursales.Contains(a.IdSucursal.Value)).ToList(),
               data => data.Where(a => a.IdPromotor == usuarioLogeado.Id).ToList());

            using var package = new ExcelPackage();
            using ExcelWorksheet sheet = package.Workbook.Worksheets.Add("Historial_PagosNC");

            sheet.Cells["A2"].Value = "HISTORIAL DE PAGOS DE NOTAS DE CREDITO";
            sheet.Cells["C1"].Value = "Rango seleccionado";
            sheet.Cells["C2"].Value = $"{fecInicio:dd/MM/yyyy} - {fecFinal:dd/MM/yyyy}";

            //Cargando tabla.
            var range = sheet.Cells["A4"].LoadFromCollection(data, true, TableStyles.Light20);
            var table = sheet.Tables.FirstOrDefault();

            //Formato de columnas de tabla.
            if (table is not null)
            {
                //Columnas para sumatoria
                int[] numberColumns = new[] { 14, 15, 16, 17, 18, 19, 20, 22 };
                int[] dateColumns = new[] { 9, 10, 23 };
                int[] hourColumns = new[] { 11 };
                table.ShowTotal = true;

                ExcelHelper.SetColumnsFormat(sheet, table, numberColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheet, table, dateColumns, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
                ExcelHelper.SetColumnsFormat(sheet, table, hourColumns, ExcelHelper.HOURS_FORMAT, RowFunctions.None);
            }

            //Ajustando todas las columnas.
            range.AutoFitColumns();
            return File(new MemoryStream(package.GetAsByteArray()), MimeType.EXCEL, $"Reporte_Historial_Pagos_NotaDeCredito {DateTime.Now}.xlsx");

        }
        public async Task<IActionResult> RepClientes(DateTime? fecInicio, DateTime? fecFinal, string estado, int idOficialCredito,int idSucursal, int? estadoCartera = null, int clasificacionCreditoId = 0)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();
            var model = _context.Clientes
            .Where(c => estadoCartera == null || c.IdEstadoEnCartera == estadoCartera)
            .Select(a => new
            {
                a.IdCliente,
                a.Cliente,
                a.Cedula,
                a.IdPromotor,
                a.Promotor,
                a.IdSucursal,
                a.Sucursal,
                a.Celular,
                a.EstadoDelCliente,
                a.EstadoEnCartera,
                a.ClasificacionId,
                a.Clasificacion,
                a.NumeroDeCiclos,
                a.DireccionDomicilio,
                a.DireccionNegocio,
                a.BarrioComarca,
                a.ActividadEconomica,
                a.TipoNegocio,

                // Información del último crédito
                a.MontoTotalDelCredito,
                a.Plazo,
                a.FormaDePago,
                a.Tasa,
                a.Capital,
                a.EstadoCancelacion,
                a.SaldoCliente,
                a.DiasDeVencimiento,
                a.FechaDesembolso,
                a.FechaVencimiento,
                a.DateFecCancelacion
            });

            model = RestriccionesHelper.AplicarRestricciones(
               model,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal),
                data => data.Where(a => idsSucursales.Contains(a.IdSucursal)),
               data => data.Where(a => a.IdPromotor == usuarioLogeado.Id));

            if (idSucursal != 0)
            {
                model = model.Where(a => a.IdSucursal == idSucursal);
            }
            if (!string.IsNullOrEmpty(estado))
            {
                model = model.Where(a => a.EstadoDelCliente.Equals(estado));
            }
            if (idOficialCredito > 0)
            {
                model = model.Where(a => a.IdPromotor == idOficialCredito);
            }
            if (clasificacionCreditoId > 0)
            {
                model = model.Where(a => a.ClasificacionId == clasificacionCreditoId);
            }
            if (fecInicio != null && fecFinal != null)
            {
                model = model.Where(a => a.DateFecCancelacion.HasValue
                    && a.DateFecCancelacion.Value.Date >= fecInicio.Value.Date && a.DateFecCancelacion.Value.Date <= fecFinal.Value.Date);
            }

            using var package = new ExcelPackage();
            using ExcelWorksheet sheet = package.Workbook.Worksheets.Add($"Clientes {estado}");

            sheet.Cells["B2"].Value = $"REPORTE DE CLIENTES - GENERADO EL {DateTime.Now:dd/MM/yyyy hh:mm tt}";

            //Cargando tabla.
            var range = sheet.Cells["A4"].LoadFromCollection(model.OrderBy(a => a.Cliente).ToList(), true, TableStyles.Light20);
            var table = sheet.Tables.FirstOrDefault();

            //Formato de columnas de tabla.
            if (table is not null)
            {
                int[] numberColumns = new[]
                {
                    19,23,25
                };


                int[] dateColumns = new[]
                {
                    27, // FechaDesembolso
                    28, // FechaVencimiento
                    29  // DateFecCancelacion
                };

                table.ShowTotal = true;

                ExcelHelper.SetColumnsFormat(sheet, table, numberColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheet, table, dateColumns, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
            }

            //Ajustando todas las columnas.
            range.AutoFitColumns();
            return File(new MemoryStream(package.GetAsByteArray()), MimeType.EXCEL, $"Reporte_Clientes {estado} {DateTime.Now}.xlsx");
        }
        public async Task<IActionResult> RepClientesCreditos()
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();
            IQueryable<CreditosPorClienteV> data = _context.CreditosPorClienteV;

            data = RestriccionesHelper.AplicarRestricciones(
               data,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal),
               data => data.Where(a => idsSucursales.Contains(a.IdSucursal)),
               data => data.Where(a => a.IdPromotor == usuarioLogeado.Id));

            using var package = new ExcelPackage();
            using ExcelWorksheet sheet = package.Workbook.Worksheets.Add("Clientes");

            sheet.Cells["B2"].Value = $"REPORTE DE CARTERA - GENERADO EL {DateTime.Now:dd/MM/yyyy hh:mm tt}";

            //Cargando tabla.
            var range = sheet.Cells["A4"].LoadFromCollection(data.OrderBy(a => a.Nombres).ToList(), true, TableStyles.Light20);
            var table = sheet.Tables.FirstOrDefault();

            //Formato de columnas de tabla.
            if (table is not null)
            {
                //Columnas para sumatoria
                int[] numberColumns = new[] { 11, 12, 13, 17, 18, 19, 20, 21 };
                int[] dateColumns = new[] { 22, 23, 24 };
                table.ShowTotal = true;

                ExcelHelper.SetColumnsFormat(sheet, table, numberColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheet, table, dateColumns, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
            }

            //Ajustando todas las columnas.
            range.AutoFitColumns();
            return File(new MemoryStream(package.GetAsByteArray()), MimeType.EXCEL, $"Reporte_Clientes {DateTime.Now}.xlsx");
        }

        public async Task<IActionResult> RepRutaTrabajo(int IdPromotor, int IdEstado, int idSucursal)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            var usuarioLogeado = await _context.DatosGeneralesColaboradorV
            .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower()))
            .FirstOrDefaultAsync();

            List<RutaTrabajo> data = await _context.RutaTrabajo
                .OrderBy(a => a.Cliente)
                 .ToListAsync();
            // TODO: restriccion manual
            if (!(usuarioLogeado.Puesto == (int)EnumPuestos.GerenteGeneral || usuarioLogeado.Puesto == (int)EnumPuestos.SuperAdministrador))
            {
                if (usuarioLogeado.Puesto == (int)EnumPuestos.GerenteRegional)
                {
                    data = data.Where(a => idsSucursales.Contains(a.IdSucursal.Value)).ToList();
                }
                else if (usuarioLogeado.Puesto == (int)EnumPuestos.SupervisorDeCreditos
                    || usuarioLogeado.Puesto == (int)EnumPuestos.Desembolsador
                    || usuarioLogeado.Puesto == (int)EnumPuestos.GerenteOperativa
                    || usuarioLogeado.Puesto == (int)EnumPuestos.Cajero)
                {
                    //Aplicar restriccion por sucursal.
                    data = data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal).ToList();
                }
                else
                {
                    //Solo puede ver su cartera.
                    data =  data.Where(a => a.IdPromotor == usuarioLogeado.Id).ToList();
                }
            }

            if (idSucursal != 0)
                data = data.Where(a => a.IdSucursal == idSucursal).ToList();
            if (IdPromotor > 0)
                data = data.Where(a => a.IdPromotor == IdPromotor).ToList();
            if (IdEstado > 0)
                data = data.Where(a => a.IdEstadoEnRuta == IdEstado).ToList();

            using var package = new ExcelPackage();
            using ExcelWorksheet sheet = package.Workbook.Worksheets.Add("Clientes");

            sheet.Cells["B1"].Value = (ViewData[this.SecurityKey] as SecurityFilterModel).PerfilEmpresa.NombreEmpresa;
            sheet.Cells["C1"].Value = $"REPORTE DE RUTA - GENERADO EL {DateTime.Now:dd/MM/yyyy hh:mm tt}";
            sheet.Cells["C2"].Value = $"TOTAL DE CLIENTES: {data.Count}";

            //Cargando tabla.
            var range = sheet.Cells["A4"].LoadFromCollection(data, true, TableStyles.Light20);
            var table = sheet.Tables.FirstOrDefault();

            if (table is not null)
            {
                //Columnas para sumatoria
                int[] numberColumns = new[] { 8, 10 };
                int[] dateColumns = new[] { 6,9 };
                table.ShowTotal = true;

                ExcelHelper.SetColumnsFormat(sheet, table, numberColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheet, table, dateColumns, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
            }

            //Ajustando todas las columnas.
            range.AutoFitColumns();
            return File(new MemoryStream(package.GetAsByteArray()), MimeType.EXCEL, $"Reporte_Rutas {DateTime.Now}.xlsx");
        }

        public async Task<IActionResult> RecPorEstadoCredito(DateTime fecInicio, DateTime fecFinal, int idAnalista = 0, int idSucursal = 0)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                 .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();
            List<RecuperacionPorEstadoResult> model = await _context.Procedures.RecuperacionPorEstadoAsync(fecInicio, fecFinal, idAnalista, idSucursal);

            model = RestriccionesHelper.AplicarRestricciones_SP(
               model,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal).ToList(),
                data => data.Where(a => idsSucursales.Contains(a.IdSucursal)).ToList(),
               data => data.Where(a => a.IdOficialCred == usuarioLogeado.Id).ToList());

            using var package = new ExcelPackage();
            using ExcelWorksheet sheet = package.Workbook.Worksheets.Add("Datos");

            sheet.Cells["C1"].Value = (ViewData[this.SecurityKey] as SecurityFilterModel).PerfilEmpresa.NombreEmpresa;
            sheet.Cells["C2"].Value = $"RECUPERACIONES POR ESTADO DE CREDITO - GENERADO EL {DateTime.Now:dd/MM/yyyy hh:mm tt}";

            //Cargando tabla.
            var range = sheet.Cells["A4"].LoadFromCollection(model, true, TableStyles.Light20);
            var table = sheet.Tables.FirstOrDefault();

            if (table is not null)
            {
                //Columnas para sumatoria
                int[] numberColumns = new[] { 5, 6, 7, 8, 9 };
                table.ShowTotal = true;

                ExcelHelper.SetColumnsFormat(sheet, table, numberColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
            }

            //Ajustando todas las columnas.
            range.AutoFitColumns();
            return File(new MemoryStream(package.GetAsByteArray()), MimeType.EXCEL, $"Reporte_Recuperaciones {DateTime.Now}.xlsx");
        }
        public async Task<IActionResult> RecPorPromotor(DateTime fecInicio, DateTime fecFinal, int idAnalista = 0, int idSucursal = 0)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                 .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            List<RecuperacionesGestorResult> model = await _context.Procedures.RecuperacionesGestorAsync(fecInicio, fecFinal);

            model = RestriccionesHelper.AplicarRestricciones_SP(
               model,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal).ToList(),
                data => data.Where(a => idsSucursales.Contains(a.IdSucursal)).ToList(),
               data => data.Where(a => a.IdPromotor == usuarioLogeado.Id).ToList());

            if (idSucursal > 0)
            {
                model = model.Where(a => a.IdSucursal == idSucursal).ToList();
            }
            if (idAnalista > 0)
            {
                model = model.Where(a => a.IdPromotor == idAnalista).ToList();
            }

            using var package = new ExcelPackage();
            using ExcelWorksheet sheet = package.Workbook.Worksheets.Add("Datos");

            sheet.Cells["C1"].Value = (ViewData[this.SecurityKey] as SecurityFilterModel).PerfilEmpresa.NombreEmpresa;
            sheet.Cells["C2"].Value = $"RECUPERACIONES POR GESTOR DE CREDITO - GENERADO EL {DateTime.Now:dd/MM/yyyy hh:mm tt}";

            //Cargando tabla.
            var range = sheet.Cells["A4"].LoadFromCollection(model, true, TableStyles.Light20);
            var table = sheet.Tables.FirstOrDefault();

            if (table is not null)
            {
                //Columnas para sumatoria
                int[] numberColumns = new[] { 5, 6, 7, 8, 9 };
                table.ShowTotal = true;

                ExcelHelper.SetColumnsFormat(sheet, table, numberColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
            }

            //Ajustando todas las columnas.
            range.AutoFitColumns();
            return File(new MemoryStream(package.GetAsByteArray()), MimeType.EXCEL, $"Reporte_Recuperaciones {DateTime.Now}.xlsx");
        }

        public async Task<IActionResult> RepResumenMes(DateTime fecInicio, DateTime fecFinal, int idOficialCredito,int idSucursal)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            var usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower()))
                .FirstOrDefaultAsync();

            var sqlParameters = new[]
            {
                new Microsoft.Data.SqlClient.SqlParameter
                {
                    ParameterName = "Start",
                    Value = fecInicio,
                    SqlDbType = System.Data.SqlDbType.Date
                },
                new Microsoft.Data.SqlClient.SqlParameter
                {
                    ParameterName = "End",
                    Value = fecFinal,
                    SqlDbType = System.Data.SqlDbType.Date
                }
            };
            var result = await _context.SqlQueryAsync<InformeDelMesResult>("EXEC Reporte.InformeDelMes @Start, @End", sqlParameters);

            // Separar cancelados (IdGrupo == 3)
            var creditosCancelados = result.Where(r => r.IdGrupo == 3).ToList();

            // TODO: restriccion manual
            if (!(usuarioLogeado.Puesto == (int)EnumPuestos.GerenteGeneral || usuarioLogeado.Puesto == (int)EnumPuestos.SuperAdministrador))
            {
                if(usuarioLogeado.Puesto == (int)EnumPuestos.GerenteRegional)
                {
                    result = result.Where(a => idsSucursales.Contains(a.IdSucursal)).ToList();
                    creditosCancelados = creditosCancelados.Where(c => idsSucursales.Contains(c.IdSucursal)).ToList();
                }
                else if (usuarioLogeado.Puesto == (int)EnumPuestos.SupervisorDeCreditos
                    || usuarioLogeado.Puesto == (int)EnumPuestos.Desembolsador
                    || usuarioLogeado.Puesto == (int)EnumPuestos.GerenteOperativa
                    || usuarioLogeado.Puesto == (int)EnumPuestos.Cajero
                    )
                {
                    result = result.Where(a => a.IdSucursal == usuarioLogeado.Sucursal).ToList();
                }
                else
                {
                    result = result.Where(a => a.IdPromotor == usuarioLogeado.Id).ToList();
                    creditosCancelados = creditosCancelados.Where(c => c.IdOficial == usuarioLogeado.Id).ToList();
                }
            }

            result.RemoveAll(r => r.IdGrupo == 3); // Eliminar cancelados del result original

            if (idOficialCredito > 0)
            {
                result = result.Where(a => a.IdPromotor == idOficialCredito).ToList();
                creditosCancelados = creditosCancelados.Where(c => c.IdOficial == idOficialCredito).ToList();
            }

            if (idSucursal != 0)
            {
                result = result.Where(a => a.IdSucursal == idSucursal).ToList();
                creditosCancelados = creditosCancelados.Where(c => c.IdSucursal == idSucursal).ToList();
            }

            // Agregar cancelados filtrados nuevamente
            result.AddRange(creditosCancelados);

            using var package = new ExcelPackage();
            using ExcelWorksheet sheet1 = package.Workbook.Worksheets.Add("Total_Clientes");
            using ExcelWorksheet sheet2 = package.Workbook.Worksheets.Add("Nuevos");
            using ExcelWorksheet sheet3 = package.Workbook.Worksheets.Add("Cancelados");
            using ExcelWorksheet sheet4 = package.Workbook.Worksheets.Add("Renovados");
            using ExcelWorksheet sheet5 = package.Workbook.Worksheets.Add("Reactivados");

            sheet1.Cells["C1"].Value = (ViewData[this.SecurityKey] as SecurityFilterModel).PerfilEmpresa.NombreEmpresa;
            sheet1.Cells["C2"].Value = $"REPORTE DE RESUMEN DE CARTERA - GENERADO EL {DateTime.Now:dd/MM/yyyy hh:mm tt}";

            //Cargando tabla.
            var range1 = sheet1.Cells["A4"].LoadFromCollection(result.Where(a => a.IdGrupo == 1).ToList(), true, TableStyles.Light20);
            var table1 = sheet1.Tables.FirstOrDefault();

            var range2 = sheet2.Cells["A1"].LoadFromCollection(result.Where(a => a.IdGrupo == 2).ToList(), true, TableStyles.Light20);
            var table2 = sheet2.Tables.FirstOrDefault();

            var range3 = sheet3.Cells["A1"].LoadFromCollection(result.Where(a => a.IdGrupo == 3).ToList(), true, TableStyles.Light20);
            var table3 = sheet3.Tables.FirstOrDefault();

            var range4 = sheet4.Cells["A1"].LoadFromCollection(result.Where(a => a.IdGrupo == 4).ToList(), true, TableStyles.Light20);
            var table4 = sheet4.Tables.FirstOrDefault();

            var range5 = sheet5.Cells["A1"].LoadFromCollection(result.Where(a => a.IdGrupo == 5).ToList(), true, TableStyles.Light20);
            var table5 = sheet5.Tables.FirstOrDefault();

            //Columnas para sumatoria
            int[] numberColumns = new[] { 9, 10, 11, 18, 19, 25, 26 };
            int[] dateColumns = new[] { 20, 21, 22, 23, 35 };

            if (table1 is not null)
            {
                table1.ShowTotal = true;
                ExcelHelper.SetColumnsFormat(sheet1, table1, numberColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheet1, table1, dateColumns, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
            }

            if (table2 is not null)
            {
                table2.ShowTotal = true;
                ExcelHelper.SetColumnsFormat(sheet2, table2, numberColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheet2, table2, dateColumns, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
            }

            if (table3 is not null)
            {
                table3.ShowTotal = true;
                ExcelHelper.SetColumnsFormat(sheet3, table3, numberColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheet3, table3, dateColumns, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
            }

            if (table4 is not null)
            {
                table4.ShowTotal = true;
                ExcelHelper.SetColumnsFormat(sheet4, table4, numberColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheet4, table4, dateColumns, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
            }
            if (table5 is not null)
            {
                table5.ShowTotal = true;
                ExcelHelper.SetColumnsFormat(sheet5, table5, numberColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheet5, table5, dateColumns, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
            }

            //Ajustando todas las columnas.
            range1.AutoFitColumns();
            range2.AutoFitColumns();
            range3.AutoFitColumns();
            range4.AutoFitColumns();

            return File(new MemoryStream(package.GetAsByteArray()), MimeType.EXCEL, $"Resumen_Cartera {DateTime.Now}.xlsx");
        }
        public async Task<IActionResult> RepPagosAnulados(DateTime fecInicio, DateTime fecFinal)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            var data = await _context.HistAnulacionPagoV
                             .Where(a => a.FechaAnulacion.Date >= fecInicio && a.FechaAnulacion.Date <= fecFinal.Date)
                             .OrderBy(a => a.Id)
                             .Select(a => new
                             {
                                 a.IdGestion,
                                 a.CodigoCredito,
                                 a.NombreCliente,
                                 a.MontoRecibido,
                                 a.SaldoActual,
                                 a.MontoFavor,
                                 a.MontoMora,
                                 a.DistPrincipal,
                                 a.DistInteres,
                                 a.DistSeguro,
                                 a.CreadoEn,
                                 AnuladoPor = a.NombreUsuario,
                                 a.SaldoAnterior,
                                 a.FechaAnulacion,
                                 a.RazonAnulacion
                             })
                             .ToListAsync();
            using var package = new ExcelPackage();
            using ExcelWorksheet sheet = package.Workbook.Worksheets.Add("Pagos_Anulados");
            sheet.Cells["A2"].Value = "PAGOS ANULADOS";
            sheet.Cells["C1"].Value = "Rango seleccionado";
            sheet.Cells["C2"].Value = $"{fecInicio:dd/MM/yyyy} - {fecFinal:dd/MM/yyyy}";

            var range = sheet.Cells["A4"].LoadFromCollection(data, true, TableStyles.Light20);
            var table = sheet.Tables.FirstOrDefault();

            if (table is not null)
            {
                //Columnas para sumatoria
                int[] numberColumns = new[] { 4, 5, 6, 7, 8, 9, 10, 13 };
                int[] dateColumns = new[] { 11, 14 };
                table.ShowTotal = true;

                ExcelHelper.SetColumnsFormat(sheet, table, numberColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheet, table, dateColumns, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
            }

            //Ajustando todas las columnas.
            range.AutoFitColumns();
            return File(new MemoryStream(package.GetAsByteArray()), MimeType.EXCEL, $"Pagos_Anulados {DateTime.Now}.xlsx");
        }
        public async Task<IActionResult> RepClienteCuotaMora(int idSucursal, int idPromotor, int numInicio, int numFinal,int estado)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            var result = await _context.Procedures.sp_clientesCuotasMoraAsync(numInicio, numFinal);

            result = RestriccionesHelper.AplicarRestricciones_SP(
                    result,
                    _applicationUser.UsuarioLogeado,
                    result => result.Where(r => r.idSucursal == _applicationUser.UsuarioLogeado.IdSucursal).ToList(),
                    result => result.Where(a => idsSucursales.Contains(a.idSucursal)).ToList(),
                    result => result.Where(r => r.idOficialCredito == _applicationUser.UsuarioLogeado.Id).ToList());

            if (idSucursal != 0)
                result = result.Where(a => a.idSucursal == idSucursal).ToList();
            if (idPromotor != 0)
                result = result.Where(a => a.idOficialCredito == idPromotor).ToList();
            if (estado != 0)
                result = result.Where(a => a.IdEstado == estado).ToList();

            using var package = new ExcelPackage();
            using ExcelWorksheet sheet = package.Workbook.Worksheets.Add("Datos");

            sheet.Cells["C1"].Value = (ViewData[this.SecurityKey] as SecurityFilterModel).PerfilEmpresa.NombreEmpresa;
            sheet.Cells["C2"].Value = $"REPORTE CLIENTES EN MORA (MÁS DE 2 CUOTAS)  {DateTime.Now:dd/MM/yyyy hh:mm tt}";

            //Cargando tabla.
            var range = sheet.Cells["A4"].LoadFromCollection(result, true, TableStyles.Light20);
            var table = sheet.Tables.FirstOrDefault();
            
            if (table is not null)
            {
                //Columnas para sumatoria
                int[] numberColumns = new[] { 7,9,11 };
                int[] dateColumns = new[] { 17, 18 };
                table.ShowTotal = true;

                ExcelHelper.SetColumnsFormat(sheet, table, numberColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheet, table, dateColumns, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
            }

            //Ajustando todas las columnas.
            range.AutoFitColumns();
            return File(new MemoryStream(package.GetAsByteArray()), MimeType.EXCEL, $"Reporte_ClientesMora {DateTime.Now}.xlsx");
        }

        public async Task<IActionResult> ComparativaMes(DateTime fechaInicio, DateTime fechaFin, string gestores, string filtroSucursal)
        {
            if (ReporteCierreHelper.EstaEnVentanaCierreIndicadores(DateTime.Now))
                return StatusCode(StatusCodes.Status423Locked, ReporteCierreHelper.MensajeBloqueoIndicadores);

            List<int> listaGestores = new();
            if (!string.IsNullOrEmpty(gestores))
            {
                listaGestores = gestores
                    .Split(",", StringSplitOptions.RemoveEmptyEntries)
                    .Select(id => int.Parse(id))
                    .ToList();
            }

            using var package = new ExcelPackage();
            using ExcelWorksheet hoja = package.Workbook.Worksheets.Add("Gestores");
            using ExcelWorksheet hoja2 = package.Workbook.Worksheets.Add("Supervisor");
            using ExcelWorksheet hoja3 = package.Workbook.Worksheets.Add("Sucursal");
            using ExcelWorksheet hoja5 = package.Workbook.Worksheets.Add("Vencidos");
            using ExcelWorksheet hoja6 = package.Workbook.Worksheets.Add("VencidosSucursal");
            using ExcelWorksheet hoja7 = package.Workbook.Worksheets.Add("VencidosSupervisor");

            //titulo 
            hoja.Cells["C1"].Value = "Reporte Comparativo";
            hoja.Cells["C2"].Value = $"{fechaFin:dd/MM/yyyy} - {fechaInicio:dd/MM/yyyy}";

            // ===== Hoja de Sucursales =====
            hoja2.Cells["C1"].Value = "Reporte Comparativo por Supervisor";
            hoja2.Cells["C2"].Value = $"{fechaFin:dd/MM/yyyy} - {fechaInicio:dd/MM/yyyy}";

            // ===== Hoja de Supervisor =====
            hoja3.Cells["C1"].Value = "Reporte Comparativo por Sucursal";
            hoja3.Cells["C2"].Value = $"{fechaFin:dd/MM/yyyy} - {fechaInicio:dd/MM/yyyy}";

            // Encabezados
            hoja.Cells["C4"].Value = "Analista";
            hoja.Cells["D4"].Value = "Indicadores";
            hoja.Cells["E4"].Value = $"{fechaFin:dd/MM/yyyy}";
            hoja.Cells["F4"].Value = $"{fechaInicio:dd/MM/yyyy}";
            hoja.Cells["G4"].Value = "Diferencia";

            hoja2.Cells["C4"].Value = "Supervisor";
            hoja2.Cells["D4"].Value = "Indicadores";
            hoja2.Cells["E4"].Value = $"{fechaFin:dd/MM/yyyy}";
            hoja2.Cells["F4"].Value = $"{fechaInicio:dd/MM/yyyy}";
            hoja2.Cells["G4"].Value = "Diferencia";

            hoja3.Cells["C4"].Value = "Sucursal";
            hoja3.Cells["D4"].Value = "Indicadores";
            hoja3.Cells["E4"].Value = $"{fechaFin:dd/MM/yyyy}";
            hoja3.Cells["F4"].Value = $"{fechaInicio:dd/MM/yyyy}";
            hoja3.Cells["G4"].Value = "Diferencia";

            hoja5.Cells["C1"].Value = "Comparativo Mora Vencida por Gestor";
            hoja5.Cells["C2"].Value = $"{fechaFin:dd/MM/yyyy} - {fechaInicio:dd/MM/yyyy}";

            hoja6.Cells["C1"].Value = "Comparativo Mora Vencida por Sucursal";
            hoja6.Cells["C2"].Value = $"{fechaFin:dd/MM/yyyy} - {fechaInicio:dd/MM/yyyy}";
            hoja6.Cells["C1"].Style.Font.Size = 14;
            hoja6.Cells["C1"].Style.Font.Bold = true;

            hoja7.Cells["C1"].Value = "Comparativo Mora Vencida por Supervisor";
            hoja7.Cells["C2"].Value = $"{fechaFin:dd/MM/yyyy} - {fechaInicio:dd/MM/yyyy}";
            hoja7.Cells["C1"].Style.Font.Size = 14;
            hoja7.Cells["C1"].Style.Font.Bold = true;

            List<DateTime> listaFechas = new() { fechaInicio.Date, fechaFin.Date };

            // Unificamos resultados
            var ResultadoFiltro = _context.IndicadoresColaborador
                .Where(d => d.FechaCreacion.HasValue && listaFechas.Contains(d.FechaCreacion.Value.Date) && listaGestores.Contains(d.IdAnalista.Value))
                .ToList();

            var dataSucursalInicio = await _context.Procedures.IndicadoresPorSucursalAsync(gestores, fechaInicio.Date);
            var dataSucursalFin = await _context.Procedures.IndicadoresPorSucursalAsync(gestores, fechaFin.Date);

            var dataSupervisorInicio = await _context.Procedures.IndicadoresPorSupervisorAsync(gestores, fechaInicio.Date);
            var dataSupervisorFin = await _context.Procedures.IndicadoresPorSupervisorAsync(gestores, fechaFin.Date);

            var indicadoresVencidos = await _context.Procedures.ComparativoIndicadoresVencidosAsync(gestores, fechaFin.Date, fechaInicio.Date);
            var indicadoresVencidosSupervisor = await _context.Procedures.ComparativoIndicadoresVencidosSupervisorAsync(gestores, fechaFin.Date, fechaInicio.Date);
            var indicadoresVencidosSucursal = await _context.Procedures.ComparativoIndicadoresVencidosSucursalAsync(gestores, fechaFin.Date, fechaInicio.Date);

            if (filtroSucursal != "0")
            {
                ResultadoFiltro = ResultadoFiltro.Where(a => a.Sucursal.Equals(filtroSucursal)).ToList();
                dataSucursalInicio = dataSucursalInicio.Where(a => a.Sucursal.Equals(filtroSucursal)).ToList();
                dataSucursalFin = dataSucursalFin.Where(a => a.Sucursal.Equals(filtroSucursal)).ToList();
                dataSupervisorInicio = dataSupervisorInicio.Where(a => a.Sucursal.Equals(filtroSucursal)).ToList();
                dataSupervisorFin = dataSupervisorFin.Where(a => a.Sucursal.Equals(filtroSucursal)).ToList();
                indicadoresVencidos = indicadoresVencidos.Where(a => a.Sucursal.Equals(filtroSucursal)).ToList();
                indicadoresVencidosSupervisor = indicadoresVencidosSupervisor.Where(a => a.Sucursal.Equals(filtroSucursal)).ToList();
                indicadoresVencidosSucursal = indicadoresVencidosSucursal.Where(a => a.Sucursal.Equals(filtroSucursal)).ToList();
            }

            var analistas = ResultadoFiltro
                .Select(x => x.IdAnalista)
                .Distinct()
                .OrderBy(x => x);

            int startRow = 5;
            int row = startRow;

            // Combinar resultados
            var sucursales = dataSucursalInicio
                .Select(x => x.Sucursal)
                .Union(dataSucursalFin.Select(x => x.Sucursal))
                .Distinct()
                .OrderBy(x => x)
                .ToList();

            // Combinar resultados supervisor
            var supervisores = dataSupervisorInicio
                .Select(x => x.NombreSupervisor)
                .Union(dataSupervisorFin.Select(x => x.NombreSupervisor))
                .Distinct()
                .OrderBy(x => x)
                .ToList();

            int rowSupervisor = 5;

            int rowSucursal = 5;
            
            int rowV = 9;

            int rowVI = 9;

            int rowVII = 10;

            foreach (var id in analistas)
            {
                var f1 = ResultadoFiltro.FirstOrDefault(x => x.IdAnalista == id && x.FechaCreacion.Value.Date == fechaInicio.Date);
                var f2 = ResultadoFiltro.FirstOrDefault(x => x.IdAnalista == id && x.FechaCreacion.Value.Date == fechaFin.Date);

                string analista = f1?.Analista ?? f2?.Analista ?? "N/A";

                var indicadores = new (string Nombre, object? ValorF2, object? ValorF1, object? Diferencia)[]
                {
                    ("SALDO TOTAL CARTERA", f2?.SaldoCartera, f1?.SaldoCartera, (f1?.SaldoCartera ?? 0) - (f2?.SaldoCartera ?? 0)),
                    ("PRÉSTAMOS Totales", f2?.ClientesTotales, f1?.ClientesTotales, (f1?.ClientesTotales ?? 0) - (f2?.ClientesTotales ?? 0)),
                    ("CLIENTES CORRIENTES", (f2?.ClientesTotales - f2?.NumClienteMoraVencida), (f1?.ClientesTotales - f1?.NumClienteMoraVencida), ((f1?.ClientesTotales ?? 0) - (f1?.NumClienteMoraVencida ?? 0)) - ((f2?.ClientesTotales ?? 0) - (f2?.NumClienteMoraVencida ?? 0))),
                    ("CLIENTES EN MORA CORRIENTE", f2?.NumClienteMoraVigente, f1?.NumClienteMoraVigente, (f1?.NumClienteMoraVigente ?? 0) - (f2?.NumClienteMoraVigente ?? 0)),
                    ("MORA CORRIENTE", f2?.MoraVigente, f1?.MoraVigente, (f1?.MoraVigente ?? 0) - (f2?.MoraVigente ?? 0)),
                    ("% MORA CORRIENTE", f2?.PorMoraVigente, f1?.PorMoraVigente, (f1?.PorMoraVigente ?? 0) - (f2?.PorMoraVigente ?? 0)),
                    ("MORA TOTAL", f2?.MoraTotal, f1?.MoraTotal, (f1?.MoraTotal ?? 0) - (f2?.MoraTotal ?? 0)),
                    ("% MORA TOTAL", f2?.PorEnmora, f1?.PorEnmora, (f1?.PorEnmora ?? 0) - (f2?.PorEnmora ?? 0)),
                    ("MORA VENCIDA", f2?.MoraVencida, f1?.MoraVencida, (f1?.MoraVencida ?? 0) - (f2?.MoraVencida ?? 0)),
                    ("% MORA VENCIDA", f2?.PorMoraVencida, f1?.PorMoraVencida, (f1?.PorMoraVencida ?? 0) - (f2?.PorMoraVencida ?? 0)),
                    ("TOTAL CLIENTES VENCIDOS", f2?.NumClienteMoraVencida, f1?.NumClienteMoraVencida, (f1?.NumClienteMoraVencida ?? 0) - (f2?.NumClienteMoraVencida ?? 0)),
                    ("RECUPERACION DE EL MES", f2?.MontoRecuperadoMes, f1?.MontoRecuperadoMes, (f1?.MontoRecuperadoMes ?? 0) - (f2?.MontoRecuperadoMes ?? 0)),
                };

                for (int i = 0; i < indicadores.Length; i++)
                {
                    var indicador = indicadores[i];

                    if (i == 0)
                    {
                        hoja.Cells[row, 3].Value = analista;
                        hoja.Cells[row, 3].Style.Font.Bold = true;
                    }

                    hoja.Cells[row, 4].Value = indicador.Nombre;
                    hoja.Cells[row, 5].Value = indicador.ValorF2;
                    hoja.Cells[row, 6].Value = indicador.ValorF1;
                    hoja.Cells[row, 7].Value = indicador.Diferencia;

                    hoja.Cells[row, 5, row, 7].Style.Numberformat.Format = "#,##0.00";
                    row++;
                }

                row++; // Fila en blanco después de cada analista
            }
            var vencidosPorSucursal = indicadoresVencidos
                .GroupBy(x => x.Sucursal)
                .OrderBy(g => g.Key);

            foreach (var sucursalGroup in vencidosPorSucursal)
            {
                // Título por sucursal (fusionado visual)
                hoja5.Cells[rowV, 3].Value = $"Sucursal: {sucursalGroup.Key}";
                hoja5.Cells[rowV, 3].Style.Font.Bold = true;
                hoja5.Cells[rowV, 3].Style.Font.Size = 12;
                hoja5.Cells[rowV, 3, rowV, 11].Style.Fill.PatternType = ExcelFillStyle.Solid;
                hoja5.Cells[rowV, 3, rowV, 11].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(217, 237, 247)); // similar a .sucursal-title
                hoja5.Cells[rowV, 3, rowV, 11].Style.Font.Color.SetColor(System.Drawing.Color.FromArgb(49, 112, 143));
                rowV++;

                // Encabezado para la tabla de esta sucursal (col 3..11)
                int headerRowIndex = rowV;
                hoja5.Cells[rowV, 3].Value = "Oficial de Crédito";
                hoja5.Cells[rowV, 4].Value = $"{fechaFin:dd/MM/yyyy}";
                hoja5.Cells[rowV, 5].Value = "CV";
                hoja5.Cells[rowV, 6].Value = $"{fechaInicio:dd/MM/yyyy}"; 
                hoja5.Cells[rowV, 7].Value = "CV";
                hoja5.Cells[rowV, 8].Value = "Var. Ctes";
                hoja5.Cells[rowV, 9].Value = "Aumento del Mes";
                hoja5.Cells[rowV, 10].Value = "Recuperado";
                hoja5.Cells[rowV, 11].Value = "Variación";

                // Estilo de encabezado
                using (var headerRange = hoja5.Cells[rowV, 3, rowV, 11])
                {
                    headerRange.Style.Font.Bold = true;
                    headerRange.Style.Fill.PatternType = ExcelFillStyle.Solid;
                    headerRange.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(0, 51, 102));
                    headerRange.Style.Font.Color.SetColor(System.Drawing.Color.White);
                    headerRange.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    headerRange.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                }

                rowV++;

                int firstDataRow = rowV;
                foreach (var x in sucursalGroup.OrderBy(x => x.Analista))
                {

                    hoja5.Cells[rowV, 3].Value = x.Analista;
                    hoja5.Cells[rowV, 4].Value = x.MontoVencido_Inicio;
                    hoja5.Cells[rowV, 4].Style.Numberformat.Format = "#,##0.00";

                    hoja5.Cells[rowV, 5].Value = x.ClientesVencidos_Inicio;

                    hoja5.Cells[rowV, 6].Value = x.MontoVencido_Fin;
                    hoja5.Cells[rowV, 6].Style.Numberformat.Format = "#,##0.00";

                    hoja5.Cells[rowV, 7].Value = x.ClientesVencidos_Fin;

                    hoja5.Cells[rowV, 8].Value = x.Diff_ClientesVencidos;
                    hoja5.Cells[rowV, 8].Style.Font.Color.SetColor(x.Diff_ClientesVencidos <= 0 ? System.Drawing.Color.Green : System.Drawing.Color.Red);

                    hoja5.Cells[rowV, 9].Value = x.MontoRecuperadoVencido_Fin + x.Diff_MontoVencido;
                    hoja5.Cells[rowV, 9].Style.Numberformat.Format = "#,##0.00";
                    hoja5.Cells[rowV, 9].Style.Font.Color.SetColor((x.MontoRecuperadoVencido_Fin + x.Diff_MontoVencido) <= 0 ? System.Drawing.Color.Green : System.Drawing.Color.Red);

                    hoja5.Cells[rowV, 10].Value = x.MontoRecuperadoVencido_Fin;
                    hoja5.Cells[rowV, 10].Style.Numberformat.Format = "#,##0.00";
                    hoja5.Cells[rowV, 10].Style.Font.Color.SetColor(System.Drawing.Color.Green);

                    hoja5.Cells[rowV, 11].Value = x.Diff_MontoVencido;
                    hoja5.Cells[rowV, 11].Style.Numberformat.Format = "#,##0.00";
                    hoja5.Cells[rowV, 11].Style.Font.Color.SetColor(x.Diff_MontoVencido <= 0 ? System.Drawing.Color.Green : System.Drawing.Color.Red);

                    rowV++;
                }
                rowV++; // separación entre sucursales
            }
            // AGRUPAR POR SUCURSAL
            var gruposSucursales = indicadoresVencidosSucursal
                .GroupBy(x => x.Sucursal)
                .OrderBy(g => g.Key);

            // ===== ENCABEZADOS =====
            hoja6.Cells[rowVI, 3].Value = "Sucursal";
            hoja6.Cells[rowVI, 4].Value = $"{fechaInicio:dd/MM/yyyy}";
            hoja6.Cells[rowVI, 5].Value = "CV1";
            hoja6.Cells[rowVI, 6].Value = $"{fechaFin:dd/MM/yyyy}";
            hoja6.Cells[rowVI, 7].Value = "CV2";
            hoja6.Cells[rowVI, 8].Value = "Var. Ctes";
            hoja6.Cells[rowVI, 9].Value = "Aumento del Mes";
            hoja6.Cells[rowVI, 10].Value = "Recuperado";
            hoja6.Cells[rowVI, 11].Value = "Variación";

            using (var headerRange = hoja6.Cells[rowVI, 3, rowVI, 11])
            {
                headerRange.Style.Font.Bold = true;
                headerRange.Style.Fill.PatternType = ExcelFillStyle.Solid;
                headerRange.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(0, 51, 102));
                headerRange.Style.Font.Color.SetColor(System.Drawing.Color.White);
                headerRange.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            }

            rowVI++;

            decimal totalMontoIni = 0;
            int totalCV1 = 0;
            decimal totalMontoFin = 0;
            int totalCV2 = 0;
            int totalVarCtes = 0;
            decimal totalAumentoMes = 0;
            decimal totalRecuperado = 0;
            decimal totalVariacion = 0;

            foreach (var sucursalGroup in gruposSucursales)
            {
                foreach (var x in sucursalGroup)
                {
                    hoja6.Cells[rowVI, 3].Value = x.Sucursal;

                    hoja6.Cells[rowVI, 4].Value = x.MontoVencido_Inicio;
                    hoja6.Cells[rowVI, 4].Style.Numberformat.Format = "#,##0.00";

                    hoja6.Cells[rowVI, 5].Value = x.ClientesVencidos_Inicio;

                    hoja6.Cells[rowVI, 6].Value = x.MontoVencido_Fin;
                    hoja6.Cells[rowVI, 6].Style.Numberformat.Format = "#,##0.00";

                    hoja6.Cells[rowVI, 7].Value = x.ClientesVencidos_Fin;

                    hoja6.Cells[rowVI, 8].Value = x.Diff_ClientesVencidos;

                    decimal aumentoMes = x.MontoRecuperadoVencido.Value + x.Diff_MontoVencido.Value;
                    hoja6.Cells[rowVI, 9].Value = aumentoMes;
                    hoja6.Cells[rowVI, 9].Style.Numberformat.Format = "#,##0.00";

                    hoja6.Cells[rowVI, 10].Value = x.MontoRecuperadoVencido;
                    hoja6.Cells[rowVI, 10].Style.Numberformat.Format = "#,##0.00";

                    hoja6.Cells[rowVI, 11].Value = x.Diff_MontoVencido;
                    hoja6.Cells[rowVI, 11].Style.Numberformat.Format = "#,##0.00";

                    totalMontoIni += x.MontoVencido_Inicio.Value;
                    totalCV1 += x.ClientesVencidos_Inicio.Value;
                    totalMontoFin += x.MontoVencido_Fin.Value;
                    totalCV2 += x.ClientesVencidos_Fin.Value;
                    totalVarCtes += x.Diff_ClientesVencidos.Value;
                    totalAumentoMes += aumentoMes;
                    totalRecuperado += x.MontoRecuperadoVencido.Value;
                    totalVariacion += x.Diff_MontoVencido.Value;

                    rowVI++;
                }
            }

            hoja6.Cells[rowVI, 3].Value = "TOTAL GENERAL";
            hoja6.Cells[rowVI, 3].Style.Font.Bold = true;

            hoja6.Cells[rowVI, 4].Value = totalMontoIni;
            hoja6.Cells[rowVI, 5].Value = totalCV1;
            hoja6.Cells[rowVI, 6].Value = totalMontoFin;
            hoja6.Cells[rowVI, 7].Value = totalCV2;
            hoja6.Cells[rowVI, 8].Value = totalVarCtes;
            hoja6.Cells[rowVI, 9].Value = totalAumentoMes;
            hoja6.Cells[rowVI, 10].Value = totalRecuperado;
            hoja6.Cells[rowVI, 11].Value = totalVariacion;

            hoja6.Cells[rowVI, 4].Style.Numberformat.Format = "#,##0.00";
            hoja6.Cells[rowVI, 6].Style.Numberformat.Format = "#,##0.00";
            hoja6.Cells[rowVI, 9].Style.Numberformat.Format = "#,##0.00";
            hoja6.Cells[rowVI, 10].Style.Numberformat.Format = "#,##0.00";
            hoja6.Cells[rowVI, 11].Style.Numberformat.Format = "#,##0.00";

            using (var totalRange = hoja6.Cells[rowVI, 3, rowVI, 11])
            {
                totalRange.Style.Font.Bold = true;
                totalRange.Style.Fill.PatternType = ExcelFillStyle.Solid;
                totalRange.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(200, 200, 200));
            }

            // ===== Agrupar por supervisor =====
            var VencidosPorSupervisores = indicadoresVencidosSupervisor
                .OrderBy(a => a.NombreSupervisor)
                .ThenBy(a => a.Sucursal);

            // ===== ENCABEZADOS =====
            hoja7.Cells[rowVII, 3].Value = "Supervisor";
            hoja7.Cells[rowVII, 4].Value = "Sucursal";
            hoja7.Cells[rowVII, 5].Value = $"{fechaInicio:dd/MM/yyyy}";
            hoja7.Cells[rowVII, 6].Value = "CV1";
            hoja7.Cells[rowVII, 7].Value = $"{fechaFin:dd/MM/yyyy}";
            hoja7.Cells[rowVII, 8].Value = "CV2";
            hoja7.Cells[rowVII, 9].Value = "Var. Ctes";
            hoja7.Cells[rowVII, 10].Value = "Aumento del Mes";
            hoja7.Cells[rowVII, 11].Value = "Recuperado";
            hoja7.Cells[rowVII, 12].Value = "Variación";

            using (var headerRange = hoja7.Cells[rowVII, 3, rowVII, 12])
            {
                headerRange.Style.Font.Bold = true;
                headerRange.Style.Fill.PatternType = ExcelFillStyle.Solid;
                headerRange.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(0, 51, 102));
                headerRange.Style.Font.Color.SetColor(System.Drawing.Color.White);
                headerRange.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            }

            rowVII++;

            // ===== Totales acumulados =====
            decimal totalMontoVencidoInicio = 0;
            decimal totalMontoVencidoFin = 0;
            decimal totalAumentoDelMes = 0;
            decimal totalMontoRecuperado = 0;
            decimal totalVariacionMonto = 0;

            int totalClientesVencidosInicio = 0;
            int totalClientesVencidosFin = 0;
            int totalVariacionClientes = 0;

            // ===== Rellenar datos por supervisor =====
            foreach (var x in VencidosPorSupervisores)
            {
                hoja7.Cells[rowVII, 3].Value = x.NombreSupervisor;
                hoja7.Cells[rowVII, 4].Value = x.Sucursal;

                hoja7.Cells[rowVII, 5].Value = x.MontoVencido_Inicio;
                hoja7.Cells[rowVII, 5].Style.Numberformat.Format = "#,##0.00";

                hoja7.Cells[rowVII, 6].Value = x.ClientesVencidos_Inicio;

                hoja7.Cells[rowVII, 7].Value = x.MontoVencido_Fin;
                hoja7.Cells[rowVII, 7].Style.Numberformat.Format = "#,##0.00";

                hoja7.Cells[rowVII, 8].Value = x.ClientesVencidos_Fin;

                hoja7.Cells[rowVII, 9].Value = x.Diff_ClientesVencidos;

                decimal aumentoMes = x.MontoRecuperadoVencido_Fin.GetValueOrDefault() + x.Diff_MontoVencido.GetValueOrDefault();
                hoja7.Cells[rowVII, 10].Value = aumentoMes;
                hoja7.Cells[rowVII, 10].Style.Numberformat.Format = "#,##0.00";

                hoja7.Cells[rowVII, 11].Value = x.MontoRecuperadoVencido_Fin;
                hoja7.Cells[rowVII, 11].Style.Numberformat.Format = "#,##0.00";

                hoja7.Cells[rowVII, 12].Value = x.Diff_MontoVencido;
                hoja7.Cells[rowVII, 12].Style.Numberformat.Format = "#,##0.00";

                // ===== Acumular totales =====
                totalMontoVencidoInicio += x.MontoVencido_Inicio;
                totalClientesVencidosInicio += x.ClientesVencidos_Inicio;
                totalMontoVencidoFin += x.MontoVencido_Fin;
                totalClientesVencidosFin += x.ClientesVencidos_Fin;
                totalVariacionClientes += x.Diff_ClientesVencidos.GetValueOrDefault();
                totalAumentoDelMes += aumentoMes;
                totalMontoRecuperado += x.MontoRecuperadoVencido_Fin.GetValueOrDefault();
                totalVariacionMonto += x.Diff_MontoVencido.GetValueOrDefault();

                rowVII++;
            }

            // ===== Fila de TOTALES =====
            hoja7.Cells[rowVII, 3].Value = "TOTALES";
            hoja7.Cells[rowVII, 3].Style.Font.Bold = true;

            hoja7.Cells[rowVII, 5].Value = totalMontoVencidoInicio;
            hoja7.Cells[rowVII, 6].Value = totalClientesVencidosInicio;
            hoja7.Cells[rowVII, 7].Value = totalMontoVencidoFin;
            hoja7.Cells[rowVII, 8].Value = totalClientesVencidosFin;
            hoja7.Cells[rowVII, 9].Value = totalVariacionClientes;
            hoja7.Cells[rowVII, 10].Value = totalAumentoDelMes;
            hoja7.Cells[rowVII, 11].Value = totalMontoRecuperado;
            hoja7.Cells[rowVII, 12].Value = totalVariacionMonto;

            // Formato numérico de totales
            for (int col = 5; col <= 12; col++)
            {
                hoja7.Cells[rowVII, col].Style.Numberformat.Format = "#,##0.00";
            }

            using (var totalRange2 = hoja7.Cells[rowVII, 3, rowVII, 12])
            {
                totalRange2.Style.Font.Bold = true;
                totalRange2.Style.Fill.PatternType = ExcelFillStyle.Solid;
                totalRange2.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(200, 200, 200));
            }
            foreach (var supervisor in supervisores)
            {
                var f1 = dataSupervisorInicio.FirstOrDefault(x => x.NombreSupervisor == supervisor);
                var f2 = dataSupervisorFin.FirstOrDefault(x => x.NombreSupervisor == supervisor);

                var indicadores = new (string Nombre, object? ValorF2, object? ValorF1, object? Diferencia)[]
                {
                    ("SALDO CARTERA", f2?.SaldoCartera, f1?.SaldoCartera, (f1?.SaldoCartera ?? 0) - (f2?.SaldoCartera ?? 0)),
                    ("PRÉSTAMOS TOTALES" , f2 ?.PrestamosTotales, f1 ?.PrestamosTotales , (f1 ?.PrestamosTotales ?? 0) -(f2 ?.PrestamosTotales ?? 0)),
                    ("CLIENTES CORRIENTES", f2?.ClientesCorrientes, f1?.ClientesCorrientes, (f1?.ClientesCorrientes ?? 0) - (f2?.ClientesCorrientes ?? 0)),
                    ("CLIENTES EN MORA CORRIENTE", f2?.NumClienteMoraVigente, f1?.NumClienteMoraVigente, (f1?.NumClienteMoraVigente ?? 0) - (f2?.NumClienteMoraVigente ?? 0)),
                    ("MORA CORRIENTE", f2?.MoraVigente, f1?.MoraVigente, (f1?.MoraVigente ?? 0) - (f2?.MoraVigente ?? 0)),
                    ("% MORA CORRIENTE", f2?.PorMoraVigente, f1?.PorMoraVigente, (f1?.PorMoraVigente ?? 0) - (f2?.PorMoraVigente ?? 0)),
                    ("MORA TOTAL", f2?.MoraTotal, f1?.MoraTotal, (f1?.MoraTotal ?? 0) - (f2?.MoraTotal ?? 0)),
                    ("% MORA TOTAL", f2?.PorEnMora, f1?.PorEnMora, (f1?.PorEnMora ?? 0) - (f2?.PorEnMora ?? 0)),
                    ("SALDOS VENCIDOS", f2?.MoraVencida, f1?.MoraVencida, (f1?.MoraVencida ?? 0) - (f2?.MoraVencida ?? 0)),
                    ("% SALDOS VENCIDOS", f2?.PorMoraVencida, f1?.PorMoraVencida, (f1?.PorMoraVencida ?? 0) - (f2?.PorMoraVencida ?? 0)),
                    ("TOTAL CLIENTES VENCIDOS", f2?.NumClienteMoraVencida, f1?.NumClienteMoraVencida, (f1?.NumClienteMoraVencida ?? 0) - (f2?.NumClienteMoraVencida ?? 0)),
                    ("RECUPERACIÓN", f2?.MontoRecuperadoMes, f1?.MontoRecuperadoMes, (f1?.MontoRecuperadoMes ?? 0) - (f2?.MontoRecuperadoMes ?? 0)),
                };

                var rep = 1;
                foreach (var indicador in indicadores)
                {

                    if (rep == 1)
                    {
                        hoja2.Cells[rowSupervisor, 3].Value = supervisor;
                        hoja2.Cells[rowSupervisor, 3].Style.Font.Bold = true;
                    }
                    rep++;
                    hoja2.Cells[rowSupervisor, 4].Value = indicador.Nombre;
                    hoja2.Cells[rowSupervisor, 5].Value = indicador.ValorF2;
                    hoja2.Cells[rowSupervisor, 6].Value = indicador.ValorF1;
                    hoja2.Cells[rowSupervisor, 7].Value = indicador.Diferencia;

                    hoja2.Cells[rowSupervisor, 5, rowSupervisor, 7].Style.Numberformat.Format = "#,##0.00";
                    rowSupervisor++;
                }
                rowSupervisor++;
            }

            foreach (var sucursal in sucursales)
            {
                var f1 = dataSucursalInicio.FirstOrDefault(x => x.Sucursal == sucursal);
                var f2 = dataSucursalFin.FirstOrDefault(x => x.Sucursal == sucursal);

                var indicadores = new (string Nombre, object? ValorF2, object? ValorF1, object? Diferencia)[]
                {
                    ("SALDO CARTERA", f2?.SaldoCartera, f1?.SaldoCartera, (f1?.SaldoCartera ?? 0) - (f2?.SaldoCartera ?? 0)),
                    ("PRÉSTAMOS TOTALES", f2?.PrestamosTotales, f1?.PrestamosTotales, (f1?.PrestamosTotales ?? 0) - (f2?.PrestamosTotales ?? 0)),
                    ("CLIENTES CORRIENTES", f2?.ClientesCorrientes, f1?.ClientesCorrientes, (f1?.ClientesCorrientes ?? 0) - (f2?.ClientesCorrientes ?? 0)),
                    ("CLIENTES EN MORA CORRIENTE", f2?.NumClienteMoraVigente, f1?.NumClienteMoraVigente, (f1?.NumClienteMoraVigente ?? 0) - (f2?.NumClienteMoraVigente ?? 0)),
                    ("MORA CORRIENTE", f2?.MoraVigente, f1?.MoraVigente, (f1?.MoraVigente ?? 0) - (f2?.MoraVigente ?? 0)),
                    ("% MORA CORRIENTE", f2?.PorMoraVigente, f1?.PorMoraVigente, (f1?.PorMoraVigente ?? 0) - (f2?.PorMoraVigente ?? 0)),
                    ("MORA TOTAL", f2?.MoraTotal, f1?.MoraTotal, (f1?.MoraTotal ?? 0) - (f2?.MoraTotal ?? 0)),
                    ("% MORA TOTAL", f2?.PorEnMora, f1?.PorEnMora, (f1?.PorEnMora ?? 0) - (f2?.PorEnMora ?? 0)),
                    ("SALDOS VENCIDOS", f2?.MoraVencida, f1?.MoraVencida, (f1?.MoraVencida ?? 0) - (f2?.MoraVencida ?? 0)),
                    ("% SALDOS VENCIDOS", f2?.PorMoraVencida, f1?.PorMoraVencida, (f1?.PorMoraVencida ?? 0) - (f2?.PorMoraVencida ?? 0)),
                    ("TOTAL CLIENTES VENCIDOS", f2?.NumClienteMoraVencida, f1?.NumClienteMoraVencida, (f1?.NumClienteMoraVencida ?? 0) - (f2?.NumClienteMoraVencida ?? 0)),
                    ("RECUPERACIÓN", f2?.MontoRecuperadoMes, f1?.MontoRecuperadoMes, (f1?.MontoRecuperadoMes ?? 0) - (f2?.MontoRecuperadoMes ?? 0)),
                };

                var rep = 1;
                foreach (var indicador in indicadores)
                {

                    if (rep == 1)
                    {
                        hoja3.Cells[rowSucursal, 3].Value = sucursal;
                        hoja3.Cells[rowSucursal, 3].Style.Font.Bold = true;
                    }
                    rep++;
                    hoja3.Cells[rowSucursal, 4].Value = indicador.Nombre;
                    hoja3.Cells[rowSucursal, 5].Value = indicador.ValorF2;
                    hoja3.Cells[rowSucursal, 6].Value = indicador.ValorF1;
                    hoja3.Cells[rowSucursal, 7].Value = indicador.Diferencia;

                    hoja3.Cells[rowSucursal, 5, rowSucursal, 7].Style.Numberformat.Format = "#,##0.00";
                    rowSucursal++;
                }
                rowSucursal++;
            }

            if (_applicationUser.UsuarioLogeado.IdPuesto == (int)EnumPuestos.SuperAdministrador
                 || _applicationUser.UsuarioLogeado.IdPuesto == (int)EnumPuestos.GerenteGeneral)
            {
                var dataGlobalInicio = await _context.Procedures.IndicadoresGlobalesAsync(gestores, fechaInicio.Date);
                var dataGlobalFin = await _context.Procedures.IndicadoresGlobalesAsync(gestores, fechaFin.Date);

                var hoja4 = package.Workbook.Worksheets.Add("Global");

                // ===== Hoja Global =====
                hoja4.Cells["C1"].Value = "Reporte Comparativo Global";
                hoja4.Cells["C2"].Value = $"{fechaFin:dd/MM/yyyy} - {fechaInicio:dd/MM/yyyy}";

                hoja4.Cells["C4"].Value = "Global";
                hoja4.Cells["D4"].Value = "Indicadores";
                hoja4.Cells["E4"].Value = $"{fechaFin:dd/MM/yyyy}";
                hoja4.Cells["F4"].Value = $"{fechaInicio:dd/MM/yyyy}";
                hoja4.Cells["G4"].Value = "Diferencia";

                var f1global = dataGlobalInicio.FirstOrDefault();
                var f2global = dataGlobalFin.FirstOrDefault();

                int rowGlobal = 5;

                var indicadoresGlobal = new (string Nombre, object? ValorF2, object? ValorF1, object? Diferencia)[]
                {
                    ("SALDO TOTAL CARTERA", f2global?.SaldoCartera, f1global?.SaldoCartera, (f1global?.SaldoCartera ?? 0) - (f2global?.SaldoCartera ?? 0)),
                    ("PRÉSTAMOS  Totales", f2global?.PrestamosTotales, f1global?.PrestamosTotales, (f1global?.PrestamosTotales ?? 0) - (f2global?.PrestamosTotales ?? 0)),
                    ("CLIENTES CORRIENTES", f2global?.ClientesCorrientes, f1global?.ClientesCorrientes, (f1global?.ClientesCorrientes ?? 0) - (f2global?.ClientesCorrientes ?? 0)),
                    ("CLIENTES EN MORA CORRIENTE", f2global?.NumClienteMoraVigente, f1global?.NumClienteMoraVigente, (f1global?.NumClienteMoraVigente ?? 0) - (f2global?.NumClienteMoraVigente ?? 0)),
                    ("MORA CORRIENTE", f2global?.MoraVigente, f1global?.MoraVigente, (f1global?.MoraVigente ?? 0) - (f2global?.MoraVigente ?? 0)),
                    ("% MORA CORRIENTE", f2global?.PorMoraVigente, f1global?.PorMoraVigente, (f1global?.PorMoraVigente ?? 0) - (f2global?.PorMoraVigente ?? 0)),
                    ("MORA TOTAL", f2global?.MoraTotal, f1global?.MoraTotal, (f1global?.MoraTotal ?? 0) - (f2global?.MoraTotal ?? 0)),
                    ("% MORA TOTAL", f2global?.PorEnMora, f1global?.PorEnMora, (f1global?.PorEnMora ?? 0) - (f2global?.PorEnMora ?? 0)),
                    ("MORA VENCIDA", f2global?.MoraVencida, f1global?.MoraVencida, (f1global?.MoraVencida ?? 0) - (f2global?.MoraVencida ?? 0)),
                    ("% MORA VENCIDA", f2global?.PorMoraVencida, f1global?.PorMoraVencida, (f1global?.PorMoraVencida ?? 0) - (f2global?.PorMoraVencida ?? 0)),
                    ("TOTAL CLIENTES VENCIDOS", f2global?.NumClienteMoraVencida, f1global?.NumClienteMoraVencida, (f1global?.NumClienteMoraVencida ?? 0) - (f2global?.NumClienteMoraVencida ?? 0)),
                    ("RECUPERACIÓN DEL MES", f2global?.MontoRecuperadoMes, f1global?.MontoRecuperadoMes, (f1global?.MontoRecuperadoMes ?? 0) - (f2global?.MontoRecuperadoMes ?? 0)),
                };

                foreach (var indicador in indicadoresGlobal)
                {
                    hoja4.Cells[rowGlobal, 4].Value = indicador.Nombre;
                    hoja4.Cells[rowGlobal, 5].Value = indicador.ValorF2;
                    hoja4.Cells[rowGlobal, 6].Value = indicador.ValorF1;
                    hoja4.Cells[rowGlobal, 7].Value = indicador.Diferencia;

                    hoja4.Cells[rowGlobal, 4, rowGlobal, 6].Style.Numberformat.Format = "#,##0.00";
                    rowGlobal++;
                }

                var rangoTabla4 = hoja4.Cells[4, 3, rowGlobal - 1, 7];
                var tabla4 = hoja4.Tables.Add(rangoTabla4, "Global");
                tabla4.ShowHeader = true;
                hoja4.Cells[4, 3, row - 1, 7].AutoFitColumns();
            }

            // Aplicar estilo de tabla
            var rangoTabla = hoja.Cells[4, 3, row -  1, 7]; ;
            var tabla = hoja.Tables.Add(rangoTabla, "Gestores");
            tabla.ShowHeader = true;

            // Aplicar estilo de tabla
            var rangoTabla2= hoja2.Cells[4, 3, rowSupervisor - 1, 7];
            var tabla2 = hoja2.Tables.Add(rangoTabla2, "Supervisores");
            tabla2.ShowHeader = true;

            // Aplicar estilo de tabla
            var rangoTabla3 = hoja3.Cells[4, 3, rowSucursal - 1, 7];
            var tabla3 = hoja3.Tables.Add(rangoTabla3, "Sucursales");
            tabla3.ShowHeader = true;

            var rangoTabla5 = hoja5.Cells[9, 3, rowV - 1, 11];
            var tabla5 = hoja5.Tables.Add(rangoTabla5, "Vencidos");
            tabla5.ShowHeader = true;

            var rangoTabla6 = hoja6.Cells[9, 3, rowVI - 1, 11];
            var tabla6 = hoja6.Tables.Add(rangoTabla6, "VencidosSucursal");
            tabla6.ShowHeader = true;

            var rangoTabla7 = hoja7.Cells[10, 3, rowVII - 1, 12];
            var tabla7 = hoja7.Tables.Add(rangoTabla7, "VencidosSupervisor");
            tabla7.ShowHeader = true;

            hoja.Cells[4, 3, row - 1, 7].AutoFitColumns();
            hoja2.Cells[4, 3, row - 1, 7].AutoFitColumns();
            hoja3.Cells[4, 3, row - 1, 7].AutoFitColumns();
            hoja5.Cells[9, 3, rowV - 1, 11].AutoFitColumns();
            hoja6.Cells[9, 3, rowVI - 1, 11].AutoFitColumns();
            hoja7.Cells[10, 3, rowVII - 1, 11].AutoFitColumns();

            return File(new MemoryStream(package.GetAsByteArray()), MimeType.EXCEL, $"Comparativa_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");
        }
        public async Task<IActionResult> RetencionGestores(DateTime fecInicio, DateTime fecFinal, int idOficialCredito, int idSucursal)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            List<RetencionResult> RetencionGestores = await _context.Procedures.RetencionAsync(fecInicio, fecFinal);

            RetencionGestores = RestriccionesHelper.AplicarRestricciones_SP(
                RetencionGestores,
                _applicationUser.UsuarioLogeado,
                result => result.Where(r => r.IdSucursal == _applicationUser.UsuarioLogeado.IdSucursal).ToList(),
                result => result.Where(a => idsSucursales.Contains(a.IdSucursal)).ToList(),
                result => result.Where(r => r.IdGestor == _applicationUser.UsuarioLogeado.Id).ToList());

            if (idOficialCredito > 0)
                RetencionGestores = RetencionGestores.Where(a => a.IdGestor == idOficialCredito).ToList();

            if (idSucursal != 0)
                RetencionGestores = RetencionGestores.Where(a => a.IdSucursal == idSucursal).ToList();

            using var package = new ExcelPackage();
            using ExcelWorksheet sheet1 = package.Workbook.Worksheets.Add("Retencion");

            sheet1.Cells["A1"].Value = (ViewData[this.SecurityKey] as SecurityFilterModel).PerfilEmpresa.NombreEmpresa;
            sheet1.Cells["A2"].Value = $"REPORTE DE RETENCION - GENERADO EL {DateTime.Now:dd/MM/yyyy hh:mm tt}";
            sheet1.Cells["C2"].Value = $"Fecha Inicio  {fecInicio:dd/MM/yyyy} - Fecha Fin {fecFinal:dd/MM/yyyy}";
            //Cargando tabla.
            var range1 = sheet1.Cells["B4"].LoadFromCollection(RetencionGestores, true, TableStyles.Light20);
            var table1 = sheet1.Tables.FirstOrDefault();

            //Columnas para sumatoria
            int[] numberColumns = new[] { 5,6,7,8,9,10};
            int[] decimalColums = new[] { 11 }; 

            if (table1 is not null)
            {
                table1.ShowTotal = true;
                ExcelHelper.SetColumnsFormat(sheet1, table1, numberColumns, ExcelHelper.NUMBER_PRECISION_0_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheet1, table1, decimalColums, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Average);

                ExcelHelper.FormatTotalsRow(sheet1, table1, 12, ExcelHelper.NUMBER_PRECISION_2_FORMAT);
            }
          
            //Ajustando todas las columnas.
            range1.AutoFitColumns();

            return File(new MemoryStream(package.GetAsByteArray()), MimeType.EXCEL, $"Retencion - Gestores {DateTime.Now}.xlsx");
        }

        public async Task<IActionResult> ComiteDeMora(DateTime fecInicio,DateTime fecFinal,int sucursal,int IdOficial)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            DatosGeneralesColaboradorV usuarioLogeado =
                await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower()
                .Equals(_userLoggedId.ToString().ToLower()))
                .FirstOrDefaultAsync();

            IQueryable<ComiteMoraV> data = _context.ComiteMoraV
                .Where(a =>
                    a.FechaRegistro.Date >= fecInicio.Date &&
                    a.FechaRegistro.Date <= fecFinal.Date)
                .OrderBy(a => a.Sucursal)
                .ThenBy(a => a.Estado)
                .ThenBy(a => a.NombreCliente);

            data = RestriccionesHelper.AplicarRestricciones(
                data,
                _applicationUser.UsuarioLogeado,
                d => d.Where(a => a.IdSucursal == usuarioLogeado.Sucursal),
                d => d.Where(a => idsSucursales.Contains(a.IdSucursal.Value)),
                d => d.Where(a => a.IdOficial == usuarioLogeado.Id));

            if (sucursal != 0)
                data = data.Where(a => a.IdSucursal == sucursal);

            if (IdOficial != 0)
                data = data.Where(a => a.IdOficial == IdOficial);

            var allOrdered = data
                .OrderBy(a => a.Sucursal)
                .ThenBy(a => a.Estado)
                .ThenBy(a => a.OficialCredito)
                .ThenBy(a => a.NombreCliente)
                .ToList();

            // ================================
            // RESUMEN POR SUCURSAL
            // ================================
            var resumenSucursal = allOrdered
                .GroupBy(x => new { x.IdSucursal, x.Sucursal })
                .Select(g => new
                {
                    Sucursal = g.Key.Sucursal,
                    CantCtes = g.Count(),
                    Realizados = g.Count(x =>
                        !string.IsNullOrWhiteSpace(x.Comentario) ||
                        !string.IsNullOrWhiteSpace(x.Arreglo)),
                    SinComite = g.Count(x =>
                        string.IsNullOrWhiteSpace(x.Comentario) &&
                        string.IsNullOrWhiteSpace(x.Arreglo))
                })
                .Select(x => new
                {
                    x.Sucursal,
                    x.CantCtes,
                    x.Realizados,
                    x.SinComite,
                    Cumplimiento = x.CantCtes == 0
                        ? 0
                        : Math.Round((decimal)x.Realizados / x.CantCtes, 4)
                })
                .OrderBy(x => x.Sucursal)
                .ToList();

            var resumenGestor = allOrdered
                .GroupBy(x => new { x.IdOficial, x.OficialCredito })
                .Select(g => new
                {
                    IdOficial = g.Key.IdOficial,
                    Oficial = string.IsNullOrWhiteSpace(g.Key.OficialCredito)
                        ? "Sin gestor"
                        : g.Key.OficialCredito,
                    Sucursales = string.Join(", ",
                        g.Select(x => x.Sucursal)
                         .Where(x => !string.IsNullOrWhiteSpace(x))
                         .Distinct()
                         .OrderBy(x => x)),
                    CantCtes = g.Count(),
                    Realizados = g.Count(x =>
                        !string.IsNullOrWhiteSpace(x.Comentario) ||
                        !string.IsNullOrWhiteSpace(x.Arreglo)),
                    SinComite = g.Count(x =>
                        string.IsNullOrWhiteSpace(x.Comentario) &&
                        string.IsNullOrWhiteSpace(x.Arreglo))
                })
                .Select(x => new
                {
                    x.IdOficial,
                    x.Oficial,
                    x.Sucursales,
                    x.CantCtes,
                    x.Realizados,
                    x.SinComite,
                    Cumplimiento = x.CantCtes == 0
                        ? 0
                        : Math.Round((decimal)x.Realizados / x.CantCtes, 4)
                })
                .OrderBy(x => x.Oficial)
                .ToList();

            using var package = new ExcelPackage();

            // ======================================================
            // HOJA 1 - DETALLE
            // ======================================================
            var sheet = package.Workbook.Worksheets.Add("Detalle Comité");

            sheet.Cells["A2"].Value = "COMITÉ DE MORA";
            sheet.Cells["A2"].Style.Font.Bold = true;
            sheet.Cells["A2"].Style.Font.Size = 14;

            sheet.Cells["C1"].Value = "Rango seleccionado:";
            sheet.Cells["C2"].Value = $"{fecInicio:dd/MM/yyyy} - {fecFinal:dd/MM/yyyy}";

            var range = sheet.Cells["A4"]
                .LoadFromCollection(allOrdered, true, TableStyles.Light20);

            var table = sheet.Tables.FirstOrDefault();

            int[] intColumns = { 13 };
            int[] numberColumns = { 12, 13, 14, 17, 18 };
            int[] dateColumns = { 2, 8, 11 };

            if (table != null)
            {
                table.ShowTotal = true;

                ExcelHelper.SetColumnsFormat(
                    sheet, table, intColumns,
                    ExcelHelper.NUMBER_PRECISION_0_FORMAT,
                    RowFunctions.Sum);

                ExcelHelper.SetColumnsFormat(
                    sheet, table, numberColumns,
                    ExcelHelper.NUMBER_PRECISION_2_FORMAT,
                    RowFunctions.Sum);

                ExcelHelper.SetColumnsFormat(
                    sheet, table, dateColumns,
                    ExcelHelper.SHORTDATE_FORMAT,
                    RowFunctions.None);
            }

            int columnaEstado = 10;
            int filaInicial = 5;

            for (int i = filaInicial; i < filaInicial + allOrdered.Count; i++)
            {
                var celda = sheet.Cells[i, columnaEstado];
                var valor = celda.Text?.Trim();

                if (valor == "Al Dia")
                {
                    celda.Style.Fill.PatternType = ExcelFillStyle.Solid;
                    celda.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGreen);
                    celda.Style.Font.Color.SetColor(System.Drawing.Color.DarkGreen);
                }
                else if (valor == "En Mora")
                {
                    celda.Style.Fill.PatternType = ExcelFillStyle.Solid;
                    celda.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.Khaki);
                    celda.Style.Font.Color.SetColor(System.Drawing.Color.DarkGoldenrod);
                }
                else if (valor == "Vencido")
                {
                    celda.Style.Fill.PatternType = ExcelFillStyle.Solid;
                    celda.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightCoral);
                    celda.Style.Font.Color.SetColor(System.Drawing.Color.DarkRed);
                }
            }

            range.AutoFitColumns();

            // ======================================================
            // HOJA 2 - RESUMEN POR SUCURSAL
            // ======================================================
            var resumenSheet =
                package.Workbook.Worksheets.Add("Resumen por Sucursal");

            resumenSheet.Cells["A1"].Value = "Comité de Mora por Sucursal";
            resumenSheet.Cells["A1:E1"].Merge = true;
            resumenSheet.Cells["A1"].Style.Font.Bold = true;
            resumenSheet.Cells["A1"].Style.Font.Size = 14;

            resumenSheet.Cells["A2"].Value = "Rango:";
            resumenSheet.Cells["B2"].Value =
                $"{fecInicio:dd/MM/yyyy} - {fecFinal:dd/MM/yyyy}";

            var resumenRange = resumenSheet.Cells["A4"]
                .LoadFromCollection(resumenSucursal, true, TableStyles.Light15);

            var resumenTable = resumenSheet.Tables.FirstOrDefault();

            if (resumenTable != null)
            {
                resumenTable.ShowTotal = true;
                resumenTable.Columns[1].TotalsRowFunction = RowFunctions.Sum;
                resumenTable.Columns[2].TotalsRowFunction = RowFunctions.Sum;
                resumenTable.Columns[3].TotalsRowFunction = RowFunctions.Sum;
            }

            int filaResumenInicio = 5;
            int filaResumenFin =
                filaResumenInicio + resumenSucursal.Count - 1;

            for (int i = filaResumenInicio; i <= filaResumenFin; i++)
            {
                var celda = resumenSheet.Cells[i, 5];
                celda.Style.Numberformat.Format = "0.00%";

                decimal valor = Convert.ToDecimal(celda.Value);

                if (valor == 0)
                    celda.Style.Font.Color.SetColor(System.Drawing.Color.Red);
                else if (valor < 0.5m)
                    celda.Style.Font.Color.SetColor(System.Drawing.Color.DarkOrange);
                else
                    celda.Style.Font.Color.SetColor(System.Drawing.Color.DarkGreen);
            }
            var totalClientes = resumenSucursal.Sum(x => x.CantCtes);
            var totalRealizados = resumenSucursal.Sum(x => x.Realizados);

            var cumplimientoReal =
                totalClientes == 0 ? 0 :
                (decimal)totalRealizados / totalClientes;

            // escribir en la celda de totales
            resumenSheet.Cells[filaResumenFin + 1, 5].Value = cumplimientoReal;
            resumenSheet.Cells[filaResumenFin + 1, 5]
                .Style.Numberformat.Format = "0.00%";

            resumenRange.AutoFitColumns();

            // ======================================================
            // HOJA 3 - RESUMEN POR GESTOR
            // ======================================================
            var gestorSheet =
                package.Workbook.Worksheets.Add("Resumen por Gestor");

            gestorSheet.Cells["A1"].Value = "Comité de Mora por Gestor";
            gestorSheet.Cells["A1:G1"].Merge = true;
            gestorSheet.Cells["A1"].Style.Font.Bold = true;
            gestorSheet.Cells["A1"].Style.Font.Size = 14;

            gestorSheet.Cells["A2"].Value = "Rango:";
            gestorSheet.Cells["B2"].Value =
                $"{fecInicio:dd/MM/yyyy} - {fecFinal:dd/MM/yyyy}";

            var gestorRange = gestorSheet.Cells["A4"]
                .LoadFromCollection(resumenGestor, true, TableStyles.Light15);

            var gestorTable = gestorSheet.Tables.FirstOrDefault();

            if (gestorTable != null)
            {
                gestorTable.ShowTotal = true;
                gestorTable.Columns[3].TotalsRowFunction = RowFunctions.Sum;
                gestorTable.Columns[4].TotalsRowFunction = RowFunctions.Sum;
                gestorTable.Columns[5].TotalsRowFunction = RowFunctions.Sum;
            }

            int filaGestorInicio = 5;
            int filaGestorFin = filaGestorInicio + resumenGestor.Count - 1;

            for (int i = filaGestorInicio; i <= filaGestorFin; i++)
            {
                var celda = gestorSheet.Cells[i, 7];
                celda.Style.Numberformat.Format = "0.00%";

                decimal valor = Convert.ToDecimal(celda.Value);

                if (valor == 0)
                    celda.Style.Font.Color.SetColor(System.Drawing.Color.Red);
                else if (valor < 0.5m)
                    celda.Style.Font.Color.SetColor(System.Drawing.Color.DarkOrange);
                else
                    celda.Style.Font.Color.SetColor(System.Drawing.Color.DarkGreen);
            }

            var totalClientesGestor = resumenGestor.Sum(x => x.CantCtes);
            var totalRealizadosGestor = resumenGestor.Sum(x => x.Realizados);

            var cumplimientoGestorReal =
                totalClientesGestor == 0 ? 0 :
                (decimal)totalRealizadosGestor / totalClientesGestor;

            gestorSheet.Cells[filaGestorFin + 1, 7].Value = cumplimientoGestorReal;
            gestorSheet.Cells[filaGestorFin + 1, 7]
                .Style.Numberformat.Format = "0.00%";

            gestorRange.AutoFitColumns();

            return File(
                new MemoryStream(package.GetAsByteArray()),
                MimeType.EXCEL,
                $"Reporte_Comite_Mora_{DateTime.Now:yyyyMMddHHmmss}.xlsx");
        }


        public async Task<IActionResult> ClientesCumpleGanadores(List<string>CodigoCreditos)
        {
            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                 .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            var result = await _context.CarteraActivaCumpleanosV
                   .Where(c => CodigoCreditos.Contains(c.CodigoCredito))
                   .Select(c => new
                   {
                       c.CodigoCredito,c.Ciclo,c.Nombres,c.Celular,c.Cedula,
                       c.Sucursal,c.Promotor,c.MontoTotalDelCredito,c.Saldo,
                       c.MontoCuota, c.Plazo,c.Tasa,c.Estado,c.PorcentajePagado, c.FechaDelUltimoPago,
                       c.FechaCancelacion
                   })
                   .ToListAsync();

            using var package = new ExcelPackage();
            using ExcelWorksheet sheet = package.Workbook.Worksheets.Add("Clientes");

            sheet.Cells["C1"].Value = (ViewData[this.SecurityKey] as SecurityFilterModel).PerfilEmpresa.NombreEmpresa;
            sheet.Cells["C2"].Value = $"CLIENTES SELECCIONADOS - GENERADO EL {DateTime.Now:dd/MM/yyyy hh:mm tt}";

            //Cargando tabla.
            var range = sheet.Cells["A4"].LoadFromCollection(result, true, TableStyles.Light20);
            var table = sheet.Tables.FirstOrDefault();

            if (table is not null)
            {
                //Columnas para sumatoria
                int[] numberColumns = new[] { 8,9,10 };
                int[] dateColumns = new[] { 15,16};
                table.ShowTotal = true;

                ExcelHelper.SetColumnsFormat(sheet, table, numberColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheet, table, dateColumns, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
            }

            //Ajustando todas las columnas.
            range.AutoFitColumns();
            return File(new MemoryStream(package.GetAsByteArray()), MimeType.EXCEL, $"Reporte_Clientes_Seleccionados {DateTime.Now}.xlsx");
        }

        public async Task<IActionResult> ComisionesExcel(int idSucursal,DateTime fecha)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            var query = _context.ComisionesMensualesV
                    .Where(c => c.FechaGeneracion.Value.Year == fecha.Year
                             && c.FechaGeneracion.Value.Month == fecha.Month);

            var result = RestriccionesHelper.AplicarRestricciones(
                  query,
                  _applicationUser.UsuarioLogeado,
                  r => r.Where(x => x.SucursalId == _applicationUser.UsuarioLogeado.IdSucursal),
                  r => r.Where(a => idsSucursales.Contains(a.SucursalId.Value)),
                  r => r.Where(x => x.ColaboradorId == _applicationUser.UsuarioLogeado.Id));

            if (idSucursal > 0)
            {
                result = result.Where(q => q.SucursalId == idSucursal);
            }

            var resultList = result.AsEnumerable().ToList();

            var gestoresSupervisores = resultList
                .Where(a => a.Tipo == 1 && ObtenerTipoComisionReporte(a) != 5 && ObtenerTipoComisionReporte(a) != 6)
                .Select(CrearFilaComisionExcel)
                .ToList();

            var recuperacionVencido = resultList
                .Where(a => ObtenerTipoComisionReporte(a) == 5)
                .AsEnumerable()
                .Select(CrearFilaComisionExcel)
                .ToList();

            var promotores = resultList
                .Where(a => ObtenerTipoComisionReporte(a) == 6)
                .Select(CrearFilaComisionPromotorExcel)
                .ToList();

            var sucursales = resultList
                .Where(a => a.Tipo == 2 && ObtenerTipoComisionReporte(a) != 5 && ObtenerTipoComisionReporte(a) != 6)
                .AsEnumerable()
                .Select(CrearFilaComisionExcel)
                .ToList();

            using var package = new ExcelPackage();
            using ExcelWorksheet sheet = package.Workbook.Worksheets.Add("Cajera Gestor Supervisor");
            using ExcelWorksheet sheet2 = package.Workbook.Worksheets.Add("Sucursal");
            using ExcelWorksheet sheet3 = package.Workbook.Worksheets.Add("Recuperacion vencido");
            using ExcelWorksheet sheet4 = package.Workbook.Worksheets.Add("Promotor");

            sheet.Cells["A2"].Value = "COMISIONES DEL MES";
            sheet.Cells["C1"].Value = "Mes seleccionado";
            sheet.Cells["C2"].Value = $"{fecha:dd/MM/yyyy}";

            sheet2.Cells["A2"].Value = "COMISIONES DEL MES";
            sheet2.Cells["C1"].Value = "Mes seleccionado";
            sheet2.Cells["C2"].Value = $"{fecha:dd/MM/yyyy}";

            sheet3.Cells["A2"].Value = "COMISIONES DEL MES";
            sheet3.Cells["C1"].Value = "Mes seleccionado";
            sheet3.Cells["C2"].Value = $"{fecha:dd/MM/yyyy}";

            sheet4.Cells["A2"].Value = "COMISIONES DEL MES";
            sheet4.Cells["C1"].Value = "Mes seleccionado";
            sheet4.Cells["C2"].Value = $"{fecha:dd/MM/yyyy}";

            //Cargando tabla.
            var range = sheet.Cells["A4"].LoadFromCollection(gestoresSupervisores, true, TableStyles.Light20);
            var table = sheet.Tables.FirstOrDefault();

            var range2 = sheet2.Cells["A4"].LoadFromCollection(sucursales, true, TableStyles.Light20);
            var table2 = sheet2.Tables.FirstOrDefault();

            var range3 = sheet3.Cells["A4"].LoadFromCollection(recuperacionVencido, true, TableStyles.Light20);
            var table3 = sheet3.Tables.FirstOrDefault();

            var range4 = sheet4.Cells["A4"].LoadFromCollection(promotores, true, TableStyles.Light20);
            var table4 = sheet4.Tables.FirstOrDefault();

            //Formato de columnas de tabla.
            if (table is not null)
            {
                //Columnas para sumatoria
                int[] numberColumns = new[] { 9,10,11,12,14 };
                int[] dateColumns = new[] { 8 };
                table.ShowTotal = true;

                ExcelHelper.SetColumnsFormat(sheet, table, numberColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheet, table, dateColumns, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
            }
            if (table2 is not null)
            {
                //Columnas para sumatoria
                int[] numberColumns2 = new[] { 9,10,11,12,14 };
                int[] dateColumns2 = new[] { 8 };
                table2.ShowTotal = true;

                ExcelHelper.SetColumnsFormat(sheet2, table2, numberColumns2, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheet2, table2, dateColumns2, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
            }
            if (table3 is not null)
            {
                int[] numberColumns3 = new[] { 9, 10, 11, 12, 14 };
                int[] dateColumns3 = new[] { 8 };
                table3.ShowTotal = true;

                ExcelHelper.SetColumnsFormat(sheet3, table3, numberColumns3, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheet3, table3, dateColumns3, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
            }
            if (table4 is not null)
            {
                int[] numberColumns4 = new[] { 8, 9, 10 };
                int[] dateColumns4 = new[] { 7 };
                table4.ShowTotal = true;

                ExcelHelper.SetColumnsFormat(sheet4, table4, numberColumns4, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheet4, table4, dateColumns4, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
            }
            //Ajustando todas las columnas.
            range.AutoFitColumns();
            range2.AutoFitColumns();
            range3.AutoFitColumns();
            range4.AutoFitColumns();
            return File(new MemoryStream(package.GetAsByteArray()), MimeType.EXCEL, $"Comisiones_del_mes {DateTime.Now}.xlsx");

        }

        private static int ObtenerTipoComisionReporte(ComisionesMensualesV item)
        {
            return item.TipoComisionId ?? item.Tipo;
        }

        private static ComisionExcelRow CrearFilaComisionExcel(ComisionesMensualesV item)
        {
            var prestamosTotales = item.ClientesTotales ?? 0;
            var creditosVencidos = item.ClientesVencidos ?? 0;

            return new ComisionExcelRow
            {
                Id = item.Id,
                ColaboradorId = item.ColaboradorId,
                Nombre = item.Nombre,
                PuestoId = item.PuestoId,
                Puesto = item.Puesto,
                SucursalId = item.SucursalId,
                Sucursal = item.Sucursal,
                FechaGeneracion = item.FechaGeneracion,
                PrestamosTotales = prestamosTotales,
                CreditosVencidos = creditosVencidos,
                ClientesCorrientes = prestamosTotales - creditosVencidos,
                RecuperacionMes = item.RecuperacionMes,
                PorMora = item.PorMora,
                Comision = item.Comision,
                Tipo = item.Tipo,
                TipoComisionId = item.TipoComisionId,
                TipoComision = item.TipoComision,
                BaseCalculo = item.BaseCalculo,
                PorcentajeAplicado = item.PorcentajeAplicado,
                CantidadMeta = item.CantidadMeta
            };
        }

        private static ComisionPromotorExcelRow CrearFilaComisionPromotorExcel(ComisionesMensualesV item)
        {
            return new ComisionPromotorExcelRow
            {
                Id = item.Id,
                ColaboradorId = item.ColaboradorId,
                Nombre = item.Nombre,
                SucursalId = item.SucursalId,
                Sucursal = item.Sucursal,
                Puesto = item.Puesto,
                FechaGeneracion = item.FechaGeneracion,
                BaseCalculo = item.BaseCalculo,
                Meta = item.CantidadMeta,
                Comision = item.Comision
            };
        }

        private sealed class ComisionExcelRow
        {
            public int Id { get; set; }
            public int? ColaboradorId { get; set; }
            public string Nombre { get; set; }
            public int? PuestoId { get; set; }
            public string Puesto { get; set; }
            public int? SucursalId { get; set; }
            public string Sucursal { get; set; }
            public DateTime? FechaGeneracion { get; set; }
            public int PrestamosTotales { get; set; }
            public int CreditosVencidos { get; set; }
            public int ClientesCorrientes { get; set; }
            public decimal? RecuperacionMes { get; set; }
            public decimal? PorMora { get; set; }
            public decimal? Comision { get; set; }
            public int Tipo { get; set; }
            public int? TipoComisionId { get; set; }
            public string TipoComision { get; set; }
            public decimal? BaseCalculo { get; set; }
            public decimal? PorcentajeAplicado { get; set; }
            public decimal? CantidadMeta { get; set; }
        }

        private sealed class ComisionPromotorExcelRow
        {
            public int Id { get; set; }
            public int? ColaboradorId { get; set; }
            public string Nombre { get; set; }
            public int? SucursalId { get; set; }
            public string Sucursal { get; set; }
            public string Puesto { get; set; }
            public DateTime? FechaGeneracion { get; set; }
            public decimal? BaseCalculo { get; set; }
            public decimal? Meta { get; set; }
            public decimal? Comision { get; set; }
        }

        public async Task<IActionResult> DesgloseCartera(int? idSucursal, int? idGestor)
        {

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            var sucursal  = await _context.Sucursal
                .Where(s => s.Id == idSucursal).FirstOrDefaultAsync();
            var gestor = await _context.DatosGeneralesColaboradorV
                .Where(s => s.Id == idGestor).FirstOrDefaultAsync();

            var query = _context.CreditosEnCarteraView.AsQueryable();

            if (idSucursal != 0)
                query = query.Where(c => c.SucursalId == idSucursal);

            if (idGestor != 0)
                query = query.Where(c => c.IdPromotor == idGestor);

            var Cartera = await query.ToListAsync();

            int? sucursalParam = idSucursal == 0 ? null : idSucursal;
            int? gestorParam = idGestor == 0 ? null : idGestor;

            var desgloseCartera = await _context.Procedures
                .ConsolidadoCredito_SPAsync(sucursalParam, gestorParam);


            using var package = new ExcelPackage();
            using ExcelWorksheet sheet1 = package.Workbook.Worksheets.Add("DesgloseCartera");
            using ExcelWorksheet sheet2 = package.Workbook.Worksheets.Add("Cartera");

            var sheets = new List<ExcelWorksheet>
            {
                sheet1,
                sheet2
            };
            foreach (var sheet in sheets)
            {
                sheet.Cells["A2"].Value = "Desglose de cartera";
                sheet.Cells["A2:D2"].Merge = true;
                sheet.Cells["A2"].Style.Font.Bold = true;
                sheet.Cells["A2"].Style.Font.Size = 14;
                sheet.Cells["A2"].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

                sheet.Cells["A3"].Value = "Fecha:";
                sheet.Cells["B3"].Value = $"{DateTime.Now:dd/MM/yyyy}";
                sheet.Cells["A3"].Style.Font.Bold = true;

                sheet.Cells["A4"].Value = "Sucursal:";
                sheet.Cells["B4"].Value = sucursal?.Nombre ?? "Global";
                sheet.Cells["A4"].Style.Font.Bold = true;

                sheet.Cells["C4"].Value = "Gestor:";
                sheet.Cells["D4"].Value = gestor != null
                    ? $"{gestor.Nombres} {gestor.Apellidos}"
                    : "Global";
                sheet.Cells["C4"].Style.Font.Bold = true;

                sheet.Cells["A:D"].AutoFitColumns();
            }


            //Cargando tabla.
            var range1 = sheet1.Cells["A6"].LoadFromCollection(desgloseCartera, true, TableStyles.Light20);
            var table1 = sheet1.Tables.FirstOrDefault();

            //Formato de columnas de tabla.
            if (table1 is not null)
            {
                //Columnas para sumatoria
                int[] numberColumns = new[] { 1,2,3,4,5,6,7,8,9,10,11,12 };
                table1.ShowTotal = true;

                ExcelHelper.SetColumnsFormat(sheet1, table1, numberColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
            }
            // Cargando tabla.
            var range2 = sheet2.Cells["A6"].LoadFromCollection(Cartera, true, TableStyles.Light20);
            var table2 = sheet2.Tables.FirstOrDefault();

            //Formato de columnas de tabla.
            if (table2 is not null)
            {
                //Columnas para sumatoria
                int[] numberColumns2 = new[] {9,10,11,12,13,14,15,16,17,18,19,20  };
                int[] dateColumns = new[] { 21,22 };
                table2.ShowTotal = true;

                ExcelHelper.SetColumnsFormat(sheet2, table2, numberColumns2, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheet2, table2, dateColumns, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
            }

            //Ajustando todas las columnas.
            range2.AutoFitColumns();
            range1.AutoFitColumns();

            return File(new MemoryStream(package.GetAsByteArray()), MimeType.EXCEL, $"Desglose_Cartera {DateTime.Now}.xlsx");

        }

        public async Task<IActionResult> DescargaExcelArreglosDias(DateTime start, int sucursal, int idgestor,int idsupervisor)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
              .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            var data = await _context.Procedures.SP_ArreglosCobro_FechaPagoAsync(start.Date);

            data = RestriccionesHelper.AplicarRestricciones_SP(
               data,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal).ToList(),
               data => data.Where(a => idsSucursales.Contains(a.IdSucursal)).ToList(),
               data => data.Where(a => a.IdPromotor == usuarioLogeado.Id).ToList());

            data = data.OrderBy(c => c.Cliente).ToList();

            if (sucursal != 0)
            {
                data = data.Where(a => a.IdSucursal == sucursal).ToList();
            }
            if (idsupervisor != 0)
            {
                //obtener infomacion de supervisor los gestores
                var listaGestores = _context.GrupoSupervisoresV.Where(c => c.IdSupervisor == idsupervisor).ToList().Select(c => c.IdGestor);
                data = data.Where(a => listaGestores.Contains(a.IdPromotor)).ToList();
            }
            if (idgestor != 0)
            {
                data = data.Where(a => a.IdPromotor == idgestor).ToList();
            }

            var result = data.Select(c => new {
                c.CodigoCredito,
                c.Cliente,
                c.TipoCredito,
                c.Estado,
                c.Sucursal,
                c.Promotor,

                c.FechaCancelacion,
                c.Saldo,
                c.FechaDelUltimoPago,
                c.DiasMora,
                c.MontoPago,
                c.Telefono

            }).ToList();
            using var package = new ExcelPackage();
            using ExcelWorksheet sheet = package.Workbook.Worksheets.Add("Datos");

            sheet.Cells["C1"].Value = (ViewData[this.SecurityKey] as SecurityFilterModel).PerfilEmpresa.NombreEmpresa;
            sheet.Cells["C2"].Value = $"REPORTE ARREGLOS DEL DIA  {DateTime.Now:dd/MM/yyyy hh:mm tt}";

            //Cargando tabla.
            var range = sheet.Cells["A4"].LoadFromCollection(result, true, TableStyles.Light20);
            var table = sheet.Tables.FirstOrDefault();

            if (table is not null)
            {
                //Columnas para sumatoria
                int[] numberColumns = new[] { 8,11};
                int[] dateColumns = new[] { 7, 9 };
                table.ShowTotal = true;

                ExcelHelper.SetColumnsFormat(sheet, table, numberColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheet, table, dateColumns, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
            }

            //Ajustando todas las columnas.
            range.AutoFitColumns();
            return File(new MemoryStream(package.GetAsByteArray()), MimeType.EXCEL, $"Reporte_Arreglos_dia {DateTime.Now}.xlsx");
        }
    }
}
