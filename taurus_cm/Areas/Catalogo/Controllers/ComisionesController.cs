using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Utils;
using taurus_data.Models.Database;
using taurus_data.Models.ViewModels;

namespace taurus_cm.Areas.Catalogo.Controllers
{
    [SecurityFilter]
    [Area("Catalogo")]
    public class ComisionesController : BaseController
    {
        private readonly credit_managerContext _context;
        private readonly ILogger _logger;

        public ComisionesController(credit_managerContext context, ILogger<ComisionesController> logger, IHttpContextAccessor accessor, IConfiguration configuration) : base(accessor, configuration)
        {
            _context = context;
            _logger = logger;
        }
        public IActionResult ReglasComisiones()
        {
            var institucion =  _context.DatosInstitucion.FirstOrDefault();
            var vm = new ReglasComisionesVM
            {
                ReglasMora = _context.ReglasMora.ToList(),
                ReglasClientesGestores = _context.ReglasClientes.ToList(),
                ReglasClientesSucursal = _context.ReglasClientesSucursal.ToList(),
                RecuperacionGestor100Clientes = institucion.RecuperacionGestor100Clientes,
                RecuperacionGestor130Clientes = institucion.RecuperacionGestor130Clientes,
                RecuperacionSupervisor = institucion.RecuperacionSupervisor,
                MetaSucursal400Clientes = institucion.MetaSucursal400Clientes,
                MetaSucursal700Clientes = institucion.MetaSucursal700Clientes
            };

            return View(vm);
        }

        // ----------- EDITAR (para llenar el modal con datos existentes) -----------

        public async Task<IActionResult> EditMora(int id)
        {
            var result = await _context.ReglasMora.FirstOrDefaultAsync(r => r.Id == id);
            if (result == null) return NotFound();
            return Json(result);
        }

        public async Task<IActionResult> EditGestor(int id)
        {
            var result = await _context.ReglasClientes.FirstOrDefaultAsync(r => r.Id == id);
            if (result == null) return NotFound();
            return Json(result);
        }

        public async Task<IActionResult> EditSucursal(int id)
        {
            var result = await _context.ReglasClientesSucursal.FirstOrDefaultAsync(r => r.Id == id);
            if (result == null) return NotFound();
            return Json(result);
        }

        // ----------- GUARDAR (crear o actualizar) -----------

        [HttpPost]
        public async Task<IActionResult> SaveMora(ReglasMora model)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            if (model.Id == 0)
            {
                // Buscar el máximo Id actual en la tabla
                var maxId = await _context.ReglasMora.MaxAsync(r => (int?)r.Id) ?? 0;
                model.Id = maxId + 1;

                _context.ReglasMora.Add(model);
            }
            else // Editar
            {
                _context.ReglasMora.Update(model);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(ReglasComisiones));
        }

        [HttpPost]
        public async Task<IActionResult> SaveGestor(ReglasClientes model)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            if (model.Id == 0)
            {
                // Buscar el máximo Id actual en la tabla
                var maxId = await _context.ReglasClientes.MaxAsync(r => (int?)r.Id) ?? 0;
                model.Id = maxId + 1;
                _context.ReglasClientes.Add(model);
            }
            else
            {
                _context.ReglasClientes.Update(model);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(ReglasComisiones));
        }

        [HttpPost]
        public async Task<IActionResult> SaveSucursal(ReglasClientesSucursal model)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            if (model.Id == 0)
            {
                // Buscar el máximo Id actual en la tabla
                var maxId = await _context.ReglasClientesSucursal.MaxAsync(r => (int?)r.Id) ?? 0;
                model.Id = maxId + 1;
                _context.ReglasClientesSucursal.Add(model);
            }
            else
            {
                _context.ReglasClientesSucursal.Update(model);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(ReglasComisiones));
        }
    }
}
