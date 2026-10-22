using Dapper;
using DocumentFormat.OpenXml.InkML;
using DocumentFormat.OpenXml.Math;
using DocumentFormat.OpenXml.Spreadsheet;
using DocumentFormat.OpenXml.Wordprocessing;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using OfficeOpenXml.Table;
using SinRiesgoServices;
using System.Data;
using System.Globalization;
using System.Text.Json;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Helpers;
using taurus_cm.Utils;
using taurus_data.Constants;
using taurus_data.Extensions;
using taurus_data.Interfaces;
using taurus_data.Models.Database;
using taurus_data.Models.ModelDTO;
using taurus_data.Models.Reporte;
using taurus_data.Models.Reporte.UI.DTO;
using taurus_data.Models.Vendor;
using taurus_data.Models.ViewModels;
using Telerik.Reporting;

namespace taurus_cm.Areas.Reports.Controllers
{
    [SecurityFilter(actionName: "")]
    [Area("Reports")]
    public class UIController : BaseController
    {
        private readonly credit_managerContext _context;
        private readonly IConfiguration _configuration;
        private readonly ILogger<UIController> _logger;
        private readonly ICompositeViewEngine _viewEngine;
        private readonly IApplicationUser _applicationUser;

        public UIController(credit_managerContext context, ICompositeViewEngine viewEngine,IHttpContextAccessor accessor, IConfiguration configuration, 
            ILogger<UIController> logger, IApplicationUser applicationUser)
            : base(accessor, configuration)
        {
            _context = context;
            _configuration = configuration;
            _logger = logger;
            _viewEngine = viewEngine;
            _applicationUser = applicationUser;
        }
        [SecurityFilter("")]
        public async Task<IActionResult> GerenteAsync()
        {
            if (ReporteCierreHelper.EstaEnVentanaCierreIndicadores(DateTime.Now))
                return View("BloqueoCierreIndicadores");

            var usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .FirstOrDefaultAsync(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower()));

            await _context.Procedures.IndicadoresPromotorAsync();

            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();

            var indicadoresHoy = await _context.IndicadoresColaborador
                .Where(d => d.FechaCreacion == DateTime.Now.Date)
                .ToListAsync();

            List<IndicadoresColaborador> indicadoresSinSupervisor = new();

            // Primero definimos el conjunto de gestores que corresponden al usuario
            IQueryable<GrupoSupervisoresV> queryGestores = _context.GrupoSupervisoresV;

            if (usuarioLogeado.Puesto == (int)EnumPuestos.GerenteGeneral || usuarioLogeado.Puesto == (int)EnumPuestos.SuperAdministrador)
            {
                // Todos los gestores
                queryGestores = _context.GrupoSupervisoresV;

                // buscamos los que no tienen supervisor
                var gestoresSinSupervisor = await _context.DatosGeneralesColaboradorV
                    .Where(s => s.Puesto == (int)EnumPuestos.OficialDeCredito && s.Estado.Value && s.Idsupervisor == null)
                    .Select(s => s.Id)
                    .ToListAsync();

                indicadoresSinSupervisor = indicadoresHoy
                    .Where(d => d.IdAnalista.HasValue && gestoresSinSupervisor.Contains(d.IdAnalista.Value))
                    .ToList();
            }
            else if (usuarioLogeado.Puesto == (int)EnumPuestos.GerenteRegional)
            {
                var nombresSucursales = sucursalesAsignadas.Select(s => s.Nombre).ToList();

                queryGestores = _context.GrupoSupervisoresV
                    .Where(g => nombresSucursales.Contains(g.Sucursal));

                indicadoresHoy = indicadoresHoy
                    .Where(d => nombresSucursales.Contains(d.Sucursal))
                    .ToList();

            }
            else if (usuarioLogeado.Puesto == (int)EnumPuestos.GerenteOperativa)
            {
                queryGestores = _context.GrupoSupervisoresV
                    .Where(g => g.Sucursal == _applicationUser.UsuarioLogeado.Sucursal);

                indicadoresHoy = indicadoresHoy
                    .Where(d => d.Sucursal.Equals(_applicationUser.UsuarioLogeado.Sucursal))
                    .ToList();
            }
            else if (usuarioLogeado.Puesto == (int)EnumPuestos.SupervisorDeCreditos)
            {
                var gestoresDelSupervisor = await _context.GrupoSupervisoresV
                    .Where(g => g.IdSupervisor == usuarioLogeado.Id)
                    .Select(g => g.IdGestor)
                    .ToListAsync();

                queryGestores = _context.GrupoSupervisoresV
                    .Where(g => g.IdSupervisor == usuarioLogeado.Id);

                indicadoresHoy = indicadoresHoy
                    .Where(d => d.IdAnalista.HasValue && gestoresDelSupervisor.Contains(d.IdAnalista.Value))
                    .ToList();
            }
            else
            {
                queryGestores = _context.GrupoSupervisoresV
                    .Where(g => g.IdGestor == usuarioLogeado.Id);

                indicadoresHoy = indicadoresHoy
                    .Where(d => d.Analista.Equals(_applicationUser.UsuarioLogeado.Nombre))
                    .ToList();
            }

            //  Left join entre gestores e indicadores
            var gestoresFiltrados = await queryGestores.ToListAsync();

            var colaboradores = gestoresFiltrados
                .Select(c => new AnalistaDTO
                {
                    IdAnalista = c.IdGestor,
                    Analista = c.NombreGestor,
                    Sucursal = c.Sucursal,
                    IdSupervisor = c.IdSupervisor,
                    NombreSupervisor = c.NombreSupervisor,
                })
                .ToList();

            List<Sucursal> suc = await _context.Sucursal.ToListAsync();
            ViewBag.Sucursal = suc;
            ViewBag.Puesto = usuarioLogeado.Puesto;
            ViewBag.IndicadoresSinSupervisor = indicadoresSinSupervisor;

            await _context.DisposeAsync();
            
            return View(colaboradores);
        }

        [HttpPost]
        public async Task<IActionResult> IndicadoresPromotorFiltro([FromBody] FiltroAnalistasDTO filtro)
        {
            if (ReporteCierreHelper.EstaEnVentanaCierreIndicadores(DateTime.Now))
                return StatusCode(StatusCodes.Status423Locked, ReporteCierreHelper.ObtenerRespuestaBloqueoIndicadores());

            //generar metas actuales y guardar en la tabla
            await _context.Procedures.IndicadoresPromotorAsync();

            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            var data = _context.IndicadoresColaborador.Where(d => d.FechaCreacion == filtro.FechaIndicador.Date && filtro.Analistas.Contains(d.IdAnalista.Value)).ToList();

            // Convertir la lista de IDs a un string separados por comas
            string analistasCsv = string.Join(",", filtro.Analistas);
            var dataSucursal = await _context.Procedures.IndicadoresPorSucursalAsync(analistasCsv,filtro.FechaIndicador.Date);

            var dataSupervisor = await _context.Procedures.IndicadoresPorSupervisorAsync(analistasCsv, filtro.FechaIndicador.Date);

            var dataGlobal = await _context.Procedures.IndicadoresGlobalesAsync(analistasCsv, filtro.FechaIndicador.Date);

            var resul = RestriccionesHelper.AplicarRestricciones_SP(
               data,
               _applicationUser.UsuarioLogeado,
               data => data.Where(d => d.Sucursal.Equals(usuarioLogeado.NombreSucursal)).ToList(),
               data => data.Where(d => sucursalesAsignadas.Any(s => s.Nombre == d.Sucursal)).ToList(),
               data => data.Where(d => d.Analista.Equals(usuarioLogeado.Nombres + " " + usuarioLogeado.Apellidos)).ToList());

            var resulSucurlsa = RestriccionesHelper.AplicarRestricciones_SP(
               dataSucursal,
               _applicationUser.UsuarioLogeado,
               data => data.Where(d => d.Sucursal.Equals(usuarioLogeado.NombreSucursal)).ToList(),
               data => data.Where(d => sucursalesAsignadas.Any(s => s.Nombre == d.Sucursal)).ToList());

            var resulSupervisor = RestriccionesHelper.AplicarRestricciones_SP(
               dataSupervisor,
               _applicationUser.UsuarioLogeado,
               data => data.Where(d => d.Sucursal.Equals(usuarioLogeado.NombreSucursal)).ToList(),
               data => data.Where(d => sucursalesAsignadas.Any(s => s.Nombre == d.Sucursal)).ToList()
               );

            //aplicando filtro por sucursal 
            if (filtro.Sucursal != "0")
            {
                resul = resul.Where(d => d.Sucursal.Equals(filtro.Sucursal)).ToList();
                resulSupervisor = resulSupervisor.Where(a => a.Sucursal.Equals(filtro.Sucursal)).ToList();
                resulSucurlsa = resulSucurlsa.Where(a => a.Sucursal.Equals(filtro.Sucursal)).ToList();
            }
            await _context.DisposeAsync();
            var result = new
            {
                vista1 = RenderRazorViewToString("_Gerente", resul),
                vista2 = RenderRazorViewToString("../Preview/IndicadoresPorPromotor", resul),
                vista3 = RenderRazorViewToString("../Preview/CardSucursal", resulSucurlsa),
                vista4 = RenderRazorViewToString("../Preview/IndicadoresPorSucursal", resulSucurlsa),
                vista5 = RenderRazorViewToString("../Preview/CardSupervisor", resulSupervisor),
                vista6 = RenderRazorViewToString("../Preview/IndicadoresPorSupervisor", resulSupervisor),
                vista7 = RenderRazorViewToString("../Preview/CardGlobal", dataGlobal),
                vista8 = RenderRazorViewToString("../Preview/IndicadorGlobal", dataGlobal)
            };

            return Json(result);
        }

        //Renderizar varias vistas parciales
        private string RenderRazorViewToString(string viewName, object model)
        {
            ViewData.Model = model;
            using (var sw = new StringWriter())
            {
                //buscando la vista parcial por nombre 
                var viewResult = _viewEngine.FindView(ControllerContext, viewName, false);
                // pasando a la vista encontrada la data 
                var viewContext = new ViewContext(ControllerContext, viewResult.View, ViewData, TempData, sw, new HtmlHelperOptions());
                //construyendo vista parcial 
                viewResult.View.RenderAsync(viewContext);
                // Devuelve el HTML generado como string
                return sw.GetStringBuilder().ToString();
            }
        }
        [HttpGet]
        //public async Task<IActionResult> filtroIndicadoresMora(string sucursal)
        //{
        //    try
        //    {
        //        var model = await _context.Procedures.IndicadoresPromotorAsync();

        //        if (model == null)
        //        {
        //            return BadRequest("No se pudo recuperar los datos del procedimiento almacenado.");
        //        }

        //        if (!string.IsNullOrEmpty(sucursal))
        //        {
        //            model = model.Where(a => a.Sucursal == sucursal).ToList();
        //        }

        //        var data = model.OrderByDescending(a => a.Sucursal).ToList();

        //        await _context.DisposeAsync();
        //        return PartialView("../Preview/IndicadoresPorPromotor", data);
        //    }
        //    catch (Exception ex)
        //    {
        //        // Registra el error para depuración y devuelve un mensaje amigable.
        //        Console.WriteLine($"Error en filtroIndicadoresMora: {ex.Message}");
        //        return StatusCode(500, "Error interno del servidor.");
        //    }
        //}

        public async Task<IActionResult> CreditosPorVencer()
        {
            var sucursales = await _context.Sucursal.ToListAsync();
            ViewBag.Sucursal = sucursales;

            await _context.DisposeAsync();
            return View();
        }

        public async Task<IActionResult> RepClientes()
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();

            List<ObtenerUsuariosConCarteraResult> colaboradores = await _context.Procedures.ObtenerUsuariosConCarteraAsync(this._userLoggedId);

            colaboradores = RestriccionesHelper.AplicarRestricciones_SP(
              colaboradores,
              _applicationUser.UsuarioLogeado,
              data => data.Where(a => a.Sucursal == _applicationUser.UsuarioLogeado.Sucursal).ToList(),
              data => data.Where(a => sucursalesAsignadas.Any(s => s.Nombre.Equals(a.Sucursal))).ToList(),
              data => data.Where(a => a.Id == _applicationUser.UsuarioLogeado.Id).ToList());

            var sucursales = await _context.Sucursal.ToListAsync();
            var clasificacionesCredito = await _context.ClasificacionCredito
                .Where(c => c.Activo)
                .OrderBy(c => c.Codigo)
                .ToListAsync();

