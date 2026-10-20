using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Utils;
using taurus_data.Models.Database;
using taurus_data.Models.Vendor;

namespace taurus_cm.Areas.Catalogo.Controllers
{
    [SecurityFilter]
    [Area("Catalogo")]
    public class DiasFeriadosNacionalesController : BaseController
    {
        private readonly credit_managerContext _context;
        private readonly ILogger<DiasFeriadosNacionalesController> _logger;

        public DiasFeriadosNacionalesController(
            credit_managerContext context,
            ILogger<DiasFeriadosNacionalesController> logger,
            IHttpContextAccessor accessor,
            IConfiguration configuration) : base(accessor, configuration)
        {
            _context = context;
            _logger = logger;
        }
        [SecurityFilter("Index")]
        public IActionResult Index()
        {
            ViewBag.Title = "Dias feriados nacionales";
            ViewBag.PuedeEditar = PuedeEditarRecurso();
            ViewBag.PuedeEliminar = PuedeEliminarRecurso();
            return View();
        }

        [HttpPost]
        public async Task<DataTableAjaxResult<DiaFeriadoNacionalCatalogoRow>?> Tabla(DataTableAjaxRequest request)
        {
            try
            {
                var dataTable = request.GetProcessed();
                var query = _context.DiasFeriadosNacionales.AsNoTracking();
                var total = await query.CountAsync();

                if (!string.IsNullOrWhiteSpace(dataTable.Search))
                {
                    var search = dataTable.Search.Trim();
                    query = query.Where(x => EF.Functions.Like(x.Nombre, $"%{search}%"));

                    if (byte.TryParse(search, out var numero))
                    {
                        query = query
                            .Union(_context.DiasFeriadosNacionales.AsNoTracking()
                                .Where(x => x.Mes == numero || x.Dia == numero));
                    }
                }

                var filtrado = await query.CountAsync();
                query = Ordenar(query, dataTable.SortColumnName, dataTable.SortAscending);

                var data = await query
                    .Skip(dataTable.Start)
                    .Take(dataTable.Length)
                    .Select(x => new DiaFeriadoNacionalCatalogoRow
                    {
                        Id = x.Id,
                        Mes = x.Mes,
                        Dia = x.Dia,
                        Nombre = x.Nombre,
                        Activo = x.Activo,
                        CreadoEn = x.CreadoEn,
                        ActualizadoEn = x.ActualizadoEn
                    })
                    .ToListAsync();

                return new DataTableAjaxResult<DiaFeriadoNacionalCatalogoRow>
                {
                    Draw = dataTable.Draw,
                    RecordsTotal = total,
                    RecordsFiltered = filtrado,
                    Data = data
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener dias feriados nacionales.");
                Response.StatusCode = StatusCodes.Status500InternalServerError;
                return null;
            }
        }
        [SecurityFilter("Index")]
        [HttpPost]
        public async Task<IActionResult> Guardar(DiaFeriadoNacionalCatalogoRequest request)
        {
            try
            {
                if (!PuedeEditarRecurso())
                    return JsonPermisoDenegado("guardar dias feriados nacionales");

                if (request.Mes < 1 || request.Mes > 12)
                    return BadRequest(new { success = false, message = "El mes debe estar entre 1 y 12." });

                if (request.Dia < 1 || request.Dia > 31)
                    return BadRequest(new { success = false, message = "El dia debe estar entre 1 y 31." });

                if (string.IsNullOrWhiteSpace(request.Nombre))
                    return BadRequest(new { success = false, message = "El nombre del feriado es requerido." });

                var existeDuplicado = await _context.DiasFeriadosNacionales
                    .AnyAsync(x => x.Id != request.Id && x.Mes == request.Mes && x.Dia == request.Dia);

                if (existeDuplicado)
                    return BadRequest(new { success = false, message = "Ya existe un feriado nacional con ese mes y dia." });

                if (request.Id > 0)
                {
                    var feriado = await _context.DiasFeriadosNacionales.FindAsync(request.Id);

                    if (feriado == null)
                        return NotFound(new { success = false, message = "No se encontro el feriado nacional." });

                    feriado.Mes = request.Mes;
                    feriado.Dia = request.Dia;
                    feriado.Nombre = request.Nombre.Trim();
                    feriado.Activo = request.Activo;
                    feriado.ActualizadoEn = DateTime.Now;
                }
                else
                {
                    await _context.DiasFeriadosNacionales.AddAsync(new DiasFeriadosNacionales
                    {
                        Mes = request.Mes,
                        Dia = request.Dia,
                        Nombre = request.Nombre.Trim(),
                        Activo = request.Activo,
                        CreadoEn = DateTime.Now
                    });
                }

                await _context.SaveChangesAsync();
                return Json(new { success = true, message = "Feriado nacional guardado correctamente." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al guardar dia feriado nacional.");
                Response.StatusCode = StatusCodes.Status500InternalServerError;
                return Json(new { success = false, message = "No se pudo guardar el feriado nacional." });
            }
        }
        [SecurityFilter("Index")]
        [HttpPost]
        public async Task<IActionResult> CambiarEstado(int id, bool activo)
        {
            try
            {
                if (!PuedeEliminarRecurso())
                    return JsonPermisoDenegado("activar o inactivar dias feriados nacionales");

                var feriado = await _context.DiasFeriadosNacionales.FindAsync(id);

                if (feriado == null)
                    return NotFound(new { success = false, message = "No se encontro el feriado nacional." });

                feriado.Activo = activo;
                feriado.ActualizadoEn = DateTime.Now;
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = activo ? "Feriado activado correctamente." : "Feriado inactivado correctamente." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al cambiar estado de dia feriado nacional.");
                Response.StatusCode = StatusCodes.Status500InternalServerError;
                return Json(new { success = false, message = "No se pudo cambiar el estado del feriado." });
            }
        }

        private static IQueryable<DiasFeriadosNacionales> Ordenar(
            IQueryable<DiasFeriadosNacionales> query,
            string? sortColumn,
            bool ascending)
        {
            return (sortColumn ?? string.Empty).ToLowerInvariant() switch
            {
                "dia" => ascending ? query.OrderBy(x => x.Dia) : query.OrderByDescending(x => x.Dia),
                "nombre" => ascending ? query.OrderBy(x => x.Nombre) : query.OrderByDescending(x => x.Nombre),
                "activo" => ascending ? query.OrderBy(x => x.Activo) : query.OrderByDescending(x => x.Activo),
                _ => ascending
                    ? query.OrderBy(x => x.Mes).ThenBy(x => x.Dia)
                    : query.OrderByDescending(x => x.Mes).ThenByDescending(x => x.Dia)
            };
        }

        public class DiaFeriadoNacionalCatalogoRequest
        {
            public int Id { get; set; }
            public byte Mes { get; set; }
            public byte Dia { get; set; }
            public string Nombre { get; set; } = string.Empty;
            public bool Activo { get; set; } = true;
        }

        public class DiaFeriadoNacionalCatalogoRow
        {
            public int Id { get; set; }
            public byte Mes { get; set; }
            public byte Dia { get; set; }
            public string Nombre { get; set; } = string.Empty;
            public bool Activo { get; set; }
            public DateTime CreadoEn { get; set; }
            public DateTime? ActualizadoEn { get; set; }
        }
    }
}
