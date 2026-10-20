using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SinRiesgoServices;
using System.Data;
using System.Linq;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Helpers;
using taurus_cm.Utils;
using taurus_data.Constants;
using taurus_data.Extensions;
using taurus_data.Interfaces;
using taurus_data.Models.Database;
using taurus_data.Models.Vendor;

namespace taurus_cm.Areas.Credit.Controllers
{
    [SecurityFilter]
    [Area("Credit")]
    public class CobranzaController : BaseController
    {
        private readonly credit_managerContext _context;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger _logger;
        private readonly IApplicationUser _applicationUser;

        public CobranzaController(IUnitOfWork unitOfWork, credit_managerContext context, ILogger<CobranzaController> logger, IHttpContextAccessor accessor,
            IConfiguration configuration, IApplicationUser applicationUser) : base(accessor, configuration)
        {
            _context = context;
            _unitOfWork = unitOfWork;
            _logger = logger;
            _applicationUser = applicationUser;
        }

        /// <summary>
        /// Carga la pantalla principal para recepcion de abonos
        /// </summary>
        /// <param name="id">El id de la cartera de credito</param>
        /// <returns></returns>
        public async Task<IActionResult> AbonarPago(int idCartera, int idGestion)
        {
            bool diaCerrado = false;
            Cartera cartera = await _context.Cartera.Where(a => a.Id == idCartera).FirstOrDefaultAsync();
            if (cartera == null)
                return NotFound();

            Arqueos arqueoDueno = await _context.Arqueos
            .Where(a => a.CreadoEn.Date == DateTime.Now.Date && a.IdPromotor == cartera.IdPromotor)
            .FirstOrDefaultAsync();

            Arqueos arqueoUsuarioActual = await _context.Arqueos
                .Where(a => a.CreadoEn.Date == DateTime.Now.Date && a.IdPromotor == _applicationUser.UsuarioLogeado.Id)
                .FirstOrDefaultAsync();

            CarteraActivaCumpleanosV infoCliente = _context.CarteraActivaCumpleanosV.Where(c => c.IdCredito == cartera.IdCredito).FirstOrDefault();

            var cajaAbierta = _context.Cajas.Where(c => c.IdSucursal == infoCliente.IdSucursal && c.IdEstado == 3 && c.IdTipoCaja == 1).FirstOrDefault();

            if (arqueoUsuarioActual != null)
            {
                diaCerrado = true;
            }
            else if (arqueoDueno != null && cartera.IdPromotor == _applicationUser.UsuarioLogeado.Id)
            {
                diaCerrado = true;
            }

            List<PlanDePagoV> planPago = await _context.PlanDePagoV.Where(a => a.IdCredito == cartera.IdCredito).ToListAsync();
            List<PagosV> pagos = await _context.PagosV.Where(a => a.IdCredito == cartera.IdCredito).ToListAsync();
            string telefonoCliente = _context.InformacionClienteV.Where(a => a.Id == cartera.IdCliente).Select(s => s.Celular).FirstOrDefault();
            string urlUbicacion = await _context.DatosGeneralesCliente
                .AsNoTracking()
                .Where(a => a.Id == cartera.IdCliente)
                .Select(a => a.UrlUbicacion)
                .FirstOrDefaultAsync();
            var excusas = await _context.Excusas.Where(a => a.Activo == true).ToListAsync();

            //obtener arreglos del dia y del cliente actual 
            List<SP_ArreglosCobro_FechaPagoResult> arreglos = await _context.Procedures.SP_ArreglosCobro_FechaPagoAsync(DateTime.Now.Date);

            SP_ArreglosCobro_FechaPagoResult arreglo = arreglos.Where(c => c.idCredito == cartera.IdCredito).FirstOrDefault();

            await _context.DisposeAsync();

            this.ViewBag.IdGestion = idGestion;
            this.ViewBag.cajaAbierta = cajaAbierta;
            this.ViewBag.PlanPago = planPago;
            this.ViewBag.Historico = pagos;
            this.ViewBag.DiaCerrado = diaCerrado;
            this.ViewBag.Telefono = telefonoCliente;
            this.ViewBag.UrlUbicacion = urlUbicacion;
            this.ViewBag.Excusas = excusas;
            this.ViewBag.EsCumple = infoCliente?.EsCumpleHoy;
            this.ViewBag.Arreglo = arreglo;

            return View(cartera);
        }
        public async Task<IActionResult> IngresarExcusa(int idExcusa, int idCredito, GeoData geoData)
        {
            try
            {
                var sqlParameters = new[]
                {
                    new SqlParameter("IdCredito", SqlDbType.Int) { Value = idCredito },
                    new SqlParameter("MontoRecibido", SqlDbType.Decimal) { Value = 0 },
                    new SqlParameter("UserId", SqlDbType.UniqueIdentifier) { Value = _userLoggedId },
                    new SqlParameter("IdGestion", SqlDbType.Int) { Value = 0 },
                    new SqlParameter("NotaCredito", SqlDbType.Int) { Value = 0 },
                    new SqlParameter("IdExcusa", SqlDbType.Int) { Value = idExcusa }
                };
                var result = await _context.SqlQueryAsync<ObtenerDatosParaAbonoPagoResult>(
                    "EXEC Credito.RealizarAbono @IdCredito, @MontoRecibido, @UserId, @IdGestion, @NotaCredito, @IdExcusa",
                    sqlParameters);

                var pagoRealizado = await _context.Pagos
                    .Where(a => a.IdGestion == 0 && a.MontoRecibido == 0 && a.FechaDePago == DateTime.Now.Date && a.IdCredito == idCredito)
                    .OrderByDescending(a => a.Id)
                    .FirstOrDefaultAsync();

                if (!string.IsNullOrEmpty(geoData.Latitud) && pagoRealizado != null)
                {
                    geoData.IdReferencia = pagoRealizado.Id;
                    await _unitOfWork.GeoData.Create(geoData);
                    await _unitOfWork.SaveChangesAsync();
                }

                await _context.DisposeAsync();

                return Json(new
                {
                    success = true,
                    idPago = 0,
                    sAnterior = 0,
                    sActual = 0
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al realizar el pago");
                return Json(new
                {
                    success = false,
                    message = "Error: " + ex.Message
                });
            }
        }



        public async Task<IActionResult> Cartera()
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            List<CobrosDelDiaV> cartera;

            DatosGeneralesColaborador usuarioLogeado = await _context.DatosGeneralesColaborador
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            if (usuarioLogeado == null)
            {
                _logger.LogError("No existe el usuario logeado en la base de datos!");
                return NotFound();
            }

            cartera = await _context.CobrosDelDiaV
                    .Where(a => a.FechaDeCobro == DateTime.Now.Date && a.Saldo > 0 && a.IdEstadoCobro == 1)
                    .OrderBy(a => a.Cliente).ToListAsync();

            cartera =  RestriccionesHelper.AplicarRestricciones_SP(
               cartera,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal).ToList(),
               data => data.Where(a => idsSucursales.Contains(a.IdSucursal)).ToList(),
               data => data.Where(a => a.IdPromotor == usuarioLogeado.Id).ToList());

            return View(cartera);
        }

