using DocumentFormat.OpenXml.Spreadsheet;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Data.SqlClient;
using System.Security.Claims;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Helpers;
using taurus_cm.Utils;
using taurus_data.Constants;
using taurus_data.Interfaces;
using taurus_data.Models.Database;

namespace taurus_cm.Areas.Arqueo.Controllers
{
    [SecurityFilter]
    [Area("Arqueo")]
    public class HomeController : BaseController
    {
        private readonly ILogger<HomeController> _logger;
        private readonly credit_managerContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IHttpContextAccessor _accessor;
        private readonly IApplicationUser _applicationUser;

        public HomeController(credit_managerContext context, UserManager<IdentityUser> userManager, ILogger<HomeController> logger,
            IHttpContextAccessor accessor, IConfiguration configuration, IApplicationUser applicationUser)
            : base(accessor, configuration)
        {
            _logger = logger;
            _context = context;
            _userManager = userManager;
            _accessor = accessor;
            _applicationUser = applicationUser;
        }

        public async Task<IActionResult> Index()
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
               .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            IQueryable<InfoArqueosPromotorV> query = _context.InfoArqueosPromotorV.OrderBy(a => a.Nombres);

            IQueryable<InfoArqueoDesembolsadorV> info = _context.InfoArqueoDesembolsadorV.OrderBy(a => a.NombreColaborador);

            query = RestriccionesHelper.AplicarRestricciones(
                query,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.Idsucursal == usuarioLogeado.Sucursal),
               data => data.Where(a => idsSucursales.Contains(a.Idsucursal)),
               data => data.Where(a => a.Id == usuarioLogeado.Id));

