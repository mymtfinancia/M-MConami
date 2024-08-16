using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Utils;
using taurus_data.Models.Database;

namespace taurus_cm.Areas.Catalogo.Controllers
{
    [SecurityFilter]
    [Area("Catalogo")]
    public class ExcusaController : BaseController
    {
        private readonly credit_managerContext _context;
        private readonly ILogger _logger;
        public ExcusaController(credit_managerContext context, ILogger<ExcusaController> logger, IHttpContextAccessor accessor, IConfiguration configuration) : base(accessor, configuration)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            return View();
        }
        public async Task<IActionResult> ObtenerExcusas()
        {
            var response = await _context.Excusas.ToListAsync();
            return Json(response);
        }
        public async Task<IActionResult> GuardarExcusa(string Nombre, string Descripcion)
        {
            if (string.IsNullOrEmpty(Nombre))
            {
                return BadRequest("Nombre es obligatorio");
            }
            var nuevaExcusa = new Excusas
            {
                Nombre = Nombre,
                Descripcion = Descripcion,
                Activo = true,
                CreadoEn = DateTime.Now,
                IdCreadoPor = _userLoggedId,
                ModificadoEn = DateTime.Now,
                IdModificadoPor = _userLoggedId
            };
            _context.Excusas.Add(nuevaExcusa);
            await _context.SaveChangesAsync();
            return Ok("Excusa guardada exitosamente.");
        }
        public async Task<IActionResult> ActualizarExcusa(string Nombre, string Descripcion, int Id)
        {
            if (string.IsNullOrEmpty(Nombre))
            {
                return BadRequest("Nombre es obligatorio");
            }
            var excusaExistente = await _context.Excusas.FindAsync(Id);
            if (excusaExistente == null)
            {
                return NotFound("Excusa no encontrada");
            }
            excusaExistente.Nombre = Nombre;
            excusaExistente.Descripcion = Descripcion;
            excusaExistente.ModificadoEn = DateTime.Now;
            excusaExistente.IdModificadoPor = _userLoggedId;

            _context.Excusas.Update(excusaExistente);
            await _context.SaveChangesAsync();
            return Ok("Excusa actualizada exitosamente.");
        }
        public async Task<IActionResult> CambiarEstadoExcusa(bool Activo, int Id)
        {
            var excusa = await _context.Excusas.FindAsync(Id);
            if (excusa == null)
            {
                return NotFound("Excusa no encontrada");
            }
            excusa.Activo = Activo;
            excusa.ModificadoEn = DateTime.Now;
            excusa.IdModificadoPor = _userLoggedId;

            _context.Excusas.Update(excusa);
            await _context.SaveChangesAsync();
            return Ok("Estado de excusa actualizada existosamente.");

        }
    }
}
