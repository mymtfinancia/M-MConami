using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.EntityFrameworkCore;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Helpers;
using taurus_cm.Utils;
using taurus_data.Constants;
using taurus_data.Interfaces;
using taurus_data.Models.Database;
using taurus_data.Models.ModelDTO;

namespace taurus_cm.Areas.Usuario.Controllers
{
    [SecurityFilter(actionName: "")]
    [Area("Usuario")]
    public class GrupoSupervisoresController : BaseController
    {
        private readonly credit_managerContext _context;
        private readonly IConfiguration _configuration;
        private readonly ILogger<GrupoSupervisoresController> _logger;
        private readonly ICompositeViewEngine _viewEngine;
        private readonly IApplicationUser _applicationUser;

        public GrupoSupervisoresController(credit_managerContext context, ICompositeViewEngine viewEngine, IHttpContextAccessor accessor, IConfiguration configuration,
            ILogger<GrupoSupervisoresController> logger, IApplicationUser applicationUser)
            : base(accessor, configuration)
        {
            _context = context;
            _configuration = configuration;
            _logger = logger;
            _viewEngine = viewEngine;
            _applicationUser = applicationUser;
        }

        public async Task<IActionResult> AsignarGestor()
        {
            // Obtener supervisores activos
            var supervisores = await _context.DatosGeneralesColaboradorV
                .Where(s => s.Puesto == (int)EnumPuestos.SupervisorDeCreditos && s.Estado == true)
                .ToListAsync();

            // Obtener gestores activos
            var gestores = await _context.DatosGeneralesColaboradorV
                .Where(s => s.Puesto == (int)EnumPuestos.OficialDeCredito && s.Estado == true)
                .ToListAsync();

            // Sucursales donde hay gestores
            var sucursalesGestores = gestores
                .Select(g => g.NombreSucursal)
                .Distinct()
                .ToList();

            // Sucursales donde ya hay supervisores
            var sucursalesConSupervisores = supervisores
                .Select(s => s.NombreSucursal)
                .Distinct()
                .ToList();

            // Buscar sucursales sin supervisor
            var sucursalesSinSupervisor = sucursalesGestores
                .Except(sucursalesConSupervisores)
                .ToList();

            if (sucursalesSinSupervisor.Any())
            {
                // Obtener gerentes de sucursal solo para las sucursales que no tienen supervisor
                var gerentesRespaldo = await _context.DatosGeneralesColaboradorV
                    .Where(g => g.Puesto == (int)EnumPuestos.GerenteOperativa && g.Estado == true && sucursalesSinSupervisor.Contains(g.NombreSucursal))
                    .ToListAsync();

                // Agregar gerentes a la lista de supervisores
                supervisores.AddRange(gerentesRespaldo);
            }

            // Ordenar supervisores para visualización
            var supervisoresOrdenados = supervisores
                .OrderBy(c => c.NombreSucursal)
                .ThenBy(c => c.Nombres)
                .ToList();

            var gestoresOrdenados = gestores
                .OrderBy(c => c.NombreSucursal)
                .ThenBy(c => c.Nombres)
                .ToList();

            ViewBag.supervisores = supervisoresOrdenados;
            ViewBag.gestores = gestoresOrdenados;

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> GuardarAsignaciones([FromBody] Dictionary<int, int?> asignaciones)
        {
            try
            {
                var idsGestores = asignaciones.Keys.ToList();

                var gestores = await _context.DatosGeneralesColaborador
                    .Where(c => idsGestores.Contains(c.Id))
                    .ToListAsync();

                foreach (var gestor in gestores)
                {
                    if (asignaciones.TryGetValue(gestor.Id, out int? idSupervisor))
                    {
                        gestor.Idsupervisor = idSupervisor;
                    }
                }

                await _context.SaveChangesAsync();

                return Json(new { Success = true, Message = "Gestores asignados correctamente." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al guardar las asignaciones");
                return BadRequest(new { Success = false, Message = "Ocurrió un error al guardar las asignaciones." });
            }
        }

    }
}
