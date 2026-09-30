using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using taurus_data.Models.Colaborador;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.WebUtilities;
using taurus_data.Interfaces;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using System.Net;
using taurus_data.Models.Database;
using DocumentFormat.OpenXml.Spreadsheet;
using taurus_cm.Utils;
using taurus_cm.Areas.Core.Controllers;
using Microsoft.EntityFrameworkCore;
using taurus_data.Constants;
using taurus_data.Models.ModelDTO;

namespace taurus_cm.Areas.Usuario.Controllers
{
    [SecurityFilter(actionName: "")]
    [Area("Usuario")]
    public class ColaboradorController : BaseController
    {
        private readonly credit_managerContext _context;
        private readonly SignInManager<IdentityUser> _signInManager;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IUserStore<IdentityUser> _userStore;
        private readonly IUserEmailStore<IdentityUser> _emailStore;
        private readonly ILogger<ColaboradorController> _logger;
        private readonly IEmailSender _emailSender;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IApplicationUser _applicationUser;

        public ColaboradorController(UserManager<IdentityUser> userManager,
            IUserStore<IdentityUser> userStore,
            SignInManager<IdentityUser> signInManager,
            ILogger<ColaboradorController> logger,
            IEmailSender emailSender,
            IUnitOfWork unitOfWork, IHttpContextAccessor accessor, IConfiguration configuration, credit_managerContext context, IApplicationUser applicationUser)
            : base(accessor, configuration)
        {
            _userManager = userManager;
            _userStore = userStore;
            _emailStore = GetEmailStore();
            _signInManager = signInManager;
            _logger = logger;
            _emailSender = emailSender;
            _unitOfWork = unitOfWork;
            _context = context;
            _applicationUser = applicationUser;
        }

        public async Task<IActionResult> Index()
        {
            var model = await _unitOfWork.DatosGeneralesColaborador.ObtenerTodos();
            return View(model.ToList());
        }

        public IActionResult Nuevo()
        {
            return View("Item", new DatosGeneralesColaboradorV());
        }

        public async Task<IActionResult> Edit(int Id)
        {
            var model = await _unitOfWork.DatosGeneralesColaborador.ObtenerDeVista(Id);
            if (model == null)
                return NotFound();

            var sucursalesAsignadas = await (from sa in _context.SucursalesAsignadasGerenteRegional
                                             join c in _context.Sucursal on sa.IdSucursal equals c.Id
                                             where sa.IdGerente == Id
                                             select new SucursalAsignadaDto
                                             {
                                                 Id = sa.Id,
                                                 IdSucursal = c.Id,
                                                 Nombre = c.Nombre,
                                                 Activo = sa.Activo
                                             }).ToListAsync();

            ViewBag.SucursalesAsignadas = sucursalesAsignadas;
            ViewBag.EsResponsableRecuperacion = await _context.DatosGeneralesColaborador
                .AsNoTracking()
                .Where(x => x.Id == Id)
                .Select(x => x.EsResponsableRecuperacion)
                .FirstOrDefaultAsync();

            return View("Item", model);
        }

        public async Task<IActionResult> CrearUsuario([FromBody] CrearColaboradorRequest entry)
        {
            try
            {
                //Si los datos no son validos.
                if (!ModelState.IsValid)
                    return Json(new { Success = false, Message = "Datos no validos.", ModelState.Values });

                //Verificando que el correo no exista.
                if (await _unitOfWork.DatosGeneralesColaborador.ExisteUsuarioPorEmail(entry.Correo))
                {
                    Response.StatusCode = (int)HttpStatusCode.BadRequest;
                    return Json(new { Success = false, Message = "El correo especificado ya existe.", Response.StatusCode });
                }

                //Creando usuario.
                var result = await _unitOfWork.DatosGeneralesColaborador.CrearColaboradorAsync(
                    new DatosGeneralesColaborador()
                    {
                        Nombres = entry.Nombres,
                        Apellidos = entry.Apellidos,
                        Cedula = entry.Cedula.ToUpper(),
                        Sucursal = entry.Sucursal,
                        Puesto = entry.Puesto,
                        Correo = entry.Correo.ToLower(),
                        IdEstado = 1,
                        AccesoDomingo = entry.AccesoDomingoSi ? true : false,
                        GestionaCreditos = entry.GestionaCreditosSi ? true : false,
                        NombreEnRecibo = entry.NombreEnRecibo,
                        Celular = entry.Celular,
                        AplicaDispensa = entry.AplicaDispensaSi ? true : false,
                        EsResponsableRecuperacion = entry.Puesto == (int)EnumPuestos.OficialDeCredito && entry.EsResponsableRecuperacion
                    },
                    entry.NuevaContraseña, _userManager, _userStore, _emailStore); ;

                //Guardando cambios.
                if (result is not null)
                {
                    await _unitOfWork.SaveChangesAsync();
                    await NotificarCorreosAdministrativosAsync(
                        "Colaborador creado",
                        $"Se creo el colaborador {result.Nombres} {result.Apellidos} ({result.Correo}).");

                    return Json(new { Success = true, result.Id });
                }
                else
                {
                    return Json(new { Success = false, Message = "Error al crear nuevo colaborador." });
                }
            }
            catch (Exception ex)
            {
                return StatusCode((int)HttpStatusCode.InternalServerError, new { Success = false, ex.Message });
            }
        }

