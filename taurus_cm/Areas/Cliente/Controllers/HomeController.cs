using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Utils;
using taurus_data.Constants;
using taurus_data.Interfaces;
using taurus_data.Models.Cliente;
using taurus_data.Models.Database;
using Wangkanai.Detection.Services;
using Wangkanai.Extensions;

namespace taurus_cm.Areas.Cliente.Controllers
{
    [SecurityFilter]
    [Area("Cliente")]
    public class HomeController : BaseController
    {
        private readonly ILogger<HomeController> _logger;
        private readonly IUnitOfWork _unitOfWork;
        private readonly credit_managerContext _context;

        public HomeController(ILogger<HomeController> logger, IUnitOfWork unitOfWork, IHttpContextAccessor accessor,
            IConfiguration configuration, credit_managerContext context) : base(accessor, configuration)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
            _context = context;
        }

        public async Task<IActionResult> AppHome()
        {
            DatosGeneralesColaborador usuarioLogeado = await _context.DatosGeneralesColaborador
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            if (usuarioLogeado.Puesto == (int)EnumPuestos.SuperAdministrador || usuarioLogeado.Puesto == (int)EnumPuestos.GerenteGeneral)
            {
                return RedirectToAction("Wellcome");
            }
            else
                return RedirectToAction("RutaDeTrabajo", "Cobranza", new { Area = "Credit" });
        }
       

        [HttpGet]
        public async Task<IActionResult> Wellcome()
        {
            List<ObtenerEstadisticasResult> model = new List<ObtenerEstadisticasResult>();
            var colaboradores = await _context.Procedures.ObtenerUsuariosAsync(this._userLoggedId);
            //List<DatosGeneralesColaborador> colaboradores = _context.DatosGeneralesColaborador.Where(a => a.Puesto == (int)EnumPuestos.OficialDeCredito).ToList();

            foreach (var item in colaboradores)
            {
                var sqlParameters = new[]
                {
                    new SqlParameter
                    {
                        ParameterName = "UserId",
                        Value = item.UserId,
                        SqlDbType = System.Data.SqlDbType.UniqueIdentifier
                    }
                };

                List<ObtenerEstadisticasResult> result = await _context.SqlQueryAsync<ObtenerEstadisticasResult>("EXEC Core.ObtenerEstadisticas @UserId", sqlParameters);

                if (result != null)
                    model.Add(result.FirstOrDefault());
            }

            //this.ViewBag.PuestoUsuario = usuarioLogeado.Puesto;
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();
            IQueryable<InformacionClienteV> infoClienteResult = _context.InformacionClienteV;

            infoClienteResult = infoClienteResult.Where(a => a.CantidadDeCreditos > 0);
            if (!(usuarioLogeado.Puesto == (int)EnumPuestos.GerenteGeneral || usuarioLogeado.Puesto == (int)EnumPuestos.SuperAdministrador))
            {
                if (usuarioLogeado.Puesto == (int)EnumPuestos.SupervisorDeCreditos)
                {
                    //Aplicar restriccion por sucursal.                    
                    infoClienteResult = infoClienteResult.Where(a => a.IdSucursal == usuarioLogeado.Sucursal);
                }
                else
                {
                    //Solo puede ver su cartera.
                    infoClienteResult = infoClienteResult.Where(a => a.IdPromotor == usuarioLogeado.Id);
                }
            }

            infoClienteResult = infoClienteResult.Take(25);
            var model = infoClienteResult.OrderByDescending(a => a.Id).ToList();

            return View(model);
        }
       

