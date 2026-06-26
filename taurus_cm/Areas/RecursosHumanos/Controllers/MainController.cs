using DocumentFormat.OpenXml.Spreadsheet;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Models.RecursosHumanos.DTO;
using taurus_cm.Utils;
using taurus_data.Constants;
using taurus_data.Models.Database;

namespace taurus_cm.Areas.RecursosHumanos.Controllers
{
    [SecurityFilter(actionName: "")]
    [Area("RecursosHumanos")]
    public class MainController : BaseController
    {
        private readonly credit_managerContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ILogger<MainController> _logger;

        public MainController(credit_managerContext context, IConfiguration configuration, IHttpContextAccessor httpContextAccessor, ILogger<MainController> logger) : base(httpContextAccessor, configuration)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            var empleados = await _context.Empleados.ToListAsync();
            return View(empleados);
        }

        [SecurityFilter("Index")]
        public async Task<IActionResult> NuevoEmpleado()
        {
            if (!PuedeEditarRecurso())
            {
                TempData["error"] = "No tienes permiso para crear colaboradores.";
                return RedirectToAction("Index");
            }

            await CargarListasDesplegables();

            var empleado = new Empleados();
            return View(empleado);
        }
        [HttpGet]
        [SecurityFilter("Index")]
        public async Task<IActionResult> Editar(int id)
        {
            if (!PuedeEditarRecurso())
            {
                TempData["error"] = "No tienes permiso para editar colaboradores.";
                return RedirectToAction("Index");
            }

            var empleado = await _context.Empleados
                .Include(e => e.Estudios)
                .Include(e => e.Familiares)
                .Include(e => e.ExperienciaLaboral)
                .Include(e => e.ReferenciasPersonales1)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (empleado == null)
                return NotFound();

            await CargarListasDesplegables(empleado.UsuarioVinculadoId);

            // Asegurar listas no null para la vista (por los @for)
            empleado.Estudios ??= new List<Estudios>();
            empleado.Familiares ??= new List<Familiares>();
            empleado.ExperienciaLaboral ??= new List<ExperienciaLaboral>();
            empleado.ReferenciasPersonales1 ??= new List<ReferenciasPersonales1>();

            return View("NuevoEmpleado", empleado);
        }
        [HttpGet]
        public async Task<IActionResult> GetMunicipios(int departamentoId)
        {
            var municipios = await _context.Municipios.Where(x => x.IdDepartamento == departamentoId).ToListAsync();

            return Json(municipios.Select(m => new { m.Id, m.Nombre }));
        }

