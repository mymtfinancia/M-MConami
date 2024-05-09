using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Drawing;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Utils;
using taurus_data.Interfaces;
using taurus_data.Models.Database;

namespace taurus_cm.Areas.Cobranza.Controllers
{
    [SecurityFilter]
    [Area("Cobranza")]
    public class CobranzaController : BaseController
    {
        private readonly ILogger<CobranzaController> _logger;
        private readonly IUnitOfWork _unitOfWork;
        private readonly credit_managerContext _context;
        public CobranzaController(ILogger<CobranzaController> logger, IUnitOfWork unitOfWork, credit_managerContext context, IHttpContextAccessor accessor, IConfiguration configuration) : base(accessor, configuration)
        {
            _unitOfWork = unitOfWork;
            _context = context;
            _logger = logger;
        }

        public IActionResult MoraVigente()
        {
            return View("MoraVigente");
        }
        public IActionResult MoraVencida()
        {
            return View("MoraVencida");
        }
        public async Task<IActionResult> ClientesEnMora(string tipo, int diasInicio = 0, int diasFinal = 0, string busqueda = "")
        {
            IQueryable<Cartera> carteraQuery = _context.Cartera;

            if (tipo == "En Mora")
            {
                carteraQuery = carteraQuery.Where(a => a.Estado == "En Mora");
            }
            else if (tipo == "Vencido")
            {
                carteraQuery = carteraQuery.Where(a => a.Estado == "Vencido");
            }

            if (diasInicio > 0 && diasFinal > 0)
            {
                carteraQuery = carteraQuery.Where(a => a.DiasMora >= diasInicio && a.DiasMora <= diasFinal);
            }
            else if (diasInicio > 0)
            {
                carteraQuery = carteraQuery.Where(a => a.DiasMora >= diasInicio);
            }
            else if (diasFinal > 0)
            {
                carteraQuery = carteraQuery.Where(a => a.DiasMora <= diasFinal);
            }

            if (!string.IsNullOrEmpty(busqueda))
            {
                carteraQuery = carteraQuery.Where(a =>
                    a.Nombres.Contains(busqueda) ||
                    a.Apellidos.Contains(busqueda) ||
                    a.Promotor.Contains(busqueda) ||
                    a.CodigoCredito.Contains(busqueda));
            }

            List<Cartera> carteraList = await carteraQuery.Take(50).ToListAsync();

            return PartialView("_ListadoMoraVigente", carteraList);
        }
        public async Task<IActionResult> RealizarCobro(string[] ids)
        {
            if (_context == null)
            {
                return BadRequest("El contexto de base de datos no está disponible.");
            }
            var consulta = from c in _context.Cartera
                           join i in _context.InformacionClienteV on c.IdCliente equals i.Id
                           where ids.Contains(c.CodigoCredito)
                           select new
                           {
                               c.CodigoCredito,
                               Nombre = i.Nombres + " " + i.Apellidos,
                               c.Saldo,
                               c.CuotasEnMora,
                               i.Celular
                           };
            var resultados = await consulta.ToListAsync();
            //TODO: CON LOS RESULTADOS OBTENIDOS REDACTAR MENSAJE Y LUEGO CREAR MÉTODO QUE ENVÍE LOS MENSAJES.
            return Ok(resultados);
        }
    }
}