        public async Task<DataTableAjaxResult<CobrosDelDiaV>?> CarteraDT(DataTableAjaxRequest request)
        {
            try
            {
                DatosGeneralesColaborador usuarioLogeado = await _context.DatosGeneralesColaborador
                    .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

                var dataTable = request.GetProcessed();
                IQueryable<CobrosDelDiaV> query = _context.CobrosDelDiaV;

                if (usuarioLogeado.Puesto == (int)EnumPuestos.GerenteGeneral || usuarioLogeado.Puesto == (int)EnumPuestos.SuperAdministrador)
                {
                    query = query.Where(a => a.FechaDeCobro == DateTime.Now.Date && a.Saldo > 0).OrderBy(a => a.Cliente);
                }
                else
                {
                    query = query.Where(a => a.FechaDeCobro == DateTime.Now.Date && a.Saldo > 0 && a.PromotorUserId == this._userLoggedId).OrderBy(a => a.Cliente);
                }

                return await query.GetPaginatedForDataTable(dataTable, x => true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener la lista de cobros del dia: {@request}", request);
                Response.StatusCode = StatusCodes.Status500InternalServerError;
                return null;
            }
        }

        public async Task<IActionResult> AccionAplicarPago(int idCredito, decimal montoRecibido, int idGestion, bool notaDeCredito, GeoData geoData)
        {
            try
            {
                if (montoRecibido <= 0)
                {
                    return Json(new
                    {
                        Success = false,
                        Message = "Por favor coloca un monto adecuado."
                    });
                }

                var sqlParameters = new[]
                {
                    new SqlParameter
                    {
                        ParameterName = "IdCredito",
                        Value = idCredito,
                        SqlDbType = System.Data.SqlDbType.Int
                    },
                    new SqlParameter
                    {
                        ParameterName = "MontoRecibido",
                        Value = montoRecibido,
                        SqlDbType = System.Data.SqlDbType.Decimal
                    },
                    new SqlParameter
                    {
                        ParameterName = "UserId",
                        Value = this._userLoggedId,
                        SqlDbType = System.Data.SqlDbType.UniqueIdentifier
                    },
                    new SqlParameter
                    {
                        ParameterName = "IdGestion",
                        Value = idGestion,
                        SqlDbType = System.Data.SqlDbType.Int
                    },
                    new SqlParameter
                    {
                        ParameterName = "NotaDeCredito",
                        Value = notaDeCredito,
                        SqlDbType = System.Data.SqlDbType.Bit
                    }
                };

                var result = await _context
                    .SqlQueryAsync<ObtenerDatosParaAbonoPagoResult>("EXEC Credito.RealizarAbono @IdCredito, @MontoRecibido, @UserId, @IdGestion, @NotaDeCredito", sqlParameters);

                Pagos pagoRealizado = await _context.Pagos
                    .Where(a => a.IdGestion == idGestion && a.MontoRecibido == montoRecibido)
                    .OrderByDescending(a => a.Id)
                    .FirstOrDefaultAsync();

                if (pagoRealizado != null)
                {
                    return Json(new
                    {
                        success = true,
                        idPago = pagoRealizado.Id,
                        sAnterior = pagoRealizado.SaldoAnterior,
                        sActual = pagoRealizado.SaldoActual
                    });
                }

                await _context.DisposeAsync();
                return Json(new
                {
                    success = true,
                    idPago = 0,
                    sAnterior = 0,
                    sActual = 0
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al realizar el pago");
                return Json(new
                {
                    Success = false,
                    ex.Message
                });
            }
        }

        public async Task<IActionResult> AbonosDelDia()
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            List<UsuariosConCobrosDelDiaV> colaboradores = await _context.UsuariosConCobrosDelDiaV.ToListAsync();

            colaboradores = RestriccionesHelper.AplicarRestricciones_SP(
                colaboradores,//consulta hacia la base de datos
                _applicationUser.UsuarioLogeado,//Usuario logueado, utilizado para determinar su puesto y aplicar filtros
                colaboradores => colaboradores.Where(c => c.Sucursal == _applicationUser.UsuarioLogeado.IdSucursal).ToList(),//filtro por sucursal
                colaboradores => colaboradores.Where(c => idsSucursales.Contains(c.Sucursal)).ToList(),
                colaboradores => colaboradores.Where(c => c.IdUsuario == _applicationUser.UsuarioLogeado.Id).ToList());//filtro por promotor

            var sucursales = await _context.Sucursal.ToListAsync();
            ViewBag.Sucursal = sucursales;
            return View(colaboradores);
        }

        public async Task<IActionResult> ObtenerAbonosDelDia(DataTableAjaxRequest dataTableRequest, int oficial, int sucursal,int abono)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            var dataTable = dataTableRequest.GetProcessed();
            IQueryable<PagosPorUsuarioV> query = _context.PagosPorUsuarioV.Where(a => a.FechaDePago == DateTime.Now.Date);

            query = RestriccionesHelper.AplicarRestricciones(
                query,//consulta hacia la base de datos
                _applicationUser.UsuarioLogeado,//Usuario logueado, utilizado para determinar su puesto y aplicar filtros
                pagos => pagos.Where(p => p.IdSucursal == _applicationUser.UsuarioLogeado.IdSucursal),//filtro por sucursal
                pagos => pagos.Where(p => idsSucursales.Contains(p.IdSucursal.Value)),
                pagos => pagos.Where(p => p.IdCreadoPor == _applicationUser.UsuarioLogeado.Id));//filtro por promotor

            if (sucursal != 0)
                query = query.Where(a => a.IdSucursal == sucursal);

            if (oficial != 0)
                query = query.Where(a => a.IdCreadoPor == oficial);

            if (abono == 1)
                query = query.Where(a => a.NotaCredito);

            if (abono == 2)
                query = query.Where(a => !a.NotaCredito);

            return Json(await query.GetPaginatedForDataTable(dataTable,
                //Filtro que se aplicara si es necesario hacer una busqueda.
                x => x.Cliente.Contains(dataTable.Search)
                    || x.Promotor.Contains(dataTable.Search)
                    || x.CodigoCredito.Contains(dataTable.Search),
                filterSummary: x => x.MontoRecibido));
        }

        public async Task<IActionResult> EliminarPago(int idPago, string razonAnulacion)
        {
            try
            {
                var sqlParameters = new[]
                {
                    new SqlParameter
                    {
                        ParameterName = "IdPago",
                        Value = idPago,
                        SqlDbType = System.Data.SqlDbType.Int
                    },
                    new SqlParameter
                    {
                        ParameterName = "UserId",
                        Value = _userLoggedId,
                        SqlDbType = System.Data.SqlDbType.UniqueIdentifier
                    },
                    new SqlParameter
                    {
                        ParameterName = "RazonAnulacion",
                        Value = razonAnulacion,
                        SqlDbType = System.Data.SqlDbType.VarChar
                    }
                };

                var result = await _context.Database.ExecuteSqlRawAsync("EXEC Credito.EliminarAbono @IdPago, @UserId, @RazonAnulacion", sqlParameters);

                return Json(new
                {
                    Success = true
                });
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    Success = false,
                    Message = ex.Message
                });
            }
        }