        [SecurityFilter(actionName: "Index")]
        public async Task<IActionResult> ListadoClientes(string search)
        {
            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();
            IQueryable<InformacionClienteV> infoClienteResult = _context.InformacionClienteV;
                        
            if (!(usuarioLogeado.Puesto == (int)EnumPuestos.GerenteGeneral || usuarioLogeado.Puesto == (int)EnumPuestos.SuperAdministrador))
            {
                if (usuarioLogeado.Puesto == (int)EnumPuestos.SupervisorDeCreditos)
                {
                    //Aplicar restriccion por sucursal.                    
                    infoClienteResult = infoClienteResult.Where(a => a.IdSucursal == usuarioLogeado.Sucursal);
                }
                else
                {
                    //Solo puede ver su cartera.
                    infoClienteResult = infoClienteResult.Where(a => a.IdPromotor == usuarioLogeado.Id);
                }
            }

            if (!string.IsNullOrEmpty(search))
            {
                infoClienteResult = infoClienteResult.Where(a => a.Nombres.Contains(search) || a.Apellidos.Contains(search) || a.Cedula.Contains(search));
            }
            else
            {
                //Solo se aplica delimitacion cuado no hay valores en la busqueda.
                infoClienteResult = infoClienteResult.Take(25);
            }
            
            var model = infoClienteResult.OrderByDescending(a => a.Id).ToList();

            return PartialView("_ListadoClientes", model);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="id">Id del cliente</param>
        /// <param name="idSolicitud">Id de la solicitud de credito</param>
        /// <param name="pageAction">El modo en el que se carga la vista</param>
        /// <returns></returns>
        ///
        [HttpGet]
        public async Task<IActionResult> Edit(int id = 0, int idSolicitud = 0, string pageAction = "")
        {
            ModeloCliente model = new();
            var colaboradores = await _context.Procedures.ObtenerUsuariosAsync(this._userLoggedId);

            if (id > 0 && idSolicitud == 0)
            {
                //Ya existe el cliente, se debe agregar una nueva solicitud de credito nada mas.
                model = await _unitOfWork.DatosGeneralesCliente.ObtenerResumenCliente(id);
            }
            else
                model = await _unitOfWork.DatosGeneralesCliente.ObtenerDatosCredito(id, idSolicitud);

            if (model != null && model.DatosGeneralesCliente == null)
                model = new ModeloCliente();

            List<Cartera> credActivos = _context.Cartera.Where(a => a.IdCliente == id && a.Saldo > 0).ToList();

            if (model != null)
            {
                model.Municipios = _context.Municipios.OrderBy(a => a.Nombre).ToList();
                model.Profesiones = _context.Profesiones.OrderBy(a => a.Nombre).ToList();
                model.TipoNegocio = _context.TipoNegocio.OrderBy(a => a.Nombre).ToList();
                model.Colaboradores = colaboradores;
                model.Departamentos = _context.Departamentos.OrderBy(a => a.Nombre).ToList();
            }

            await _context.DisposeAsync();

            ViewBag.PageAction = pageAction;
            ViewBag.CreditosActivos = credActivos;

            return View(model);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="id">Id del cliente</param>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> ResumenCliente(int id)
        {
            InformacionClienteV cliente = await _unitOfWork.DatosGeneralesCliente.ObtenerInfoCliente(id);
            IEnumerable<Cartera> creditos = await _unitOfWork.DatosGeneralesCliente.ObtenerCarteraCliente(id);
            IEnumerable<FileData> files = await _unitOfWork.FileData.RetriveMultipleFileData(cliente.GuidId);

            this.ViewBag.Files = files;
            this.ViewBag.Creditos = creditos;

            return PartialView(cliente);
        }

        public async Task<IActionResult> RevisarCreditosActuales(string cedula)
        {
            try
            {
                SolicitudCreditoV solCredito = await _context.SolicitudCreditoV
                    .Where(a => a.Cedula.Equals(cedula))
                    .OrderByDescending(a => a.IdSolicitudCredito)
                    .FirstOrDefaultAsync();

                if (solCredito != null && solCredito.IdSolicitudCredito > 0)
                {
                    return Json(new { Success = true, Credito = solCredito });
                }

                return Json(new { Success = true, Credito = new SolicitudCreditoV() });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener informacion de creditos por cedula");
                return Json(new { Success = false, Credito = new SolicitudCreditoV() });
            }
        }

        public async Task<IActionResult> CargarMunicipios(int idDepartamento)
        {
            List<dynamic> result = new List<dynamic>();
            List<Municipios> municipios = await _context.Municipios
                .Where(a => a.IdDepartamento == idDepartamento)
                .ToListAsync();

            foreach (var item in municipios)
            {
                result.Add(new { id = item.Id, text = item.Nombre });
            }

            return Json(result);
        }

        #region CRUD

        /// <summary>
        /// Actualiza la informacion de una solicitus de credito y la informacion del cliente.
        /// </summary>
        /// <param name="cliente"></param>
        /// <param name="credito"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> ActualizarCliente(DatosGeneralesCliente cliente, SolicitudCredito credito)
        {
            try
            {
                await _unitOfWork.DatosGeneralesCliente.ActualizarDatosCliente(cliente, credito);
                _unitOfWork.Dispose();

                return Json(new { Success = true });
            }
            catch (Exception ex)
            {
                return Json(new { Success = false, Message = ex.Message });
            }
        }

        /// <summary>
        /// Crea una nueva solicitud de credito para un cliente nuevo.
        /// </summary>
        /// <param name="cliente">Objeto cliente</param>
        /// <param name="credito">Objeto credito</param>
        /// <param name="geoData">Objeto con datos de geolocalizacion</param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> CrearCliente(DatosGeneralesCliente cliente, SolicitudCredito credito, string accion, GeoData geoData)
        {
            try
            {
                //Validar que el cliente con la cedula no exista.
                DatosGeneralesCliente clienteActual = await _unitOfWork.DatosGeneralesCliente.ObtenerClientePorCedula(cliente.Cedula);
                if (clienteActual != null && clienteActual.Id > 0)
                {
                    return Json(new { Success = false, Message = "El cliente nuevo que intenta agregar ya existe!" });
                }

                await _unitOfWork.DatosGeneralesCliente.CrearDatosGeneralesCliente(cliente, credito);
                var result = await _context.Database.ExecuteSqlRawAsync("EXEC Credito.PostCreateCredito @IdCredito", new Microsoft.Data.SqlClient.SqlParameter
                {
                    ParameterName = "IdCredito",
                    Value = credito.Id,
                    SqlDbType = System.Data.SqlDbType.Int
                });

                try
                {
                    //Crear los datos de geolocalizacion.
                    if (!string.IsNullOrEmpty(geoData.Latitud))
                    {
                        geoData.IdReferencia = cliente.Id;
                        await _unitOfWork.GeoData.Create(geoData);
                        await _unitOfWork.SaveChangesAsync();
                    }
                }
                catch (Exception)
                {
                }

                _unitOfWork.Dispose();
                return Json(new { Success = true, Id = cliente.Id, IdSolicitud = credito.Id });
            }
            catch (Exception ex)
            {
                return Json(new { Success = false, Message = ex.Message });
            }
        }

        /// <summary>
        /// Crea una nueva solicitud de credito para un cliente existente.
        /// </summary>
        /// <param name="cliente"></param>
        /// <param name="credito"></param>
        /// <param name="accion"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> CrearSolicitud(DatosGeneralesCliente cliente, SolicitudCredito credito, string accion, GeoData geoData)
        {
            try
            {
                accion = accion + "";
                if ((accion.ToLower().Equals("represtamo") || accion.ToLower().Equals("reestructuracion")) && cliente.Id > 0)
                {
                    credito.TipoCredito = accion.ToUpper();
                }

                await _unitOfWork.DatosGeneralesCliente.CrearDatosGeneralesCliente(cliente, credito);
                var result = await _context.Database.ExecuteSqlRawAsync("EXEC Credito.PostCreateCredito @IdCredito", new Microsoft.Data.SqlClient.SqlParameter
                {
                    ParameterName = "IdCredito",
                    Value = credito.Id,
                    SqlDbType = System.Data.SqlDbType.Int
                });

                _unitOfWork.Dispose();
                return Json(new { Success = true, Id = cliente.Id, IdSolicitud = credito.Id });
            }
            catch (Exception ex)
            {
                return Json(new { Success = false, Message = ex.Message });
            }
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

        #endregion
    }
}