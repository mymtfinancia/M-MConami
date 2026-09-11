using DocumentFormat.OpenXml.Spreadsheet;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Models.RecursosHumanos.DTO;
using taurus_cm.Models.RecursosHumanos.ViewModel;
using taurus_cm.Utils;
using taurus_data.Constants;
using taurus_data.Models.Database;
using taurus_data.Models.Vendor;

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
            return View(new List<Empleados>());
        }

        [HttpPost]
        [SecurityFilter("Index")]
        public async Task<IActionResult> EmpleadosTabla(DataTableAjaxRequest dataTableRequest)
        {
            var dataTable = dataTableRequest.GetProcessed();

            var empleados = await _context.EmpleadosV
                .AsNoTracking()
                .Select(x => new
                {
                    x.Id,
                    x.CodigoEmpleado,
                    x.Nombres,
                    x.Apellidos,
                    x.Cedula,
                    x.Correo,
                    x.FechaIngreso,
                    x.EstadoId,
                    x.SucursalTrabajoId,
                    x.Cargo,
                    x.TiempoLaborado
                })
                .ToListAsync();

            var sucursalIds = empleados
                .Where(x => x.SucursalTrabajoId.HasValue)
                .Select(x => x.SucursalTrabajoId!.Value)
                .Distinct()
                .ToList();

            var sucursales = sucursalIds.Count == 0
                ? new Dictionary<int, string>()
                : await _context.Sucursal
                    .AsNoTracking()
                    .Where(x => sucursalIds.Contains(x.Id))
                    .ToDictionaryAsync(x => x.Id, x => x.Nombre ?? "N/A");

            var filas = empleados
                .Select(x => new MainEmpleadoListadoViewModel
                {
                    Id = x.Id,
                    CodigoEmpleado = x.CodigoEmpleado ?? string.Empty,
                    NombreEmpleado = $"{x.Nombres} {x.Apellidos}".Trim(),
                    Cedula = x.Cedula ?? string.Empty,
                    Correo = x.Correo ?? string.Empty,
                    TiempoLaborado = x.TiempoLaborado ?? string.Empty,
                    FechaIngreso = x.FechaIngreso,
                    EstadoId = x.EstadoId,
                    EstadoNombre = x.EstadoId switch
                    {
                        1 => "Creado",
                        2 => "Activo",
                        3 => "Inactivo",
                        _ => "Otro"
                    },
                    Cargo = string.IsNullOrWhiteSpace(x.Cargo) ? "N/A" : x.Cargo,
                    Sucursal = x.SucursalTrabajoId.HasValue
                        && sucursales.TryGetValue(x.SucursalTrabajoId.Value, out var sucursal)
                            ? sucursal
                            : "N/A"
                })
                .ToList();

            var totalGlobal = filas.Count;

            if (!string.IsNullOrWhiteSpace(dataTable.Search))
            {
                var search = dataTable.Search.Trim();
                filas = filas
                    .Where(x =>
                        x.CodigoEmpleado.Contains(search, StringComparison.OrdinalIgnoreCase)
                        || x.NombreEmpleado.Contains(search, StringComparison.OrdinalIgnoreCase)
                        || x.Cedula.Contains(search, StringComparison.OrdinalIgnoreCase)
                        || x.Correo.Contains(search, StringComparison.OrdinalIgnoreCase)
                        || x.TiempoLaborado.Contains(search, StringComparison.OrdinalIgnoreCase)
                        || x.Sucursal.Contains(search, StringComparison.OrdinalIgnoreCase)
                        || x.Cargo.Contains(search, StringComparison.OrdinalIgnoreCase)
                        || x.EstadoNombre.Contains(search, StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            var totalFiltrado = filas.Count;

            filas = OrdenarEmpleados(filas, dataTable.SortColumnName, dataTable.SortAscending);

            var data = filas
                .Skip(dataTable.Start)
                .Take(dataTable.Length)
                .ToList();

            return Json(new DataTableAjaxResult<MainEmpleadoListadoViewModel>
            {
                Draw = dataTable.Draw,
                RecordsTotal = totalGlobal,
                RecordsFiltered = totalFiltrado,
                Data = data
            });
        }

        private static List<MainEmpleadoListadoViewModel> OrdenarEmpleados(
            List<MainEmpleadoListadoViewModel> filas,
            string sortColumn,
            bool ascending)
        {
            IOrderedEnumerable<MainEmpleadoListadoViewModel> ordenado = (sortColumn ?? string.Empty).ToLowerInvariant() switch
            {
                "codigoempleado" => ascending ? filas.OrderBy(x => x.CodigoEmpleado) : filas.OrderByDescending(x => x.CodigoEmpleado),
                "nombreempleado" => ascending ? filas.OrderBy(x => x.NombreEmpleado) : filas.OrderByDescending(x => x.NombreEmpleado),
                "tiempolaborado" => ascending ? filas.OrderBy(x => x.TiempoLaborado) : filas.OrderByDescending(x => x.TiempoLaborado),
                "cedula" => ascending ? filas.OrderBy(x => x.Cedula) : filas.OrderByDescending(x => x.Cedula),
                "sucursal" => ascending ? filas.OrderBy(x => x.Sucursal) : filas.OrderByDescending(x => x.Sucursal),
                "cargo" => ascending ? filas.OrderBy(x => x.Cargo) : filas.OrderByDescending(x => x.Cargo),
                "fechaingreso" => ascending ? filas.OrderBy(x => x.FechaIngreso) : filas.OrderByDescending(x => x.FechaIngreso),
                "estadonombre" => ascending ? filas.OrderBy(x => x.EstadoNombre) : filas.OrderByDescending(x => x.EstadoNombre),
                _ => ascending ? filas.OrderBy(x => x.Id) : filas.OrderByDescending(x => x.Id)
            };

            return ordenado.ToList();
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

            ViewBag.PuedeAdministrarExclusionPrestamos = await PuedeAdministrarExclusionPrestamosAsync();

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

        private async Task<bool> PuedeAdministrarExclusionPrestamosAsync()
        {
            var userId = _userLoggedId.ToString().ToLower();

            var puesto = await _context.DatosGeneralesColaborador
                .AsNoTracking()
                .Where(x => x.UserId.ToLower() == userId)
                .Select(x => (int?)x.Puesto)
                .FirstOrDefaultAsync();

            return puesto == (int)EnumPuestos.GerenteGeneral
                || puesto == (int)EnumPuestos.SuperAdministrador;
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
            empleado.PeriodoPrueba = empleadoSPDto.PeriodoPrueba;
            empleado.ViaticoExtra = empleadoSPDto.ViaticoExtra ?? 0;

            if (await PuedeAdministrarExclusionPrestamosAsync())
                empleado.ExcluirPrestamos = empleadoSPDto.ExcluirPrestamos;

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
                if (EsSolicitudAjax())
                    return Json(new { success = false, message = "No tienes permiso para activar colaboradores." });

                TempData["error"] = "No tienes permiso para activar colaboradores.";
                return RedirectToAction("Index");
            }

            var empleado = await _context.Empleados.FindAsync(id);

            if (empleado == null)
            {
                if (EsSolicitudAjax())
                    return Json(new { success = false, message = $"No se encontro el empleado con ID {id}." });

                throw new KeyNotFoundException($"No se encontró el empleado con ID {id}");
            }

            //empleado activo
            empleado.EstadoId = 2;

            empleado.ModificadoPorId = this._userLoggedId;
            empleado.ModificadoEn = DateTime.Now;

            await _context.SaveChangesAsync();

            if (EsSolicitudAjax())
                return Json(new { success = true, message = "Colaborador activado correctamente." });

            return RedirectToAction("Index");
        }
        [HttpPost]
        [SecurityFilter("Index")]
        public async Task<IActionResult> DesactivarEmpleado(int id)
        {
            if (!PuedeEliminarRecurso())
            {
                if (EsSolicitudAjax())
                    return Json(new { success = false, message = "No tienes permiso para desactivar colaboradores." });

                TempData["error"] = "No tienes permiso para desactivar colaboradores.";
                return RedirectToAction("Index");
            }

            var empleado = await _context.Empleados.FindAsync(id);

            if (empleado == null)
            {
                if (EsSolicitudAjax())
                    return Json(new { success = false, message = $"No se encontro el empleado con ID {id}." });

                throw new KeyNotFoundException($"No se encontró el empleado con ID {id}");
            }

            //empleado desactivado
            empleado.EstadoId = 3;

            empleado.ModificadoPorId = this._userLoggedId;
            empleado.ModificadoEn = DateTime.Now;

            await _context.SaveChangesAsync();

            if (EsSolicitudAjax())
                return Json(new { success = true, message = "Colaborador inactivado correctamente." });

            return RedirectToAction("Index");
        }

        private bool EsSolicitudAjax()
        {
            return string.Equals(
                Request.Headers["X-Requested-With"],
                "XMLHttpRequest",
                StringComparison.OrdinalIgnoreCase);
        }
        [SecurityFilter("Index")]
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

        [HttpGet]
        [SecurityFilter("Index")]
        public async Task<IActionResult> Contrato(int id)
        {
            var empleado = await _context.EmpleadosV
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == id);

            if (empleado == null)
                return NotFound();

            var institucion = await _context.DatosInstitucion
                .AsNoTracking()
                .Select(x => new
                {
                    x.Nombre,
                    x.TelefonoSucursal,
                    x.Celular,
                    x.Logo
                })
                .FirstOrDefaultAsync();

            var fechaContrato = empleado.FechaContratacion == default
                ? empleado.FechaIngreso
                : empleado.FechaContratacion;

            var salarioLetras = ConvertirMontoALetras(empleado.SalarioBase);

            var modelo = new ContratoEmpleadoViewModel
            {
                EmpleadoId = empleado.Id,
                EmpresaNombre = institucion?.Nombre ?? "M&M T-Financia",
                EmpresaTelefono = string.IsNullOrWhiteSpace(institucion?.TelefonoSucursal)
                    ? institucion?.Celular ?? string.Empty
                    : institucion.TelefonoSucursal,
                EmpresaLogoDataUri = institucion?.Logo != null && institucion.Logo.Length > 0
                    ? $"data:image/png;base64,{Convert.ToBase64String(institucion.Logo)}"
                    : string.Empty,
                NombreEmpleado = empleado.NombreCompleto ?? $"{empleado.Nombres} {empleado.Apellidos}".Trim(),
                CedulaEmpleado = empleado.Cedula ?? string.Empty,
                EstadoCivilEmpleado = empleado.EstadoCivil ?? "N/A",
                ProfesionEmpleado = empleado.Profecion ?? "N/A",
                CargoEmpleado = empleado.Cargo ?? "N/A",
                SalarioBase = empleado.SalarioBase,
                SalarioLetras = salarioLetras,
                FechaContrato = fechaContrato
            };

            return View(modelo);
        }

        private static string ConvertirMontoALetras(decimal monto)
        {
            var entero = (long)Math.Floor(monto);
            var centavos = (int)Math.Round((monto - entero) * 100, 0);
            if (centavos == 100)
            {
                entero += 1;
                centavos = 0;
            }

            return $"{NumeroALetras(entero)} cordobas con {centavos:00}/100";
        }

        private static string NumeroALetras(long numero)
        {
            if (numero == 0)
                return "cero";

            if (numero < 0)
                return "menos " + NumeroALetras(Math.Abs(numero));

            string[] unidades =
            {
                "", "uno", "dos", "tres", "cuatro", "cinco", "seis", "siete", "ocho", "nueve",
                "diez", "once", "doce", "trece", "catorce", "quince", "dieciseis", "diecisiete", "dieciocho", "diecinueve",
                "veinte", "veintiuno", "veintidos", "veintitres", "veinticuatro", "veinticinco", "veintiseis", "veintisiete", "veintiocho", "veintinueve"
            };

            string[] decenas = { "", "", "veinte", "treinta", "cuarenta", "cincuenta", "sesenta", "setenta", "ochenta", "noventa" };
            string[] centenas = { "", "ciento", "doscientos", "trescientos", "cuatrocientos", "quinientos", "seiscientos", "setecientos", "ochocientos", "novecientos" };

            string MenorMil(long valor)
            {
                if (valor == 0)
                    return "";
                if (valor == 100)
                    return "cien";
                if (valor < 30)
                    return unidades[valor];
                if (valor < 100)
                {
                    var decena = valor / 10;
                    var unidad = valor % 10;
                    return unidad == 0 ? decenas[decena] : $"{decenas[decena]} y {unidades[unidad]}";
                }

                var centena = valor / 100;
                var resto = valor % 100;
                return resto == 0 ? centenas[centena] : $"{centenas[centena]} {MenorMil(resto)}";
            }

            if (numero < 1000)
                return MenorMil(numero);

            if (numero < 1000000)
            {
                var miles = numero / 1000;
                var resto = numero % 1000;
                var textoMiles = miles == 1 ? "mil" : $"{MenorMil(miles)} mil";
                return resto == 0 ? textoMiles : $"{textoMiles} {MenorMil(resto)}";
            }

            var millones = numero / 1000000;
            var restante = numero % 1000000;
            var textoMillones = millones == 1 ? "un millon" : $"{NumeroALetras(millones)} millones";
            return restante == 0 ? textoMillones : $"{textoMillones} {NumeroALetras(restante)}";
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