        public async Task<IActionResult> ModificarUsuario([FromBody] ColaboradorRequest entry)
        {
            try
            {
                //Si los datos no son validos.
                if (!ModelState.IsValid)
                    return Json(new { Success = false, Message = "Datos no validos.", ModelState.Values });

                var estadoActual = await _context.DatosGeneralesColaborador
                    .AsNoTracking()
                    .Where(x => x.Id == entry.Id)
                    .Select(x => x.Estado)
                    .FirstOrDefaultAsync();
                var colaboradorSeInactivo = estadoActual != false && entry.Estado == 0;

                DatosGeneralesColaborador model = new DatosGeneralesColaborador()
                {
                    Id = entry.Id,
                    Nombres = entry.Nombres,
                    Apellidos = entry.Apellidos,
                    Cedula = entry.Cedula,
                    Puesto = entry.Puesto,
                    Sucursal = entry.Sucursal,
                    Estado = entry.Estado == 1,
                    AccesoDomingo = entry.AccesoDomingoSi ? true : false,
                    GestionaCreditos = entry.GestionaCreditosSi ? true : false,
                    NombreEnRecibo = entry.NombreEnRecibo,
                    Celular = entry.Celular,
                    AplicaDispensa = entry.AplicaDispensaSi ? true : false,
                    EsResponsableRecuperacion = entry.Puesto == (int)EnumPuestos.OficialDeCredito && entry.EsResponsableRecuperacion
                };

                bool success = await _unitOfWork.DatosGeneralesColaborador.ModificarColaboradorAsync(model);

                //Actualizando usuario.
                if (success)
                {
                    if (colaboradorSeInactivo)
                    {
                        //Cerrar la sesion del usuario que se esta inactivando.
                        var userIdentity = await _userManager.FindByNameAsync(entry.Correo);
                        if (userIdentity is not null)
                        {
                            await _userManager.UpdateSecurityStampAsync(userIdentity);
                        }

                        await NotificarCorreosAdministrativosAsync(
                            "Colaborador inactivado",
                            $"Se inactivo el colaborador {entry.Nombres} {entry.Apellidos} ({entry.Correo}).");
                    }

                    return Json(new { Success = true });
                }
                else
                {
                    _logger.LogError("Error al modificar colaborador.");
                    return NotFound();
                }
            }
            catch (Exception ex)
            {
                return StatusCode((int)HttpStatusCode.InternalServerError, new { Success = false, ex.Message });
            }
        }

        public async Task<IActionResult> CambiarContraseñaPropia([FromBody] ContraseñaColaboradorRequest entry)
        {
            /*TODO Terminar de trabajarlo, esta pendiente la gestion de los permisos para el cambio de contraseña.*/
            try
            {
                //Si los datos no son validos.
                if (!ModelState.IsValid || entry.Contraseña.Trim() == string.Empty)
                    return Json(new { Success = false, Message = "Contraseñas no validas.", ModelState.Values });

                //Cambiando contraseña.
                var user = await _userManager.GetUserAsync(User);
                if (user == null)
                    return NotFound();

                var changePasswordResult = await _userManager.ChangePasswordAsync(user, entry.Contraseña, entry.NuevaContraseña);
                if (!changePasswordResult.Succeeded)
                {
                    foreach (var error in changePasswordResult.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }
                    return Json(new { Success = false, Code = changePasswordResult.Errors.Select(x => x.Code).FirstOrDefault(), Message = changePasswordResult.Errors.Select(x => x.Description).FirstOrDefault() });
                }

                await _signInManager.RefreshSignInAsync(user);
                _logger.LogInformation("User changed their password successfully.");

                return Json(new { Success = true });
            }
            catch (Exception ex)
            {
                return StatusCode((int)HttpStatusCode.InternalServerError, new { Success = false, ex.Message });
            }
        }

