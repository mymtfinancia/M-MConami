using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.DataAccess.Cliente;
using taurus_cm.Models.Credit;
using taurus_cm.Utils;
using taurus_data.Constants;
using taurus_data.Interfaces;
using taurus_data.Models.Credito.ArreglosCredito.VM;
using taurus_data.Models.Database;
using Wangkanai.Extensions;

namespace taurus_cm.Areas.Credit.Controllers
{
    [SecurityFilter(actionName: "")]
    [Area("Credit")]
    public class HomeController : BaseController
    {
        private readonly credit_managerContext _context;
        private readonly ILogger<HomeController> _logger;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IApplicationUser _applicationUser;
        private readonly ClienteGuardadoDataAccess _clienteGuardado;
        public HomeController(ILogger<HomeController> logger, IUnitOfWork unitOfWork, credit_managerContext context,
            IHttpContextAccessor accessor, IConfiguration configuration, IApplicationUser applicationUser,
            ClienteGuardadoDataAccess clienteGuardado) : base(accessor, configuration)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
            _context = context;
            _applicationUser = applicationUser;
            _clienteGuardado = clienteGuardado;
        }

        public IActionResult Index()
        {
            List<SolicitudCreditoV> creditos = _context.SolicitudCreditoV.Where(a => a.IdEstado == 1).OrderBy(a => a.IdSolicitudCredito).ToList();
            _context.Dispose();

            return View(creditos);
        }
        [SecurityFilter("Activos")]
        public async Task<IActionResult> EstadoDeCuenta(int idCredito, bool sinLayout = false)
        {
            EstadoCuentaCartera cartera = _context.EstadoCuentaCartera.Where(a => a.IdCredito == idCredito).FirstOrDefault();
            List<PlanDePago> planPago = _context.PlanDePago.Where(a => a.IdCredito == idCredito).OrderBy(a => a.Id).ToList();
            List<Pagos> pagos = _context.Pagos.Where(a => a.IdCredito == idCredito).OrderBy(a => a.Id).ToList();
            var arreglos = await _context.ArregloCobro
                .AsNoTracking()
                .Where(a => a.IdCredito == idCredito)
                .OrderByDescending(a => a.Activo)
                .ThenByDescending(a => a.FechaArreglo)
                .Select(a => new ArregloCobroHistItemVm
                {
                    IdArreglo = a.IdArreglo,
                    Activo = a.Activo,
                    FechaArreglo = a.FechaArreglo,
                    IdModalidad = a.IdModalidad,
                    InactivadoEn = a.InactivadoEn
                })
                .ToListAsync();
            DatosDelFiador datosDelFiador = _context.DatosDelFiador.Where(a => a.IdSolicitudCredito == idCredito).FirstOrDefault();
            List<Departamentos> departamento = _context.Departamentos.ToList();
            List<Municipios> municipios = _context.Municipios.ToList();

            List<FileData> totalFileData = new();

            Guid? solicitudGuid = await _context.SolicitudCredito.Where(x => x.Id == cartera.IdCredito).Select(x => x.GuidId).FirstOrDefaultAsync();
            Guid? clienteGuid = await _context.DatosGeneralesCliente.Where(x => x.Id == cartera.IdCliente).Select(x => x.GuidId).FirstOrDefaultAsync();

            if (solicitudGuid is not null)
                totalFileData.AddRange(await _unitOfWork.FileData.RetriveMultipleFileData(solicitudGuid.Value));
            if (clienteGuid is not null)
                totalFileData.AddRange(await _unitOfWork.FileData.RetriveMultipleFileData(clienteGuid.Value));

            await _context.DisposeAsync();

            this.ViewBag.PlanPago = planPago;
            this.ViewBag.Pagos = pagos;
            this.ViewBag.Files = totalFileData;
            this.ViewBag.SinLayout = sinLayout;
            this.ViewBag.DatosFiador = datosDelFiador;
            this.ViewBag.departamentos = departamento;
            this.ViewBag.municipios = municipios;
            this.ViewBag.TieneArreglos = arreglos.Any();
            this.ViewBag.CantidadArreglos = arreglos.Count;
            this.ViewBag.TieneArregloActivo = arreglos.Any(a => a.Activo);
            this.ViewBag.Arreglos = arreglos;

            return View(cartera);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="id">Id de la solicitud de credito</param>
        /// <returns></returns>
        public async Task<IActionResult> VistaAprobacion(int idCliente, int idSolicitud)
        {
            var credito = await _context.SolicitudCreditoV.AsNoTracking()
                .FirstOrDefaultAsync(a => a.IdSolicitudCredito == idSolicitud && a.IdCliente == idCliente,
                    HttpContext.RequestAborted);

            if (credito == null)
            {
                _logger.LogError("No existe el credito", idSolicitud);
                return BadRequest();
            }

            var accionBandeja = credito.Devuelta == true ? "Devueltos" : "Pendientes";
            if (credito.IdEstado != 1 || ObtenerModeloSeguridad()?.ListaMenu.Any(p =>
                    p.Area == "Credit" && p.Controlador == "Bandejas" && p.Accion == accionBandeja) != true)
                return Forbid();

            var informacionFinanciera = await _clienteGuardado.ObtenerInformacionFinancieraAsync(
                credito.IdCliente, credito.IdSolicitudCredito, _userLoggedId, string.Empty, HttpContext.RequestAborted);
            if (informacionFinanciera is null)
                return Forbid();

            ViewBag.AnalisisFinanciero = new AnalisisFinancieroViewModel(informacionFinanciera);
            var colaboradores = await _context.Procedures.ObtenerUsuariosAsync(this._userLoggedId);

            InformacionClienteV cliente = await _context.InformacionClienteV.Where(a => a.Id == idCliente).FirstOrDefaultAsync();
            string urlUbicacion = await _context.DatosGeneralesCliente
                .AsNoTracking()
                .Where(a => a.Id == idCliente)
                .Select(a => a.UrlUbicacion)
                .FirstOrDefaultAsync();
            List<FileData> totalFileData = new();
            List<Garantias> garantias = await _context.Garantias.Where(a => a.IdCredito == idSolicitud).ToListAsync();
            List<ConsultaCrediticia> cdr = await _context.ConsultaCrediticia.Where(a => a.IdCredito == idSolicitud).ToListAsync();

            totalFileData.AddRange(await _unitOfWork.FileData.RetriveMultipleFileData(credito.GuidId));
            totalFileData.AddRange(await _unitOfWork.FileData.RetriveMultipleFileData(cliente.GuidId));

            await _context.DisposeAsync();

            this.ViewBag.Files = totalFileData;
            this.ViewBag.Cliente = cliente;
            this.ViewBag.UrlUbicacion = urlUbicacion;
            this.ViewBag.Garantias = garantias;
            this.ViewBag.Colaboradores = colaboradores;
            this.ViewBag.CDR = cdr;

            return View(credito);
        }

        [HttpPost]
        public async Task<IActionResult> AprobarCredito(int idCredito, string comentario)
        {
            try
            {
                SolicitudCredito credito = _context.SolicitudCredito.Where(a => a.Id == idCredito).FirstOrDefault();

                if (credito == null)
                {
                    _logger.LogError("No se encontro la solicitud de credito #{idCredito}", idCredito);
                    return BadRequest();
                }

                if (credito.IdPromotorOriginal == null)
                {
                    _logger.LogError("La solicitud no cuenta con el promotor #{idCredito}", idCredito);
                    return BadRequest();
                }

                if (credito.IdEstado != 1)
                {
                    return Json(new { Success = false, Message = "El crédito debe estar en estado Pendiente" });
                }

                credito.IdEstado = 2;
                credito.ComentarioFinal = comentario;
                credito.ModificadoEn = DateTime.Now;
                credito.IdModificadoPor = this._userLoggedId;

                await _context.SaveChangesAsync();
                await _context.DisposeAsync();

                return Json(new { Success = true, Message = "OK" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al intentar aprobar una solicitud");
                return Json(new { Success = false, ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> DevolverCredito(int idCredito, string comentario)
        {
            try
            {
                SolicitudCredito credito = _context.SolicitudCredito.Where(a => a.Id == idCredito).FirstOrDefault();

                if (credito == null)
                {
                    _logger.LogError("No se encontro la solicitud de credito #{idCredito}", idCredito);
                    return BadRequest();
                }
                if(comentario.IsNullOrEmpty()){
                    return Json(new { Success = false, Message = "El comentario es obligatorio. Por favor, ingrese un comentario para continuar." });
                }

                if (credito.IdEstado != 1)
                {
                    return Json(new { Success = false, Message = "El crédito debe estar en estado Pendiente" });
                }

                credito.IdEstado = 1;
                credito.Devuelta = true;
                credito.ComentarioAprobador = comentario;
                credito.ModificadoEn = DateTime.Now;
                credito.IdModificadoPor = this._userLoggedId;

                await _context.SaveChangesAsync();
                await _context.DisposeAsync();

                return Json(new { Success = true, Message = "OK" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al intentar devolver una solicitud");
                return Json(new { Success = false, ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> RechazarCredito(int idCredito, string comentario)
        {
            try
            {
                SolicitudCredito credito = _context.SolicitudCredito.Where(a => a.Id == idCredito).FirstOrDefault();

                if (credito == null)
                {
                    _logger.LogError($"No se encontro la solicitud de credito #{idCredito}");
                    return BadRequest();
                }

                if (credito.IdEstado != 1)
                {
                    return Json(new { Success = false, Message = "El crédito debe estar en estado Pendiente" });
                }

                credito.IdEstado = 5;
                credito.ComentarioFinal = comentario;
                credito.ModificadoEn = DateTime.Now;
                credito.IdModificadoPor = this._userLoggedId;

                await _context.SaveChangesAsync();
                await _context.DisposeAsync();

                return Json(new { Success = true, Message = "OK" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al intentar aprobar una solicitud");
                return Json(new { Success = false, Message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> ActualizarSolicitud(SolicitudCredito credito)
        {
            try
            {
                if (credito.MontoSolicitado is null or <= 0)
                    return Json(new { Success = false, Message = "El monto solicitado debe ser mayor a cero." });

                SolicitudCredito dCredito = _context.SolicitudCredito.Where(a => a.Id == credito.Id).FirstOrDefault();
                DatosGeneralesCliente cliente = _context.DatosGeneralesCliente.Where(a => a.Id == credito.IdCliente).FirstOrDefault();

                if (dCredito == null || cliente == null)
                {
                    _logger.LogError("No se encontro la solicitud de credito #{Id}", credito.Id);
                    return BadRequest();
                }

                if (credito.IdPromotorOriginal == null || credito.IdPromotorOriginal == 0)
                {
                    _logger.LogError("La solicitud de credito no cuenta con el promotor #{Id}", credito.Id);
                    return BadRequest();
                }

                //Recalcular la informacion de las cuotas.
                SP_CalcularCuotaResult modelCuota = await _unitOfWork.DatosGeneralesCliente.CalcularCuota(credito.IdFormaPago.Value, credito.MontoSolicitado.Value,
                    credito.MontoDeSeguro.Value, credito.TasaMensual.Value, credito.PlazoMeses.Value, credito.CuotaCalculada.Value, credito.DiasCredito);

                dCredito.ModificadoEn = DateTime.Now;
                dCredito.IdModificadoPor = this._userLoggedId;
                //
                dCredito.MontoSolicitado = credito.MontoSolicitado;
                dCredito.PlazoMeses = credito.PlazoMeses;
                dCredito.TasaMensual = modelCuota.InteresMensual;
                dCredito.MontoDeSeguro = credito.MontoDeSeguro;
                dCredito.IdFormaPago = credito.IdFormaPago;
                dCredito.ComentarioAprobador = credito.ComentarioAprobador;
                dCredito.NumeroCuotas = modelCuota.NumeroCuotas;
                dCredito.CuotaCalculada = modelCuota.Cuota.Value;
                dCredito.FecPrimeraCuotaSolicitada = credito.FecPrimeraCuotaSolicitada;
                dCredito.FecDesembolsoSolicitada = credito.FecDesembolsoSolicitada;
                dCredito.DiasCredito = credito.DiasCredito;
                dCredito.IdPromotor = credito.IdPromotor;
                dCredito.IdPromotorOriginal = credito.IdPromotorOriginal;

                //Las tablas de cliente y credito siempre deben tener el mismo oficial de credito asignado.
                cliente.IdPromotor = credito.IdPromotor;

                await using (var transaccion = await _context.Database.BeginTransactionAsync(HttpContext.RequestAborted))
                {
                    await _context.SaveChangesAsync(HttpContext.RequestAborted);
                    await _unitOfWork.DatosGeneralesCliente.RecalcularTotalesInformacionFinancieraAsync(
                        dCredito.Id, HttpContext.RequestAborted);
                    await transaccion.CommitAsync(HttpContext.RequestAborted);
                }
                await _context.DisposeAsync();

                return Json(new { Success = true, Message = "OK" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al actualizar los datos de una solicitud");
                return Json(new { Success = false, Message = ex.Message });
            }
        }
        [SecurityFilter("")]
        public async Task<IActionResult> Activos()
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            var sucursales = await _context.Sucursal.ToListAsync();

            if (_applicationUser.UsuarioLogeado.IdPuesto == (int)EnumPuestos.GerenteRegional)
            {
                sucursales = sucursales.Where(s => idsSucursales.Contains(s.Id)).ToList();
            }
            ViewBag.Sucursal = sucursales;

            await _context.DisposeAsync();
            return View();
        }
        [SecurityFilter("")]
        public async Task<IActionResult> CreditosInactivos()
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            var sucursales = await _context.Sucursal.ToListAsync();

            if (_applicationUser.UsuarioLogeado.IdPuesto == (int)EnumPuestos.GerenteRegional)
            {
                sucursales = sucursales.Where(s => idsSucursales.Contains(s.Id)).ToList();
            }
            ViewBag.Sucursal = sucursales;

            await _context.DisposeAsync();
            return View();
        }
        [SecurityFilter("")]
        public async Task<IActionResult> CreditosSaneados()
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            var sucursales = await _context.Sucursal.ToListAsync();

            if (_applicationUser.UsuarioLogeado.IdPuesto == (int)EnumPuestos.GerenteRegional)
            {
                sucursales = sucursales.Where(s => idsSucursales.Contains(s.Id)).ToList();
            }
            ViewBag.Sucursal = sucursales;

            await _context.DisposeAsync();
            return View();
        }

        public async Task<IActionResult> HistoricoDeCredito(int idCliente)
        {
            var historico = await _context.HistorialCreditos
                                          .Where(a => a.IdCliente == idCliente)
                                          .ToListAsync();
            return PartialView("_HistoricoDeCredito", historico); // Asegúrate de que es una vista parcial
        }
        
        public async Task<IActionResult> ReferenciasPersonales(int idSolicitud)
        {
            var referencias = await _context.ReferenciasPersonales.Where(a => a.IdSolicitudCredito == idSolicitud)
                .ToListAsync();
            return PartialView("_ReferenciasPersonales", referencias);
        }

        }
        }