            info = RestriccionesHelper.AplicarRestricciones(
               info,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal),
               data => data.Where(a => idsSucursales.Contains(a.IdSucursal)),
               data => data.Where(a => a.Id == usuarioLogeado.Id));

            List<InfoArqueosPromotorV> colaboradores = await query.ToListAsync();
            List<InfoArqueoDesembolsadorV> result = await info.ToListAsync();

            ViewBag.InfoArqueoDesembolsadorV = result;

            return View(colaboradores);
        }

        public async Task<IActionResult> Test() {
            return View();
        }
        public async Task<IActionResult> Historico()
        {
            DateTime fecha_actual = DateTime.Now.Date.AddDays(-1);
            List<ArqueosV> arqueos = _context.ArqueosV.Where(x => x.CreadoEn.Date >= fecha_actual.Date).OrderByDescending(a => a.CreadoEn).ThenByDescending(a => a.Id).ToList();

            List<ArqueoDesembolsadorV> arqDesembolsador = _context.ArqueoDesembolsadorV.Where(d => d.CreadoEn.Date == fecha_actual.Date).OrderByDescending(a => a.CreadoEn).ThenByDescending(a => a.Id).ToList();

            List<ObtenerUsuariosResult> promotores = await _context.Procedures.ObtenerUsuariosAsync(this._userLoggedId);

            var sucursales = await _context.Sucursal.ToListAsync();

            ViewBag.Sucursal = sucursales;
            this.ViewBag.Promotores = promotores;
            ViewBag.ArqueoDesembolsadorV = arqDesembolsador;
            return View(arqueos);
        }

        public async Task<IActionResult> ObtenerDatosArqueo(int userId)
        {
            try
            {
                //Obtener el total de pagos recibidos en el dia.
                decimal pagosDelDia = await _context.PagosV
                    .Where(a => a.IdPromotor == userId && a.CreadoEn.Date == DateTime.Now.Date && !a.NotaCredito)
                    .SumAsync(x => x.MontoRecibido);

                return Json(new
                {
                    PagosRecibidos = pagosDelDia
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener los montos a arquear.");
                return Problem();
            }
        }

        public async Task<ActionResult> ArqueoPromotor(int userId, decimal totalArquear)
        {
            DatosGeneralesColaborador colaborador = _context.DatosGeneralesColaborador.Where(a => a.Id == userId).FirstOrDefault();
            TasaDeCambio tasa = _context.TasaDeCambio.OrderByDescending(a => a.Id).FirstOrDefault();
            Arqueos arqueoDeHoy = _context.Arqueos.Where(a => a.IdPromotor == userId && a.CreadoEn.Date == DateTime.Now.Date).FirstOrDefault();
            
            if (colaborador == null)
            {
                _logger.LogError("El colaborar a arquear no fue encontrado");
                return NotFound();
            }

            if (tasa == null)
            {
                _logger.LogError("No existe tasa de cambio configurada");
                return NotFound();
            }

            //Sumar todos los pagos realizados por el usuario al que se esta arqueando.
            totalArquear = await _context
                .PagosV
                .Where(a => a.IdCreadoPor == new Guid(colaborador.UserId) && a.FechaDePago == DateTime.Now.Date && a.MontoRecibido > 0)
                .SumAsync(a => a.MontoRecibido);


            if (arqueoDeHoy == null)
            {
                //var userLoged = _accessor.HttpContext?.User;

                //if (!colaborador.Correo.Equals(userLoged.Identity.Name)) {
                //    //Cerrar la sesion en todos los dispositivos para el usuario al que se le hara el arqueo.
                //    var userIdentity = await _userManager.FindByNameAsync(colaborador.Correo);
                //    await _userManager.UpdateSecurityStampAsync(userIdentity);
                //    await _context.Database.ExecuteSqlRawAsync($"UPDATE Colaborador.DatosGeneralesColaborador SET Idestado = 2 WHERE Id = {userId}");
                //}
                
                arqueoDeHoy = new Arqueos
                {
                    CreadoEn = DateTime.Now,
                    TotalAbonos = totalArquear,
                    TasaCambio = tasa.Valor,
                    IdPromotor = userId,
                    NombrePromotor = $"{colaborador.Nombres} {colaborador.Apellidos}"
                };
            }

            await _context.DisposeAsync();
            return View(arqueoDeHoy);
        }

        public async Task<ActionResult> ArqueoDesembolsador(int userId,int sucursal)
        {
            DatosGeneralesColaborador colaborador = _context.DatosGeneralesColaborador.Where(a => a.Id == userId).FirstOrDefault();
            
            ArqueoDesembolsador arqueoDeHoy = _context.ArqueoDesembolsador.Where(a => a.IdColaborador == userId && a.CreadoEn.Date == DateTime.Now.Date).FirstOrDefault();

            var desembolsosPendientes = await ObtenerDesembolsosPendientesArqueoDesembolsador(userId, sucursal);
            if (desembolsosPendientes.Any())
            {
                TempData["ArqueoDesembolsadorError"] = CrearMensajeDesembolsosPendientes(desembolsosPendientes);
                return RedirectToAction(nameof(Index));
            }

            var desembolsos = await _context.Desembolso.ToListAsync();

            var TotalDesembolsos = desembolsos.Count(d => d.FechaCreacion.Value.Date == DateTime.Now.Date && d.IdDesembolsador == userId);
            //obtener el numero de desembolsos devueltos
            var  DesemDevueltos = desembolsos.Count(d => d.FechaCreacion.Value.Date == DateTime.Now.Date && d.IdEstado == 3 && d.IdDesembolsador == userId);

            desembolsos = desembolsos.Where(d => d.FechaCreacion.Value.Date == DateTime.Today &&
                            d.IdEstado == 3 &&
                            d.IdSucursal == sucursal && 
                            d.IdDesembolsador == userId).ToList();

            if (arqueoDeHoy == null)
            {

                var totalDesembolsado = desembolsos.Sum(d => d.Capital ?? 0);
                var totalNC = desembolsos.Sum(d => d.MontoNc ?? 0);

                arqueoDeHoy = new ArqueoDesembolsador
                {
                    CreadoEn = DateTime.Now,
                    TotalEntregar = totalDesembolsado - totalNC,
                    IdColaborador = userId,
                    NombreColaborador = $"{colaborador.Nombres} {colaborador.Apellidos}",
                    TotalDesembolso = TotalDesembolsos,
                    TotalDevoluciones = DesemDevueltos
                };
            }

            await _context.DisposeAsync();
            return View(arqueoDeHoy);
        }
        public ActionResult VerArqueo(int id)
        {
            Arqueos arqueo = _context.Arqueos.Where(a => a.Id == id).FirstOrDefault();
            ViewBag.UltimoArqueo = DateTime.MinValue;
            return View("ArqueoPromotor", arqueo);
        }

        public ActionResult VerArqueoDesembolsador(int id)
        {
            ArqueoDesembolsador arqueo = _context.ArqueoDesembolsador.Where(a => a.Id == id).FirstOrDefault();

            return View("ArqueoDesembolsador", arqueo);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="id">Id del arqueo</param>
        /// <returns></returns>
        public ActionResult ImpresionArqueo(int id)
        {
            ArqueosV arqueo = _context.ArqueosV.Where(a => a.Id == id).FirstOrDefault();
            return View(arqueo);
        }

        public async Task<ActionResult> GuardarArqueo(Arqueos modelo)
        {
            try
            {
                DatosGeneralesColaborador colaborador = _context.DatosGeneralesColaborador.Where(a => a.Id == modelo.IdPromotor).FirstOrDefault();
                if (modelo.Id > 0)
                {
                    Arqueos temp = _context.Arqueos.Where(a => a.Id == modelo.Id).FirstOrDefault();
                    if (temp != null)
                    {
                        _context.Arqueos.Remove(temp);
                        await _context.SaveChangesAsync();
                    }
                }

                modelo.Id = 0;
                modelo.IdCreadoPor = this._userLoggedId;
                modelo.CreadoEn = DateTime.Now;

                await _context.Arqueos.AddAsync(modelo);
                await _context.SaveChangesAsync();

                //Cambiando el estado del arqueo a "Finalizado"
                if (modelo.IdEstado == 2)
                {
                    var userLoged = _accessor.HttpContext?.User;

                    if (!colaborador.Correo.Equals(userLoged.Identity.Name))
                    {
                        //Cerrar la sesion en todos los dispositivos para el usuario al que se le hara el arqueo.
                        var userIdentity = await _userManager.FindByNameAsync(colaborador.Correo);
                        await _userManager.UpdateSecurityStampAsync(userIdentity);
                        await _context.Database.ExecuteSqlRawAsync($"UPDATE Colaborador.DatosGeneralesColaborador SET Idestado = 2 WHERE Id = {modelo.IdPromotor}");
                    }
                    //Insertar los pagos cero para el promotor arqueado.
                    //var result = await _context.Database.ExecuteSqlRawAsync($"EXEC Credito.PagoCeroPorPromotor @IdPromotor = {modelo.IdPromotor}");
                    var resEstado = await _context.Database.ExecuteSqlRawAsync($"UPDATE Colaborador.DatosGeneralesColaborador " +
                        $"SET Idestado = 1 WHERE Id = {modelo.IdPromotor} AND AccesoDomingo = 0");
                }
                else
                {
                    await _context.Procedures.ComiteMoraAsync(modelo.IdPromotor);
                }

                await _context.DisposeAsync();
                return Json(new { success = true, message = "OK", id = modelo.Id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al crear un arqueo");
                return Json(new { success = false, message = ex.Message, Id = 0 });
            }
        }
        public async Task<ActionResult> GuardarArqueoDesembolsador(ArqueoDesembolsador modelo)
        {
            try
            {
                DatosGeneralesColaborador colaborador = _context.DatosGeneralesColaborador.Where(a => a.Id == modelo.IdColaborador).FirstOrDefault();
                if (colaborador == null)
                    return Json(new { success = false, message = "No se encontro el desembolsador a arquear.", Id = 0 });

                var desembolsosPendientes = await ObtenerDesembolsosPendientesArqueoDesembolsador(modelo.IdColaborador, colaborador.Sucursal);
                if (desembolsosPendientes.Any())
                {
                    return Json(new
                    {
                        success = false,
                        message = CrearMensajeDesembolsosPendientes(desembolsosPendientes),
                        Id = 0
                    });
                }

                if (modelo.Id > 0)
                {
                    ArqueoDesembolsador temp = _context.ArqueoDesembolsador.Where(a => a.Id == modelo.Id).FirstOrDefault();
                    if (temp != null)
                    {
                        _context.ArqueoDesembolsador.Remove(temp);
                        await _context.SaveChangesAsync();
                    }
                }

                modelo.Id = 0;
                modelo.IdCreadoPor = this._userLoggedId;
                modelo.CreadoEn = DateTime.Now;
                modelo.IdSucursal = colaborador.Sucursal;

                await _context.ArqueoDesembolsador.AddAsync(modelo);
                await _context.SaveChangesAsync();

                //Cambiando el estado del arqueo a "Finalizado"
                if (modelo.IdEstado == 2)
                {
                    var userLoged = _accessor.HttpContext?.User;

                    if (!colaborador.Correo.Equals(userLoged.Identity.Name))
                    {
                        //Cerrar la sesion en todos los dispositivos para el usuario al que se le hara el arqueo.
                        var userIdentity = await _userManager.FindByNameAsync(colaborador.Correo);
                        await _userManager.UpdateSecurityStampAsync(userIdentity);
                        await _context.Database.ExecuteSqlRawAsync($"UPDATE Colaborador.DatosGeneralesColaborador SET Idestado = 2 WHERE Id = {modelo.IdColaborador}");
                    }
                    //Insertar los pagos cero para el promotor arqueado.
                    //var result = await _context.Database.ExecuteSqlRawAsync($"EXEC Credito.PagoCeroPorPromotor @IdPromotor = {modelo.IdPromotor}");
                    var resEstado = await _context.Database.ExecuteSqlRawAsync($"UPDATE Colaborador.DatosGeneralesColaborador " +
                        $"SET Idestado = 1 WHERE Id = {modelo.IdColaborador} AND AccesoDomingo = 0");
                }

                await _context.DisposeAsync();
                return Json(new { success = true, message = "OK", id = modelo.Id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al crear un arqueo de desembolsador");
                return Json(new { success = false, message = ex.Message, Id = 0 });
            }
        }

        private async Task<List<Desembolso>> ObtenerDesembolsosPendientesArqueoDesembolsador(int userId, int sucursal)
        {
            DateTime hoy = DateTime.Now.Date;

            return await _context.Desembolso
                .Where(d => d.FechaCreacion.HasValue
                    && d.FechaCreacion.Value.Date == hoy
                    && d.IdDesembolsador == userId
                    && d.IdSucursal == sucursal
                    && d.IdEstado != 2
                    && d.IdEstado != 3)
                .OrderBy(d => d.CodigoCredito)
                .ToListAsync();
        }

        private static string CrearMensajeDesembolsosPendientes(List<Desembolso> desembolsosPendientes)
        {
            string codigos = string.Join(", ", desembolsosPendientes
                .Take(8)
                .Select(d => string.IsNullOrWhiteSpace(d.CodigoCredito) ? $"Registro #{d.Id}" : d.CodigoCredito));

            if (desembolsosPendientes.Count > 8)
                codigos += $" y {desembolsosPendientes.Count - 8} mas";

            return $"No se puede arquear al desembolsador. Tiene {desembolsosPendientes.Count} desembolso(s) pendiente(s) del dia. Todos deben estar completados/aprobados o devueltos. Pendientes: {codigos}.";
        }
        public async Task<ActionResult> DevolverArqueoGestor(int idArqueo)
        {
            try
            {

                Arqueos temp = _context.Arqueos.Where(a => a.Id == idArqueo).FirstOrDefault();
                if (temp != null)
                {
                    temp.IdEstado = 0;
                    await _context.SaveChangesAsync();
                }
                else
                {
                    return Json(new { success = false, message = "Ocurrio un error al devolver el arqueo" });
                }
              
                await _context.DisposeAsync();
                return Json(new { success = true, message = "Devuelto correctamente" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al devolver el arqueo");
                return Json(new { success = false, message = ex.Message, Id = 0 });
            }
        }

        public async Task<ActionResult> LiberarUsuario(int idUsuario)
        {
            try
            {
                await _context.Database.ExecuteSqlRawAsync($"UPDATE Colaborador.DatosGeneralesColaborador SET Idestado = 1 WHERE Id = {idUsuario}");
                await _context.DisposeAsync();

                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al liberar al usuario");
                return Json(new { success = false });
            }
        }


        #region Filtro
        [SecurityFilter("Historico")]
        public async Task<IActionResult> ArqueoFiltro(DateTime fecInicio, DateTime fecFinal, int idOficialCredito,int sucursal)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            IQueryable<ArqueosV> arqueosQuery = _context.ArqueosV;

            arqueosQuery = arqueosQuery.Where(x => x.CreadoEn.Date >= fecInicio.Date && x.CreadoEn.Date <= fecFinal.Date);

            arqueosQuery = RestriccionesHelper.AplicarRestricciones(
              arqueosQuery,
              _applicationUser.UsuarioLogeado,
              data => data.Where(a => a.Idsucursal == usuarioLogeado.Sucursal),
              data => data.Where(a => idsSucursales.Contains(a.Idsucursal)),
              data => data.Where(a => a.IdPromotor == usuarioLogeado.Id));

            if (sucursal != 0)
            {
                arqueosQuery = arqueosQuery.Where(a => a.Idsucursal == sucursal);
            }
            if (idOficialCredito > 0)
            {
                arqueosQuery = arqueosQuery.Where(a => a.IdPromotor == idOficialCredito);
            }

            arqueosQuery = arqueosQuery.OrderByDescending(a => a.CreadoEn).ThenByDescending(a => a.Id);

            List<ArqueosV> arqueos = await arqueosQuery.ToListAsync();

            return PartialView("_ListadoArqueo", arqueos);
        }

        [SecurityFilter("Historico")]
        public async Task<IActionResult> ArqueoFiltroDesembolsador(DateTime fecInicio, DateTime fecFinal, int sucursal)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            IQueryable<ArqueoDesembolsadorV> arqueosQuery = _context.ArqueoDesembolsadorV;

            arqueosQuery = arqueosQuery.Where(x => x.CreadoEn.Date >= fecInicio.Date && x.CreadoEn.Date <= fecFinal.Date);

            arqueosQuery = RestriccionesHelper.AplicarRestricciones(
               arqueosQuery,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal),
               data => data.Where(a => idsSucursales.Contains(a.IdSucursal)),
               data => data.Where(a => a.Id == usuarioLogeado.Id));

            if (sucursal != 0)
            {
                arqueosQuery = arqueosQuery.Where(a => a.IdSucursal == sucursal);
            }
            
            arqueosQuery = arqueosQuery.OrderByDescending(a => a.CreadoEn).ThenByDescending(a => a.Id);

            List<ArqueoDesembolsadorV> arqueos = await arqueosQuery.ToListAsync();

            return PartialView("_ListaArqueoDesembolso", arqueos);
        }

        #endregion
    }
}