        private async Task CargarListasDesplegables(string? usuarioSeleccionadoId = null)
        {
            usuarioSeleccionadoId = string.IsNullOrWhiteSpace(usuarioSeleccionadoId)
                ? null
                : usuarioSeleccionadoId.Trim();

            ViewBag.DepartamentosGeo = await _context.Departamentos.ToListAsync();
            ViewBag.Cargos = await _context.Cargos.ToListAsync();
            ViewBag.Nacionalidades = await _context.Nacionalidad.ToListAsync();
            ViewBag.Profesiones = await _context.ProfesionOficio.ToListAsync();
            ViewBag.EstadosCiviles = await _context.EstadosCiviles.ToListAsync();
            ViewBag.Monedas = await _context.Monedas.ToListAsync();
            ViewBag.CiclosSalariales = await _context.CiclosSalariales.ToListAsync();
            ViewBag.TiposContratos = await _context.TipoContrato.ToListAsync();
            ViewBag.MetodosPago = await _context.MetodosPago.ToListAsync();
            ViewBag.DiasLaborales = await _context.DiasLaborales.ToListAsync();
            ViewBag.RangoHoras = await _context.RangoHoras.ToListAsync();
            ViewBag.TiposJornada = await _context.TiposJornada.ToListAsync();
            ViewBag.DepartamentosInternos = await _context.Departamentos1.ToListAsync();
            ViewBag.sucursal = await _context.Sucursal.ToListAsync();

            var usuariosVinculados = await _context.Empleados
                .AsNoTracking()
                .Where(x => !string.IsNullOrWhiteSpace(x.UsuarioVinculadoId)
                    && x.UsuarioVinculadoId != usuarioSeleccionadoId)
                .Select(x => x.UsuarioVinculadoId!)
                .Distinct()
                .ToListAsync();

            var usuariosVinculables = await _context.DatosGeneralesColaboradorV
                .AsNoTracking()
                .Where(x => (x.Estado == true && !usuariosVinculados.Contains(x.UserId))
                    || x.UserId == usuarioSeleccionadoId)
                .OrderBy(x => x.Nombres)
                .ThenBy(x => x.Apellidos)
                .Select(x => new UsuarioVinculableItem
                {
                    UserId = x.UserId,
                    Nombres = x.Nombres ?? "",
                    Apellidos = x.Apellidos ?? "",
                    NombreCompleto = (x.Nombres ?? "") + " " + (x.Apellidos ?? ""),
                    Correo = x.Correo ?? "",
                    Puesto = x.NombrePuesto ?? "",
                    Sucursal = x.NombreSucursal ?? "",
                    SucursalId = x.Sucursal
                })
                .ToListAsync();

            if (usuarioSeleccionadoId != null
                && !usuariosVinculables.Any(x => x.UserId == usuarioSeleccionadoId))
            {
                usuariosVinculables.Insert(0, new UsuarioVinculableItem
                {
                    UserId = usuarioSeleccionadoId,
                    NombreCompleto = "Usuario vinculado actual",
                    TextoManual = $"Usuario vinculado actual - {usuarioSeleccionadoId}"
                });
            }

            ViewBag.UsuariosVinculables = usuariosVinculables;

            ViewBag.Jefes = await _context.Empleados
                .AsNoTracking()
                .Where(e => e.EstadoId == 2)
                .OrderBy(e => e.Nombres)
                .ThenBy(e => e.Apellidos)
                .Select(e => new JefeItem
                {
                    Id = e.Id,
                    NombreCompleto = $"{e.Nombres} {e.Apellidos}"
                })
                .ToListAsync();

            ViewBag.Municipios = new List<Municipios>();
        }

        [HttpPost]
        [SecurityFilter("Index")]
        public async Task<IActionResult> CrearEmpleado([FromBody] EmpleadoSPDto empleadoSPDto)
        {
            try
            {
                if (!PuedeEditarRecurso())
                    return JsonPermisoDenegado("crear o editar colaboradores");

                var options = new JsonSerializerOptions
                {
                    ReferenceHandler = ReferenceHandler.IgnoreCycles,
                    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
                    WriteIndented = false,
                    Converters = { new JsonStringEnumConverter() }
                };

                string json = JsonSerializer.Serialize(empleadoSPDto, options);

                var jsonParam = new SqlParameter("@Json", json);
                var userIdParam = new SqlParameter("@UserId", this._userLoggedId);

                await _context.Database.ExecuteSqlRawAsync("[RH].[GuardarEmpleado_SP] @Json, @UserId", jsonParam, userIdParam);
                await ReforzarVinculacionEmpleadoAsync(empleadoSPDto);

                return Json(new { success = true, message = "Accion ejecutada correctamente." });
            }
            catch (Exception ex)
            {
                _logger.LogError("Error al crear el empleado: " + ex.Message);
                return Json(new { success = false, message = "Error al crear el empleado: " + ex.Message });
            }
        }

        private async Task ReforzarVinculacionEmpleadoAsync(EmpleadoSPDto empleadoSPDto)
        {
            Empleados? empleado = null;

            if (empleadoSPDto.Id.HasValue)
            {
                empleado = await _context.Empleados
                    .FirstOrDefaultAsync(x => x.Id == empleadoSPDto.Id.Value);
            }

            if (empleado == null && !string.IsNullOrWhiteSpace(empleadoSPDto.Cedula))
            {
                var cedula = empleadoSPDto.Cedula.Trim();

                empleado = await _context.Empleados
                    .OrderByDescending(x => x.Id)
                    .FirstOrDefaultAsync(x => x.Cedula == cedula);
            }

            if (empleado == null)
                return;

            empleado.UsuarioVinculadoId = string.IsNullOrWhiteSpace(empleadoSPDto.UsuarioVinculadoId)
                ? null
                : empleadoSPDto.UsuarioVinculadoId.Trim();

            if (empleadoSPDto.SucursalId > 0)
                empleado.SucursalTrabajoId = empleadoSPDto.SucursalId;

            empleado.Bonofijo = empleadoSPDto.BonoFijo ?? 0;
            empleado.ModificadoPorId = this._userLoggedId;
            empleado.ModificadoEn = DateTime.Now;

            await _context.SaveChangesAsync();
        }

