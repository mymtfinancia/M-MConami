using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Helpers;
using taurus_cm.Utils;
using taurus_data.Constants;
using taurus_data.Interfaces;
using taurus_data.Models.Database;
using taurus_data.Repositories.Reports;

namespace taurus_cm.Areas.Reports.Controllers
{
    [SecurityFilter(actionName: "")]
    [Area("Reports")]
    public class PreviewController : BaseController
    {
        private readonly credit_managerContext _context;
        private readonly IApplicationUser _applicationUser;
        private readonly ILogger<PreviewController> _logger;
        public PreviewController(credit_managerContext context, IHttpContextAccessor accessor, IConfiguration configuration, IApplicationUser applicationUser, ILogger<PreviewController> logger) : base(accessor, configuration)
        {
            _context = context;
            _applicationUser = applicationUser;
            _logger = logger;
        }

        //public async Task<IActionResult> IndicadoresPorPromotor()
        //{
        //    DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
        //        .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

        //    var data = await _context.Procedures.IndicadoresPromotorAsync();      
        //    if (!(usuarioLogeado.Puesto == (int)EnumPuestos.GerenteGeneral || usuarioLogeado.Puesto == (int)EnumPuestos.SuperAdministrador))
        //    {
        //        if (usuarioLogeado.Puesto == (int)EnumPuestos.SupervisorDeCreditos)
        //        {
        //            //Aplicar restriccion por sucursal.
        //            data = data.Where(a => a.Sucursal.Equals(usuarioLogeado.NombreSucursal)).ToList();
        //        }
        //        else
        //        {
        //            //Solo puede ver su cartera.
        //            string promotor = (usuarioLogeado.Nombres + usuarioLogeado.Apellidos).Replace(" ", "");
        //            data = data.Where(a => a.Analista.Replace(" ", "").Equals(promotor)).ToList();
        //        }
        //    }
        //    return PartialView(data);
        //}
        [SecurityFilter(actionName: "Desembolsos", controller: "UI")]
        [HttpPost]
        public async Task<IActionResult> Desembolsos(DateTime? start, DateTime? end, int? promotorId, string sucursal,int IdDesembolsador, [FromServices] IReportsRepository _reports)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
              .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();
            bool esAdmin = false;

            List<int> PuestosAdmin = new List<int> {
                (int)EnumPuestos.SuperAdministrador,
                (int)EnumPuestos.GerenteGeneral,
                (int)EnumPuestos.GerenteRegional
            };

            if (PuestosAdmin.Contains(usuarioLogeado.Puesto))
                esAdmin = true;


            if (start.HasValue && end.HasValue)
            {
                var data = await _reports.GetDesembolsosAsync(start.Value, end.Value, promotorId, sucursal,IdDesembolsador);
                var result = RestriccionesHelper.AplicarRestricciones_SP(
                    data,
                    _applicationUser.UsuarioLogeado,
                    data => data.Where(d => d.IdSucursal == _applicationUser.UsuarioLogeado.IdSucursal).ToList(),
                    data => data.Where(a => idsSucursales.Contains(a.IdSucursal.Value)).ToList(),
                    data => data.Where(d => d.IdOficial == _applicationUser.UsuarioLogeado.Id).ToList()
                    );
                
                ViewBag.esAdmin = esAdmin;
                return PartialView(result);
            }
            ViewBag.esAdmin = esAdmin;
            return PartialView(new List<Desembolsos>());
        }
        //[HttpPost]
        //public async Task<IActionResult> ActaComite(DateTime? start, DateTime? end, string sucursal, [FromServices] IReportsRepository _reports)
        //{
        //    if (start.HasValue && end.HasValue)
        //    {
        //        var data = await _reports.GetActaComiteAsync(start.Value, end.Value, sucursal,81);
        //        return PartialView(data);
        //    }

        //    return PartialView(new List<ActaComite>());
        //}

        public async Task<IActionResult> CambiarEstadoDesembolso(int idRegistro, int nuevoEstado)
        {
            try
            {
                if (idRegistro == null)
                {
                    return BadRequest("Código de crédito inválido.");
                }

                var desembolso = await _context.Desembolso
                    .FirstOrDefaultAsync(r => r.Id == idRegistro);

                if (desembolso == null)
                {
                    return NotFound("Desembolso no encontrado.");
                }
                // Si el nuevo estado es Pendiente (1) y el actual era Devuelto (3), limpiar comentario
                if (nuevoEstado == 1 && desembolso.IdEstado == 3)
                {
                    desembolso.ComentarioDevolucion = null;
                }
                desembolso.IdEstado = nuevoEstado;

                // Guardar quién hizo la acción y la hora
                desembolso.IdUsuarioAccion = _applicationUser.UsuarioLogeado.Id;
                desembolso.FechaAccion = DateTime.Now;

                await _context.SaveChangesAsync();

                return RedirectToAction("Desembolsos", "UI", new { Area = "Reports" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al cambiar el estado");
                return StatusCode(500, "Ocurrió un error al actualizar el estado.");
            }
        }
        [HttpPost]
        public async Task<IActionResult> GuardarComentarioDevolucion(int idRegistro, string comentario)
        {
            try
            {
                var desembolso = await _context.Desembolso
                    .FirstOrDefaultAsync(r => r.Id == idRegistro);

                if (desembolso == null)
                {
                    return NotFound("Desembolso no encontrado.");
                }

                desembolso.ComentarioDevolucion = comentario;
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Devuelto exitosamente." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al guardar el comentario");
                return StatusCode(500, new { success = false, message = "Ocurrió un error al procesar la solicitud.", error = ex.Message });
            }
        }
    }
}
