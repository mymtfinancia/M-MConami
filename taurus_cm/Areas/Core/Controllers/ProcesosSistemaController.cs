using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NuGet.ProjectModel;
using OfficeOpenXml.ConditionalFormatting;
using taurus_cm.Utils;
using taurus_data.Interfaces;
using taurus_data.Models.Core; 
using taurus_data.Models.Database;

namespace taurus_cm.Areas.Core.Controllers
{
    [SecurityFilter]
    [Area("Core")]
    public class ProcesosSistemaController : BaseController
    {
        private readonly ILogger<ProcesosSistemaController> _logger;
        private readonly IUnitOfWork _unitOfWork;
        private readonly credit_managerContext _context;

        public ProcesosSistemaController(
            ILogger<ProcesosSistemaController> logger, credit_managerContext context,
            IUnitOfWork unitOfWork, IHttpContextAccessor accessor, IConfiguration configuration) : base(accessor, configuration)
        {
            _logger = logger;
            _unitOfWork = unitOfWork;
            _context = context;
        }

        public async Task<IActionResult> ObtenerPermisos(int userId)
        {
            try
            {
                return Json((await _unitOfWork.ProcesosSistema.ObtenerPermisosDeUsuario(userId)));
            }
            catch
            {
                return new StatusCodeResult(StatusCodes.Status500InternalServerError);
            }

        }

        public async Task<IActionResult> CambiarPermiso(List<SeguridadMenu> seguridadMenu)
        {
            try
            {
                if (seguridadMenu != null && seguridadMenu.Count > 0)
                {
                    List<PermisosUsuario> newList = new List<PermisosUsuario>();

                    List<PermisosUsuario> permisos = await _context.PermisosUsuario
                        .Where(a => a.IdUsuario == seguridadMenu[0].IdUsuario)
                        .ToListAsync();

                    // Guardar favoritos
                    var favoritos = permisos.ToDictionary(x => x.IdProcesoSistema, x => x.Favorito ?? null);

                    _context.PermisosUsuario.RemoveRange(permisos);

                    foreach (var item in seguridadMenu)
                    {
                        bool? favorito = null;

                        if (favoritos.ContainsKey(item.IdProcesoSistema))
                            favorito = favoritos[item.IdProcesoSistema];

                        newList.Add(new PermisosUsuario()
                        {
                            IdProcesoSistema = item.IdProcesoSistema,
                            DescargaReportes = item.DescargaReportes,
                            PuedeEditar = item.PuedeEditar,
                            PuedeEliminar = item.PuedeEliminar,
                            IdUsuario = item.IdUsuario,
                            CreadoEn = DateTime.Now,
                            CreadoPorId = this._userLoggedId,
                            Favorito = favorito 
                        });
                    }

                    await _context.PermisosUsuario.AddRangeAsync(newList);
                    await _context.SaveChangesAsync();
                }

                return Json(new
                {
                    success = true
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al crear la asignacion de permisos por usuario");

                return Json(new
                {
                    success = false,
                    ex.Message
                });
            }
        }

    }
}
