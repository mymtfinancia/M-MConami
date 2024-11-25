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
    public class CajaController : BaseController
    {

        private readonly ILogger<CajaController> _logger;
        private readonly credit_managerContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public CajaController(credit_managerContext context, UserManager<IdentityUser> userManager, ILogger<CajaController> logger,
            IHttpContextAccessor accessor, IConfiguration configuration)
            : base(accessor, configuration)
        {
            _logger = logger;
            _context = context;
            _userManager = userManager;
        }

        // GET: CajaController
        public ActionResult Index()
        {
            return View();
        }

        // GET: CajaController/Details/5
        public ActionResult Details(int id)
        {
            return View();
        }

        // GET: CajaController/Create
        public ActionResult Create()
        {
            return View();
        }

        // POST: CajaController/Create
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

        // GET: CajaController/Edit/5
        public ActionResult Edit(int id)
        {
            return View();
        }

        // POST: CajaController/Edit/5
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

        // GET: CajaController/Delete/5
        public ActionResult Delete(int id)
        {
            return View();
        }

        // POST: CajaController/Delete/5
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
