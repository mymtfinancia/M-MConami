using DocumentFormat.OpenXml.Office2010.Excel;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using OfficeOpenXml.Table;
using System.Data;
using System.Text.Json;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Helpers;
using taurus_cm.Utils;
using taurus_data.Constants;
using taurus_data.Extensions;
using taurus_data.Interfaces;
using taurus_data.Models.Database;
using taurus_data.Models.Vendor;
using Wangkanai.Extensions;

namespace taurus_cm.Areas.Caja.Controllers
{
    [SecurityFilter(actionName: "")]
    [Area("Caja")]
    public class ListaCajasController : BaseController
    {
        private readonly ILogger<ListaCajasController> _logger;
        private readonly credit_managerContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IApplicationUser _applicationUser;
        private readonly IConfiguration _configuration;
        public ListaCajasController(credit_managerContext context, UserManager<IdentityUser> userManager, ILogger<ListaCajasController> logger,
            IHttpContextAccessor accessor, IConfiguration configuration,IApplicationUser applicationUser)
            : base(accessor, configuration)
        {
            _logger = logger;
            _context = context;
            _userManager = userManager;
            _applicationUser = applicationUser;
            _configuration = configuration;
        }
        // GET: ListaCajasController
        [SecurityFilter("Index")]
        public async Task<ActionResult> Index()
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            IQueryable<ListaCajas> model = _context.ListaCajas;

            switch (usuarioLogeado.Puesto)
            {
                //puede ver todos los tipos de caja 
                case (int)EnumPuestos.SuperAdministrador:
                    break;
                    // tipo de caja de cobros
                case (int)EnumPuestos.GerenteGeneral:
                    model = model.Where(a => a.IdTipoCaja == 1);
                    break;

                case (int)EnumPuestos.GerenteRegional:

                    model = model.Where(a => idsSucursales.Contains(a.IdSucursal));
                    break;

                default:
                    model = model.Where(a => a.IdSucursal == usuarioLogeado.Sucursal);
                    break;
            }

            var data = model.OrderByDescending(a => a.Id).ToList();
            var sucursales = await _context.Sucursal.ToListAsync();
            var datosColaboradores = await _context.DatosGeneralesColaborador.ToListAsync();

            ViewBag.DatosGeneralesColaborador = datosColaboradores;
            ViewBag.Sucursal = sucursales;

