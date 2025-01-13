using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Utils;
using taurus_data.Models.Database;

namespace taurus_cm.Areas.Galeria.Controllers
{
    [SecurityFilter]
    [Area("Galeria")]
    public class GaleriaController : BaseController
    {
        private readonly ILogger<GaleriaController> _logger;
        private readonly credit_managerContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public GaleriaController(credit_managerContext context, UserManager<IdentityUser> userManager, ILogger<GaleriaController> logger,
            IHttpContextAccessor accessor, IConfiguration configuration)
            : base(accessor, configuration)
        {
            _logger = logger;
            _context = context;
            _userManager = userManager;
        }
        public IActionResult Index()
        {
            return View();
        }

        public async Task<IActionResult> GetGalleryImages(int officerId, int page = 1, int pageSize = 20)
        {

            int offset = (page - 1) * pageSize;

            var images = await _context.FileData
                .Join(_context.SolicitudCredito,
                    fd => fd.BelongsToGuidId,
                    sc => sc.GuidId,
                    (fd, sc) => new { FileData = fd, SolicitudCredito = sc })
                .Where(x => x.SolicitudCredito.IdPromotor == officerId)
                .Skip(offset)
                .Take(pageSize)
                .Select(x => x.FileData)
                .ToListAsync();

            var groupedImages = images.GroupBy(fd => fd.SectionId)
                                      .OrderBy(g => g.Key) 
                                      .ToList();

            return PartialView("_GalleryImages", groupedImages);
        }


    }
}