        [HttpPost]
        [SecurityFilter("Index")]
        public async Task<IActionResult> ActivarEmpleado(int id)
        {
            if (!PuedeEditarRecurso())
            {
                TempData["error"] = "No tienes permiso para activar colaboradores.";
                return RedirectToAction("Index");
            }

            var empleado = await _context.Empleados.FindAsync(id);

            if (empleado == null) throw new KeyNotFoundException($"No se encontró el empleado con ID {id}");

            //empleado activo
            empleado.EstadoId = 2;

            empleado.ModificadoPorId = this._userLoggedId;
            empleado.ModificadoEn = DateTime.Now;

            await _context.SaveChangesAsync();

            return RedirectToAction("Index");
        }
        [HttpPost]
        [SecurityFilter("Index")]
        public async Task<IActionResult> DesactivarEmpleado(int id)
        {
            if (!PuedeEliminarRecurso())
            {
                TempData["error"] = "No tienes permiso para desactivar colaboradores.";
                return RedirectToAction("Index");
            }

            var empleado = await _context.Empleados.FindAsync(id);

            if (empleado == null) throw new KeyNotFoundException($"No se encontró el empleado con ID {id}");

            //empleado desactivado
            empleado.EstadoId = 3;

            empleado.ModificadoPorId = this._userLoggedId;
            empleado.ModificadoEn = DateTime.Now;

            await _context.SaveChangesAsync();

            return RedirectToAction("Index");
        }
        public async Task<IActionResult> Detalles(int id)
        {
            try
            {
                var empleado = await _context.EmpleadosV.Where(EmpleadosV => EmpleadosV.Id == id).FirstOrDefaultAsync();
                if (empleado == null)
                {
                    return NotFound();
                }
                var Estudios = await _context.Estudios.Where(e => e.EmpleadoId == id).ToListAsync();
                var Familiares = await _context.Familiares.Where(f => f.EmpleadoId == id).ToListAsync();
                var ExperienciaLaborals = await _context.ExperienciaLaboral.Where(el => el.EmpleadoId == id).ToListAsync();
                var ReferenciasPersonales1s = await _context.ReferenciasPersonales1.Where(rp => rp.EmpleadoId == id).ToListAsync();

                var expedienteEmpleado = new Models.RecursosHumanos.ViewModel.ExpedienteEmpleado
                {
                    empleado = empleado,
                    estudios = Estudios,
                    experienciaLaborals = ExperienciaLaborals,
                    familiares = Familiares,
                    referenciasPersonales1s = ReferenciasPersonales1s
                };

                return View(expedienteEmpleado);

            }
            catch (Exception ex)
            {
                return RedirectToAction(nameof(Index));
            }
        }

        public sealed class UsuarioVinculableItem
        {
            public string UserId { get; set; } = string.Empty;
            public string Nombres { get; set; } = string.Empty;
            public string Apellidos { get; set; } = string.Empty;
            public string NombreCompleto { get; set; } = string.Empty;
            public string Correo { get; set; } = string.Empty;
            public string Puesto { get; set; } = string.Empty;
            public string Sucursal { get; set; } = string.Empty;
            public int SucursalId { get; set; }
            public string? TextoManual { get; set; }
            public string TextoCorto =>
                !string.IsNullOrWhiteSpace(TextoManual)
                    ? TextoManual
                    : string.IsNullOrWhiteSpace(Correo)
                        ? NombreCompleto
                        : $"{NombreCompleto} - {Correo}";
            public string Texto =>
                !string.IsNullOrWhiteSpace(TextoManual)
                    ? TextoManual
                    :
                string.IsNullOrWhiteSpace(Correo)
                    ? $"{NombreCompleto} - {Puesto} ({Sucursal})"
                    : $"{NombreCompleto} - {Correo} - {Puesto} ({Sucursal})";
        }
    }
}