            await _context.DisposeAsync();
            return View(data);
        }
        [HttpPost]
        public async Task<ActionResult> RegistrarCaja(int IdSucursal, int IdCajero, int IdTipoCaja)
        {
            try
            {
                var colaborador = _context.DatosGeneralesColaborador
                   .FirstOrDefault(d => d.Sucursal == IdSucursal && d.Id == IdCajero);

                if (colaborador == null)
                {
                    return Json(new { Success = false, Message = "Colaborador no válido." });
                }

                if (IdTipoCaja == 1)
                {
                    var cajaExistente = _context.Cajas
                                .Where(c => c.IdSucursal == IdSucursal && IdTipoCaja == 1)
                                .OrderByDescending(c => c.FechaCreacion)
                                .FirstOrDefault();

                    if (cajaExistente != null && cajaExistente.IdEstado != 2)
                    {
                        return Json(new
                        {
                            Success = false,
                            Message = "La sucursal ya tiene una caja activa. La caja anterior debe estar Inactiva para crear una nueva."
                        });
                    }

                    //identificar si el cajero ya cuenta con una caja asignada
                    var cajaCajero = _context.Cajas
                           .Where(c => c.IdCajero == IdCajero && c.IdSucursal == IdSucursal && IdTipoCaja == 1)
                           .OrderByDescending(c => c.FechaCreacion)
                           .FirstOrDefault();

                    if (cajaCajero != null && cajaCajero.IdEstado != 2)
                    {
                        return Json(new
                        {
                            Success = false,
                            Message = "Este cajero ya tiene una caja activa en esta sucursal. La caja anterior debe estar Inactiva para crear una nueva."
                        });
                    }

                }

                // Validar tipo de caja según el rol
                var usuarioLogeado = await _context.DatosGeneralesColaboradorV
                    .FirstOrDefaultAsync(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower()));

                if (usuarioLogeado.Puesto == (int)EnumPuestos.GerenteGeneral && IdTipoCaja != 1)
                {
                    return Json(new { Success = false, Message = "Solo puede crear cajas de tipo Cobro." });
                }

                var nuevaCaja = new Cajas
                {
                    FechaCreacion = DateTime.Now,
                    IdSucursal = IdSucursal,
                    IdEstado = 1,
                    IdCajero = IdCajero,
                    IdTipoCaja = IdTipoCaja,
                    MontoInicial = 0,
                    MontoTotalDolares = 0,
                    TotalEgresosDolares = 0,
                    TotalIngresosDolares = 0,
                    TotalIngresos = 0,
                    TotalEgresos = 0,
                    Balance = 0,
                    BalanceDolares = 0,
                    FechaApertura = DateTime.Now
                };

                _context.Cajas.Add(nuevaCaja);
                await _context.SaveChangesAsync();

                return Json(new { Success = true, Message = "Caja creada exitosamente." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al crear la Caja.");
                return Json(new { Success = false, Message = ex.Message });
            }
        }

        [HttpGet]
        public async Task<JsonResult> ObtenerAdminsPorSucursal(int idSucursal)
        {
            var admins = _context.DatosGeneralesColaborador
                .Where(c => c.Sucursal == idSucursal &&
                    (c.Puesto == (int)EnumPuestos.SuperAdministrador))
                .Select(c => new { c.Id, c.Nombres, c.Apellidos })
                .ToList();

            return Json(admins);
        }
        [HttpGet]
        public async Task<JsonResult> ObtenerCajerosPorSucursal(int idSucursal)
        {
            var cajeros = _context.DatosGeneralesColaborador
                //identificanco al colaborador por sucural y rol cajero
                .Where(c => c.Sucursal == idSucursal && c.Puesto == (int)EnumPuestos.Cajero)
                .Select(c => new { c.Id, c.Nombres, c.Apellidos })
                .ToList();

            await _context.DisposeAsync();
            return Json(cajeros);
        }

        [SecurityFilter("Index")]
        [HttpGet]
        public async Task<ActionResult> Caja(int id)
        {
            var caja = await _context.ListaCajas
                .Where(c => c.Id == id)
                .FirstOrDefaultAsync();

            TasaDeCambio tasa = await _context.TasaDeCambio.OrderByDescending(a => a.Id).FirstOrDefaultAsync();
            List<TipoTransaccion> tipoTransa = await _context.TipoTransaccion.ToListAsync();

            ViewBag.TipoTransaccion = tipoTransa;
            ViewBag.TasaDeCambio = tasa;
            await _context.DisposeAsync();
            return View(caja);
        }

        /// <summary>
        /// Metodo que se encarga de obtener el listado de transacciones por caja
        /// </summary>
        /// <param name="IdCaja"></param>
        /// <param name="dataTableRequest"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<ActionResult> TransaccionesCaja(int IdCaja, DataTableAjaxRequest dataTableRequest, int idTipoTransaccion)
        {
            var dataTable = dataTableRequest.GetProcessed();
            var caja = await _context.Cajas.FindAsync(IdCaja);
            var transacciones = _context.TransaccionV.Where(a => a.IdCaja == IdCaja && a.FechaTransaccion >= caja.FechaApertura && a.Estado == 0);

            if (idTipoTransaccion != 0)
            {
                transacciones = transacciones.Where(t => t.TipoTransaccionId == idTipoTransaccion);
            }
            return Json(await transacciones.GetPaginatedForDataTable(dataTable,
            //Filtro que se aplicara si es necesario hacer una busqueda.
                x => x.Id.ToString().Contains(dataTable.Search)
                    || x.Descripcion.Contains(dataTable.Search)
                    || x.TipodeTransaccion.Contains(dataTable.Search)
                    || x.Referencia.Contains(dataTable.Search),
                filterSummary: x => x.IdMoneda == 2 ? x.MontoTransaccion : 0,
                filterSummary2: x => x.IdMoneda == 1 ? x.MontoTransaccion : 0));

        }


        [HttpPost]
        public async Task<JsonResult> InactivarCaja(int IdCaja)
        {
            try
            {
                // Buscar la caja
                var caja = await _context.Cajas.FirstOrDefaultAsync(c => c.Id == IdCaja);

                // Validar si la caja existe
                if (caja == null)
                {
                    return Json(new
                    {
                        success = false,
                        message = "La caja no existe o ya fue eliminada."
                    });
                }

                if (caja.IdEstado == 2)
                {
                    return Json(new
                    {
                        success = false,
                        message = "No se puede inactivar una caja que esta Inactiva."
                    });
                }

                caja.IdEstado = 2;

                await _context.SaveChangesAsync();
                await _context.DisposeAsync();

                return Json(new
                {
                    success = true,
                    message = "Esta caja se ha inactivado correctamente."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ocurrió un error al intentar inactivar la caja");
                return Json(new
                {
                    success = false,
                    message = "Ocurrió un error al intentar inactivar la caja. Inténtalo de nuevo.",
                    error = ex.Message
                });
            }
        }

        [HttpPost]
        public async Task<JsonResult> iniciarCaja(int IdCaja)
        {
            try
            {
                DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
               .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower()))
               .FirstOrDefaultAsync();

                if (!(usuarioLogeado.Puesto == (int)EnumPuestos.GerenteGeneral || usuarioLogeado.Puesto == (int)EnumPuestos.SuperAdministrador
                    || usuarioLogeado.Puesto == (int)EnumPuestos.GerenteRegional))
                {

                    var caja = await _context.Cajas.Where(c => c.Id == IdCaja && c.IdCajero == usuarioLogeado.Id).FirstOrDefaultAsync();

                    if (caja == null)
                    {
                        return Json(new
                        {
                            success = false,
                            message = "Usted no es el cajero a cargo de esta caja."
                        });
                    }

                }

                await _context.Procedures.AbrirCajaAsync(IdCaja);
                return Json(new
                {
                    success = true,
                    message = "Esta caja se ha iniciado correctamente."
                });

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ocurrió un error al intentar iniciar la caja");
                return Json(new
                {
                    success = false,
                    message = "Ocurrió un error al intentar iniciar la caja. Inténtalo de nuevo.",
                    error = ex.Message
                });
            }
            finally
            {
                await _context.DisposeAsync();
            }
        }

        [HttpPost]
        public async Task<JsonResult> ReestrablerArqueo(int IdCaja)
        {
            try
            {
                DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
               .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower()))
               .FirstOrDefaultAsync();

                var AqueadoHoy = await _context.BilletajeArqueo.Where(b => b.IdCaja == IdCaja && b.CreadoEn.Date == DateTime.Now.Date).FirstOrDefaultAsync();
                     
                if(AqueadoHoy == null)
                {
                    return Json(new
                    {
                        success = false,
                        message = "No se puede ejecutar esta acción ya que esta caja no cuenta con un arqueo del día."
                    });
                }

                if (!(usuarioLogeado.Puesto == (int)EnumPuestos.GerenteGeneral || usuarioLogeado.Puesto == (int)EnumPuestos.SuperAdministrador))
                {

                    var caja = await _context.Cajas.Where(c => c.Id == IdCaja && c.IdCajero == usuarioLogeado.Id).FirstOrDefaultAsync();

                    if (caja == null)
                    {
                        return Json(new
                        {
                            success = false,
                            message = "Usted no es el cajero a cargo de esta caja."
                        });
                    }

                }

                //await _context.Procedures.AbrirCajaAsync(IdCaja);
                await _context.Database.ExecuteSqlRawAsync(
                    "EXEC Caja.SP_EliminarArqueoCajaDia @IdCaja = {0}, @Fecha = {1}",
                    IdCaja, DateTime.Now.Date
                );

                return Json(new
                {
                    success = true,
                    message = "Caja reestablecida correctamente."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al intentar reestablecer la caja");
                return Json(new
                {
                    success = false,
                    message = "Ocurrió un error al intentar reestablecer la caja. Inténtelo nuevamente.",
                    error = ex.Message
                });
            }
            finally
            {
                await _context.DisposeAsync();
            }
        }
        public async Task<ActionResult> TransaccionesManuales(int IdCaja)
        {
            try
            {
                Cajas caja = new();
                List<TipoTransaccion> tipoTransaccion = _context.TipoTransaccion.ToList();
                TasaDeCambio tasa = _context.TasaDeCambio.OrderByDescending(a => a.Id).FirstOrDefault();

                caja = await _context.Cajas.Where(x => x.Id == IdCaja).FirstOrDefaultAsync();
                DatosGeneralesColaborador colaborador = _context.DatosGeneralesColaborador.Where(a => a.Id == caja.IdCajero).FirstOrDefault();

                var balanceTotal = (caja.BalanceDolares * tasa.Valor.Value) + caja.Balance;

                this.ViewBag.TipoTransaccion = tipoTransaccion;
                this.ViewBag.Cajas = caja;
                this.ViewBag.DatosGeneralesColaborador = colaborador;
                this.ViewBag.BalanceTotal = balanceTotal;

                await _context.DisposeAsync();
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in TransaccionesManuales");
                return Json(new { MessagePack = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> UltimaTransaccionCaja(int idCaja, int? tipoTransaccionId = null)
        {
            if (idCaja <= 0)
                return BadRequest(new { success = false, message = "La caja no es válida." });

            var caja = await _context.Cajas.AsNoTracking().FirstOrDefaultAsync(x => x.Id == idCaja);
            if (caja == null)
                return NotFound(new { success = false, message = "Caja no encontrada." });

            var fechaInicio = caja.FechaApertura ?? DateTime.MinValue;
            var ultima = await _context.TransaccionV
                .AsNoTracking()
                .Where(x => x.IdCaja == idCaja
                    && x.FechaTransaccion >= fechaInicio
                    && x.FechaTransaccion <= DateTime.Now)
                .Where(x => !tipoTransaccionId.HasValue || tipoTransaccionId <= 0
                    || x.TipoTransaccionId == tipoTransaccionId)
                .OrderByDescending(x => x.FechaTransaccion)
                .ThenByDescending(x => x.Id)
                .Select(x => new
                {
                    id = x.Id,
                    fecha = x.FechaTransaccion,
                    hora = x.HoraTransaccion,
                    monto = x.MontoTransaccion,
                    moneda = x.Moneda,
                    movimiento = x.Movimiento,
                    descripcion = x.Descripcion,
                    referencia = x.Referencia,
                    creadoPor = x.CreadoPor
                })
                .FirstOrDefaultAsync();

            return Ok(new { success = true, transaccion = ultima });
        }

        [HttpPost]
        public async Task<ActionResult> CrearTransaccion(int TipoTransaccion, int movimiento, decimal monto, int Moneda, string descripcion, string referencia, int IdCaja, int? IdDesembolso)
        {
            try
            {
                DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
               .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower()))
               .FirstOrDefaultAsync();

                var caja = await _context.Cajas.FirstOrDefaultAsync(x => x.Id == IdCaja);

                if (movimiento != 1)
                {
                    decimal balanceActual = Moneda != 1 ? caja.Balance.Value : caja.BalanceDolares.Value;

                    if (monto > balanceActual)
                    {
                        return Json(new
                        {
                            Success = false,
                            Message = "El monto a egresar no puede ser mayor al balance actual"
                        });
                    }
                }

                if (monto <= 0)
                {
                    return Json(new
                    {
                        Success = false,
                        Message = "El monto es invalido."
                    });
                }

                if (!(usuarioLogeado.Puesto == (int)EnumPuestos.GerenteGeneral || usuarioLogeado.Puesto == (int)EnumPuestos.SuperAdministrador))
                {

                    if (caja.IdCajero != usuarioLogeado.Id)
                    {
                        return Json(new
                        {
                            Success = false,
                            Message = "Usted no es El cajero a cargo de esta caja no puede crear un movimiento "
                        });
                    }
                }
                DateTime fechaActual = DateTime.Now;

                await _context.Procedures.CrearTransaccionAsync(IdCaja, monto, movimiento, Moneda, descripcion, referencia, fechaActual, TipoTransaccion, this._userLoggedId, null);

                var idTransaccion = await _context.TransaccionesCaja
                    .AsNoTracking()
                    .Where(x => x.IdCaja == IdCaja
                        && x.TipoTransaccionId == TipoTransaccion
                        && x.MovimientoId == movimiento
                        && x.IdMoneda == Moneda
                        && x.MontoTransaccion == monto
                        && x.FechaTransaccion >= fechaActual.AddSeconds(-5))
                    .OrderByDescending(x => x.Id)
                    .Select(x => (int?)x.Id)
                    .FirstOrDefaultAsync();

                //trasaccion de desembolso
                if (TipoTransaccion == 26 && IdDesembolso.HasValue)
                {
                    var desembolso = await _context.Desembolso.FindAsync(IdDesembolso);
                    if (desembolso != null)
                    {
                        desembolso.IdEstado = 4;
                        _context.Update(desembolso);
                        await _context.SaveChangesAsync();
                    }
                }

                return Json(new
                {
                    Success = true,
                    Message = "Transacción creada exitosamente.",
                    IdTransaccion = idTransaccion
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al monto de crear una transaccion.");
                return Json(new { Success = false, MessagePack = ex.Message });
            }
            finally
            {
                await _context.DisposeAsync();
            }
        }

        [HttpPost]
        public async Task<IActionResult> SubirComprobantesTransaccion(int idTransaccion)
        {
            if (idTransaccion <= 0 || Request.Form.Files.Count == 0)
                return BadRequest(new { success = false, message = "Debe seleccionar al menos un comprobante." });

            if (!await PuedeModificarComprobantesAsync(idTransaccion))
                return BadRequest(new { success = false, message = "Los comprobantes solo pueden modificarse el día de apertura de la caja." });

            await GuardarComprobantesAsync(idTransaccion, Request.Form.Files);
            return Ok(new { success = true });
        }

        [HttpPost]
        public async Task<IActionResult> EliminarComprobanteTransaccion(int id)
        {
            var comprobante = await _context.TransaccionComprobante
                .FirstOrDefaultAsync(x => x.Id == id && x.Activo);

            if (comprobante == null)
                return NotFound(new { success = false, message = "El comprobante no existe." });

            if (!await PuedeModificarComprobantesAsync(comprobante.IdTransaccion))
                return BadRequest(new { success = false, message = "Los comprobantes solo pueden modificarse el día de apertura de la caja." });

            var rootPath = _configuration["AppSettings:ComprobantesTransacciones:RootPath"];
            var nombre = Path.GetFileName(comprobante.RutaArchivo);
            var rutaFisica = string.IsNullOrWhiteSpace(rootPath)
                ? null
                : Path.Combine(rootPath, comprobante.IdTransaccion.ToString(), nombre);
            if (!string.IsNullOrWhiteSpace(rutaFisica) && System.IO.File.Exists(rutaFisica))
                System.IO.File.Delete(rutaFisica);

            _context.TransaccionComprobante.Remove(comprobante);
            await _context.SaveChangesAsync();

            return Ok(new { success = true });
        }

        private async Task GuardarComprobantesAsync(int idTransaccion, IFormFileCollection archivos)
        {
            var rootPath = _configuration["AppSettings:ComprobantesTransacciones:RootPath"];
            if (string.IsNullOrWhiteSpace(rootPath))
                throw new InvalidOperationException("No está configurada la ruta de comprobantes de transacciones.");

            var carpeta = Path.Combine(rootPath, idTransaccion.ToString());
            Directory.CreateDirectory(carpeta);

            foreach (var archivo in archivos)
            {
                var extensionesPermitidas = new[] { ".png", ".jpg", ".jpeg", ".pdf", ".xls", ".xlsx" };
                var extension = Path.GetExtension(archivo.FileName).ToLowerInvariant();
                if (archivo.Length <= 0 || !extensionesPermitidas.Contains(extension))
                    continue;

                var nombre = $"{Guid.NewGuid():N}{extension}";
                var rutaFisica = Path.Combine(carpeta, nombre);
                await using (var stream = new FileStream(rutaFisica, FileMode.CreateNew))
                    await archivo.CopyToAsync(stream);

                _context.TransaccionComprobante.Add(new TransaccionComprobante
                {
                    IdTransaccion = idTransaccion,
                    NombreArchivo = Path.GetFileName(archivo.FileName),
                    RutaArchivo = $"/uploads/caja/transacciones/{idTransaccion}/{nombre}",
                    Extension = extension,
                    MimeType = archivo.ContentType,
                    Tamano = archivo.Length,
                    CreadoEn = DateTime.Now,
                    CreadoPorId = _userLoggedId,
                    Activo = true
                });
            }

            await _context.SaveChangesAsync();
        }

        [HttpGet]
        public async Task<IActionResult> ComprobantesTransaccion(int idTransaccion)
        {
            if (idTransaccion <= 0)
                return BadRequest(new { success = false, message = "Transacción no válida." });

            var puedeEditar = await PuedeModificarComprobantesAsync(idTransaccion);

            var comprobantes = await _context.TransaccionComprobante
                .AsNoTracking()
                .Where(x => x.IdTransaccion == idTransaccion && x.Activo)
                .OrderBy(x => x.Id)
                .Select(x => new
                {
                    id = x.Id,
                    nombre = x.NombreArchivo,
                    mimeType = x.MimeType
                })
                .ToListAsync();

            return Ok(new
            {
                success = true,
                puedeEditar,
                comprobantes = comprobantes.Select(x => new
                {
                    x.id,
                    x.nombre,
                    x.mimeType,
                    url = Url.Action(nameof(ComprobanteTransaccionArchivo), new { id = x.id })
                })
            });
        }

        private async Task<bool> PuedeModificarComprobantesAsync(int idTransaccion)
        {
            var fechaApertura = await _context.TransaccionesCaja
                .Where(x => x.Id == idTransaccion)
                .Select(x => x.IdCajaNavigation.FechaApertura)
                .FirstOrDefaultAsync();

            return fechaApertura.HasValue && fechaApertura.Value.Date == DateTime.Today;
        }

        [HttpGet]
        public async Task<IActionResult> ComprobanteTransaccionArchivo(int id)
        {
            var comprobante = await _context.TransaccionComprobante
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == id && x.Activo);

            if (comprobante == null)
                return NotFound();

            var rootPath = _configuration["AppSettings:ComprobantesTransacciones:RootPath"];
            if (string.IsNullOrWhiteSpace(rootPath))
                return NotFound();

            var carpeta = Path.Combine(rootPath, comprobante.IdTransaccion.ToString());
            var nombre = Path.GetFileName(comprobante.RutaArchivo);
            var rutaFisica = Path.Combine(carpeta, nombre);

            if (!System.IO.File.Exists(rutaFisica))
                return NotFound();

            var contenido = await System.IO.File.ReadAllBytesAsync(rutaFisica);
            return File(contenido, comprobante.MimeType);
        }

        [HttpPost]
        public async Task<ActionResult> EditarTransaccion(int Movimiento, decimal Monto, int Moneda, string Descripcion, string Referencia, int IdTransaccion, int IdCaja)
        {
            try
            {
                DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
               .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower()))
               .FirstOrDefaultAsync();

                var caja = await _context.Cajas.FirstOrDefaultAsync(x => x.Id == IdCaja);

                if (Monto <= 0)
                {
                    return Json(new
                    {
                        Success = false,
                        Message = "El monto es invalido."
                    });
                }

                if (!(usuarioLogeado.Puesto == (int)EnumPuestos.GerenteGeneral || usuarioLogeado.Puesto == (int)EnumPuestos.SuperAdministrador))
                {

                    if (caja.IdCajero != usuarioLogeado.Id)
                    {
                        return Json(new
                        {
                            Success = false,
                            Message = "Usted no es El cajero a cargo de esta caja no puede editar esta transaccion. "
                        });
                    }
                }

                await _context.Procedures.sp_actualizarTransaccionAsync(IdTransaccion, Movimiento, Moneda, Descripcion, Referencia, Monto, this._userLoggedId);

                return Json(new
                {
                    Success = true,
                    Message = "Transacción editada exitosamente."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al momento de editar la transaccion.");
                return Json(new { Success = false, MessagePack = ex.Message });
            }
            finally
            {
                await _context.DisposeAsync();
            }
        }
        public async Task<ActionResult> ArqueoCaja(int IdCaja, int IdCajero)
        {
            //validacion si existen desembolso en estado pendiente o devuelto 

            // Obtener información necesaria
            var colaborador = await _context.DatosGeneralesColaborador.FirstOrDefaultAsync(a => a.Id == IdCajero);
            var caja = await _context.Cajas.FirstOrDefaultAsync(a => a.Id == IdCaja);
            var tasa = await _context.TasaDeCambio.OrderByDescending(a => a.Id).FirstOrDefaultAsync();

            if (colaborador == null || caja == null)
            {
                return NotFound("Colaborador o caja no encontrada.");
            }

            if (tasa == null)
            {
                _logger.LogError("No existe tasa de cambio configurada");
                return NotFound("No existe tasa de cambio configurada.");
            }


            if (caja.IdTipoCaja == 1)
            {
                // revisar si hay desembolsos pendientes en la sucursal de esta caja
                var hayDesembolsosPendientes = await _context.Desembolso
                    .AnyAsync(d => d.FechaCreacion.Value.Date == DateTime.Now.Date &&
                                   d.EntregadoEnCaja == false &&
                                   d.IdSucursal == caja.IdSucursal);

                if (hayDesembolsosPendientes)
                {
                    TempData["Error"] = "No se puede realizar el arqueo. Existen desembolsos pendientes por entregar en caja.";
                    return RedirectToAction("Caja", new { id = IdCaja });

                }

                int cantidad = await ContarDesembolsosPendientesAsync(caja.IdSucursal);

                if (cantidad > 0)
                {
                    TempData["Error"] =
                        $"No se puede realizar el arqueo. Existen {cantidad} desembolso(s) pendientes o devueltos.";

                    return RedirectToAction("Caja", new { id = IdCaja });
                }
            }

            // Busca si ya existe un arqueo de billetaje para la caja en la fecha actual
            var arqueoDeHoy = await _context.BilletajeArqueo
                .FirstOrDefaultAsync(a => a.IdCaja == IdCaja && a.CreadoEn.Date == DateTime.Now.Date);

            if (arqueoDeHoy == null)
            {
                arqueoDeHoy = new BilletajeArqueo
                {
                    CreadoEn = DateTime.Now,
                    TasaCambio = tasa.Valor,
                    IdCaja = IdCaja,
                    TotalBalanceCordobas = caja.Balance ?? 0,
                    TotalBalanceDolares = caja.BalanceDolares ?? 0,
                    NombreCajero = $"{colaborador.Nombres} {colaborador.Apellidos}"
                };
            }

            return View(arqueoDeHoy);
        }

        [SecurityFilter("Index")]
        [HttpGet]
        public ActionResult HistorialCaja(int IdCaja)
        {
            return View(IdCaja);
        }

        public async Task<ActionResult> HistorialCierreCaja(DataTableAjaxRequest dataTableRequest, DateTime? fecInicio, DateTime? fecFinal, int IdCaja)
        {
            var dataTable = dataTableRequest.GetProcessed();
            IQueryable<HistorialCierresCaja> historialCierres = _context.HistorialCierresCaja.Where(a => a.IdCaja == IdCaja);

            if (fecInicio != null && fecFinal != null)
            {
                historialCierres = historialCierres.Where(a => a.FechaCierre.Value.Date >= fecInicio.Value.Date && a.FechaCierre.Value.Date <= fecFinal.Value.Date);
            }

            var dataTableResult = await historialCierres.GetPaginatedForDataTable(dataTable,
                   (x => x.TotalIngresos.Value.ToString().Contains(dataTable.Search)));

            await _context.DisposeAsync();
            return Json(dataTableResult);
        }

        public async Task<IActionResult> ExcelHistorialdeCierreCaja(int IdCaja, DateTime? fecInicio, DateTime? fecFinal)
        {
            using var package = new ExcelPackage();
            var query = _context.HistorialCierresCaja
                 .Where(a => a.IdCaja == IdCaja).AsQueryable();

            if (!fecInicio.HasValue)
                fecInicio = DateTime.Now;
            if (!fecFinal.HasValue)
                fecFinal = DateTime.Now;

            var data = await query
                        .Where(a => a.FechaCierre >= fecInicio.Value.Date && a.FechaCierre <= fecFinal.Value.Date)
                        .OrderBy(a => a.FechaCierre)
                        .Select(a => new
                        {
                            a.Id,
                            a.IdCaja,
                            a.FechaCierre,
                            a.TotalIngresos,
                            a.TotalEgresos,
                            a.Balance,
                            a.CreadoPorId,
                            a.CreadoEn,
                            a.MontoTotalDolares,
                            a.TotalIngresosDolares,
                            a.TotalEgresosDolares,
                            a.BalanceDolares
                        })
                        .ToListAsync();

            //Nombre de la hoja excel
            using ExcelWorksheet sheet = package.Workbook.Worksheets.Add("Transacciones entre Caja-Sucursales");

            //Columna y Fila donde se escribe el Titulo del Reporte.
            sheet.Cells["A2"].Value = $"REPORTE DE HISTORIAL DE CAJA CERRADA - GENERADO EL {DateTime.Now:dd/MM/yyyy hh:mm tt}";

            var range = sheet.Cells["A4"].LoadFromCollection(data, true, TableStyles.Light20);
            var table = sheet.Tables.FirstOrDefault();

            //Formato de columnas de tabla.
            if (table is not null)
            {
                //Columnas para sumatoria
                int[] numberColumns = new[] { 4, 5, 6, 9, 10, 11, 12 };
                int[] dateColumns = new[] { 3, 8 };
                table.ShowTotal = true;

                ExcelHelper.SetColumnsFormat(sheet, table, numberColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheet, table, dateColumns, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
            }
            //Ajustando todas las columnas.
            range.AutoFitColumns();

            await _context.DisposeAsync();
            return File(new MemoryStream(package.GetAsByteArray()), MimeType.EXCEL, $"Reporte_Historial_Caja {DateTime.Now}.xlsx");
        }

        public async Task<ActionResult> GuardarArqueo(BilletajeArqueo modelo)
        {
            try
            {
                DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                    .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

                Cajas caja = _context.Cajas.FirstOrDefault(a => a.Id == modelo.IdCaja);
                HistorialCierresCaja historial = new HistorialCierresCaja();

                if (caja == null)
                {
                    return Json(new { success = false, message = "Caja no encontrada", Id = 0 });
                }
                if (modelo.Id > 0)
                {
                    BilletajeArqueo temp = _context.BilletajeArqueo.Where(a => a.Id == modelo.Id).FirstOrDefault();
                    if (temp != null)
                    {
                        _context.BilletajeArqueo.Remove(temp);
                        await _context.SaveChangesAsync();
                    }
                }

                modelo.Id = 0;
                modelo.IdCreadoPor = this._userLoggedId;
                modelo.CreadoEn = DateTime.Now;

                await _context.BilletajeArqueo.AddAsync(modelo);
                await _context.SaveChangesAsync();

                //Cambiando el estado del arqueo a "Finalizado"
                if (modelo.IdEstado == 2)
                {
                    //cambiando el estado de caja de activa a cerrada
                    var query = "UPDATE Caja.Cajas SET IdEstado = @IdEstado WHERE Id = @IdCaja";

                    var parameters = new[]
                    {
                        new SqlParameter("@IdEstado", System.Data.SqlDbType.Int) { Value = 3 },
                        new SqlParameter("@IdCaja", System.Data.SqlDbType.Int) { Value = modelo.IdCaja }
                    };

                    var resEstado = await _context.Database.ExecuteSqlRawAsync(query, parameters);
                }

                // Agregando registro al historial de cierre de caja
                historial.IdCaja = caja.Id;
                historial.TotalIngresos = caja.TotalIngresos;
                historial.TotalEgresos = caja.TotalEgresos;
                historial.Balance = caja.Balance;
                historial.MontoTotalDolares = caja.MontoTotalDolares;
                historial.TotalIngresosDolares = caja.TotalIngresosDolares ?? 0;
                historial.TotalEgresosDolares = caja.TotalEgresosDolares ?? 0;
                historial.BalanceDolares = caja.BalanceDolares ?? 0;
                historial.FechaCierre = DateTime.Now;
                historial.CreadoPorId = usuarioLogeado.Id;
                historial.CreadoEn = DateTime.Now;
                historial.IdBilletajeArqueo = modelo.Id;
                historial.FechaApertura = caja.FechaApertura;
                historial.MontoInicialCordobas = caja.MontoInicial;
                historial.MontoInicialDolares = caja.MontoTotalDolares;


                await _context.HistorialCierresCaja.AddAsync(historial);
                await _context.SaveChangesAsync();

                await _context.DisposeAsync();
                return Json(new { success = true, message = "OK", id = modelo.Id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al crear un arqueo");
                return Json(new { success = false, message = ex.Message, Id = 0 });
            }
        }

        [HttpPost]
        public async Task<ActionResult> ComverciondeMoneda(decimal monto, int Moneda, int IdCaja, decimal tasa)
        {
            try
            {
                await _context.Procedures.SP_CrearTransaccionConversionAsync(IdCaja, monto, Moneda, this._userLoggedId, tasa);
                // Validar respuesta del procedimiento
                //if (respuesta == null)
                //{
                //    return Json(new
                //    {
                //        Success = false,
                //        Message = "No se pudo crear la transacción. Por favor, inténtelo de nuevo."
                //    });
                //}

                return Json(new
                {
                    Success = true,
                    Message = "Transacción creada exitosamente."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener los montos a arquear.");
                return Json(new { MessagePack = ex.Message });
            }

        }

        [HttpPost]
        public async Task<IActionResult> AnularTransaccion(int idTransaccion)
        {
            try
            {
                await _context.Procedures.sp_anularTransaccionAsync(idTransaccion, this._userLoggedId);
                await _context.DisposeAsync();

                return Json(new { success = true, message = "anulada correctamente" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en AnularTransaccion de caja.");
                return Json(new { MessagePack = ex.Message });
            }
        }

        public async Task<IActionResult> ResumenDeOperaciones(int idHistorialCierre)
        {
            try
            {
                var infoCajaCerrada = await _context.HistorialCierresCaja.FirstOrDefaultAsync(a => a.Id == idHistorialCierre);

                if (infoCajaCerrada == null)
                    return NotFound("Información de cierre de caja no encontrada.");

                var consolidado = await _context.Procedures.ConsolidadoCierreCaja_SPAsync(idHistorialCierre);

                var transacciones = await _context.TransaccionV
                                    .Where(a => a.IdCaja == infoCajaCerrada.IdCaja
                                                && a.FechaTransaccion >= infoCajaCerrada.FechaApertura
                                                && a.FechaTransaccion <= infoCajaCerrada.FechaCierre
                                                && a.Estado == 0)
                                    .ToListAsync();

                ViewBag.HistorialCierresCaja = infoCajaCerrada;
                ViewBag.TransaccionV = transacciones;
                ViewBag.ConsolidadoCierre = consolidado;

                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener la informacion de caja.");
                return Json(new { MessagePack = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> ConsolidadoCierreCaja(int idHistorialCierre)
        {
            var cierre = await _context.HistorialCierresCaja
                .Include(x => x.IdCajaNavigation)
                    .ThenInclude(x => x.IdSucursalNavigation)
                .FirstOrDefaultAsync(x => x.Id == idHistorialCierre);

            if (cierre == null)
                return NotFound("Información de cierre de caja no encontrada.");

            ViewBag.HistorialCierre = cierre;
            ViewBag.Consolidado = await _context.Procedures.ConsolidadoCierreCaja_SPAsync(idHistorialCierre);
            var anuladas = await _context.TransaccionesAnuladasV
                .AsNoTracking()
                .Where(x => x.IdSucursal == cierre.IdCajaNavigation.IdSucursal &&
                            x.FechaAnulacion >= cierre.FechaApertura &&
                            x.FechaAnulacion <= cierre.FechaCierre)
                .OrderBy(x => x.FechaAnulacion)
                .ToListAsync();
            ViewBag.TransaccionesAnuladas = anuladas;
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> DescargarConsolidadoCierreExcel(int idHistorialCierre)
        {
            var cierre = await _context.HistorialCierresCaja
                .Include(x => x.IdCajaNavigation)
                .FirstOrDefaultAsync(x => x.Id == idHistorialCierre);

            if (cierre == null)
                return NotFound("Información de cierre de caja no encontrada.");

            var consolidado = await _context.Procedures.ConsolidadoCierreCaja_SPAsync(idHistorialCierre);
            using var package = new ExcelPackage();
            var sheet = package.Workbook.Worksheets.Add("Consolidado cierre");

            sheet.Cells["A1"].Value = "CONSOLIDADO DE CIERRE DE CAJA";
            sheet.Cells["A2"].Value = $"Caja: #{cierre.IdCaja}";
            sheet.Cells["A3"].Value = $"Apertura: {cierre.FechaApertura:dd/MM/yyyy HH:mm}";
            sheet.Cells["A4"].Value = $"Cierre: {cierre.FechaCierre:dd/MM/yyyy HH:mm}";

            var filas = consolidado.Select(x => new
            {
                TipoTransaccion = x.TipoTransaccion ?? "",
                Movimiento = x.Movimiento ?? "",
                Moneda = x.Moneda ?? "",
                Cantidad = x.CantidadTransacciones ?? 0,
                MontoTotal = x.MontoTotal ?? 0
            }).ToList();

            var range = sheet.Cells["A6"].LoadFromCollection(filas, true, TableStyles.Medium2);
            range.AutoFitColumns();
            sheet.Cells["E7:E" + Math.Max(7, filas.Count + 6)].Style.Numberformat.Format = "#,##0.00";
            sheet.Cells["A1:E1"].Merge = true;
            sheet.Cells["A1:E1"].Style.Font.Bold = true;
            sheet.Cells["A1:E1"].Style.Font.Size = 14;

            return File(package.GetAsByteArray(), MimeType.EXCEL,
                $"Consolidado_Cierre_Caja_{idHistorialCierre}.xlsx");
        }
        public async Task<IActionResult> DescargarTransaccionesCierreExcel(int idHistorialCierre)
        {
            using var package = new ExcelPackage();

            // Obtener la información de cierre de caja
            var infoCajaCerrada = await _context.HistorialCierresCaja.FirstOrDefaultAsync(a => a.Id == idHistorialCierre);

            if (infoCajaCerrada == null)
            {
                return Json(new { success = false, message = "Información de cierre de caja no encontrada." });
            }

            // Obtener las transacciones correspondientes
            var data = await _context.TransaccionV
                            .Where(a => a.IdCaja == infoCajaCerrada.IdCaja
                                     && a.FechaTransaccion >= infoCajaCerrada.FechaApertura
                                     && a.FechaTransaccion <= infoCajaCerrada.FechaCierre
                                     && a.Estado == 0)
                            .ToListAsync();

            // Filtrar por tipo de moneda
            var transaccionesCordobas = data.Where(a => a.IdMoneda == 2).ToList();
            var transaccionesDolares = data.Where(a => a.IdMoneda == 1).ToList();

            // Crear hoja para transacciones en Córdobas
            var sheetCordobas = package.Workbook.Worksheets.Add("Transacciones Cordobas");
            sheetCordobas.Cells["A1"].Value = "Transacciones en Córdobas";
            sheetCordobas.Cells["C1"].Value = "Rango seleccionado";
            sheetCordobas.Cells["C2"].Value = $"{infoCajaCerrada.FechaApertura:dd/MM/yyyy} - {infoCajaCerrada.FechaCierre:yyyyMMddHHmmss}";
            var rangeCordobas = sheetCordobas.Cells["A4"].LoadFromCollection(transaccionesCordobas, true, TableStyles.Light20);

            // Formato de columnas para Córdobas
            var tableCordobas = sheetCordobas.Tables.FirstOrDefault();
            if (tableCordobas is not null)
            {
                tableCordobas.ShowTotal = true;

                int[] numberColumns = new[] { 10 };
                int[] dateColumns = new[] { 11, 19 };

                ExcelHelper.SetColumnsFormat(sheetCordobas, tableCordobas, numberColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheetCordobas, tableCordobas, dateColumns, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
            }
            rangeCordobas.AutoFitColumns();

            // Crear hoja para transacciones en Dólares
            var sheetDolares = package.Workbook.Worksheets.Add("Transacciones Dolares");
            sheetDolares.Cells["A1"].Value = "Transacciones en Dólares";
            sheetDolares.Cells["C1"].Value = "Rango seleccionado";
            sheetDolares.Cells["C2"].Value = $"{infoCajaCerrada.FechaApertura:yyyyMMddHHmmss} - {infoCajaCerrada.FechaCierre:dd/MM/yyyy}";
            var rangeDolares = sheetDolares.Cells["A4"].LoadFromCollection(transaccionesDolares, true, TableStyles.Light20);

            // Formato de columnas para Dólares
            var tableDolares = sheetDolares.Tables.FirstOrDefault();
            if (tableDolares is not null)
            {
                tableDolares.ShowTotal = true;

                // Formatos personalizados
                int[] numberColumns = new[] { 10 };
                int[] dateColumns = new[] { 11, 19 };

                ExcelHelper.SetColumnsFormat(sheetDolares, tableDolares, numberColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheetDolares, tableDolares, dateColumns, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
            }
            rangeDolares.AutoFitColumns();

            return File(
                new MemoryStream(package.GetAsByteArray()),
                MimeType.EXCEL,
                $"Transacciones_Caja_{infoCajaCerrada.IdCaja}_{DateTime.Now:yyyyMMddHHmmss}.xlsx"
            );
        }

        public async Task<ActionResult> ObtenerArqueoCaja(int idBilletaje)
        {
            // Buscar el arqueo de billetaje por el ID proporcionado
            BilletajeArqueo arqueo = await _context.BilletajeArqueo
                .Where(a => a.Id == idBilletaje)
                .FirstOrDefaultAsync();

            if (arqueo == null)
            {
                _logger.LogError($"No se encontró un registro de billetaje con Id {idBilletaje}");
                return NotFound($"No se encontró un registro de billetaje con Id {idBilletaje}");
            }

            return View("ArqueoCaja", arqueo);
        }

        [HttpGet]
        public async Task<IActionResult> ConsolidadoCierrePorBilletaje(int idBilletaje)
        {
            var historial = await _context.HistorialCierresCaja
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.IdBilletajeArqueo == idBilletaje);

            if (historial == null)
                return NotFound("Este arqueo todavía no tiene un historial de cierre asociado.");

            return RedirectToAction(nameof(ConsolidadoCierreCaja), new
            {
                idHistorialCierre = historial.Id
            });
        }
        public async Task<IActionResult> DescargarTransaccionesCajaExcel(int idCaja,int idTipoTransaccion)
        {
            using var package = new ExcelPackage();

            // Obtener la información de cierre de caja
            var infoCaja = await _context.Cajas.FirstOrDefaultAsync(a => a.Id == idCaja);

            if (infoCaja == null)
            {
                return Json(new { success = false, message = "Información de caja no encontrada." });
            }

            // Obtener las transacciones correspondientes
            var query =_context.TransaccionV
                            .Where(a => a.IdCaja == infoCaja.Id
                                     && a.FechaTransaccion >= infoCaja.FechaApertura
                                     && a.FechaTransaccion <= DateTime.Now
                                     && a.Estado == 0);

            if(idTipoTransaccion != 0)
            {
                query = query.Where(d => d.TipoTransaccionId == idTipoTransaccion);
            }
            // Obtener y dividir las transacciones por moneda
            var data = await query.ToListAsync();

            // Filtrar por tipo de moneda
            var transaccionesCordobas = data.Where(a => a.IdMoneda == 2).ToList();
            var transaccionesDolares = data.Where(a => a.IdMoneda == 1).ToList();

            // Crear hoja para transacciones en Córdobas
            var sheetCordobas = package.Workbook.Worksheets.Add("Transacciones Cordobas");
            sheetCordobas.Cells["A1"].Value = "Transacciones en Córdobas";
            sheetCordobas.Cells["C1"].Value = "Rango seleccionado";
            sheetCordobas.Cells["C2"].Value = $"{infoCaja.FechaApertura:yyyyMMddHHmmss} - {DateTime.Now:yyyyMMddHHmmss}";
            var rangeCordobas = sheetCordobas.Cells["A4"].LoadFromCollection(transaccionesCordobas, true, TableStyles.Light20);

            // Formato de columnas para Córdobas
            var tableCordobas = sheetCordobas.Tables.FirstOrDefault();
            if (tableCordobas is not null)
            {
                tableCordobas.ShowTotal = true;

                int[] numberColumns = new[] { 10 };
                int[] dateColumns = new[] { 11, 19 };

                ExcelHelper.SetColumnsFormat(sheetCordobas, tableCordobas, numberColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheetCordobas, tableCordobas, dateColumns, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
            }
            rangeCordobas.AutoFitColumns();

            // Crear hoja para transacciones en Dólares
            var sheetDolares = package.Workbook.Worksheets.Add("Transacciones Dolares");
            sheetDolares.Cells["A1"].Value = "Transacciones en Dólares";
            sheetDolares.Cells["C1"].Value = "Rango seleccionado";
            sheetDolares.Cells["C2"].Value = $"{infoCaja.FechaApertura:yyyyMMddHHmmss} - {DateTime.Now:yyyyMMddHHmmss}";
            var rangeDolares = sheetDolares.Cells["A4"].LoadFromCollection(transaccionesDolares, true, TableStyles.Light20);

            // Formato de columnas para Dólares
            var tableDolares = sheetDolares.Tables.FirstOrDefault();
            if (tableDolares is not null)
            {
                tableDolares.ShowTotal = true;

                // Formatos personalizados
                int[] numberColumns = new[] { 10 };
                int[] dateColumns = new[] { 11, 19 };

                ExcelHelper.SetColumnsFormat(sheetDolares, tableDolares, numberColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheetDolares, tableDolares, dateColumns, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
            }
            rangeDolares.AutoFitColumns();

            return File(
                new MemoryStream(package.GetAsByteArray()),
                MimeType.EXCEL,
                $"Transacciones_Caja_{infoCaja.Id}_{DateTime.Now:yyyyMMddHHmmss}.xlsx"
            );
        }
        [SecurityFilter("Index")]
        public async Task<IActionResult> ImprimirReciboCaja(int idTransaccion)
        {
            TransaccionV historialTransaccion = await _context.TransaccionV.Where(a => a.Id == idTransaccion).FirstOrDefaultAsync();
            await _context.DisposeAsync();
            return View(historialTransaccion);
        }
        public async Task<IActionResult> EntregarEfectivo(int IdCaja, int? idColaborador = 0)
        {
            int canDesembolso = 0;
            var objCaja = await _context.Cajas.FindAsync(IdCaja);
            if (objCaja == null) return NotFound();

            var usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .FirstOrDefaultAsync(a => a.UserId.ToLower() == _userLoggedId.ToString().ToLower());

            // Obtener los IdColaborador que tienen desembolsos pendientes hoy en esta sucursal
            var idsColaboradoresConDesembolsos = await _context.Desembolso
                .Where(d => d.FechaCreacion.Value.Date == DateTime.Now.Date &&
                            d.EntregadoEnCaja == false &&
                            d.IdSucursal == objCaja.IdSucursal)
                .Select(d => d.IdDesembolsador)
                .Distinct()
                .ToListAsync();

            // Obtener la lista de colaboradores (datos) con esos IDs
            var colaboradores = await _context.DatosGeneralesColaboradorV
                .Where(c => idsColaboradoresConDesembolsos.Contains(c.Id))
                .ToListAsync();

            List<Desembolso> desembolsos = new();
            EntregaEfectivo entregaEfectivo = new();
            List<string> codigos_creditos = new();

            // Si ya seleccionaron un colaborador, obtenemos los desembolsos y armamos el modelo
            if (idColaborador != 0 && idsColaboradoresConDesembolsos.Contains(idColaborador.Value))
            {
                desembolsos = await _context.Desembolso
                    .Where(d => d.FechaCreacion.Value.Date == DateTime.Today &&
                                d.EntregadoEnCaja == false &&
                                d.IdSucursal == objCaja.IdSucursal &&
                                d.IdDesembolsador == idColaborador)
                    .ToListAsync();

                canDesembolso = desembolsos.Count;
                codigos_creditos = desembolsos.Select(d => d.CodigoCredito).ToList();

                entregaEfectivo = new EntregaEfectivo
                {
                    IdColaborador = usuarioLogeado.Id,
                    NombreColaborador = $"{usuarioLogeado.Nombres} {usuarioLogeado.Apellidos}",
                    TotalDesembolsado = desembolsos.Sum(d => d.Capital ?? 0),
                    TotalNc = desembolsos.Sum(d => d.MontoNc ?? 0),
                    TotalArquear = (desembolsos.Sum(d => d.Capital ?? 0) - desembolsos.Sum(d => d.MontoNc ?? 0)),
                    CreadoEn = DateTime.Now,
                    IdEstado = 1,
                    IdSucursal = objCaja.IdSucursal,
                    IdDesembolsador = idColaborador,
                    NombreDesembolsador = desembolsos
                        .Select(d => $"{d.NombresDesembolsador} {d.ApellidosDesembolsador}".Trim())
                        .FirstOrDefault(x => !string.IsNullOrWhiteSpace(x)),
                    NumDesembolsos = desembolsos.Count
                };
            }

            ViewBag.codigoCreditos = codigos_creditos;
            ViewBag.canDesembolso = canDesembolso;
            ViewBag.ObtenerUsuariosResult = colaboradores;
            ViewBag.IdCaja = IdCaja;
            return View(entregaEfectivo);
        }

        [HttpPost]
        public async Task<IActionResult> GuardarEntregaEfectivo(EntregaEfectivo modelo, string codigosJson)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                if (string.IsNullOrWhiteSpace(codigosJson))
                    return BadRequest("Lista de códigos vacía o inválida.");

                var codigos = JsonSerializer.Deserialize<List<string>>(codigosJson);
                if (codigos == null || !codigos.Any())
                    return BadRequest("No se pudieron procesar los códigos.");

                var usuarioLogeado = await _context.DatosGeneralesColaboradorV
                    .FirstOrDefaultAsync(a => a.UserId.ToLower() == _userLoggedId.ToString().ToLower());

                modelo.Id = 0;
                modelo.IdCreadoPor = _userLoggedId;
                modelo.CreadoEn = DateTime.Now;
                modelo.NumDesembolsos = codigos.Count;

                await _context.EntregaEfectivo.AddAsync(modelo);
                await _context.SaveChangesAsync();

                var desembolsos = await _context.Desembolso
                    .Where(d => codigos.Contains(d.CodigoCredito) && d.EntregadoEnCaja == false)
                    .ToListAsync();

                if (desembolsos.Count != codigos.Count)
                {
                    await transaction.RollbackAsync();
                    return Json(new
                    {
                        success = false,
                        message = "Uno o más desembolsos ya fueron entregados en caja o no están disponibles.",
                        Id = 0
                    });
                }

                var detalles = desembolsos.Select(d => new EntregaEfectivoDetalle
                {
                    IdEntregaEfectivo = modelo.Id,
                    IdDesembolso = d.Id,
                    CodigoCredito = d.CodigoCredito,
                    CreadoEn = DateTime.Now
                }).ToList();

                await _context.EntregaEfectivoDetalle.AddRangeAsync(detalles);

                foreach (var d in desembolsos)
                {
                    d.EntregadoEnCaja = true;
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Json(new { success = true, message = "OK", id = modelo.Id });
            }
            catch (JsonException jex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(jex, "Error de deserialización en los códigos.");
                return Json(new { success = false, message = "Error al procesar la lista de códigos.", Id = 0 });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Error al crear el registro de entrega de efectivo");
                return Json(new { success = false, message = ex.Message, Id = 0 });
            }
        }

        [HttpPost]
        public async Task<IActionResult> EliminarEntregaEfectivo(int id)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                var entrega = await _context.EntregaEfectivo.FirstOrDefaultAsync(x => x.Id == id);
                if (entrega == null)
                    return Json(new { success = false, message = "La entrega de efectivo no fue encontrada." });

                var detalles = await _context.EntregaEfectivoDetalle
                    .Where(x => x.IdEntregaEfectivo == id)
                    .ToListAsync();

                var idsDesembolsos = detalles.Select(x => x.IdDesembolso).Distinct().ToList();

                if (idsDesembolsos.Count > 0)
                {
                    var desembolsos = await _context.Desembolso
                        .Where(d => idsDesembolsos.Contains(d.Id))
                        .ToListAsync();

                    foreach (var desembolso in desembolsos)
                    {
                        desembolso.EntregadoEnCaja = false;
                    }
                }

                if (detalles.Count > 0)
                    _context.EntregaEfectivoDetalle.RemoveRange(detalles);

                _context.EntregaEfectivo.Remove(entrega);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Json(new { success = true, message = "La entrega fue eliminada y los desembolsos quedaron disponibles nuevamente." });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Error al eliminar la entrega de efectivo {IdEntrega}", id);
                return Json(new { success = false, message = "No se pudo eliminar la entrega de efectivo." });
            }
        }

        public async Task<IActionResult> HistorialEntregaEfectivo(int idSucursal)
        {
            List<EntregaEfectivo> entregaEfectivos = _context.EntregaEfectivo.Where(x => x.CreadoEn.Date == DateTime.Now.Date && x.IdSucursal == idSucursal).OrderByDescending(a => a.CreadoEn).ThenByDescending(a => a.Id).ToList();

            ViewBag.IdSucursal = idSucursal;
            return View(entregaEfectivos);
        }
        [SecurityFilter("Index")]
        public async Task<IActionResult> HistorialEntregaFiltro(DateTime fecFinal, DateTime fecInicio, int idSucursal)
        {
            List<EntregaEfectivo> entregaEfectivos = _context.EntregaEfectivo
                .Where(x =>
                    x.CreadoEn.Date >= fecInicio.Date &&
                    x.CreadoEn.Date <= fecFinal.Date &&
                    x.IdSucursal == idSucursal)
                .OrderByDescending(a => a.CreadoEn)
                .ThenByDescending(a => a.Id)
                .ToList();
            return PartialView("PartialView/_ListaEntregaEfectivo", entregaEfectivos);
        }
        [HttpGet]
        public async Task<IActionResult> ObtenerDesembolsosDevueltos(int idCaja)
        {
            var objCaja = await _context.Cajas.FindAsync(idCaja);
            if (objCaja == null)
                return NotFound(new { estado = "Error", mensaje = "Caja no encontrada." });

            // 🔹 Traer todos los desembolsos devueltos en la fecha actual y sucursal
            var desembolsosDevueltos = from d in _context.Desembolso
                                       where d.FechaDesembolso.Value.Date == DateTime.Now.Date
                                             && d.IdEstado == 3
                                             && d.IdSucursal == objCaja.IdSucursal
                                       select d;

            // 🔹 Filtrar: solo los que no tengan un crédito activo en Cartera
            var resultado = await desembolsosDevueltos
                .Where(d => !_context.Cartera.Any(c => c.CodigoCredito == d.CodigoCredito))
                .Select(d => new
                {
                    d.Id,
                    d.CodigoCredito,
                    d.Capital,
                    d.FechaDesembolso,
                    NombreCliente = d.Nombres + " " + d.Apellidos
                })
                .ToListAsync();

            return Json(resultado);
        }

       private async Task<int> ContarDesembolsosPendientesAsync(int idSucursal)
        {
            //estado pendiente anulado
            List<int> estadosNoPermitidos = new() { 1, 3 };

            return await _context.Desembolso
                .CountAsync(d =>
                    d.IdSucursal == idSucursal &&
                    d.IdEstado.HasValue &&
                    estadosNoPermitidos.Contains(d.IdEstado.Value) && d.FechaCreacion.Value.Date == DateTime.Now.Date);
        }
    }

}