        public async Task<IActionResult> ImprimirRecibo(int idPago)
        {
            ReciboPagoV historialPago = await _context.ReciboPagoV.Where(a => a.NumTransaccion == idPago).FirstOrDefaultAsync();
            await _context.DisposeAsync();
            return View(historialPago);
        }

        public async Task<IActionResult> RutaDeTrabajo()
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            DatosGeneralesColaborador usuarioLogeado = await _context.DatosGeneralesColaborador
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            bool estaEnLista = await _context.UsuariosConCobrosDelDiaV.AnyAsync(u => u.IdUsuario == usuarioLogeado.Id);

            Arqueos temp = _context.Arqueos.Where(a => a.IdPromotor == usuarioLogeado.Id
            & a.CreadoEn.Date == DateTime.Now.Date).FirstOrDefault();

            int estadoArqueo = temp != null ? temp.IdEstado : 0;

            var promotores = await _context.Procedures.ObtenerUsuariosConCarteraAsync(this._userLoggedId);
            var sucursales = await _context.Sucursal.ToListAsync();

            if (usuarioLogeado == null)
            {
                _logger.LogError("No existe el usuario logeado en la base de datos!");
                return NotFound();
            }

            //Todos los clientes que les toca pago hoy, sin importar si el credito esta o no en atraso.
            List<ListadoRutaDeTrabajoV> model = _context.ListadoRutaDeTrabajoV.ToList();