        public async Task<IActionResult> CambiarContraseña([FromBody] ContraseñaColaboradorRequest request)
        {
            /*TODO Terminar de trabajarlo, esta pendiente la gestion de los permisos para el cambio de contraseña.*/
            //Si los datos no son validos.
            if (!ModelState.IsValid)
                return Json(new { Success = false, Message = "Contraseñas no validas.", ModelState.Values });

            try
            {
                var userColab = await _unitOfWork.DatosGeneralesColaborador.GetByIdAsync(request.Id);
                if (userColab is null)
                    return NotFound();

                var user = await _userManager.FindByIdAsync(userColab.UserId);

                if (user is null)
                    return NotFound();

                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                var changePasswordResult = await _userManager.ResetPasswordAsync(user, token, request.NuevaContraseña);

                if (!changePasswordResult.Succeeded)
                {
                    foreach (var error in changePasswordResult.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }
                    return Json(new { Success = false, Code = changePasswordResult.Errors.Select(x => x.Code).FirstOrDefault(), Message = changePasswordResult.Errors.Select(x => x.Description).FirstOrDefault() });
                }

                _logger.LogInformation("User changed password of another user successfully.");
                await NotificarCorreosAdministrativosAsync(
                    "Contrasena de colaborador cambiada",
                    $"Se cambio la contrasena del colaborador {userColab.Nombres} {userColab.Apellidos} ({userColab.Correo}).");

                return Json(new { Success = true });
            }
            catch (Exception ex)
            {
                return StatusCode((int)HttpStatusCode.InternalServerError, new { Success = false, ex.Message });
            }
        }

        private IUserEmailStore<IdentityUser> GetEmailStore()
        {
            if (!_userManager.SupportsUserEmail)
            {
                throw new NotSupportedException("The default UI requires a user store with email support.");
            }
            return (IUserEmailStore<IdentityUser>)_userStore;
        }

