using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Data.SqlClient;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Utils;
using taurus_data.Interfaces;
using taurus_data.Models.Credito;
using taurus_data.Models.Database;
using Microsoft.Data.SqlClient;
using taurus_data.Constants;
using taurus_data.Models.ModelDTO;

namespace taurus_cm.Areas.Credit.Controllers
{
    [SecurityFilter(actionName: "")]
    [Area("Credit")]
    public class OperacionesController : BaseController
    {
        private readonly credit_managerContext _context;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<HomeController> _logger;

        public OperacionesController(credit_managerContext context, IUnitOfWork unitOfWork, ILogger<HomeController> logger, IHttpContextAccessor accessor, IConfiguration configuration) : base(accessor, configuration)
        {
            _context = context;
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        public IActionResult Index()
        {
            return View();
        }
        [SecurityFilter("Desembolsos", "UI","Reports")]
        public async Task<IActionResult> Desembolso(int idCliente, int idSolicitud,bool? desdeTabla = false, int? idRegistro = 0)
        {
            bool esAdmin = false;
            DatosGeneralesColaborador usuarioLogeado = await _context.DatosGeneralesColaborador
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            SolicitudCreditoV credito = _context.SolicitudCreditoV.Where(a => a.IdSolicitudCredito == idSolicitud).FirstOrDefault();

            var cajaAbierta = _context.Cajas.Where(c => c.IdSucursal == credito.IdSucursal && c.IdEstado == 3 && c.IdTipoCaja == 1).FirstOrDefault();

            List<int> puestos = new List<int> { (int)EnumPuestos.Desembolsador, (int)EnumPuestos.SupervisorDeCreditos, (int)EnumPuestos.GerenteOperativa };
            List<DatosGeneralesColaborador> colaboradores = _context.DatosGeneralesColaborador
                .Where(dc => dc.Estado == true && puestos.Contains(dc.Puesto) && dc.Sucursal == credito.IdSucursal).OrderBy(c=> c.Sucursal)
                .ToList();

            var gestores_promotores = await _context.Procedures.ObtenerUsuariosAsync(this._userLoggedId);

            InformacionClienteV cliente = _context.InformacionClienteV.Where(a => a.Id == idCliente).FirstOrDefault();
            string direccionNegocio = await _context.DatosDelNegocio
                .AsNoTracking()
                .Where(a => a.IdSolicitudCredito == idSolicitud)
                .Select(a => a.DireccionNegocio)
                .FirstOrDefaultAsync();
            var datosCliente = await _context.DatosGeneralesCliente
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == idCliente);
            List<FileData> totalFileData = new();
            List<Garantias> garantias = _context.Garantias.Where(a => a.IdCredito == idSolicitud).ToList();

            totalFileData.AddRange(await _unitOfWork.FileData.RetriveMultipleFileData(credito.GuidId));
            totalFileData.AddRange(await _unitOfWork.FileData.RetriveMultipleFileData(cliente.GuidId));

            int IdDesembolsador = 0;
            int estado = 1;

            if (desdeTabla == true)
            {
                var desembolso = await _context.Desembolso
                    .Where(d => d.Id == idRegistro)
                    .Select(d => new { d.IdDesembolsador, d.IdEstado })
                    .FirstOrDefaultAsync();

                if (desembolso != null)
                {
                    IdDesembolsador = desembolso.IdDesembolsador ?? 0;
                    estado = desembolso.IdEstado ?? 1;
                }
            }

            if (usuarioLogeado.Puesto is ((int)EnumPuestos.GerenteGeneral) or ((int)EnumPuestos.SuperAdministrador))
            {
                esAdmin = true;
            }

            this.ViewBag.Files = totalFileData;
            this.ViewBag.Cliente = cliente;
            this.ViewBag.DireccionNegocio = string.IsNullOrWhiteSpace(direccionNegocio)
                ? cliente?.DireccionNegocio
                : direccionNegocio;
            this.ViewBag.UrlUbicacion = datosCliente?.UrlUbicacion;
            this.ViewBag.Garantias = garantias;
            this.ViewBag.desdeTabla = desdeTabla;
            this.ViewBag.esAdmin = esAdmin;
            this.ViewBag.Colaboradores = colaboradores;
            this.ViewBag.GestoresPromotores = gestores_promotores;
            this.ViewBag.IdDesembolsador = IdDesembolsador;
            this.ViewBag.estado = estado;
            this.ViewBag.idRegistro = idRegistro;
            this.ViewBag.cajaAbierta = cajaAbierta;

            return View(credito);
        }
        [HttpPost]
        public async Task<IActionResult> ActualizarCelularCliente(int idCliente, string celular)
        {
            try
            {
                if (idCliente <= 0)
                    return Json(new { success = false, message = "IdCliente inválido." });

                celular = (celular ?? string.Empty).Trim();

                if (string.IsNullOrWhiteSpace(celular))
                    return Json(new { success = false, message = "Debe indicar un número de celular." });

                // Opcional: normalizar a solo dígitos (igual que en MobilController)
                string celularNormalizado = new string(celular.Where(char.IsDigit).ToArray());
                if (string.IsNullOrWhiteSpace(celularNormalizado))
                    return Json(new { success = false, message = "Número de celular inválido." });

                var cliente = await _context.DatosGeneralesCliente
                    .FirstOrDefaultAsync(c => c.Id == idCliente);

                if (cliente == null)
                    return Json(new { success = false, message = "Cliente no encontrado." });

                cliente.Celular = celularNormalizado;
                cliente.ModificadoEn = DateTime.Now;
                cliente.IdModificadoPor = _userLoggedId;

                await _context.SaveChangesAsync();

                // Sincronizar desembolsos del día (SP)
                await _context.Procedures.SincronizarDesembolsosDelDiaAsync();

                return Json(new { success = true, message = "Número actualizado y desembolsos sincronizados." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error actualizando celular. IdCliente={IdCliente}", idCliente);
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> ActualizarUrlUbicacion(int idCliente, string urlUbicacion)
        {
            try
            {
                if (idCliente <= 0)
                    return Json(new { success = false, message = "IdCliente inválido." });

                urlUbicacion = (urlUbicacion ?? string.Empty).Trim();
                if (!string.IsNullOrWhiteSpace(urlUbicacion)
                    && (!Uri.TryCreate(urlUbicacion, UriKind.Absolute, out var uri)
                        || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
                        || string.IsNullOrWhiteSpace(uri.Host)))
                {
                    return Json(new { success = false, message = "La URL no es válida. Use una dirección que inicie con http:// o https://." });
                }

                var cliente = await _context.DatosGeneralesCliente
                    .FirstOrDefaultAsync(c => c.Id == idCliente);
                if (cliente == null)
                    return Json(new { success = false, message = "Cliente no encontrado." });

                var anterior = (cliente.UrlUbicacion ?? string.Empty).Trim();
                if (string.Equals(anterior, urlUbicacion, StringComparison.OrdinalIgnoreCase))
                    return Json(new { success = true, message = "La ubicación no tuvo cambios." });

                _context.BitacoraActualizacionUbicacion.Add(new BitacoraActualizacionUbicacion
                {
                    ClienteId = idCliente,
                    UrlAnterior = string.IsNullOrWhiteSpace(anterior) ? null : anterior,
                    UrlNueva = string.IsNullOrWhiteSpace(urlUbicacion) ? null : urlUbicacion,
                    ModificadoPor = _userLoggedId,
                    ModificadoEn = DateTime.Now
                });

                cliente.UrlUbicacion = string.IsNullOrWhiteSpace(urlUbicacion) ? null : urlUbicacion;
                cliente.ModificadoEn = DateTime.Now;
                cliente.IdModificadoPor = _userLoggedId;
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "URL de ubicación actualizada correctamente." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error actualizando URL de ubicación. IdCliente={IdCliente}", idCliente);
                return Json(new { success = false, message = "No se pudo actualizar la URL de ubicación." });
            }
        }
        [HttpGet]
        public async Task<IActionResult> DesembolsoArchivos(Guid guid)
        {
            var files = await _unitOfWork.FileData.RetriveMultipleFileData(guid);
            return Json(files);
        }

        [HttpPost]
        public async Task<IActionResult> CambiarEstadoDesembolso([FromBody] CambiarEstadoDTO data)
        {
            int idSolicitud = data.idSolicitud;
            int idColaborador = data.idColaborador;
            try
            {
                //Este es el credito nuevo que se esta intentando desembolsar.
                SolicitudCredito credito = _context.SolicitudCredito.Where(a => a.Id == idSolicitud).FirstOrDefault();

                if (credito == null)
                {
                    _logger.LogError("No se encontro la solicitud de credito #{idCredito}", idSolicitud);
                    return BadRequest();
                }
                if (credito.IdEstado != (int)EstadoCredito.Aprobado)
                {
                    return Json(new { Success = false, Message = "El crédito debe estar en estado Aprobado" });
                }

                //Generar nota de credito. Aplica cuando el cliente tiene unicamente un unico credito activo.
                if ((credito.TipoCredito + "").Equals("REPRESTAMO") || (credito.TipoCredito + "").Equals("REESTRUCTURACION"))
                {
                    List<Cartera> creditosActuales = await _context.Cartera
                        .Where(a => a.IdCliente == credito.IdCliente && a.Saldo > 0).OrderBy(a => a.Id).ToListAsync();

                    //Generar nota de credito para cancelar el credito activo actual.
                    if (creditosActuales != null && creditosActuales.Count == 1)
                    {
                        await this.CrearNotaDeCredito(creditosActuales.First(), (credito.TipoCredito + ""));
                        credito.IdAnterior = creditosActuales.First().IdCredito;
                    }
                }

                //Cambiando estado del credito a activo.
                credito.IdEstado = (int)EstadoCredito.Activo;
                credito.ModificadoEn = DateTime.Now;
                credito.IdModificadoPor = _userLoggedId;

                //Generando plan de pago y trasladandolo a cartera activa.
                await _context.Procedures.GenerarPlanDePagoAsync(idSolicitud, _userLoggedId);
                await _context.Procedures.SincronizarDesembolsosDelDiaAsync();
                await _context.SaveChangesAsync();

                //obteniendo credito activo
                Cartera objcredito = _context.Cartera.FirstOrDefault(c => c.IdCredito == idSolicitud);
                //colocando desembolsador al credito recien desembolsado
                Desembolso objDesembolso = _context.Desembolso
                                            .Where(c => c.CodigoCredito == objcredito.CodigoCredito)
                                            .OrderByDescending(c => c.FechaDesembolso)
                                            .FirstOrDefault();
                objDesembolso.IdDesembolsador = idColaborador;

                await _context.SaveChangesAsync();
                await _context.DisposeAsync();

                return Json(new { Success = true, Message = "OK" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al intentar desembolsar el credito {idSolicitud}", idSolicitud);
                return Json(new { Success = false, ex.Message });
            }
        }

        public record RetornarEstadoPendienteRequest(int IdSolicitud, string Comentario);

        [HttpPost]

        public async Task<IActionResult> RetornarEstadoPendiente([FromBody] RetornarEstadoPendienteRequest request)
        {
            try
            {
                SolicitudCredito credito = await _context.SolicitudCredito.SingleOrDefaultAsync(a => a.Id == request.IdSolicitud);

                if (credito == null)
                {
                    _logger.LogError("No se encontro la solicitud de credito #{idCredito}", request.IdSolicitud);
                    return BadRequest();
                }

                if (credito.IdEstado != (int)EstadoCredito.Aprobado)
                {
                    return Json(new { Success = false, Message = "El crédito debe estar en estado Aprobado" });
                }

                credito.IdEstado = (int)EstadoCredito.Pendiente;
                credito.ComentarioAprobador = "Retorno de desembolsador: " + request.Comentario;
                credito.ModificadoEn = DateTime.Now;
                credito.IdModificadoPor = _userLoggedId;

                await _context.SaveChangesAsync();

                return Json(new { Success = true, Message = "OK" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al intentar retornar el credito {idSolicitud} a estado pendiente", request.IdSolicitud);
                return Json(new { Success = false, ex.Message });
            }
        }

        public IActionResult CambioCartera()
        {
            List<DatosGeneralesColaboradorV> colaboradores = _context
                .DatosGeneralesColaboradorV
                .Where(a => a.Puesto == 1)
                .OrderBy(a => a.Nombres)
                .ToList();
            return View(colaboradores);
        }

        public IActionResult CerrarDia()
        {
            int contadorGestiones = _context.Cobros.Where(a => a.FechaDeCobro.Date == DateTime.Now.Date).Count();

            return View(contadorGestiones);
        }

        public async Task<IActionResult> ConfirmarCierre(DateTime fechaCierre)
        {
            try
            {
                var sqlParameters = new[]
                {
                    new Microsoft.Data.SqlClient.SqlParameter
                    {
                        ParameterName = "FechaCierre",
                        Value = fechaCierre,
                        SqlDbType = System.Data.SqlDbType.Date
                    }
                };

                _context.Database.SetCommandTimeout(60 * 4);
                var result = await _context.Database.ExecuteSqlRawAsync("EXEC [BG].[CierreCarteraDiario] @FechaCierre", sqlParameters);

                return Json(new { success = true, message = "OK" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al cerrar la cartera");
                return Json(new { success = false, message = ex.Message });
            }
        }

        public async Task<IActionResult> ConfirmarGestiones(DateTime fechaGestiones)
        {
            try
            {
                var sqlParameters = new[]
                {
                    new Microsoft.Data.SqlClient.SqlParameter
                    {
                        ParameterName = "FechaCobro",
                        Value = fechaGestiones,
                        SqlDbType = System.Data.SqlDbType.Date
                    }
                };

                var result = await _context.Database.ExecuteSqlRawAsync("EXEC [BG].[CrearGestionesDiarias] @FechaCobro", sqlParameters);
                return Json(new { success = true, message = "OK" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al cerrar la cartera");
                return Json(new { success = false, message = ex.Message });
            }
        }

        public async Task<IActionResult> CrearCambioCartera(int idViejoPromotor, int idNuevoPromotor)
        {
            try
            {
                var sqlParameters = new[]
                {
                    new Microsoft.Data.SqlClient.SqlParameter
                    {
                        ParameterName = "ViejoPromotor",
                        Value = idViejoPromotor,
                        SqlDbType = System.Data.SqlDbType.Int
                    },
                    new Microsoft.Data.SqlClient.SqlParameter
                    {
                        ParameterName = "NuevoPromotor",
                        Value = idNuevoPromotor,
                        SqlDbType = System.Data.SqlDbType.Decimal
                    }
                };

                var result = await _context.Database.ExecuteSqlRawAsync("EXEC Credito.CambioCartera @ViejoPromotor, @NuevoPromotor", sqlParameters);
                return Json(new { success = true, message = "OK" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al cambiar de cartera");
                return Json(new { success = false, message = ex.Message });
            }
        }


        public async Task<IActionResult> DevolverDesembolso(int idCredito)
        {
            try
            {
                var sqlParameters = new[]
                {
                    new Microsoft.Data.SqlClient.SqlParameter
                    {
                        ParameterName = "IdCredito",
                        Value = idCredito,
                        SqlDbType = System.Data.SqlDbType.Int
                    },
                    new Microsoft.Data.SqlClient.SqlParameter
                    {
                        ParameterName = "UserId",
                        Value = _userLoggedId,
                        SqlDbType = System.Data.SqlDbType.UniqueIdentifier,
                    }
                };

                var result = await _context.Database.ExecuteSqlRawAsync("EXEC Credito.RetornarDesembolso @IdCredito,@UserId", sqlParameters);
                return Json(new { success = true, message = "OK" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al revolver el desembolso");
                return Json(new { success = false, message = ex.Message });
            }
        }

        private async Task<bool> CrearNotaDeCredito(Cartera cartera, string tipoCredito)
        {
            bool success = false;

            try
            {
                NotaCredito notaCredito = new NotaCredito()
                {
                    Concepto = this.ConceptoNotaCredito(tipoCredito),
                    TipoNota = tipoCredito,
                    CreadoEn = DateTime.Now,
                    Fecha = DateTime.Now,
                    IdCreadoPor = this._userLoggedId,
                    IdReferencia = cartera.IdCredito,
                    MontoTotal = cartera.Saldo,
                    ReferenciaNombre = cartera.Nombres + " " + cartera.Apellidos,
                    IdEstado = 1
                };

                _context.NotaCredito.Add(notaCredito);
                await _context.SaveChangesAsync();
                success = true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al crear la nota de credito");
                throw;
            }

            return success;
        }

        private string ConceptoNotaCredito(string tipoNota)
        {
            string concepto = string.Empty;

            switch (tipoNota)
            {
                case "REPRESTAMO":
                    concepto = "Cancelación de Saldo de Crédito por Represtamo";
                    break;
                case "REESTRUCTURACION":
                    concepto = "Cancelación de Saldo de Crédito por Reestructuración";
                    break;
                case "DISPENSA":
                    concepto = "Cancelación de Saldo de Crédito por dispensa de intereses";
                    break;
                case "OTROS":
                    concepto = "Cancelación de Saldo de Crédito - Otros";
                    break;
                default:
                    concepto = "N/A";
                    break;
            }

            return concepto;
        }
        public IActionResult SaneamientoCredito()
        {

            return View();
        }
        public IActionResult SanearCredito(string idCredito)
        {
            bool success = false;
            try
            {
                var credito = _context.Cartera
                              .Where(c => c.CodigoCredito == idCredito)
                              .Select(c => c.IdCredito)
                              .FirstOrDefault();
                if (credito != null)
                {
                    _context.Database.ExecuteSqlRaw("EXEC Credito.SanearCredito @IdCredito", new Microsoft.Data.SqlClient.SqlParameter("@IdCredito", credito));
                    success = true;
                }
            }
            catch (Exception)
            {
                return StatusCode(500);
            }
            return Json(new { success = success });
        }
    }
}
