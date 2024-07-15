using DocumentFormat.OpenXml.Drawing.Charts;
using DocumentFormat.OpenXml.Office2010.Excel;
using Humanizer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SixLabors.ImageSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Utils;
using taurus_data.Models.Database;
using taurus_data.Models.Database.Partials;

namespace taurus_cm.Areas.Catalogo.Controllers
{
    [SecurityFilter]
    [Area("Catalogo")]
    public class MunicipiosController : BaseController
    {
        private readonly credit_managerContext _context;
        private readonly ILogger _logger;
        public MunicipiosController(credit_managerContext context, ILogger<MunicipiosController> logger, IHttpContextAccessor accessor, IConfiguration configuration) : base(accessor, configuration)
        {
            _context = context;
            _logger = logger;
        }
        public async Task<IActionResult> Index()
        {
            List<Departamentos> departamentos = await _context.Departamentos.ToListAsync();
            ViewBag.Departamentos = departamentos;
            List<MunicipiosV> listaMunicipios = await _context.MunicipiosV.OrderBy(x => x.NombreDepartamento).ThenBy(x => x.Nombre).ToListAsync();
            return View(listaMunicipios);
            
        }

        public async Task<IActionResult> GuardarMunicipios(string nombre,int id)
        {
            List<MunicipiosV> listaMunicipios = new();

            try

            {
                Municipios  model = new();
                model.IdDepartamento = id;
                model.Nombre = nombre;
                model.IdEstado = 1;
                await _context.Municipios.AddAsync(model);
                await _context.SaveChangesAsync();
                listaMunicipios = await _context.MunicipiosV.OrderBy(x => x.NombreDepartamento).ThenBy(x => x.Nombre).ToListAsync();
                await _context.DisposeAsync();
                
                //return Json(new { Success = true, Message = "OK" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al guardar el departamento");
                //return Json(new { Success = false, ex.Message });
            }
            return PartialView("_ListaMunicipios", listaMunicipios);
        }

        public async Task<IActionResult> EditarMunicipio(int idMunicipio, string municipio, int idDepartamento)
        {
            List<MunicipiosV> listaMunicipios = new();
            try
            {
                Municipios model = await _context.Municipios.Where(x => x.Id == idMunicipio).FirstOrDefaultAsync();
                
                if (model == null)
                    return NotFound();

                
                model.IdDepartamento = idDepartamento;
                model.Nombre = municipio;
                await _context.SaveChangesAsync();
                listaMunicipios = await _context.MunicipiosV.OrderBy(x => x.NombreDepartamento).ThenBy(x => x.Nombre).ToListAsync();
                await _context.DisposeAsync();

                
                //return Json(new { Success = true, Message = "OK" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al guardar la info del Municipio");
                //return Json(new { Success = false, ex.Message });
            }
            return PartialView("_ListaMunicipios", listaMunicipios);
        }

    }
}