        private async Task NotificarCorreosAdministrativosAsync(string asunto, string mensaje)
        {
            try
            {
                var correos = await _context.CorreosAdministrativos
                    .Where(x => x.Estado)
                    .Select(x => x.Correo)
                    .ToListAsync();

                foreach (var correo in correos.Where(c => !string.IsNullOrWhiteSpace(c)).Distinct())
                {
                    await _emailSender.SendEmailAsync(correo, asunto, CrearCuerpoNotificacion(mensaje));
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al enviar notificacion administrativa: {Asunto}", asunto);
            }
        }

        private string CrearCuerpoNotificacion(string mensaje)
        {
            var usuario = User?.Identity?.Name ?? "Sistema";

            return $@"
                <p>{WebUtility.HtmlEncode(mensaje)}</p>
                <p><strong>Realizado por:</strong> {WebUtility.HtmlEncode(usuario)}</p>
                <p><strong>Fecha:</strong> {DateTime.Now:dd/MM/yyyy HH:mm:ss}</p>";
        }
        public async Task<IActionResult> LiberarUsuario([FromBody] ColaboradorRequest entry)
        {
            try
            {
                if (!ModelState.IsValid)
                    return Json(new { Success = false, Message = "Datos no validos.", ModelState.Values });

                if (await _unitOfWork.DatosGeneralesColaborador.LiberarUsuario(new DatosGeneralesColaborador()
                {
                    Id = entry.Id
                }))
                {
                    return Json(new { Success = true });
                }
                else
                {
                    return NotFound();
                }
            }
            catch (Exception ex)
            {
                return StatusCode((int)HttpStatusCode.InternalServerError, new { Success = false, ex.Message });
            }
        }

        public async Task<IActionResult> AccionUsuario(int idAccion, int idUsuario)
        {
            try
            {
                var sqlParameters = new[]
                {
                    new Microsoft.Data.SqlClient.SqlParameter
                    {
                        ParameterName = "IdAccion",
                        Value = idAccion,
                        SqlDbType = System.Data.SqlDbType.Int
                    },
                    new Microsoft.Data.SqlClient.SqlParameter
                    {
                        ParameterName = "IdUsuario",
                        Value = idUsuario,
                        SqlDbType = System.Data.SqlDbType.Int
                    }
                };

                var result = await _context.Database.ExecuteSqlRawAsync("EXEC Core.AccionUsuario @IdAccion, @IdUsuario", sqlParameters);
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al ejecutar la accion de usuario");
                return Json(new { success = false });
            }
        }

        [HttpPost]
        public async Task<IActionResult> EliminarArqueoDesembolsadorDia(int idUsuario)
        {
            try
            {
                var puestosPermitidos = new[]
                {
                    (int)EnumPuestos.Desembolsador,
                    (int)EnumPuestos.GerenteOperativa,
                    (int)EnumPuestos.SupervisorDeCreditos
                };

                var colaborador = await _context.DatosGeneralesColaborador
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x => x.Id == idUsuario);

                if (colaborador == null)
                {
                    return Json(new { success = false, message = "No se encontro el colaborador." });
                }

                if (!puestosPermitidos.Contains(colaborador.Puesto))
                {
                    return Json(new { success = false, message = "Este colaborador no aplica para arqueo de desembolsador." });
                }

                var fechaInicio = DateTime.Now.Date;
                var fechaFin = fechaInicio.AddDays(1);
                var arqueos = await _context.ArqueoDesembolsador
                    .Where(x => x.IdColaborador == idUsuario
                        && x.CreadoEn >= fechaInicio
                        && x.CreadoEn < fechaFin)
                    .ToListAsync();

                if (!arqueos.Any())
                {
                    return Json(new { success = false, message = "No se encontraron arqueos de desembolsador del dia actual." });
                }

                _context.ArqueoDesembolsador.RemoveRange(arqueos);
                await _context.SaveChangesAsync();

                return Json(new
                {
                    success = true,
                    message = $"Se eliminaron {arqueos.Count} arqueo(s) de desembolsador del dia actual."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al eliminar arqueo de desembolsador del dia");
                return Json(new { success = false, message = "Error al eliminar el arqueo de desembolsador." });
            }
        }

        [HttpPost]
        public async Task<IActionResult> AgregarSucursal(int userId, int IdSucursal)
        {
            try
            {
                // Verificar si ya existe una asignación activa con la misma sucursal y gerente
                var existeAsignacion = await _context.SucursalesAsignadasGerenteRegional
                    .AnyAsync(x => x.IdGerente == userId && x.IdSucursal == IdSucursal && x.Activo);

                if (existeAsignacion)
                {
                    return Json(new { success = false, message = "Esta sucursal ya está asignada a este colaborador." });
                }

                var nuevaAsignacion = new SucursalesAsignadasGerenteRegional()
                {
                    IdGerente = userId,
                    IdSucursal = IdSucursal,
                    IdCreadoPor = this._userLoggedId,
                    CreadoEn = DateTime.Now,
                    ModificadoEn = DateTime.Now,
                    IdModificadoPor = this._userLoggedId,
                    Activo = true
                };

                _context.SucursalesAsignadasGerenteRegional.Add(nuevaAsignacion);

                // Invalida cache del usuario logueado (si aplica a este contexto)
                _applicationUser.InvalidarCacheSucursales(_applicationUser.UsuarioLogeado.UserId.Value);

                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Sucursal agregada correctamente." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al guardar la sucursal");
                return Json(new { success = false, message = "Error al guardar la sucursal." });
            }
        }

        [HttpPost]
        public async Task<IActionResult> CambiarEstadoSucursal(int IdAsignacion,bool activo)
        {
            if (IdAsignacion <= 0)
                return BadRequest(new { success = false, message = "Id inválido" });

            try
            {
                var sucursalAsignada = await _context.SucursalesAsignadasGerenteRegional
                                                     .FirstOrDefaultAsync(a => a.Id == IdAsignacion);

                if (sucursalAsignada == null)
                    return NotFound(new { success = false, message = "Asignación no encontrada" });

                sucursalAsignada.Activo = activo;
                _applicationUser.InvalidarCacheSucursales(_applicationUser.UsuarioLogeado.UserId.Value);
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Se ha cambiado el estado correctamente" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al cambiar el estado de la sucursal");
                return Json(new { success = false, message = "Error interno del servidor" });
            }
        }
        [HttpPost]
        public async Task<IActionResult> EliminarSucursal(int IdAsignacion)
        {
            if (IdAsignacion <= 0)
                return BadRequest(new { success = false, message = "Id inválido" });

            try
            {
                var sucursalAsignada = await _context.SucursalesAsignadasGerenteRegional
                                                     .FirstOrDefaultAsync(a => a.Id == IdAsignacion);

                if (sucursalAsignada == null)
                    return NotFound(new { success = false, message = "Asignación no encontrada" });

                 _context.SucursalesAsignadasGerenteRegional.Remove(sucursalAsignada);
                _applicationUser.InvalidarCacheSucursales(_applicationUser.UsuarioLogeado.UserId.Value);
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Se ha cambiado el estado correctamente" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al cambiar el estado de la sucursal");
                return Json(new { success = false, message = "Error interno del servidor" });
            }
        }

    }
}
