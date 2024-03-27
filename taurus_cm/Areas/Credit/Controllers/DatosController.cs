using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Utils;
using taurus_data.Interfaces;
using taurus_data.Models.Database;

namespace taurus_cm.Areas.Credit.Controllers
{
    [SecurityFilter(actionName: "")]
    [Area("Credit")]
    public class DatosController : BaseController
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly credit_managerContext _context;

        public DatosController(IUnitOfWork unitOfWork, credit_managerContext context,
            IHttpContextAccessor accessor, IConfiguration configuration) : base(accessor, configuration)
        {
            _unitOfWork = unitOfWork;
            _context = context;
        }

        /*public IActionResult ObtenerFotos(Guid cliente)
        {
            return Json(_unitOfWork);
        }*/

        public async Task<JsonResult> BuscarClientes(string query)
        {
            List<InformacionClienteV> clientes = await _context.InformacionClienteV
                .Where(x => (x.Nombres + " " + x.Apellidos).Contains(query) || x.Cedula == query)
                .ToListAsync();

            return Json(clientes);
        }

        public async Task<JsonResult> BuscarReestruc(string query)
        {
            List<Cartera> cartera = await _context.Cartera
                .Where(x => (x.Nombres + " " + x.Apellidos).Contains(query) || x.Cedula == query)
                .ToListAsync();
            cartera = cartera.Where(a => a.Saldo > 0).ToList();

            return Json(cartera);
        }
        public async Task<IActionResult> BuscarCodigoSaneado(string term)
        {
            if (!string.IsNullOrEmpty(term))
            {
                var data = await _context.Cartera
                    .Where(x => x.CodigoCredito.ToUpper().Contains(term.ToUpper()))
                    .ToListAsync();
                data = data.Where(x => x.Saldo > 0).ToList();
                data = data.Where(x=> x.IdEstado != 5).ToList();

                return Ok(data);
            }
            else
            {
                return Ok();
            }
        }       
    }
}
