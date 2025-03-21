using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Data.SqlClient;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Utils;
using taurus_data.Constants;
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

        public HomeController(credit_managerContext context, UserManager<IdentityUser> userManager, ILogger<HomeController> logger,
            IHttpContextAccessor accessor, IConfiguration configuration)
            : base(accessor, configuration)
        {
            _logger = logger;
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
               .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            IQueryable<InfoArqueosPromotorV> query = _context.InfoArqueosPromotorV.OrderBy(a => a.Nombres);

            if (!(usuarioLogeado.Puesto == (int)EnumPuestos.GerenteGeneral || usuarioLogeado.Puesto == (int)EnumPuestos.SuperAdministrador))
            {
                if (usuarioLogeado.Puesto == (int)EnumPuestos.SupervisorDeCreditos)
                {
                    //Aplicar restriccion por sucursal.
                    query = query.Where(a => a.Idsucursal == usuarioLogeado.Sucursal);
                }
                else
                {
                    query = query.Where(a => a.Id == usuarioLogeado.Id);
                }
            }
            List<InfoArqueosPromotorV> colaboradores = await query.ToListAsync();
            return View(colaboradores);
        }

        public async Task<IActionResult> Test() {
            return View();
        }
        public async Task<IActionResult> Historico()
        {
            DateTime fecha_actual = DateTime.Now.Date.AddDays(-30);
            List<ArqueosV> arqueos = _context.ArqueosV.Where(x => x.CreadoEn.Date >= fecha_actual.Date).OrderByDescending(a => a.CreadoEn).ThenByDescending(a => a.Id).ToList();

            List<DatosGeneralesColaborador> promotores = _context.DatosGeneralesColaborador.Where(a => a.Estado.Value && a.Puesto == 1).ToList();
            
            var sucursales = await _context.Sucursal.ToListAsync();

            ViewBag.Sucursal = sucursales;
            this.ViewBag.Promotores = promotores;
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
            //List<PagosV> pagosDelDia = new List<PagosV>();
            DatosGeneralesColaborador colaborador = _context.DatosGeneralesColaborador.Where(a => a.Id == userId).FirstOrDefault();
            TasaDeCambio tasa = _context.TasaDeCambio.OrderByDescending(a => a.Id).FirstOrDefault();
            Arqueos arqueoDeHoy = _context.Arqueos.Where(a => a.IdPromotor == userId && a.CreadoEn.Date == DateTime.Now.Date).FirstOrDefault();
            //Arqueos ultimoArqueoHecho = _context.Arqueos
            //    .Where(a => a.IdPromotor == userId && a.IdEstado == 2)
            //    .OrderByDescending(a => a.Id).FirstOrDefault();
            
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

            //pagosDelDia = await _context.PagosV.Where(a => a.IdPromotor == colaborador.Id && a.CreadoEn.Date == DateTime.Now.Date && a.IdExcusa == 0).ToListAsync();

            //Si ya existe al menos un arqueo confirmado hecho en sistema.
            //if (ultimoArqueoHecho != null)
            //{
            //    //Obtener todos pagos realizados pendientes de arquear desde la ultima fecha de arqueo.
            //    pagosDelDia = await _context.PagosV
            //        .Where(a => a.IdPromotor == colaborador.Id && a.CreadoEn.Date > ultimoArqueoHecho.CreadoEn.Date && !a.NotaCredito)
            //        .ToListAsync();
            //}
            //else {
            //    //Obtener todos pagos realizados en el dia actual. Ya que jamas antes se ha realizado un arqueo en sistema.
            //    pagosDelDia = await _context.PagosV
            //        .Where(a => a.IdPromotor == colaborador.Id && a.CreadoEn.Date == DateTime.Now.Date && !a.NotaCredito)
            //        .ToListAsync();
            //}

            if (arqueoDeHoy == null)
            {
                //Cerrar la sesion en todos los dispositivos para el usuario al que se le hara el arqueo.
                var userIdentity = await _userManager.FindByNameAsync(colaborador.Correo);
                await _userManager.UpdateSecurityStampAsync(userIdentity);
                await _context.Database.ExecuteSqlRawAsync($"UPDATE Colaborador.DatosGeneralesColaborador SET Idestado = 2 WHERE Id = {userId}");

                arqueoDeHoy = new Arqueos
                {
                    CreadoEn = DateTime.Now,
                    TotalAbonos = (totalArquear != null ? totalArquear : 0),
                    TasaCambio = tasa.Valor,
                    IdPromotor = userId,
                    NombrePromotor = $"{colaborador.Nombres} {colaborador.Apellidos}"
                };
            }

            //arqueoDeHoy ??= new Arqueos
            //{
            //    CreadoEn = DateTime.Now,
            //    TotalAbonos = (pagosDelDia != null ? pagosDelDia.Sum(a => a.MontoRecibido) : 0),
            //    TasaCambio = tasa.Valor,
            //    IdPromotor = userId,
            //    NombrePromotor = $"{colaborador.Nombres} {colaborador.Apellidos}"
            //};

            await _context.DisposeAsync();
            //this.ViewBag.UltimoArqueo = (ultimoArqueoHecho != null ? ultimoArqueoHecho.CreadoEn.Date : DateTime.Now.Date);

            return View(arqueoDeHoy);
        }

        public ActionResult VerArqueo(int id)
        {
            Arqueos arqueo = _context.Arqueos.Where(a => a.Id == id).FirstOrDefault();
            ViewBag.UltimoArqueo = DateTime.MinValue;
            return View("ArqueoPromotor", arqueo);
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
                    //Insertar los pagos cero para el promotor arqueado.
                    //var result = await _context.Database.ExecuteSqlRawAsync($"EXEC Credito.PagoCeroPorPromotor @IdPromotor = {modelo.IdPromotor}");
                    var resEstado = await _context.Database.ExecuteSqlRawAsync($"UPDATE Colaborador.DatosGeneralesColaborador " +
                        $"SET Idestado = 1 WHERE Id = {modelo.IdPromotor} AND AccesoDomingo = 0");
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
           
            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            IQueryable<ArqueosV> arqueosQuery = _context.ArqueosV;

            arqueosQuery = arqueosQuery.Where(x => x.CreadoEn.Date >= fecInicio.Date && x.CreadoEn.Date <= fecFinal.Date);

            if (!(usuarioLogeado.Puesto == (int)EnumPuestos.GerenteGeneral || usuarioLogeado.Puesto == (int)EnumPuestos.SuperAdministrador))
            {
                if (usuarioLogeado.Puesto == (int)EnumPuestos.SupervisorDeCreditos)
                {
                    arqueosQuery = arqueosQuery.Where(a => a.Idsucursal == usuarioLogeado.Sucursal);
                }
                else
                {
                    arqueosQuery = arqueosQuery.Where(a => a.Id == usuarioLogeado.Id);
                }
            }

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
        #endregion
    }
}
