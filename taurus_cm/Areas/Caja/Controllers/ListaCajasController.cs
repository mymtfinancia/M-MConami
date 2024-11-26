using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Utils;
using taurus_data.Models.Database;

namespace taurus_cm.Areas.Caja.Controllers
{
    [SecurityFilter]
    [Area("Caja")]
    public class ListaCajasController : BaseController
    {

        private readonly ILogger<ListaCajasController> _logger;
        private readonly credit_managerContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public ListaCajasController(credit_managerContext context, UserManager<IdentityUser> userManager, ILogger<ListaCajasController> logger,
            IHttpContextAccessor accessor, IConfiguration configuration)
            : base(accessor, configuration)
        {
            _logger = logger;
            _context = context;
            _userManager = userManager;
        }
        // GET: ListaCajasController
        public ActionResult Index()
        {
            return View();
        }

        // GET: ListaCajasController/Details/5
        public ActionResult Details(int id)
        {
            return View();
        }
        public ActionResult Caja(int id)
        {
            return View();
        }
        public ActionResult HistorialCaja(int id)
        {
            return View();
        }
        // GET: ListaCajasController/Create
        public ActionResult Create()
        {
            return View();
        }

        // POST: ListaCajasController/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(IFormCollection collection)
        {
            try
            {
                return RedirectToAction(nameof(Index));
            }
            catch
            {
                return View();
            }
        }

        // GET: ListaCajasController/Edit/5
        public ActionResult Edit(int id)
        {
            return View();
        }

        // POST: ListaCajasController/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(int id, IFormCollection collection)
        {
            try
            {
                return RedirectToAction(nameof(Index));
            }
            catch
            {
                return View();
            }
        }

        // GET: ListaCajasController/Delete/5
        public ActionResult Delete(int id)
        {
            return View();
        }

        // POST: ListaCajasController/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id, IFormCollection collection)
        {
            try
            {
                return RedirectToAction(nameof(Index));
            }
            catch
            {
                return View();
            }
        }
    }
}