            //Ver todos los datos de todas las rutas.
            model = RestriccionesHelper.AplicarRestricciones_SP(
               model,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursalPromotor == usuarioLogeado.Sucursal).ToList(),
               data => data.Where(a => idsSucursales.Contains(a.IdSucursal.Value)).ToList(),
               data => data.Where(a => a.IdPromotor == usuarioLogeado.Id).ToList());

            this.ViewBag.UrlUbicaciones = await _context.DatosGeneralesCliente
                .AsNoTracking()
                .Where(c => model.Select(r => r.IdCliente).Contains(c.Id) && c.UrlUbicacion != null && c.UrlUbicacion != "")
                .ToDictionaryAsync(c => c.Id, c => c.UrlUbicacion);

            promotores = RestriccionesHelper.AplicarRestricciones_SP(
               promotores,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal).ToList(),
               data => data.Where(a => idsSucursales.Contains(a.IdSucursal)).ToList(),
               data => data.Where(a => a.Id == usuarioLogeado.Id).ToList());

            await _context.DisposeAsync();
            //this.ViewBag.IdPuesto = usuarioLogeado.Puesto;
            this.ViewBag.Promotores = promotores;
            this.ViewBag.IdGestor = usuarioLogeado.Id;
            this.ViewBag.Sucursal = sucursales;
            this.ViewBag.EnLista = estaEnLista;
            this.ViewBag.EstadoArqueo = estadoArqueo;
            return View(model);
        }

        public async Task<IActionResult> RutaDeTrabajoFiltro(int idPromotor = 0, int idFiltroEstadoRuta = 0, string barrio = "", int idSucursal = 0)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            DatosGeneralesColaborador usuarioLogeado = await _context.DatosGeneralesColaborador
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            if (usuarioLogeado == null)
            {
                _logger.LogError("No existe el usuario logeado en la base de datos!");
                return NotFound();
            }

            //Todos los clientes que les toca pago hoy, sin importar si el credito esta o no en atraso.
            List<ListadoRutaDeTrabajoV> model = _context.ListadoRutaDeTrabajoV.ToList();

            //Aplicar seguridad por datos.
            //Filtrar solo la cartera que le pertenece al usuario logueado.
            model = RestriccionesHelper.AplicarRestricciones_SP(
               model,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursalPromotor == usuarioLogeado.Sucursal).ToList(),
               data => data.Where(a => idsSucursales.Contains(a.IdSucursal.Value)).ToList(),
               data => data.Where(a => a.IdPromotor == usuarioLogeado.Id).ToList());

            //Aplicar filtros, si es que hay alguno seleccionado en pantalla.
            if (idSucursal != 0)
                model = model.Where(a => a.IdSucursal == idSucursal).ToList();
            if (idPromotor > 0)
                model = model.Where(a => a.IdPromotor == idPromotor).ToList();
            if (idFiltroEstadoRuta > 0)
                model = model.Where(a => a.IdEstadoEnRuta == idFiltroEstadoRuta).ToList();
            if (!string.IsNullOrEmpty(barrio))
                model = model.Where(a => a.BarrioComarca.ToUpper().Contains(barrio.ToUpper())).ToList();

            this.ViewBag.UrlUbicaciones = await _context.DatosGeneralesCliente
                .AsNoTracking()
                .Where(c => model.Select(r => r.IdCliente).Contains(c.Id) && c.UrlUbicacion != null && c.UrlUbicacion != "")
                .ToDictionaryAsync(c => c.Id, c => c.UrlUbicacion);

            await _context.DisposeAsync();

            this.ViewBag.IdPuesto = usuarioLogeado.Puesto;
            return PartialView("_ListaRutaTrabajo", model);
        }

        public IActionResult BuscarGestion(int idCredito)
        {
            CobrosDelDiaV gestion = _context.CobrosDelDiaV
                .Where(a => a.FechaDeCobro == DateTime.Now.Date && a.IdCredito == idCredito).FirstOrDefault();

            if (gestion == null)
                return NotFound();

            return RedirectToAction("AbonarPago", new { idCartera = gestion.IdCartera, idGestion = gestion.Id });
        }
    }
}