            ViewBag.Sucursal = sucursales;
            ViewBag.ClasificacionesCredito = clasificacionesCredito;
            return View(colaboradores);
        }
        public async Task<IActionResult> RepClientesTable(DataTableAjaxRequest dataTableRequest, string estadoCliente, int idOficialCredito,
            DateTime? initDate, DateTime? endDate,int idSucursal, int clasificacionCreditoId = 0)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            var dataTable = dataTableRequest.GetProcessed();
            IQueryable<Clientes> model = _context.Clientes;
            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            //Filtros personalizados
            if (idSucursal != 0)
            {
                model = model.Where(a => a.IdSucursal == idSucursal);
            }
            if (!string.IsNullOrEmpty(estadoCliente))
            {
                model = model.Where(a => a.EstadoDelCliente.Equals(estadoCliente));
            }
            if (idOficialCredito > 0)
            {
                model = model.Where(a => a.IdPromotor == idOficialCredito);
            }
            if (clasificacionCreditoId > 0)
            {
                model = model.Where(a => a.ClasificacionId == clasificacionCreditoId);
            }
            if (initDate != null && endDate != null)
            {
                model = model.Where(a => a.DateFecCancelacion.HasValue
                    && a.DateFecCancelacion.Value.Date >= initDate.Value.Date && a.DateFecCancelacion.Value.Date <= endDate.Value.Date);
            }

            model = RestriccionesHelper.AplicarRestricciones(
               model,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal),
               data => data.Where(a => idsSucursales.Contains(a.IdSucursal)),
               data => data.Where(a => a.IdPromotor == usuarioLogeado.Id));

            var dataTableResult = await model.GetPaginatedForDataTable(dataTable,
                (x => x.Cliente.Contains(dataTable.Search)
                    || x.Cedula.Contains(dataTable.Search)
                    || (x.Clasificacion != null && x.Clasificacion.Contains(dataTable.Search))),
                x => x.SaldoCliente);

            await _context.DisposeAsync();
            return Json(dataTableResult);
        }

        public async Task<IActionResult> RepHistorialPagos()
        {
            var sucursales = await _context.Sucursal.ToListAsync();
            ViewBag.Sucursal = sucursales;

            await _context.DisposeAsync();
            return View();
        }

        [SecurityFilter("RepHistorialPagos")]
        public async Task<IActionResult> DetHistPagos(DateTime fecInicio, DateTime fecFinal, int sucursal, int IdOficial)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            IQueryable<HistorialPagosCompleto> model = _context.HistorialPagosCompleto;
            model = model.Where(a => a.Fecha.Date >= fecInicio.Date && a.Fecha.Date <= fecFinal.Date);

            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            model = RestriccionesHelper.AplicarRestricciones(
               model,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursal.Equals(usuarioLogeado.Sucursal)),
               data => data.Where(a => idsSucursales.Contains(a.IdSucursal.Value)),
               data => data.Where(a => a.IdPromotor.Equals(usuarioLogeado.Id)));
            
            if (sucursal != 0)
            {
                model = model.Where(a => a.IdSucursal == sucursal);
            }
            if (IdOficial != 0)
            {
                model = model.Where(a => a.IdPromotor == IdOficial);
            }

            var data = model.OrderByDescending(a => a.Id).ToList();

            await _context.DisposeAsync();
            return PartialView("_HistorialPagosTabla", data);
        }

        [HttpPost]
        [SecurityFilter("RepHistorialPagos")]
        public async Task<IActionResult> DetHistPagosTable(DataTableAjaxRequest dataTableRequest, DateTime fecInicio, DateTime fecFinal, int sucursal, int idOficial)
        {
            var model = await ObtenerConsultaHistorialPagosAsync(fecInicio, fecFinal, sucursal, idOficial, "Normal");
            var dataTable = dataTableRequest.GetProcessed();

            var result = await model.GetPaginatedForDataTable(
                dataTable,
                x => x.Cliente.Contains(dataTable.Search)
                  || x.CodigoCredito.Contains(dataTable.Search)
                  || x.Sucursal.Contains(dataTable.Search)
                  || x.Promotor.Contains(dataTable.Search)
                  || x.CobradoPor.Contains(dataTable.Search),
                x => x.MontoRecibido,
                x => x.DistInteres);

            await _context.DisposeAsync();
            return Json(result);
        }

        [HttpPost]
        [SecurityFilter("RepHistorialPagos")]
        public async Task<IActionResult> DetHistPagosNcTable(DataTableAjaxRequest dataTableRequest, DateTime fecInicio, DateTime fecFinal, int sucursal, int idOficial)
        {
            var model = await ObtenerConsultaHistorialPagosAsync(fecInicio, fecFinal, sucursal, idOficial, "NC");
            var dataTable = dataTableRequest.GetProcessed();

            var result = await model.GetPaginatedForDataTable(
                dataTable,
                x => x.Cliente.Contains(dataTable.Search)
                  || x.CodigoCredito.Contains(dataTable.Search)
                  || x.Sucursal.Contains(dataTable.Search)
                  || x.Promotor.Contains(dataTable.Search)
                  || x.CobradoPor.Contains(dataTable.Search),
                x => x.MontoRecibido,
                x => x.DistInteres);

            await _context.DisposeAsync();
            return Json(result);
        }

        private async Task<IQueryable<HistorialPagosCompleto>> ObtenerConsultaHistorialPagosAsync(
            DateTime fecInicio,
            DateTime fecFinal,
            int sucursal,
            int idOficial,
            string tipoPago)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower()))
                .FirstOrDefaultAsync();

            IQueryable<HistorialPagosCompleto> model = _context.HistorialPagosCompleto;

            model = model.Where(a =>
                a.Fecha.Date >= fecInicio.Date
                && a.Fecha.Date <= fecFinal.Date
                && a.TipoDePago == tipoPago);

            model = RestriccionesHelper.AplicarRestricciones(
               model,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursal.Equals(usuarioLogeado.Sucursal)),
               data => data.Where(a => a.IdSucursal.HasValue && idsSucursales.Contains(a.IdSucursal.Value)),
               data => data.Where(a => a.IdPromotor.Equals(usuarioLogeado.Id)));

            if (sucursal != 0)
                model = model.Where(a => a.IdSucursal == sucursal);

            if (idOficial != 0)
                model = model.Where(a => a.IdPromotor == idOficial);

            return model;
        }

        public async Task<IActionResult> DetHistPagosNC(DateTime fecInicio, DateTime fecFinal)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            //DATOS QUE SE MUESTRAN EN LA TABLA PAGOS DE NOTAS DE CREDITOS
            List<HistorialPagosNc> model = _context.HistorialPagosNc
                .Where(a => a.Fecha.Date >= fecInicio.Date && a.Fecha.Date <= fecFinal.Date)
                .OrderBy(a => a.Id)
                .ToList();

            model = RestriccionesHelper.AplicarRestricciones_SP(
               model,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursal.Equals(usuarioLogeado.Sucursal)).ToList(),
               data => data.Where(a => sucursalesAsignadas.Any(s => s.IdSucursal == a.IdSucursal)).ToList(),
               data => data.Where(a => a.IdPromotor.Equals(usuarioLogeado.Id)).ToList());

            await _context.DisposeAsync();
            return PartialView("_HistorialPagosTablaNC", model);
        }
        public async Task<IActionResult> CambiarPagoNotaCredito(int idPago, bool notaCredito)
        {
            try
            {
                // Definir los parámetros para el procedimiento almacenado
                var sqlParameters = new[]
                {
                    new SqlParameter
                    {
                        ParameterName = "@IdPago",
                        Value = idPago,
                        SqlDbType = System.Data.SqlDbType.Int
                    },
                    new SqlParameter
                    {
                        ParameterName = "@UserId",
                        Value = _userLoggedId,
                        SqlDbType = System.Data.SqlDbType.UniqueIdentifier,
                        Size = 200  // Ajusta el tamaño si es necesario
                    },
                    new SqlParameter
                    {
                        ParameterName = "@NotaCredito",
                        Value = notaCredito,
                        SqlDbType = System.Data.SqlDbType.Bit
                    }
                };

                // Ejecutar el procedimiento almacenado (no se espera valor de retorno)
                await _context.Database.ExecuteSqlRawAsync("EXEC Credito.CambiarPagosNC @IdPago, @UserId, @NotaCredito", sqlParameters);
                await _context.DisposeAsync();

                // Retornar respuesta en caso de éxito
                return Json(new
                {
                    Success = true
                });
            }
            catch (Exception ex)
            {
                // Retornar respuesta en caso de error
                _logger.LogError(ex, "Error al cambiar un pago de tipo NC");
                return Json(new
                {
                    Success = false,
                    Message = ex.Message
                });
            }
        }

        public IActionResult Desembolsos()
        {
            List<Desembolsos> sucu = _context.Desembolsos.GroupBy(x => x.Sucursal).Select(g => g.First()).ToList();
            List<Desembolso> idDesembolsador = _context.Desembolso.GroupBy(x => x.IdDesembolsador).Select(g => g.First()).ToList();


            ViewBag.sucursal = sucu;

            _context.Dispose();
            return View();
        }

        public async Task<IActionResult> DetCreditosPorVencer(DateTime fecInicio, DateTime fecFinal,int sucursal)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            List<CreditosProximosVencer> model = _context.CreditosProximosVencer
                .Where(a => a.FechaCancelacion >= fecInicio && a.FechaCancelacion <= fecFinal)
                .OrderBy(a => a.FechaCancelacion)
                .ToList();

            model = RestriccionesHelper.AplicarRestricciones_SP(
               model,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursal.Equals(usuarioLogeado.Sucursal)).ToList(),
               data => data.Where(a => sucursalesAsignadas.Any(s => s.IdSucursal == a.IdSucursal)).ToList(),
               data => data.Where(a => a.IdPromotor.Equals(usuarioLogeado.Id)).ToList());

            if (sucursal != 0)
            {
                model = model.Where(a => a.IdSucursal == sucursal).ToList();
            }

            await _context.DisposeAsync();
            return PartialView("_CredPorVencerTabla", model);
        }

        public async Task<IActionResult> RecuperacionPorEstado()
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                 .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();
            List<ObtenerUsuariosResult> colaboradores = await _context.Procedures.ObtenerUsuariosAsync(this._userLoggedId);
            List<RecuperacionPorEstadoResult> model = await _context.Procedures.RecuperacionPorEstadoAsync(null, null, null, null);

            model = RestriccionesHelper.AplicarRestricciones_SP(
               model,
               _applicationUser.UsuarioLogeado,
               data => model.Where(a => a.IdSucursal == usuarioLogeado.Sucursal).ToList(),
               data => model.Where(a => idsSucursales.Contains(a.IdSucursal)).ToList(),
               data => data.Where(a => a.IdOficialCred == usuarioLogeado.Id).ToList());

            var sucursales = await _context.Sucursal.ToListAsync();
            await _context.DisposeAsync();

            ViewBag.Sucursal = sucursales;
            this.ViewBag.Promotores = colaboradores;
            return View(model);
        }
        public async Task<IActionResult> FiltroRecPorEstado(DateTime fecInicio, DateTime fecFinal, int idAnalista = 0, int idSucursal = 0)
        {
            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                 .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();
            List<RecuperacionPorEstadoResult> model = await _context.Procedures.RecuperacionPorEstadoAsync(fecInicio, fecFinal, idAnalista, idSucursal);

            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();
            model = RestriccionesHelper.AplicarRestricciones_SP(
               model,
               _applicationUser.UsuarioLogeado,
               data => model.Where(a => a.IdSucursal == usuarioLogeado.Sucursal).ToList(),
               data => model.Where(a => idsSucursales.Contains(a.IdSucursal)).ToList(),
               data => data.Where(a => a.IdOficialCred == usuarioLogeado.Id).ToList());

            await _context.DisposeAsync();
            return PartialView("_RecPorEstadoTabla", model);
        }
        public async Task<IActionResult> DetPagosPorEstado(int idEstado, DateTime fecInicio, DateTime fecFinal, int idAnalista)
        {
            List<PagosV> model = await _context.PagosV
                .Where(a => a.IdEstadoEnRuta == idEstado && a.IdPromotor == idAnalista && (a.CreadoEn.Date >= fecInicio.Date && a.CreadoEn.Date <= fecFinal.Date))
                .ToListAsync();

            await _context.DisposeAsync();
            return PartialView("_PagosPorEstadoTabla", model);
        }

        public async Task<IActionResult> InformeDelMes()
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();

            int currentYear = DateTime.Now.Year;
            int currentMonth = DateTime.Now.Month;
            int lastDay = DateTime.DaysInMonth(currentYear, currentMonth);

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                 .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();
            List<ObtenerUsuariosResult> colaboradores = await _context.Procedures.ObtenerUsuariosAsync(this._userLoggedId);
            var sucursales = await _context.Sucursal.ToListAsync();
            var sqlParameters = new[]
            {
                new Microsoft.Data.SqlClient.SqlParameter
                {
                    ParameterName = "Start",
                    Value = (new DateTime(currentYear, currentMonth, 1)),
                    SqlDbType = System.Data.SqlDbType.Date
                },
                new Microsoft.Data.SqlClient.SqlParameter
                {
                    ParameterName = "End",
                    Value = (new DateTime(currentYear, currentMonth, lastDay)),
                    SqlDbType = System.Data.SqlDbType.Date
                }
            };

            var result = await _context.SqlQueryAsync<InformeDelMesResult>("EXEC Reporte.InformeDelMes @Start, @End", sqlParameters);
            
            result = RestriccionesHelper.AplicarRestricciones_SP(
               result,
               _applicationUser.UsuarioLogeado,
               data => result.Where(a => a.IdSucursal == usuarioLogeado.Sucursal).ToList(),
               data => result.Where(a => sucursalesAsignadas.Any(s => s.IdSucursal == a.IdSucursal )).ToList(),
               data => result.Where(a => a.IdPromotor == usuarioLogeado.Id).ToList());

            ViewBag.Sucursal = sucursales;
            this.ViewBag.Promotores = colaboradores;
            return View(result);
        }
        public async Task<IActionResult> InformeDelMesFiltro(DateTime fecInicio, DateTime fecFinal, int idOficialCredito, int idSucursal)
        {
            var usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower()))
                .FirstOrDefaultAsync();

            var sqlParameters = new[]
            {
                new SqlParameter("Start", SqlDbType.Date) { Value = fecInicio },
                new SqlParameter("End", SqlDbType.Date) { Value = fecFinal }
            };

            var result = await _context.SqlQueryAsync<InformeDelMesResult>("EXEC Reporte.InformeDelMes @Start, @End", sqlParameters);

            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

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
                    creditosCancelados = creditosCancelados.Where(c => c.IdSucursal == usuarioLogeado.Sucursal).ToList();
                }
                else
                {
                    result = result.Where(a => a.IdPromotor == usuarioLogeado.Id).ToList();
                    creditosCancelados = creditosCancelados.Where(c => c.IdOficial == usuarioLogeado.Id).ToList();
                }
            }

            result.RemoveAll(r => r.IdGrupo == 3); // Eliminar cancelados del result original

            // Aplicar filtros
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

            return PartialView("_InformeDelMesTabla", result);
        }


        public IActionResult ReportePagosAnulados()
        {
            List<HistAnulacionPagoV> model = _context.HistAnulacionPagoV.
                Where(a => a.CreadoEn == DateTime.Now.Date).
                OrderBy(a => a.Id).ToList();
            return View(model);
        }
        public IActionResult ObtenerPagosAnulados(DateTime fechaInicio, DateTime fechaFinal)
        {
            List<HistAnulacionPagoV> model = _context.HistAnulacionPagoV.
                Where(a => a.FechaAnulacion.Date >= fechaInicio.Date && a.FechaAnulacion.Date <= fechaFinal.Date)
                .OrderBy(a => a.Id)
                .ToList();
            _context.Dispose();

            return PartialView("_TablaHistorialPagosAnulados", model);
        }
        public IActionResult RSinRiesgo()
        {
            return View();
        }
        public async Task<IActionResult> ObtenerExcelSinRiesgo(int mes, int anyo)
        {
            List<Hoja1Result> hoja1Results = await _context.Procedures.Hoja1Async(mes, anyo);
            List<Hoja2Result> hoja2Results = await _context.Procedures.Hoja2Async(mes, anyo);
            using (var package = new ExcelPackage())
            {
                var hoja1Worksheet = package.Workbook.Worksheets.Add("Hoja1");
                var hoja2Worksheet = package.Workbook.Worksheets.Add("Hoja2");

                hoja1Worksheet.Cells[1, 1].Value = "tipo_ent";
                hoja1Worksheet.Cells[1, 2].Value = "num_corre";
                hoja1Worksheet.Cells[1, 3].Value = "fec_rep";
                hoja1Worksheet.Cells[1, 4].Value = "depart";
                hoja1Worksheet.Cells[1, 5].Value = "cedula";
                hoja1Worksheet.Cells[1, 6].Value = "Nombre";
                hoja1Worksheet.Cells[1, 7].Value = "tip_cre";
                hoja1Worksheet.Cells[1, 8].Value = "fec_desem";
                hoja1Worksheet.Cells[1, 9].Value = "tip_obli";
                hoja1Worksheet.Cells[1, 10].Value = "mont_auto";
                hoja1Worksheet.Cells[1, 11].Value = "plazo";
                hoja1Worksheet.Cells[1, 12].Value = "frec_pago";
                hoja1Worksheet.Cells[1, 13].Value = "Saldo";
                hoja1Worksheet.Cells[1, 14].Value = "estado";
                hoja1Worksheet.Cells[1, 15].Value = "mont_venci";
                hoja1Worksheet.Cells[1, 16].Value = "antig_mora";
                hoja1Worksheet.Cells[1, 17].Value = "tip_gara";
                hoja1Worksheet.Cells[1, 18].Value = "for_recup";
                hoja1Worksheet.Cells[1, 19].Value = "NumCredito";
                hoja1Worksheet.Cells[1, 20].Value = "MontoCuota";
                for (int i = 0; i < hoja1Results.Count; i++)
                {
                    hoja1Worksheet.Cells[i + 2, 1].Value = hoja1Results[i].tipo_ent;
                    hoja1Worksheet.Cells[i + 2, 2].Value = hoja1Results[i].num_corre;
                    hoja1Worksheet.Cells[i + 2, 3].Value = hoja1Results[i].fec_rep;
                    hoja1Worksheet.Cells[i + 2, 4].Value = hoja1Results[i].depart;
                    hoja1Worksheet.Cells[i + 2, 5].Value = hoja1Results[i].cedula;
                    hoja1Worksheet.Cells[i + 2, 6].Value = hoja1Results[i].Nombre;
                    hoja1Worksheet.Cells[i + 2, 7].Value = hoja1Results[i].tip_cre;
                    hoja1Worksheet.Cells[i + 2, 8].Value = hoja1Results[i].fec_desem;
                    hoja1Worksheet.Cells[i + 2, 9].Value = hoja1Results[i].tip_obli;
                    hoja1Worksheet.Cells[i + 2, 10].Value = hoja1Results[i].mont_auto;
                    hoja1Worksheet.Cells[i + 2, 11].Value = hoja1Results[i].plazo;
                    hoja1Worksheet.Cells[i + 2, 12].Value = hoja1Results[i].frec_pago;
                    hoja1Worksheet.Cells[i + 2, 13].Value = hoja1Results[i].Saldo;
                    hoja1Worksheet.Cells[i + 2, 14].Value = hoja1Results[i].estado;
                    hoja1Worksheet.Cells[i + 2, 15].Value = hoja1Results[i].mont_venci;
                    hoja1Worksheet.Cells[i + 2, 16].Value = hoja1Results[i].antig_mora;
                    hoja1Worksheet.Cells[i + 2, 17].Value = hoja1Results[i].tip_gara;
                    hoja1Worksheet.Cells[i + 2, 18].Value = hoja1Results[i].for_recup;
                    hoja1Worksheet.Cells[i + 2, 19].Value = hoja1Results[i].NumCredito;
                    hoja1Worksheet.Cells[i + 2, 20].Value = hoja1Results[i].MontoCuota;
                }
                hoja2Worksheet.Cells[1, 1].Value = "ENTIDAD";
                hoja2Worksheet.Cells[1, 2].Value = "FECHA DE REPORTE";
                hoja2Worksheet.Cells[1, 3].Value = "IDENTIFICACION";
                hoja2Worksheet.Cells[1, 4].Value = "TIPO DE PERSONA";
                hoja2Worksheet.Cells[1, 5].Value = "NACIONALIDAD";
                hoja2Worksheet.Cells[1, 6].Value = "SEXO";
                hoja2Worksheet.Cells[1, 7].Value = "FECHA DE NACIMIENTO";
                hoja2Worksheet.Cells[1, 8].Value = "ESTADO CIVIL";
                hoja2Worksheet.Cells[1, 9].Value = "DIRECCION DOMICILIO";
                hoja2Worksheet.Cells[1, 10].Value = "DEPARTAMENTO DOMICILIO";
                hoja2Worksheet.Cells[1, 11].Value = "MUNICIPIO DOMICILIO";
                hoja2Worksheet.Cells[1, 12].Value = "DIRECCION TRABAJO";
                hoja2Worksheet.Cells[1, 13].Value = "DEPARTAMENTO TRABAJO";
                hoja2Worksheet.Cells[1, 14].Value = "MUNICIPIO TRABAJO";
                hoja2Worksheet.Cells[1, 15].Value = "TELEFONO DOMICILIAR";
                hoja2Worksheet.Cells[1, 16].Value = "TELEFONO TRABAJO";
                hoja2Worksheet.Cells[1, 17].Value = "CELULAR";
                hoja2Worksheet.Cells[1, 18].Value = "CORREO ELECTRONICO";
                hoja2Worksheet.Cells[1, 19].Value = "OCUPACION";
                hoja2Worksheet.Cells[1, 20].Value = "ACTIVIDAD ECONOMICA";
                hoja2Worksheet.Cells[1, 21].Value = "SECTOR";

                for (int i = 0; i < hoja2Results.Count; i++)
                {
                    hoja2Worksheet.Cells[i + 2, 1].Value = hoja2Results[i].ENTIDAD;
                    hoja2Worksheet.Cells[i + 2, 2].Value = hoja2Results[i].fec_rep;
                    hoja2Worksheet.Cells[i + 2, 3].Value = hoja2Results[i].IDENTIFICACION;
                    hoja2Worksheet.Cells[i + 2, 4].Value = hoja2Results[i].TIPODEPERSONA;
                    hoja2Worksheet.Cells[i + 2, 5].Value = hoja2Results[i].NACIONALIDAD;
                    hoja2Worksheet.Cells[i + 2, 6].Value = hoja2Results[i].SEXO;
                    hoja2Worksheet.Cells[i + 2, 7].Value = hoja2Results[i].FECHADENACIMIENTO;
                    hoja2Worksheet.Cells[i + 2, 8].Value = hoja2Results[i].ESTADOCIVIL;
                    hoja2Worksheet.Cells[i + 2, 9].Value = hoja2Results[i].DIRECCIONDOMICILIO;
                    hoja2Worksheet.Cells[i + 2, 10].Value = hoja2Results[i].DEPARTAMENTODOMICILIO;
                    hoja2Worksheet.Cells[i + 2, 11].Value = hoja2Results[i].MUNICIPIODOMICILIO;
                    hoja2Worksheet.Cells[i + 2, 12].Value = hoja2Results[i].DIRECCIONTRABAJO;
                    hoja2Worksheet.Cells[i + 2, 13].Value = hoja2Results[i].DEPARTAMENTOTRABAJO;
                    hoja2Worksheet.Cells[i + 2, 14].Value = hoja2Results[i].MUNICIPIOTRABAJO;
                    hoja2Worksheet.Cells[i + 2, 15].Value = hoja2Results[i].TELEFONODOMICILIAR;
                    hoja2Worksheet.Cells[i + 2, 16].Value = hoja2Results[i].TELEFONOTRABAJO;
                    hoja2Worksheet.Cells[i + 2, 17].Value = hoja2Results[i].CELULAR;
                    hoja2Worksheet.Cells[i + 2, 18].Value = hoja2Results[i].CORREOELECTRONICO;
                    hoja2Worksheet.Cells[i + 2, 19].Value = hoja2Results[i].OCUPACION;
                    hoja2Worksheet.Cells[i + 2, 20].Value = hoja2Results[i].ACTIVIDADECONOMICA;
                    hoja2Worksheet.Cells[i + 2, 21].Value = hoja2Results[i].SECTOR;
                }
                if (hoja2Results != null && hoja2Results.Count > 0)
                {
                    int[] numeroColumna = new[] { 7 };
                    var table = hoja2Worksheet.Tables.FirstOrDefault();
                    ExcelHelper.SetColumnsFormat(hoja2Worksheet, table, numeroColumna, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
                }
                MemoryStream stream = new MemoryStream();
                package.SaveAs(stream);
                stream.Position = 0;
                DateTime fechaActual = DateTime.Now;
                string nombreArchivo = $"MP{fechaActual.ToString("yyyyMMdd")}.OFL.xlsx";

                await _context.DisposeAsync();

                return File(stream, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", nombreArchivo);
            }
        }

        public async Task<IActionResult> RecuperacionesPromotor()
        {
            //List<DatosGeneralesColaborador> gestores = new List<DatosGeneralesColaborador>();
            //gestores = await _context.DatosGeneralesColaborador.Where(a => a.Puesto == 1).ToListAsync();
            List<ObtenerUsuariosConCarteraResult> colaboradores = await _context.Procedures.ObtenerUsuariosConCarteraAsync(this._userLoggedId);

            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            colaboradores = RestriccionesHelper.AplicarRestricciones_SP(
              colaboradores,
              _applicationUser.UsuarioLogeado,
              data => data.Where(a => a.IdSucursal == _applicationUser.UsuarioLogeado.IdSucursal).ToList(),
              data => data.Where(a => idsSucursales.Contains(a.IdSucursal)).ToList(),
              data => data.Where(a => a.Id == _applicationUser.UsuarioLogeado.Id).ToList());

            var sucursales = await _context.Sucursal.ToListAsync();
            await _context.DisposeAsync();

            this.ViewBag.Sucursal = sucursales;
            this.ViewBag.Gestores = colaboradores;
            await _context.DisposeAsync();

            return View();
        }
        public async Task<IActionResult> RecuperacionesPromotorFiltro(int idPromotor,int idSucursal, DateTime fechaInicio, DateTime fechaFinal)
        {
            var connection = new SqlConnection(_configuration.GetConnectionString("DefaultConnection"));
            var storedProcedureName = "Reporte.RecuperacionesGestor";
            var values = new { FechaInicio = fechaInicio, FechaFinal = fechaFinal };
            var results = await connection.QueryAsync<ModeloRecupGestor>(storedProcedureName, values, commandType: CommandType.StoredProcedure);

            await connection.DisposeAsync();

            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            // TODO: restriccion manual
            if (!(_applicationUser.UsuarioLogeado.IdPuesto == (int)EnumPuestos.GerenteGeneral || _applicationUser.UsuarioLogeado.IdPuesto == (int)EnumPuestos.SuperAdministrador))
            {
                if(_applicationUser.UsuarioLogeado.IdPuesto == (int)EnumPuestos.GerenteRegional)
                {
                    results = results.Where(a => idsSucursales.Contains(a.IdSucursal)).ToList();
                }
                else if (_applicationUser.UsuarioLogeado.IdPuesto == (int)EnumPuestos.SupervisorDeCreditos
                    || _applicationUser.UsuarioLogeado.IdPuesto == (int)EnumPuestos.Desembolsador
                    || _applicationUser.UsuarioLogeado.IdPuesto == (int)EnumPuestos.GerenteOperativa
                    || _applicationUser.UsuarioLogeado.IdPuesto == (int)EnumPuestos.Cajero)
                {
                    //Aplicar restriccion por sucursal.                    
                    results = results.Where(a => a.IdSucursal == _applicationUser.UsuarioLogeado.IdSucursal).ToList();
                }
                else
                {
                    //Solo puede ver su cartera.
                    results = results.Where(a => a.IdPromotor == _applicationUser.UsuarioLogeado.Id).ToList();
                }
            }

            if (idSucursal != 0)
                results = results.Where(a => a.IdSucursal == idSucursal).ToList();
            if (idPromotor > 0)
                results = results.Where(a => a.IdPromotor == idPromotor).ToList();

            await _context.DisposeAsync();
            return PartialView("_DetRecuperacionesPromotor", results);
        }

        public async Task<IActionResult> RecupUsuario()
        {
            List<DatosGeneralesColaborador> gestores = new List<DatosGeneralesColaborador>();
            gestores = await _context.DatosGeneralesColaborador.Where(a => a.Estado.Value).OrderBy(a => a.Nombres).ToListAsync();
            await _context.DisposeAsync();

            this.ViewBag.Gestores = gestores;
            await _context.DisposeAsync();

            return View();
        }
        public async Task<IActionResult> RecupUsuarioFiltro(int idUsuario, DateTime fechaInicio, DateTime fechaFinal)
        {
            var connection = new SqlConnection(_configuration.GetConnectionString("DefaultConnection"));
            var storedProcedureName = "Reporte.RecuperacionesUsuario";
            var values = new { FechaInicio = fechaInicio, FechaFinal = fechaFinal };
            var results = await connection.QueryAsync<ModeloRecupUsuario>(storedProcedureName, values, commandType: CommandType.StoredProcedure);

            await connection.DisposeAsync();

            if (idUsuario > 0)
            {
                results = results.Where(a => a.IdUsuario == idUsuario).ToList();
            }

            await _context.DisposeAsync();
            return PartialView("_DetRecupUsurio", results);
        }

        public async Task<IActionResult> RepGeolocalizacion()
        {
            List<DatosGeneralesColaboradorV> colaboradores = await _context.DatosGeneralesColaboradorV
                .Where(a => a.Estado.Value)
                .OrderBy(a => a.Nombres)
                .ToListAsync();

            await _context.DisposeAsync();
            return View(colaboradores);
        }

        public async Task<IActionResult> ObtenerGeolocalizaciones(int? oficialCredito, string fechaReporte)
        {
            DateTime fechaReporteDate;
            try
            {
                fechaReporteDate = DateTime.ParseExact(fechaReporte, "dd/MM/yyyy", CultureInfo.InvariantCulture);
            }
            catch (FormatException ex)
            {
                return BadRequest("Formato de fecha no válido: " + ex.Message);
            }

            var data = await _context.Procedures.SP_UltimaUbicUsuarioAsync(fechaReporteDate);
            if (oficialCredito.HasValue && oficialCredito.Value > 0)
            {
                data = data.Where(a => a.IdColaborador == oficialCredito.Value).ToList();
            }

            await _context.DisposeAsync();
            return Ok(data);
        }
        public async Task<IActionResult> RepGeolocalizacionCliente()
        {
            List<DatosGeneralesColaboradorV> colaboradores = await _context.DatosGeneralesColaboradorV
                .Where(a => a.Estado.Value && a.Puesto == 1)
                .OrderBy(a => a.Nombres)
                .ToListAsync();
            await _context.DisposeAsync();

            return View(colaboradores);
        }
        public async Task<IActionResult> ObtenerGeolocalizacionesClientes(int oficialCredito)
        {
            try
            {
                var data = await _context.GeoDataPorCliente.Where(a => a.IdPromotor == oficialCredito).ToListAsync();
                await _context.DisposeAsync();

                return Ok(data);
            }
            catch (Exception ex)
            {
                return BadRequest("Ha ocurrido un error obteniendo la geodata" + ex.Message);
            }

        }

        [HttpGet]
        public async Task<JsonResult> OficialSucursal(int idSucursal)
        {
            List<ObtenerUsuariosConCarteraResult> colaboradores = await _context.Procedures.ObtenerUsuariosConCarteraAsync(this._userLoggedId);

            var oficial = colaboradores.Where(c => c.IdSucursal == idSucursal)
                            .Select(c => new { c.Id, c.Nombre, c.Apellido })
                            .ToList();

            await _context.DisposeAsync();
            return Json(oficial);
        }

        [HttpGet]
        public async Task<JsonResult> ColaboradorDesembolsador(int idSucursal)
        {
            List<int> puestos = new List<int> { (int)EnumPuestos.Desembolsador, (int)EnumPuestos.SupervisorDeCreditos, (int)EnumPuestos.GerenteOperativa };
            List<DatosGeneralesColaborador> colaboradores = _context.DatosGeneralesColaborador
                .Where(dc => dc.Estado == true && puestos.Contains(dc.Puesto) && dc.Sucursal == idSucursal).OrderBy(c => c.Sucursal)
                .ToList();

            var oficial = colaboradores.Where(c => c.Sucursal == idSucursal)
                            .Select(c => new { c.Id, c.Nombres, c.Apellidos })
                            .ToList();

            await _context.DisposeAsync();
            return Json(oficial);
        }

        [HttpGet]
        public async Task<IActionResult> ClientesCuotasPendientes()
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();

            List<ObtenerUsuariosConCarteraResult> colaboradores = await _context.Procedures.ObtenerUsuariosConCarteraAsync(this._userLoggedId);

            colaboradores = RestriccionesHelper.AplicarRestricciones_SP(
               colaboradores,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursal == _applicationUser.UsuarioLogeado.IdSucursal).ToList(),
               data => data.Where(a => sucursalesAsignadas.Any(s => s.IdSucursal == a.IdSucursal)).ToList(),
               data => data.Where(a => a.Id == _applicationUser.UsuarioLogeado.Id).ToList());
            List<Sucursal> sucursal = _context.Sucursal.ToList();

            this.ViewBag.Gestores = colaboradores;
            this.ViewBag.Sucursal = sucursal;
            await _context.DisposeAsync();
            return View();
        }

        public async Task<IActionResult> ClientesCuotasPendientesFiltro(int idSucursal,int idPromotor,int numInicio,int numFinal,int estado)
        {
            try
            {
                var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();

                //aplicando Refactorizacion 

                var result = await _context.Procedures.sp_clientesCuotasMoraAsync(numInicio,numFinal);

                result = RestriccionesHelper.AplicarRestricciones_SP(
                    result,
                    _applicationUser.UsuarioLogeado,
                    result => result.Where(r => r.idSucursal == _applicationUser.UsuarioLogeado.IdSucursal).ToList(),
                    result => result.Where(r => sucursalesAsignadas.Any(s=> s.IdSucursal == r.idSucursal)).ToList(),
                    result => result.Where(r => r.idOficialCredito == _applicationUser.UsuarioLogeado.Id).ToList());

                if (idSucursal != 0)
                    result = result.Where(a => a.idSucursal == idSucursal).ToList();
                if(idPromotor != 0)
                    result = result.Where(a => a.idOficialCredito == idPromotor).ToList();
                if(estado != 0)
                    result = result.Where(a => a.IdEstado == estado).ToList();

                return PartialView("_ClientesCuotaPendiente",result);
            }
            catch(Exception ex)
            {
                _logger.LogError("error al cargar los datos", ex);
                return View();
            }
        }

        [HttpGet]
        [SecurityFilter("ComparativoMes")]
        public async Task<IActionResult> ComparativoMes()
        {
            if (ReporteCierreHelper.EstaEnVentanaCierreIndicadores(DateTime.Now))
                return View("BloqueoCierreIndicadores");

            var usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .FirstOrDefaultAsync(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower()));

            await _context.Procedures.IndicadoresPromotorAsync();

            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();

            var fechaInicio = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
            var fechaFin = DateTime.Now.Date;

            var indicadoresMes = await _context.IndicadoresColaborador
                .Where(d => d.FechaCreacion >= fechaInicio && d.FechaCreacion <= fechaFin)
                .ToListAsync();

            var todosLosGestores = await _context.GrupoSupervisoresV.ToListAsync();

            // 🔹 Filtrar gestores según puesto
            if (!(usuarioLogeado.Puesto == (int)EnumPuestos.GerenteGeneral || usuarioLogeado.Puesto == (int)EnumPuestos.SuperAdministrador))
            {
                if (usuarioLogeado.Puesto == (int)EnumPuestos.GerenteRegional)
                {
                    var nombresSucursales = sucursalesAsignadas.Select(s => s.Nombre).ToList();

                    todosLosGestores = _context.GrupoSupervisoresV
                        .Where(g => nombresSucursales.Contains(g.Sucursal)).ToList();

                    indicadoresMes = indicadoresMes
                        .Where(d => nombresSucursales.Contains(d.Sucursal))
                        .ToList();

                }
                else if (usuarioLogeado.Puesto == (int)EnumPuestos.GerenteOperativa)
                {
                    todosLosGestores = todosLosGestores
                        .Where(c => c.Sucursal.Equals(_applicationUser.UsuarioLogeado.Sucursal))
                        .ToList();

                    indicadoresMes = indicadoresMes
                        .Where(d => d.Sucursal.Equals(_applicationUser.UsuarioLogeado.Sucursal))
                        .ToList();
                }
                else if (usuarioLogeado.Puesto == (int)EnumPuestos.SupervisorDeCreditos)
                {
                    var gestoresDelSupervisor = await _context.GrupoSupervisoresV
                        .Where(g => g.IdSupervisor == usuarioLogeado.Id)
                        .Select(g => g.IdGestor)
                        .ToListAsync();

                    todosLosGestores = todosLosGestores
                        .Where(c => gestoresDelSupervisor.Contains(c.IdGestor))
                        .ToList();

                    indicadoresMes = indicadoresMes
                        .Where(d => d.IdAnalista.HasValue && gestoresDelSupervisor.Contains(d.IdAnalista.Value))
                        .ToList();
                }
                else
                {
                    todosLosGestores = todosLosGestores
                        .Where(c => c.IdGestor == usuarioLogeado.Id)
                        .ToList();

                    indicadoresMes = indicadoresMes
                        .Where(d => d.Analista.Equals(_applicationUser.UsuarioLogeado.Nombre))
                        .ToList();
                }
            }

            var colaboradores = todosLosGestores
                .Select(c => new AnalistaDTO
                {
                    IdAnalista = c.IdGestor,
                    Analista = c.NombreGestor,
                    Sucursal = c.Sucursal,
                    IdSupervisor = c.IdSupervisor,
                    NombreSupervisor = c.NombreSupervisor,
                })
                .ToList();

            List<Sucursal> suc = await _context.Sucursal.ToListAsync();
            ViewBag.Sucursal = suc;

            await _context.DisposeAsync();

            return View(colaboradores);
        }


        public async Task<IActionResult> ComparativoMesFiltro([FromBody] ComparativaMesDTO filtro)
        {
            if (ReporteCierreHelper.EstaEnVentanaCierreIndicadores(DateTime.Now))
                return StatusCode(StatusCodes.Status423Locked, ReporteCierreHelper.ObtenerRespuestaBloqueoIndicadores());

            //generar metas actuales y guardar en la tabla
            await _context.Procedures.IndicadoresPromotorAsync();

            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();

            // Convertimos a lista de IDs
            var nombreSucursales = sucursalesAsignadas.Select(s => s.Nombre).ToList();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            List<DateTime> listaFechas = new();

            listaFechas.Add(filtro.FechaInicio);
            listaFechas.Add(filtro.FechaFin);

            List<IndicadoresColaborador> ResultadoFiltro = _context.IndicadoresColaborador
                    .Where(d => listaFechas.Contains(d.FechaCreacion.Value.Date) && filtro.Analistas.Contains(d.IdAnalista.Value)).ToList();

            // Convertir la lista de IDs a un string separados por comas
            string analistasCsv = string.Join(",", filtro.Analistas);

            //informacion de sucursl
            var dataSucursalInicio = await _context.Procedures.IndicadoresPorSucursalAsync(analistasCsv, filtro.FechaInicio.Date);

            var dataSucursalFin = await _context.Procedures.IndicadoresPorSucursalAsync(analistasCsv, filtro.FechaFin.Date);
            //informacion de supervisor
            var dataSupervisorInicio = await _context.Procedures.IndicadoresPorSupervisorAsync(analistasCsv, filtro.FechaInicio.Date);

            var dataSupervisorFin = await _context.Procedures.IndicadoresPorSupervisorAsync(analistasCsv, filtro.FechaFin.Date);
            //informacion global
            var dataGlobalInicio = await _context.Procedures.IndicadoresGlobalesAsync(analistasCsv,filtro.FechaInicio.Date);
            var dataGlobalFin = await _context.Procedures.IndicadoresGlobalesAsync(analistasCsv,filtro.FechaFin.Date);

            var indicadoresVencidos  = await _context.Procedures.ComparativoIndicadoresVencidosAsync(analistasCsv, filtro.FechaFin.Date, filtro.FechaInicio.Date);

            var indicadoresVencidosSucursal = await _context.Procedures.ComparativoIndicadoresVencidosSucursalAsync(analistasCsv, filtro.FechaFin.Date, filtro.FechaInicio.Date);

            var indicadoresVencidosSupervisor = await _context.Procedures.ComparativoIndicadoresVencidosSupervisorAsync(analistasCsv, filtro.FechaFin.Date, filtro.FechaInicio.Date);

            // TODO: restriccion manual
            if (!(usuarioLogeado.Puesto == (int)EnumPuestos.GerenteGeneral || usuarioLogeado.Puesto == (int)EnumPuestos.SuperAdministrador))
            {
                if (usuarioLogeado.Puesto == (int)EnumPuestos.GerenteRegional)
                {
                    ResultadoFiltro = ResultadoFiltro.Where(a => nombreSucursales.Contains(a.Sucursal)).ToList();
                    dataSucursalInicio = dataSucursalInicio.Where(a => nombreSucursales.Contains(a.Sucursal)).ToList();
                    dataSucursalFin = dataSucursalFin.Where(a => nombreSucursales.Contains(a.Sucursal)).ToList();
                    dataSupervisorInicio = dataSupervisorInicio.Where(a => nombreSucursales.Contains(a.Sucursal)).ToList();
                    dataSupervisorFin = dataSupervisorFin.Where(a => nombreSucursales.Contains(a.Sucursal)).ToList();
                    indicadoresVencidos = indicadoresVencidos.Where(a => nombreSucursales.Contains(a.Sucursal)).ToList();
                    indicadoresVencidosSucursal = indicadoresVencidosSucursal.Where(i => nombreSucursales.Contains(i.Sucursal)).ToList();
                    indicadoresVencidosSupervisor = indicadoresVencidosSupervisor.Where(i => nombreSucursales.Contains(i.Sucursal)).ToList();
                }
                else if (usuarioLogeado.Puesto == (int)EnumPuestos.SupervisorDeCreditos
                    || usuarioLogeado.Puesto == (int)EnumPuestos.Desembolsador
                    || usuarioLogeado.Puesto == (int)EnumPuestos.GerenteOperativa
                    || usuarioLogeado.Puesto == (int)EnumPuestos.Cajero)
                {
                    //Aplicar restriccion por sucursal.                    
                    ResultadoFiltro = ResultadoFiltro.Where(a => a.Sucursal.Equals(usuarioLogeado.NombreSucursal)).ToList();
                    dataSucursalInicio = dataSucursalInicio.Where(a => a.Sucursal.Equals(usuarioLogeado.NombreSucursal)).ToList();
                    dataSucursalFin = dataSucursalFin.Where(a => a.Sucursal.Equals(usuarioLogeado.NombreSucursal)).ToList();
                    dataSupervisorInicio = dataSupervisorInicio.Where(a => a.Sucursal.Equals(usuarioLogeado.NombreSucursal)).ToList();
                    dataSupervisorFin = dataSupervisorFin.Where(a => a.Sucursal.Equals(usuarioLogeado.NombreSucursal)).ToList();
                    indicadoresVencidos = indicadoresVencidos.Where(a => a.Sucursal.Equals(usuarioLogeado.NombreSucursal)).ToList();
                    indicadoresVencidosSucursal = indicadoresVencidosSucursal.Where(i => i.Sucursal.Equals(i.Sucursal)).ToList();
                    indicadoresVencidosSupervisor = indicadoresVencidosSupervisor.Where(i => i.Sucursal.Equals(i.Sucursal)).ToList();
                }
                else
                {
                    //Solo puede ver su cartera.
                    ResultadoFiltro = ResultadoFiltro.Where(a => a.Analista.Equals(usuarioLogeado.Nombres + " " + usuarioLogeado.Apellidos)).ToList();
                    dataSucursalInicio = dataSucursalInicio.Where(a => a.Sucursal.Equals(usuarioLogeado.NombreSucursal)).ToList();
                    dataSucursalFin = dataSucursalFin.Where(a => a.Sucursal.Equals(usuarioLogeado.NombreSucursal)).ToList();
                    indicadoresVencidos = indicadoresVencidos.Where(a => a.IdAnalista == this._applicationUser.UsuarioLogeado.Id).ToList();
                    indicadoresVencidosSucursal = indicadoresVencidosSucursal.Where(i => i.Sucursal.Equals(i.Sucursal)).ToList();

                }
            }
            //aplicando filtro por sucursal 
            if (filtro.Sucursal != "0")
            {
                ResultadoFiltro = ResultadoFiltro.Where(a => a.Sucursal.Equals(filtro.Sucursal)).ToList();
                dataSucursalInicio = dataSucursalInicio.Where(a => a.Sucursal.Equals(filtro.Sucursal)).ToList();
                dataSucursalFin = dataSucursalFin.Where(a => a.Sucursal.Equals(filtro.Sucursal)).ToList();
                dataSupervisorInicio = dataSupervisorInicio.Where(a => a.Sucursal.Equals(filtro.Sucursal)).ToList();
                dataSupervisorFin = dataSupervisorFin.Where(a => a.Sucursal.Equals(filtro.Sucursal)).ToList();
                indicadoresVencidos = indicadoresVencidos.Where(a => a.Sucursal.Equals(filtro.Sucursal)).ToList();
                indicadoresVencidosSupervisor = indicadoresVencidosSupervisor.Where(i => i.Sucursal.Equals(filtro.Sucursal)).ToList();
            }

            ComparativaIndicadoresViewModel data = new()
            {
                DatosFecha1 = ResultadoFiltro.Where(r => r.FechaCreacion.Value.Date == filtro.FechaInicio.Date).ToList(),
                DatosFecha2 = ResultadoFiltro.Where(r => r.FechaCreacion.Value.Date == filtro.FechaFin.Date).ToList()

            };

            ComparativaSucursalViewModel data2 = new()
            {
                DatosFecha1 = dataSucursalInicio,
                DatosFecha2 = dataSucursalFin
            };

            ComparativaSupervisorViewModel data3 = new()
            {
                DatosFecha1 = dataSupervisorInicio,
                DatosFecha2 = dataSupervisorFin
            };
            ComparativoGlobal data4 = new()
            {
                DatosFecha1 = dataGlobalInicio,
                DatosFecha2 = dataGlobalFin
            };

            await _context.DisposeAsync();
            var result = new
            {
                vista1 = RenderRazorViewToString("_ComparativaMes", data),
                vista2 = RenderRazorViewToString("../Preview/_ComparativaMesSucursal", data2),
                vista3 = RenderRazorViewToString("../Preview/_ComparativaMesSupervisor", data3),
                vista4 = RenderRazorViewToString("../Preview/_ComparativaMesGlobal", data4),
                vista5 = RenderRazorViewToString("../Preview/_ComparativoVencidos", indicadoresVencidos),
                vista6 = RenderRazorViewToString("../Preview/_ComparativoVencidosSucursal", indicadoresVencidosSucursal),
                vista7 = RenderRazorViewToString("../Preview/_ComparativoVencidoSupervisor", indicadoresVencidosSupervisor)
            };

            return Json(result);
        }
        public async Task<IActionResult> SaldosPorPromotor(int idPromotor)
        {
            SaldosPorPromotorV model = await _context.SaldosPorPromotorV.FirstOrDefaultAsync(a => a.IdPromotor == idPromotor);
            return PartialView("_InfoSaldos", model);

        }
        [HttpGet]
        public async Task<IActionResult> ObtenerNombreColaborador(int id)
        {
            var col = await _context.DatosGeneralesColaborador.FindAsync(id);
            var nombre = col != null ? $"{col.Nombres} {col.Apellidos}" : "No encontrado";
            return Content(nombre);
        }

        [HttpGet]
        public async Task<IActionResult> ObtenerColaboradoresCandidatos(int idDesembolso)
        {
            var desembolso = await _context.Desembolso.FindAsync(idDesembolso);
            if (desembolso == null)
                return Json(new List<object>());

            List<int> puestos = new List<int> { (int)EnumPuestos.Desembolsador, (int)EnumPuestos.SupervisorDeCreditos, (int)EnumPuestos.GerenteOperativa };
            var colaboradores = await _context.DatosGeneralesColaborador
                .Where(dc => dc.Estado == true && puestos.Contains(dc.Puesto) && dc.Sucursal == desembolso.IdSucursal)
                .Select(c => new { id = c.Id, nombre = c.Nombres + " " + c.Apellidos })
                .ToListAsync();

            return Json(colaboradores);
        }
        [HttpPost]
        public async Task<IActionResult> ActualizarColaborador(int idDesembolso, int nuevoColaboradorId)
        {
            var desembolso = await _context.Desembolso.FindAsync(idDesembolso);
            if (desembolso == null)
                return Json(new { success = false });

            desembolso.IdDesembolsador = nuevoColaboradorId;
            await _context.SaveChangesAsync();

            return Json(new { success = true });
        }
        
        public async Task<IActionResult> ComiteMora()
        {
            var sucursales = await _context.Sucursal.ToListAsync();
            var comentarios = await _context.ComentarioComiteMora
                .AsNoTracking()
                .Where(x => x.Activo)
                .OrderBy(x => x.Orden)
                .ThenBy(x => x.Nombre)
                .ToListAsync();

            ViewBag.Sucursal = sucursales;
            ViewBag.ComentariosComiteMora = comentarios;

            await _context.DisposeAsync();
            return View();
        }

        [SecurityFilter("ComiteInactivos")]
        public async Task<IActionResult> ComiteInactivos()
        {
            ViewBag.Sucursal = await _context.Sucursal
                .AsNoTracking()
                .OrderBy(x => x.Nombre)
                .ToListAsync();
            return View();
        }

        [HttpPost]
        [SecurityFilter("ComiteInactivos")]
        public async Task<IActionResult> ClientesInactivosComiteTable(
            DataTableAjaxRequest dataTableRequest,
            DateTime fechaInicio,
            DateTime fechaFin,
            int sucursal = 0,
            int idOficial = 0)
        {
            var dataTable = dataTableRequest.GetProcessed();
            var inicio = fechaInicio.Date;
            var fin = fechaFin.Date.AddDays(1);
            var query = _context.ClientesInactivosComiteV
                .AsNoTracking()
                .Where(x => x.FechaCancelacion >= inicio && x.FechaCancelacion < fin);

            query = await AplicarRestriccionesComiteInactivosAsync(query);
            if (sucursal > 0) query = query.Where(x => x.IdSucursal == sucursal);
            if (idOficial > 0) query = query.Where(x => x.IdPromotor == idOficial);
            query = query.OrderBy(x => x.TieneComiteHoy == true).ThenBy(x => x.Cliente);

            return Json(await query.GetPaginatedForDataTable(
                dataTable,
                x => x.Cliente.Contains(dataTable.Search) ||
                     x.Cedula.Contains(dataTable.Search) ||
                     x.Promotor.Contains(dataTable.Search) ||
                     x.TipoNegocio.Contains(dataTable.Search)));
        }

        [HttpPost]
        [SecurityFilter("ComiteInactivos")]
        public async Task<IActionResult> HistorialComiteInactivosTable(
            DataTableAjaxRequest dataTableRequest,
            DateTime fechaInicio,
            DateTime fechaFin,
            int sucursal = 0,
            int idOficial = 0)
        {
            var dataTable = dataTableRequest.GetProcessed();
            var inicio = fechaInicio.Date;
            var fin = fechaFin.Date.AddDays(1);
            var query = _context.ComiteInactivosV
                .AsNoTracking()
                .Where(x => x.FechaComite >= inicio && x.FechaComite < fin);

            query = await AplicarRestriccionesComiteInactivosAsync(query);
            if (sucursal > 0) query = query.Where(x => x.IdSucursal == sucursal);
            if (idOficial > 0) query = query.Where(x => x.IdPromotor == idOficial);

            return Json(await query.GetPaginatedForDataTable(
                dataTable,
                x => x.Cliente.Contains(dataTable.Search) ||
                     x.Cedula.Contains(dataTable.Search) ||
                     x.Promotor.Contains(dataTable.Search) ||
                     x.Descripcion.Contains(dataTable.Search)));
        }

        [HttpGet]
        [SecurityFilter("ComiteInactivos")]
        public async Task<IActionResult> DescargarExcelComiteInactivos(DateTime fechaInicio, DateTime fechaFin, int sucursal = 0, int idOficial = 0)
        {
            var inicio = fechaInicio.Date;
            var fin = fechaFin.Date.AddDays(1);
            var pendientes = _context.ClientesInactivosComiteV.AsNoTracking().Where(x => x.FechaCancelacion >= inicio && x.FechaCancelacion < fin);
            pendientes = await AplicarRestriccionesComiteInactivosAsync(pendientes);
            var comites = _context.ComiteInactivosV.AsNoTracking().Where(x => x.FechaComite >= inicio && x.FechaComite < fin);
            comites = await AplicarRestriccionesComiteInactivosAsync(comites);
            if (sucursal > 0) { pendientes = pendientes.Where(x => x.IdSucursal == sucursal); comites = comites.Where(x => x.IdSucursal == sucursal); }
            if (idOficial > 0) { pendientes = pendientes.Where(x => x.IdPromotor == idOficial); comites = comites.Where(x => x.IdPromotor == idOficial); }
            var clientes = await pendientes.ToListAsync();
            var historial = await comites.OrderBy(x => x.FechaComite).ToListAsync();
            var resumen = clientes.GroupBy(x => new { x.IdSucursal, Sucursal = x.Sucursal ?? "Sin sucursal", x.IdPromotor, Gestor = x.Promotor ?? "Sin gestor" }).Select(g =>
            {
                var ids = g.Select(x => x.ClienteId).Distinct().ToHashSet();
                var conComite = historial.Where(x => x.IdSucursal == g.Key.IdSucursal && x.IdPromotor == g.Key.IdPromotor).Select(x => x.ClienteId).Where(ids.Contains).Distinct().Count();
                return new { g.Key.Sucursal, g.Key.Gestor, Clientes = ids.Count, ClientesConComite = conComite, Porcentaje = ids.Count == 0 ? 0m : Math.Round(conComite * 100m / ids.Count, 2) };
            }).OrderBy(x => x.Sucursal).ThenBy(x => x.Gestor).ToList();
            var detalle = historial.Select(x => new { x.Cliente, x.Cedula, x.Sucursal, Gestor = x.Promotor, x.CreditoId, x.FechaComite, Comentario = x.Descripcion }).ToList();
            using var package = new ExcelPackage();
            var resumenSheet = package.Workbook.Worksheets.Add("Resumen comité");
            resumenSheet.Cells["A1"].Value = "Cobertura de comité de inactivos";
            resumenSheet.Cells["A2"].Value = $"Rango: {inicio:dd/MM/yyyy} - {fechaFin:dd/MM/yyyy}";
            var resumenRange = resumenSheet.Cells["A4"].LoadFromCollection(resumen, true, OfficeOpenXml.Table.TableStyles.Medium2);
            if (resumen.Any()) { resumenSheet.Column(5).Style.Numberformat.Format = "0.00%"; for (var i = 5; i < resumen.Count + 5; i++) resumenSheet.Cells[i, 5].Value = (decimal)resumenSheet.Cells[i, 5].Value / 100m; }
            resumenRange.AutoFitColumns();
            var detalleSheet = package.Workbook.Worksheets.Add("Historial comité");
            detalleSheet.Cells["A1"].Value = "Historial de comités realizados";
            detalleSheet.Cells["A2"].Value = $"Rango: {inicio:dd/MM/yyyy} - {fechaFin:dd/MM/yyyy}";
            var detalleRange = detalleSheet.Cells["A4"].LoadFromCollection(detalle, true, OfficeOpenXml.Table.TableStyles.Light20);
            if (detalle.Any()) detalleSheet.Column(6).Style.Numberformat.Format = "dd/MM/yyyy";
            detalleRange.AutoFitColumns();
            return File(new MemoryStream(package.GetAsByteArray()), MimeType.EXCEL, $"Comite_Inactivos_{inicio:yyyyMMdd}_{fechaFin:yyyyMMdd}.xlsx");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [SecurityFilter("ComiteInactivos")]
        public async Task<IActionResult> GuardarComiteInactivo([FromBody] ComiteInactivosGuardarDto request)
        {
            var descripcion = request?.Descripcion?.Trim();
            if (request == null || request.ClienteId <= 0 || request.CreditoId <= 0 || string.IsNullOrWhiteSpace(descripcion))
                return BadRequest(new { success = false, message = "El cliente, crédito y comentario son obligatorios." });

            var hoy = DateTime.Now.Date;
            var existe = await _context.ComiteInactivos.AnyAsync(x =>
                x.ClienteId == request.ClienteId &&
                x.CreditoId == request.CreditoId &&
                x.FechaComite == hoy);

            if (existe)
                return Conflict(new { success = false, message = "Ya existe un comentario para este cliente y crédito en la fecha actual." });

            var pendiente = await _context.ClientesInactivosComiteV
                .AsNoTracking()
                .Where(x => x.ClienteId == request.ClienteId && x.CreditoId == request.CreditoId)
                .Select(x => new { x.ClienteId })
                .FirstOrDefaultAsync();

            if (pendiente == null)
                return BadRequest(new { success = false, message = "El cliente ya no está disponible como pendiente para el comité." });

            _context.ComiteInactivos.Add(new ComiteInactivos
            {
                ClienteId = request.ClienteId,
                CreditoId = request.CreditoId,
                FechaComite = hoy,
                Descripcion = descripcion,
                CreadoPorId = _userLoggedId,
                CreadoEn = DateTime.Now
            });

            await _context.SaveChangesAsync();
            return Json(new { success = true, message = "Comentario guardado correctamente." });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [SecurityFilter("ComiteInactivos")]
        public async Task<IActionResult> EditarComiteInactivo([FromBody] ComiteInactivosEditarDto request)
        {
            var descripcion = request?.Descripcion?.Trim();
            if (request == null || request.Id <= 0 || string.IsNullOrWhiteSpace(descripcion))
                return BadRequest(new { success = false, message = "El comentario es obligatorio." });

            var registro = await _context.ComiteInactivos.FirstOrDefaultAsync(x => x.Id == request.Id);
            if (registro == null)
                return NotFound(new { success = false, message = "El comentario no existe." });

            if (registro.FechaComite != DateTime.Now.Date)
                return BadRequest(new { success = false, message = "Solo se pueden modificar comentarios de la fecha actual." });

            registro.Descripcion = descripcion;
            registro.ModificadoPorId = _userLoggedId;
            registro.ModificadoEn = DateTime.Now;
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Comentario actualizado correctamente." });
        }

        private async Task<IQueryable<ClientesInactivosComiteV>> AplicarRestriccionesComiteInactivosAsync(
            IQueryable<ClientesInactivosComiteV> query)
        {
            var usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.UserId == _userLoggedId.ToString());
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(x => x.IdSucursal).ToList();

            if (usuarioLogeado == null)
                return query.Where(_ => false);

            return RestriccionesHelper.AplicarRestricciones(
                query,
                _applicationUser.UsuarioLogeado,
                data => data.Where(x => x.IdSucursal == usuarioLogeado.Sucursal),
                data => data.Where(x => idsSucursales.Contains(x.IdSucursal ?? 0)),
                data => data.Where(x => x.IdPromotor == usuarioLogeado.Id));
        }

        private async Task<IQueryable<ComiteInactivosV>> AplicarRestriccionesComiteInactivosAsync(
            IQueryable<ComiteInactivosV> query)
        {
            var usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.UserId == _userLoggedId.ToString());
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(x => x.IdSucursal).ToList();

            if (usuarioLogeado == null)
                return query.Where(_ => false);

            return RestriccionesHelper.AplicarRestricciones(
                query,
                _applicationUser.UsuarioLogeado,
                data => data.Where(x => x.IdSucursal == usuarioLogeado.Sucursal),
                data => data.Where(x => idsSucursales.Contains(x.IdSucursal ?? 0)),
                data => data.Where(x => x.IdPromotor == usuarioLogeado.Id));
        }
        [SecurityFilter("ComiteMora")]
        public async Task<IActionResult> InfoComiteMora(DateTime fecInicio, DateTime fecFinal, int sucursal, int IdOficial)
        {
            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();

            // Convertimos a lista de IDs
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            IQueryable<ComiteMoraV> model = _context.ComiteMoraV
                                .Where(a => a.FechaRegistro.Date >= fecInicio.Date && a.FechaRegistro.Date <= fecFinal.Date);

            model = RestriccionesHelper.AplicarRestricciones(
               model,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursal.Equals(usuarioLogeado.Sucursal)),
               data => data.Where(r => idsSucursales.Contains(r.IdSucursal.Value)),
               data => data.Where(a => a.IdOficial.Equals(usuarioLogeado.Id)));

            if (sucursal != 0)
            {
                model = model.Where(a => a.IdSucursal == sucursal);
            }
            if (IdOficial != 0)
            {
                model = model.Where(a => a.IdOficial == IdOficial);
            }

            var data = model.OrderByDescending(a => a.NombreCliente)
                .ThenBy(a => a.UltPago)
                .ToList();

            await _context.DisposeAsync();
            return PartialView("_ComiteMoraTabla", data);
        }
        public async Task<IActionResult> ObtenerComentarioArreglo(int idCredito, DateTime FechaRegistro)
        {
            // Registro del día actual
            var registroActual = await _context.ComiteMoraHistorico
                .FirstOrDefaultAsync(c => c.IdCredito == idCredito && c.FechaRegistro.Date == FechaRegistro.Date);

            // Registro del día anterior
            var fechaAnterior = FechaRegistro.AddDays(-1).Date;

            var registroAnterior = await _context.ComiteMoraHistorico
                .FirstOrDefaultAsync(c => c.IdCredito == idCredito && c.FechaRegistro.Date == fechaAnterior);

            // Si no existe el registro actual
            if (registroActual == null)
                return NotFound();

            return Json(new
            {
                comentario = registroActual.Comentario ?? "",
                arreglo = registroActual.Arreglo ?? "",
                arregloAnterior = registroAnterior?.Arreglo ?? "" 
            });
        }

        [HttpPost]
        public async Task<IActionResult> ActualizarComentario(int IdCredito, string Comentario, string Arreglo, DateTime FechaRegistro)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest("Datos inválidos.");
            }

            var registro = await _context.ComiteMoraHistorico
                .FirstOrDefaultAsync(c => c.IdCredito == IdCredito && c.FechaRegistro.Date == FechaRegistro.Date);

            if (registro == null)
            {
                return NotFound("Registro no encontrado.");
            }

            registro.Comentario = Comentario;
            registro.Arreglo = Arreglo;

            await _context.SaveChangesAsync();

            return Ok(new { success = true, message = "Actualización exitosa." });
        }
        public async Task<IActionResult> CumpleClientes()
        {
            try
            {
                var Sucursales = await _context.Sucursal.ToListAsync();
                var Gestores = await _context.Procedures.ObtenerUsuariosConCarteraAsync(this._userLoggedId);
                ViewBag.Sucursal = Sucursales;
                ViewBag.Gestores = Gestores;
                await _context.DisposeAsync();
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError("error al cargar los datos", ex);
                return View();
            }
        }
        public async Task<IActionResult> CumpleClientesDatatable(DataTableAjaxRequest dataTableRequest, int idSucursal, int idPromotor, DateTime fechaInicio, DateTime fechaFin)
        {
            try
            {
                var dataTable = dataTableRequest.GetProcessed();

                var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();

                // Convertimos a lista de IDs
                var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

                IQueryable<CarteraActivaCumpleanosV> result = _context.CarteraActivaCumpleanosV
                 .Where(c => c.FechaNacimiento.HasValue &&
                     (
                         (c.FechaNacimiento.Value.Month > fechaInicio.Month ||
                         (c.FechaNacimiento.Value.Month == fechaInicio.Month && c.FechaNacimiento.Value.Day >= fechaInicio.Day))
                         &&
                         (c.FechaNacimiento.Value.Month < fechaFin.Month ||
                         (c.FechaNacimiento.Value.Month == fechaFin.Month && c.FechaNacimiento.Value.Day <= fechaFin.Day))
                     ))
                 .OrderBy(c => c.Nombres) 
                 .ThenBy(c => c.FechaNacimiento.Value.Month) 
                 .ThenBy(c => c.FechaNacimiento.Value.Day);  


                result = RestriccionesHelper.AplicarRestricciones(
                    result,
                    _applicationUser.UsuarioLogeado,
                    result => result.Where(r => r.IdSucursal == _applicationUser.UsuarioLogeado.IdSucursal),
                    result => result.Where(r => idsSucursales.Contains(r.IdSucursal.Value)),
                    result => result.Where(r => r.IdPromotor == _applicationUser.UsuarioLogeado.Id));

                if (idSucursal != 0)
                    result = result.Where(a => a.IdSucursal == idSucursal);
                if (idPromotor != 0)
                    result = result.Where(a => a.IdPromotor == idPromotor);

                return Json(await result.GetPaginatedForDataTable(dataTable,
                //Filtro que se aplicara si es necesario hacer una busqueda.
                x => x.Nombres.Contains(dataTable.Search)
                    || x.CodigoCredito.Contains(dataTable.Search)
                    || x.Cedula.Contains(dataTable.Search)));
            }
            catch (Exception ex)
            {
                _logger.LogError("error al cargar los datos", ex);
                return View();
            }
        }
        [HttpGet]
        public async Task<IActionResult> CumpleClienteRandom(int idSucursal, int idPromotor, DateTime fechaInicio, DateTime fechaFin)
        {
            try
            {
                IQueryable<CarteraActivaCumpleanosV> result = _context.CarteraActivaCumpleanosV
                    .Where(c => c.FechaNacimiento.HasValue &&
                        (
                            (c.FechaNacimiento.Value.Month > fechaInicio.Month ||
                            (c.FechaNacimiento.Value.Month == fechaInicio.Month && c.FechaNacimiento.Value.Day >= fechaInicio.Day))
                            &&
                            (c.FechaNacimiento.Value.Month < fechaFin.Month ||
                            (c.FechaNacimiento.Value.Month == fechaFin.Month && c.FechaNacimiento.Value.Day <= fechaFin.Day))
                        ))
                    .OrderBy(c => c.Nombres)
                    .ThenBy(c => c.FechaNacimiento.Value.Month)
                    .ThenBy(c => c.FechaNacimiento.Value.Day);

                var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();

                // Convertimos a lista de IDs
                var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

                // Aplicar restricciones
                result = RestriccionesHelper.AplicarRestricciones(
                    result,
                    _applicationUser.UsuarioLogeado,
                    r => r.Where(x => x.IdSucursal == _applicationUser.UsuarioLogeado.IdSucursal),
                    r => result.Where(r => idsSucursales.Contains(r.IdSucursal.Value)),
                    r => r.Where(x => x.IdPromotor == _applicationUser.UsuarioLogeado.Id));

                // Filtros opcionales
                if (idSucursal != 0)
                    result = result.Where(a => a.IdSucursal == idSucursal);
                if (idPromotor != 0)
                    result = result.Where(a => a.IdPromotor == idPromotor);

                // Traer la lista en memoria para hacer el random
                var lista = await result.ToListAsync();

                if (!lista.Any())
                    return Json(null);

                // Random usando el código como semilla (o totalmente aleatorio)
                Random rnd = new Random();
                var clienteRandom = lista[rnd.Next(lista.Count)];

                return Json(clienteRandom);
            }
            catch (Exception ex)
            {
                _logger.LogError("Error al seleccionar cliente aleatorio", ex);
                return Json(null);
            }
        }
        public async Task<IActionResult> ListadoReportes()
        {
            List<PermisosUsuarioV> permisos = await _context.PermisosUsuarioV
                .Where(p => p.GuidUserId == this._userLoggedId && p.IdGrupo == 8)
                .OrderBy(a => a.NombreProceso)
                .ToListAsync();

            return View(permisos);
        }

        public IActionResult FiltrarPermisos(string filtro)
        {
            if (string.IsNullOrEmpty(filtro))
                filtro = string.Empty;

            // Filtrar los permisos según los parámetros recibidos
            var permisos = _context.PermisosUsuarioV
                .Where(p => p.GuidUserId == this._userLoggedId
                            && p.IdGrupo == 8
                            && p.NombreProceso.Contains(filtro))
                .OrderBy(a => a.NombreProceso)
                .ToList();

            // Devolver la vista parcial con los permisos filtrados
            return PartialView("../Preview/_Reporte", permisos);
        }

        public IActionResult AddFavorito(int idProceso)
        {
            try
            {
                DatosGeneralesColaborador col = _context.DatosGeneralesColaborador
                    .FirstOrDefault(c => c.UserId.ToLower() == this._userLoggedId.ToString().ToLower());
                PermisosUsuario permiso = _context.PermisosUsuario
                    .FirstOrDefault(p => p.IdProcesoSistema == idProceso && p.IdUsuario == col.Id);

                if (permiso != null)
                {
                    permiso.Favorito = true;
                    _context.SaveChanges();
                }

                return Json(new { success = true, message = "Favorite added successfully." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in AddFavorito");
                return Json(new { success = false, message = "An error occurred while adding the favorite." });
            }
        }
        public IActionResult RemoveFavorito(int idProceso)
        {
            try
            {
                DatosGeneralesColaborador col = _context.DatosGeneralesColaborador
                    .FirstOrDefault(c => c.UserId.ToLower() == this._userLoggedId.ToString().ToLower());
                PermisosUsuario permiso = _context.PermisosUsuario
                    .FirstOrDefault(p => p.IdProcesoSistema == idProceso && p.IdUsuario == col.Id);
                if (permiso != null)
                {
                    permiso.Favorito = false;
                    _context.SaveChanges();
                }
                return Json(new { success = true, message = "Favorite removed successfully." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in RemoveFavorito");
                return Json(new { success = false, message = "An error occurred while removing the favorite." });
            }
        }
        public async Task<IActionResult> Comisiones()
        {
            var sucursales = await _context.Sucursal.ToListAsync();
            ViewBag.Sucursal = sucursales;
            return View();
        }


        public async Task<IActionResult> ComisionesFiltro(int idSucursal, DateTime fecha)
        {
            try
            {
                var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
                var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

                var query = _context.ComisionesMensualesV
                    .Where(c => c.FechaGeneracion.Value.Year == fecha.Year
                             && c.FechaGeneracion.Value.Month == fecha.Month);

                // Aplicar restricciones
                var result = RestriccionesHelper.AplicarRestricciones(
                    query,
                    _applicationUser.UsuarioLogeado,
                    r => r.Where(x => x.SucursalId == _applicationUser.UsuarioLogeado.IdSucursal),
                    r => r.Where(x => idsSucursales.Contains( x.SucursalId.Value)),
                    r => r.Where(x => x.ColaboradorId == _applicationUser.UsuarioLogeado.Id));

                if (idSucursal > 0)
                {
                    result = result.Where(q => q.SucursalId == idSucursal);
                }

                var data = await result.ToListAsync();

                return PartialView("../Preview/_Comisiones", data);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al cargar los datos de comisiones");
                return View();
            }
        }

        public async Task<IActionResult> DesgloseCartera()
        {
            //aplicando filtro a los parametros de sucursal y colaboradores
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();

            var sucursales = await _context.Sucursal.ToListAsync();
            List<ObtenerUsuariosConCarteraResult> colaboradores = await _context.Procedures.ObtenerUsuariosConCarteraAsync(this._userLoggedId);

            colaboradores = RestriccionesHelper.AplicarRestricciones_SP(
              colaboradores,
              _applicationUser.UsuarioLogeado,
              data => data.Where(a => a.Sucursal == _applicationUser.UsuarioLogeado.Sucursal).ToList(),
              data => data.Where(a => sucursalesAsignadas.Any(s => s.Nombre.Equals(a.Sucursal))).ToList(),
              data => data.Where(a => a.Id == _applicationUser.UsuarioLogeado.Id).ToList());

            sucursales = RestriccionesHelper.AplicarRestricciones_SP(
              sucursales,
              _applicationUser.UsuarioLogeado,
              data => data.Where(a => a.Nombre == _applicationUser.UsuarioLogeado.Sucursal).ToList(),
              data => data.Where(a => sucursalesAsignadas.Any(s => s.Nombre.Equals(a.Nombre))).ToList(),
              data => data.Where(a => a.Id == _applicationUser.UsuarioLogeado.Id).ToList());

            ViewBag.Sucursal = sucursales;
            ViewBag.Colaboradores = colaboradores;
            return View();
        }
        public async Task<IActionResult> DesgloseCarteraFiltro(int? idSucursal,int? idGestor)
        {

            if (idGestor == 0)
            {
                idGestor = null;
            }
            if(idSucursal == 0)
            {
                idSucursal = null;
            }
            var desgloseCartera = await _context.Procedures.ConsolidadoCredito_SPAsync(idSucursal,idGestor);

            return PartialView("../Preview/_DesgloseCartera", desgloseCartera);
        }

        public async Task<IActionResult> HistorialCartera()
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();

            var sucursales = await _context.Sucursal.ToListAsync();
            List<ObtenerUsuariosConCarteraResult> colaboradores = await _context.Procedures.ObtenerUsuariosConCarteraAsync(this._userLoggedId);

            colaboradores = RestriccionesHelper.AplicarRestricciones_SP(
              colaboradores,
              _applicationUser.UsuarioLogeado,
              data => data.Where(a => a.Sucursal == _applicationUser.UsuarioLogeado.Sucursal).ToList(),
              data => data.Where(a => sucursalesAsignadas.Any(s => s.Nombre.Equals(a.Sucursal))).ToList(),
              data => data.Where(a => a.Id == _applicationUser.UsuarioLogeado.Id).ToList());

            sucursales = RestriccionesHelper.AplicarRestricciones_SP(
              sucursales,
              _applicationUser.UsuarioLogeado,
              data => data.Where(a => a.Nombre == _applicationUser.UsuarioLogeado.Sucursal).ToList(),
              data => data.Where(a => sucursalesAsignadas.Any(s => s.IdSucursal == a.Id)).ToList(),
              data => data.Where(a => a.Nombre == _applicationUser.UsuarioLogeado.Sucursal).ToList());

            ViewBag.Sucursal = sucursales;
            ViewBag.FechaCierre = DateTime.Now.Date.AddDays(-1);

            return View(colaboradores);
        }

        [HttpPost]
        public async Task<IActionResult> HistorialCarteraTable(DataTableAjaxRequest dataTableRequest, DateTime fechaCierre, int idOficialCredito, int idSucursal)
        {
            var dataTable = dataTableRequest.GetProcessed();
            var model = await ObtenerConsultaHistorialCarteraAsync(fechaCierre, idOficialCredito, idSucursal);

            var dataTableResult = await model.GetPaginatedForDataTable(
                dataTable,
                x => x.Cliente.Contains(dataTable.Search)
                    || x.Cedula.Contains(dataTable.Search)
                    || x.IdCredito.ToString().Contains(dataTable.Search)
                    || (x.Oficial != null && x.Oficial.Contains(dataTable.Search))
                    || (x.Sucursal != null && x.Sucursal.Contains(dataTable.Search))
                    || (x.EstadoCartera != null && x.EstadoCartera.Contains(dataTable.Search))
                    || (x.Clasificacion != null && x.Clasificacion.Contains(dataTable.Search)),
                x => x.SaldoCierre);

            return Json(dataTableResult);
        }

        [HttpGet]
        public async Task<IActionResult> DescargarHistorialCarteraExcel(DateTime fechaCierre, int idOficialCredito = 0, int idSucursal = 0)
        {
            var model = await ObtenerConsultaHistorialCarteraAsync(fechaCierre, idOficialCredito, idSucursal);
            var data = await model
                .OrderBy(x => x.Sucursal)
                .ThenBy(x => x.Oficial)
                .ThenBy(x => x.Cliente)
                .Select(x => new HistorialCarteraExcelRow
                {
                    FechaCierre = x.FechaCierre,
                    FechaGeneracion = x.FechaGeneracion,
                    Sucursal = x.Sucursal,
                    Oficial = x.Oficial,
                    IdCliente = x.IdCliente,
                    Cliente = x.Cliente,
                    Cedula = x.Cedula,
                    IdCredito = x.IdCredito,
                    EstadoCartera = x.EstadoCartera,
                    Clasificacion = x.Clasificacion,
                    FechaDesembolso = x.FechaDesembolso,
                    MontoDesembolsado = x.MontoDesembolsado,
                    SaldoCapitalCierre = x.SaldoCapitalCierre,
                    SaldoInteresCierre = x.SaldoInteresCierre,
                    SaldoCierre = x.SaldoCierre,
                    Tasa = x.Tasa,
                    CapitalPagadoHastaCierre = x.CapitalPagadoHastaCierre,
                    InteresPagadoHastaCierre = x.InteresPagadoHastaCierre,
                    TotalPagadoCierre = x.TotalPagadoCierre
                })
                .ToListAsync();

            using var package = new ExcelPackage();
            var sheet = package.Workbook.Worksheets.Add("Historial cartera");

            sheet.Cells["A1:S1"].Merge = true;
            sheet.Cells["A1"].Value = $"Historial de cartera al {fechaCierre:dd/MM/yyyy}";
            sheet.Cells["A1"].Style.Font.Bold = true;
            sheet.Cells["A1"].Style.Font.Size = 14;

            sheet.Cells["A2:S2"].Merge = true;
            sheet.Cells["A2"].Value = "La fecha de cierre corresponde al dia anterior de la fecha real en que se genero el historico.";

            var tableRange = sheet.Cells["A4"].LoadFromCollection(data, true, OfficeOpenXml.Table.TableStyles.Medium2);
            var table = sheet.Tables.FirstOrDefault();

            string[] headers =
            {
                "Fecha cierre",
                "Fecha generacion",
                "Sucursal",
                "Oficial",
                "Id cliente",
                "Cliente",
                "Cedula",
                "Id credito",
                "Estado cartera",
                "Clasificacion",
                "Fecha desembolso",
                "Monto desembolsado",
                "Saldo capital cierre",
                "Saldo interes cierre",
                "Saldo cierre",
                "Tasa",
                "Capital pagado cierre",
                "Interes pagado cierre",
                "Total pagado cierre"
            };

            for (int i = 0; i < headers.Length; i++)
            {
                sheet.Cells[4, i + 1].Value = headers[i];
            }

            if (table is not null)
            {
                table.Name = "TablaHistorialCartera";
                table.ShowTotal = true;
                ExcelHelper.SetColumnsFormat(sheet, table, new[] { 1, 2, 11 }, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
                ExcelHelper.SetColumnsFormat(sheet, table, new[] { 12, 13, 14, 15, 17, 18, 19 }, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheet, table, new[] { 16 }, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.None);
            }

            sheet.Cells[tableRange.Start.Row, tableRange.Start.Column, tableRange.End.Row, tableRange.End.Column].AutoFitColumns();

            var fileName = $"Historial_Cartera_{fechaCierre:yyyyMMdd}.xlsx";
            return File(package.GetAsByteArray(), MimeType.EXCEL, fileName);
        }

        private async Task<IQueryable<CarteraHistoricaV>> ObtenerConsultaHistorialCarteraAsync(DateTime fechaCierre, int idOficialCredito, int idSucursal)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();
            var usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower()))
                .FirstOrDefaultAsync();
            var fecha = fechaCierre.Date;

            IQueryable<CarteraHistoricaV> model = _context.CarteraHistoricaV
                .AsNoTracking()
                .Where(x => x.FechaCierre.HasValue && x.FechaCierre.Value.Date == fecha);

            if (idSucursal > 0)
            {
                model = model.Where(a => a.IdSucursal == idSucursal);
            }

            if (idOficialCredito > 0)
            {
                model = model.Where(a => a.IdPromotor == idOficialCredito);
            }

            model = RestriccionesHelper.AplicarRestricciones(
               model,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal),
               data => data.Where(a => idsSucursales.Contains(a.IdSucursal)),
               data => data.Where(a => a.IdPromotor == usuarioLogeado.Id));

            return model;
        }

        private sealed class HistorialCarteraExcelRow
        {
            public DateTime? FechaCierre { get; set; }
            public DateTime? FechaGeneracion { get; set; }
            public string Sucursal { get; set; }
            public string Oficial { get; set; }
            public int IdCliente { get; set; }
            public string Cliente { get; set; }
            public string Cedula { get; set; }
            public int IdCredito { get; set; }
            public string EstadoCartera { get; set; }
            public string Clasificacion { get; set; }
            public DateTime FechaDesembolso { get; set; }
            public decimal MontoDesembolsado { get; set; }
            public decimal? SaldoCapitalCierre { get; set; }
            public decimal? SaldoInteresCierre { get; set; }
            public decimal? SaldoCierre { get; set; }
            public decimal Tasa { get; set; }
            public decimal CapitalPagadoHastaCierre { get; set; }
            public decimal InteresPagadoHastaCierre { get; set; }
            public decimal TotalPagadoCierre { get; set; }
        }

        public async Task<IActionResult> RepClientesVencidos()
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();

            List<ObtenerUsuariosConCarteraResult> colaboradores = await _context.Procedures.ObtenerUsuariosConCarteraAsync(this._userLoggedId);

            colaboradores = RestriccionesHelper.AplicarRestricciones_SP(
              colaboradores,
              _applicationUser.UsuarioLogeado,
              data => data.Where(a => a.Sucursal == _applicationUser.UsuarioLogeado.Sucursal).ToList(),
              data => data.Where(a => sucursalesAsignadas.Any(s => s.Nombre.Equals(a.Sucursal))).ToList(),
              data => data.Where(a => a.Id == _applicationUser.UsuarioLogeado.Id).ToList());

            var sucursales = await _context.Sucursal.ToListAsync();

            ViewBag.Sucursal = sucursales;
            return View(colaboradores);
        }

        public async Task<IActionResult> RepClientesVencidosTable(DataTableAjaxRequest dataTableRequest, int idOficialCredito, int idSucursal)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            var dataTable = dataTableRequest.GetProcessed();
            IQueryable<Clientes> model = _context.Clientes.Where(c => c.IdEstadoEnCartera == (int)EnumEstadoCredito.Vencido)
                .OrderBy(c => c.Sucursal).ThenBy(c => c.Cliente).ThenBy(c => c.FechaVencimiento);

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            //Filtros personalizados
            if (idSucursal != 0)
            {
                model = model.Where(a => a.IdSucursal == idSucursal);
            }
            if (idOficialCredito > 0)
            {
                model = model.Where(a => a.IdPromotor == idOficialCredito);
            }

            model = RestriccionesHelper.AplicarRestricciones(
               model,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal),
               data => data.Where(a => idsSucursales.Contains(a.IdSucursal)),
               data => data.Where(a => a.IdPromotor == usuarioLogeado.Id));

            var dataTableResult = await model.GetPaginatedForDataTable(dataTable,
                (x => x.Cliente.Contains(dataTable.Search) || x.Cedula.Contains(dataTable.Search)),
                x => x.SaldoCliente);

            await _context.DisposeAsync();
            return Json(dataTableResult);
        }
        [HttpGet]
        [SecurityFilter("ComiteMora")]
        public async Task<IActionResult> AgregarManualComiteMora()
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var sucursales = await _context.Sucursal.ToListAsync();

            List<ObtenerUsuariosConCarteraResult> colaboradores = await _context.Procedures.ObtenerUsuariosConCarteraAsync(this._userLoggedId);

            colaboradores = RestriccionesHelper.AplicarRestricciones_SP(
              colaboradores,
              _applicationUser.UsuarioLogeado,
              data => data.Where(a => a.Sucursal == _applicationUser.UsuarioLogeado.Sucursal).ToList(),
              data => data.Where(a => sucursalesAsignadas.Any(s => s.Nombre.Equals(a.Sucursal))).ToList(),
              data => data.Where(a => a.Id == _applicationUser.UsuarioLogeado.Id).ToList());

            ViewBag.Sucursal = sucursales;
            ViewBag.Colaboradores = colaboradores;

            return View();
        }
        [HttpGet]
        [SecurityFilter("ComiteMora")]
        public async Task<IActionResult> AgregarManualComiteMoraData(int sucursal = 0, int idOficial = 0)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            var usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .FirstOrDefaultAsync(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower()));

            IQueryable<ArreglosPendientesComiteV> query = _context.ArreglosPendientesComiteV;

            query = RestriccionesHelper.AplicarRestricciones(
               query,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal),
               data => data.Where(a => idsSucursales.Contains(a.IdSucursal)),
               data => data.Where(a => a.IdPromotor == usuarioLogeado.Id));

            if (sucursal != 0)
                query = query.Where(x => x.IdSucursal == sucursal);

            if (idOficial != 0)
                query = query.Where(x => x.IdPromotor == idOficial);

            var data = await query
                .OrderBy(x => x.Sucursal)
                .ThenBy(x => x.Cliente)
                .Select(x => new
                {
                    idCredito = x.IdCredito,
                    idPromotor = x.IdPromotor,
                    cliente = x.Cliente,
                    promotor = x.Promotor,
                    sucursal = x.Sucursal,
                    saldo = x.Saldo.ToString("N2"),
                    estado = x.Estado,
                    fechaArreglo = x.FechaArreglo.ToString("dd/MM/yyyy")
                })
                .ToListAsync();

            return Json(data);
        }

        [HttpPost]
        [SecurityFilter("ComiteMora")]
        public async Task<IActionResult> AgregarClienteComiteManualGuardar([FromBody] List<ComiteMoraManualItemDto> items)
        {
            if (items == null || items.Count == 0)
                return BadRequest("Lista vacía.");

            var invalid = items.Any(x => x.IdCredito <= 0 || x.IdPromotor <= 0);
            if (invalid)
                return BadRequest("La lista contiene elementos inválidos.");

            items = items
                .GroupBy(x => new { x.IdCredito, x.IdPromotor })
                .Select(g => g.First())
                .ToList();

            int ok = 0;
            int fail = 0;

            var resultados = new List<object>();

            foreach (var it in items)
            {
                try
                {
                    var result = await _context.Procedures
                        .SP_ComiteMora_AgregarManualAsync(it.IdPromotor, it.IdCredito);

                    var spResult = result?.FirstOrDefault();

                    if (spResult != null && spResult.Success == 1)
                    {
                        ok++;

                        resultados.Add(new
                        {
                            idCredito = it.IdCredito,
                            idPromotor = it.IdPromotor,
                            success = true,
                            message = spResult.Message
                        });
                    }
                    else
                    {
                        fail++;

                        resultados.Add(new
                        {
                            idCredito = it.IdCredito,
                            idPromotor = it.IdPromotor,
                            success = false,
                            message = spResult?.Message ?? "Error desconocido del SP"
                        });
                    }
                }
                catch (Exception ex)
                {
                    fail++;

                    _logger.LogError(ex,
                        "Error agregando manualmente al comité. IdCredito={IdCredito}, IdPromotor={IdPromotor}",
                        it.IdCredito, it.IdPromotor);

                    resultados.Add(new
                    {
                        idCredito = it.IdCredito,
                        idPromotor = it.IdPromotor,
                        success = false,
                        message = ex.Message
                    });
                }
            }

            return Json(new
            {
                success = fail == 0,
                total = items.Count,
                ok,
                fail,
                results = resultados
            });
        }

        public async Task<IActionResult> ValidacionLlamadaDesembolso() 
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            var sucursales = await _context.Sucursal.ToListAsync();


            sucursales = RestriccionesHelper.AplicarRestricciones_SP(
              sucursales,
              _applicationUser.UsuarioLogeado,
              data => data.Where(a => a.Id == usuarioLogeado.Sucursal).ToList(),
              data => data.Where(a => idsSucursales.Contains(a.Id)).ToList(),
              data => data.Where(a => a.Id == usuarioLogeado.Id).ToList());

            var sucursalesPermitidasIds = sucursales
            .Select(s => s.Id)
            .ToList();

            List<ObtenerUsuariosConCarteraResult> oficial = await _context.Procedures.ObtenerUsuariosConCarteraAsync(this._userLoggedId);

            oficial = oficial.Where(c => sucursalesPermitidasIds.Contains(c.IdSucursal)).ToList();

            var supervisores = await _context.DatosGeneralesColaboradorV
                .Where(s => s.Puesto == (int)EnumPuestos.SupervisorDeCreditos && s.Estado == true)
                .ToListAsync();

            supervisores = supervisores.Where(c => sucursalesPermitidasIds.Contains(c.Sucursal)).ToList();

            ViewBag.Sucursal = sucursales;
            ViewBag.oficiales = oficial;
            return View();
        }
        [HttpGet]
        [SecurityFilter("ValidacionLlamadaDesembolso")]
        public async Task<IActionResult> FiltroValidacionLlamadasDesembolso(
            DateTime initDate,
            DateTime endDate,
            int idSucursal = 0,
            int idOficial = 0)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            var usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .FirstOrDefaultAsync(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower()));

            // Base: desembolsos verificados/aprobados en rango
            IQueryable<ValidacionLlamadaDesembolsoV> baseQuery = _context.ValidacionLlamadaDesembolsoV
                .AsNoTracking()
                .Where(d =>
                    d.FechaDesembolso.Value.Date >= initDate.Date &&
                    d.FechaDesembolso.Value.Date <= endDate.Date);

            List<ValidacionLlamadaDesembolsoV> prueba = await _context.ValidacionLlamadaDesembolsoV
                .AsNoTracking()
                .Where(d =>
                    d.FechaDesembolso.Value.Date >= initDate.Date &&
                    d.FechaDesembolso.Value.Date <= endDate.Date).ToListAsync();

            // Restricciones
            baseQuery = RestriccionesHelper.AplicarRestricciones(
                baseQuery,
                _applicationUser.UsuarioLogeado,
                q => q.Where(d => d.IdSucursal == usuarioLogeado.Sucursal),
                q => q.Where(d => d.IdSucursal.HasValue && idsSucursales.Contains(d.IdSucursal.Value)),
                q => q.Where(d => d.IdOficial.HasValue && d.IdOficial.Value == usuarioLogeado.Id));

            // Filtros UI
            if (idSucursal != 0)
                baseQuery = baseQuery.Where(d => d.IdSucursal == idSucursal);

            if (idOficial != 0)
                baseQuery = baseQuery.Where(d => d.IdOficial == idOficial);

            var data = await baseQuery
                .OrderByDescending(x => x.FechaDesembolso)
                .ThenBy(x => x.Sucursal)
                .ThenBy(x => x.Cliente)
                .ToListAsync();

            return PartialView("../Preview/_ValidacionLlamadas", data);
        }
        [HttpGet]
        [SecurityFilter("ValidacionLlamadaDesembolso")]
        public async Task<IActionResult> ObtenerDetalleValidacionLlamada(int idValidacion)
        {
            if (idValidacion <= 0)
                return BadRequest(new { success = false, message = "IdValidacion inválido." });

            var detalle = await _context.ValidacionLlamadaDesembolsoV
            .AsNoTracking()
            .Where(x => x.IdValidacion == idValidacion)
            .Select(x => new
            {
                x.IdValidacion,
                x.CodigoCredito,
                x.NumeroMarcado,
                x.FechaHoraInicio,
                x.FechaHoraFin,
                x.DuracionSegundos,
                x.Contesto,
                x.VerificoFechaPago,
                x.Comentario,
                x.EstadoValidacion
            })
            .FirstOrDefaultAsync();

            if (detalle == null)
                return NotFound(new { success = false, message = "No se encontró detalle para la validación indicada." });

            return Json(new { success = true, data = detalle });
        }
    

        public sealed class WhatsAppMassiveRequest
        {
            public string PhoneNumber { get; set; } = string.Empty;
            public string Body { get; set; } = string.Empty;
            public string ReferenceId { get; set; } = string.Empty;
            public string NumeroOrigen { get; set; } = string.Empty;
        }

        public sealed class EnvioMasivoRequest
        {
            public int IdSucursal { get; set; }
            public int? IdGestor { get; set; }
            public string Mensaje { get; set; } = string.Empty;
        }

        public sealed class EnvioMasivoResult
        {
            public bool Success { get; set; }
            public string Message { get; set; } = string.Empty;
            public int TotalClientes { get; set; }
            public int TotalConCelular { get; set; }
            public int TotalEncolados { get; set; }
        }

        [HttpGet]
        public async Task<IActionResult> MensajesMasivos()
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();

            var sucursales = await _context.Sucursal.ToListAsync();
            sucursales = RestriccionesHelper.AplicarRestricciones_SP(
              sucursales,
              _applicationUser.UsuarioLogeado,
              data => data.Where(a => a.Nombre == _applicationUser.UsuarioLogeado.Sucursal).ToList(),
              data => data.Where(a => sucursalesAsignadas.Any(s => s.Nombre.Equals(a.Nombre))).ToList(),
              data => data.Where(a => a.Id == _applicationUser.UsuarioLogeado.Id).ToList());

            // Gestores inicial vacío (hasta que seleccionen sucursal)
            ViewBag.Sucursal = sucursales;
            ViewBag.Gestores = new List<ObtenerUsuariosConCarteraResult>();
            return View();
        }

        [HttpGet]
        public async Task<JsonResult> GestoresConCreditosPorSucursal(int idSucursal)
        {
            // Usa el SP existente que ya trae "usuarios con cartera"
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            var gestores = await _context.Procedures.ObtenerUsuariosConCarteraAsync(this._userLoggedId);

            // Aplicar restricciones del usuario logeado (misma idea que otros reportes)
            gestores = RestriccionesHelper.AplicarRestricciones_SP(
                gestores,
                _applicationUser.UsuarioLogeado,
                data => data.Where(a => a.IdSucursal == _applicationUser.UsuarioLogeado.IdSucursal).ToList(),
                data => data.Where(a => idsSucursales.Contains(a.IdSucursal)).ToList(),
                data => data.Where(a => a.Id == _applicationUser.UsuarioLogeado.Id).ToList());

            // Filtrar por sucursal seleccionada
            gestores = gestores.Where(g => g.IdSucursal == idSucursal).ToList();

            var result = gestores
                .OrderBy(g => g.Nombre)
                .ThenBy(g => g.Apellido)
                .Select(g => new { id = g.Id, nombre = $"{g.Nombre} {g.Apellido}" })
                .ToList();

            return Json(result);
        }

        [HttpPost]
        public async Task<IActionResult> EnviarMensajesMasivos([FromBody] EnvioMasivoRequest request, [FromServices] IHttpClientFactory httpClientFactory)
        {
            if (request is null)
                return BadRequest(new { success = false, message = "Solicitud inválida." });

            if (request.IdSucursal <= 0)
                return BadRequest(new { success = false, message = "Debe seleccionar una sucursal." });

            if (string.IsNullOrWhiteSpace(request.Mensaje))
                return BadRequest(new { success = false, message = "Debe escribir un mensaje." });

            var sucursal = await _context.Sucursal.FirstOrDefaultAsync(s => s.Id == request.IdSucursal);
            if (sucursal is null)
                return BadRequest(new { success = false, message = "Sucursal no encontrada." });

            var telefonoOrigen = (sucursal.TelefonoSucursal ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(telefonoOrigen))
                return BadRequest(new { success = false, message = "La sucursal no tiene TelefonoSucursal configurado." });

            IQueryable<DatosClientesSms> query = _context.DatosClientesSms
                .Where(c => c.MensajesDeHoy == 0 && c.IdSucursal == request.IdSucursal);

            if (request.IdGestor.HasValue && request.IdGestor.Value > 0)
                query = query.Where(c => c.IdPromotor == request.IdGestor.Value);

            var clientes = await query
                .Select(c => new
                {
                    c.IdCredito,
                    c.CodigoCredito,
                    c.Celular
                })
                .Take(2)
                .ToListAsync();

            var conCelular = clientes
                .Where(c => !string.IsNullOrWhiteSpace(c.Celular))
                .Select(c => new
                {
                    c.IdCredito,
                    c.CodigoCredito,
                    Celular = c.Celular!.Trim()
                })
                .ToList();

            var messages = conCelular.Select(c => new WhatsAppMassiveRequest
            {
                PhoneNumber = "82223061",
                Body = request.Mensaje,
                ReferenceId = c.IdCredito.ToString(),
                NumeroOrigen = telefonoOrigen
            }).ToList();

            if (messages.Count == 0)
            {
                return Ok(new EnvioMasivoResult
                {
                    Success = false,
                    Message = "No hay clientes con celular válido para enviar.",
                    TotalClientes = clientes.Count,
                    TotalConCelular = 0,
                    TotalEncolados = 0
                });
            }

            var http = httpClientFactory.CreateClient();
            var url = "https://api.mymtfinancia.com/api/Message/QueueWhatsAppMessagesMassive";

            using var resp = await http.PostAsJsonAsync(url, messages, new JsonSerializerOptions
            {
                PropertyNamingPolicy = null
            });

            var ok = resp.IsSuccessStatusCode;
            var body = await resp.Content.ReadAsStringAsync();

            if (!ok)
            {
                return Ok(new EnvioMasivoResult
                {
                    Success = false,
                    Message = body,
                    TotalClientes = clientes.Count,
                    TotalConCelular = conCelular.Count,
                    TotalEncolados = 0
                });
            }

            // 3) Guardar MensajesEnviados
            var ahora = DateTime.Now;

            var enviados = conCelular.Select(c => new MensajesEnviados
            {
                IdCredito = c.IdCredito,
                CodigoCredito = c.CodigoCredito ?? string.Empty,
                Celular = c.Celular,
                MensajeEnviado = request.Mensaje,
                FechaEnviado = ahora,
                CreadoEn = ahora,
                ModificadoEn = ahora,
                IdCreadoPor = _userLoggedId,
                IdModificadoPor = _userLoggedId
            }).ToList();

            await GuardarMensajesEnviadosInternal(enviados);

            return Ok(new EnvioMasivoResult
            {
                Success = true,
                Message = $"OK - {messages.Count} mensajes encolados.",
                TotalClientes = clientes.Count,
                TotalConCelular = conCelular.Count,
                TotalEncolados = messages.Count
            });
        }

        private async Task GuardarMensajesEnviadosInternal(IEnumerable<MensajesEnviados> mensajes)
        {
            var settings = new Newtonsoft.Json.JsonSerializerSettings
            {
                DateFormatString = "yyyy-MM-dd HH:mm:ss"
            };

            var jsonMensajes = Newtonsoft.Json.JsonConvert.SerializeObject(mensajes, settings);

            var parameters = new List<SqlParameter>
            {
                new SqlParameter("@Mensajes", jsonMensajes)
            };

            await _context.Database.ExecuteSqlRawAsync(
                "EXEC Cobranza.SP_InsertarMensajesEnviados @Mensajes",
                parameters.ToArray());
        }
    }
}
