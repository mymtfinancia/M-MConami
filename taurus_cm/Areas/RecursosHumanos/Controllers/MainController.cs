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
            ViewBag.TiposSubsidios = await _context.TiposSubsidios
                .AsNoTracking()
                .Where(x => x.Activo)
                .OrderBy(x => x.Nombre)
                .ToListAsync();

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

            var empleadoIds = empleados.Select(x => x.Id).ToList();
            var fechaHoy = DateTime.Today;
            var subsidiosActivosLista = empleadoIds.Count == 0
                ? new List<SubsidioEmpleadoListadoItem>()
                : await _context.SubsidiosEmpleado
                    .AsNoTracking()
                    .Where(x => empleadoIds.Contains(x.EmpleadoId)
                        && x.Activo
                        && x.FechaInicio.Date <= fechaHoy
                        && x.FechaFin.Date >= fechaHoy)
                    .GroupJoin(
                        _context.TiposSubsidios.AsNoTracking(),
                        subsidio => subsidio.TipoSubsidioId,
                        tipo => tipo.Id,
                        (subsidio, tipos) => new { subsidio, tipo = tipos.FirstOrDefault() })
                    .Select(x => new SubsidioEmpleadoListadoItem
                    {
                        EmpleadoId = x.subsidio.EmpleadoId,
                        Tipo = x.tipo != null ? x.tipo.Nombre : "Tipo " + x.subsidio.TipoSubsidioId,
                        FechaInicio = x.subsidio.FechaInicio,
                        FechaFin = x.subsidio.FechaFin
                    })
                    .ToListAsync();

            var subsidiosActivos = subsidiosActivosLista
                .GroupBy(x => x.EmpleadoId)
                .ToDictionary(
                    g => g.Key,
                    g => g
                        .OrderByDescending(x => x.FechaFin)
                        .ThenByDescending(x => x.FechaInicio)
                        .First());

            var filas = empleados
                .Select(x =>
                {
                    subsidiosActivos.TryGetValue(x.Id, out var subsidioActivo);

                    return new MainEmpleadoListadoViewModel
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
                                : "N/A",
                        TieneSubsidioActivo = subsidioActivo != null,
                        SubsidioTipo = subsidioActivo?.Tipo ?? string.Empty,
                        SubsidioFechaInicio = subsidioActivo?.FechaInicio,
                        SubsidioFechaFin = subsidioActivo?.FechaFin
                    };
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

        [HttpGet]
        [SecurityFilter("Index")]
        public async Task<IActionResult> SolicitudesVacacionesEmpleado(int empleadoId)
        {
            if (empleadoId <= 0)
                return Json(new { success = false, message = "Colaborador inválido." });

            const string sql = @"
                SELECT
                    SV.Id,
                    SV.FechaSolicitud,
                    SV.FechaInicio,
                    SV.FechaFin,
                    SV.DiasSolicitados,
                    (
                        SELECT ISNULL(SUM(VE.SaldoDias), 0)
                        FROM RH.VacacionEmpleado VE
                        WHERE VE.EmpleadoId = SV.EmpleadoId
                    ) AS SaldoDias,
                    EPR.Codigo AS EstadoCodigo,
                    EPR.Nombre AS EstadoNombre,
                    SV.ObservacionEmpleado,
                    SV.ObservacionRevision,
                    SV.FechaResolucion
                FROM RH.SolicitudVacacion SV
                INNER JOIN RH.EstadoProcesoRH EPR ON EPR.Id = SV.EstadoProcesoId
                WHERE SV.EmpleadoId = @EmpleadoId
                  AND EPR.Codigo = 'APROBADO'
                ORDER BY SV.FechaSolicitud ASC, SV.Id ASC";

            var solicitudes = await _context.SqlQueryAsync<SolicitudVacacionEmpleadoViewModel>(
                sql,
                new object[] { new SqlParameter("@EmpleadoId", empleadoId) });

            return Json(new { success = true, data = solicitudes });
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

        [HttpGet]
        [SecurityFilter("Index")]
        public async Task<IActionResult> ObtenerSubsidiosEmpleado(int empleadoId)
        {
            var empleado = await _context.EmpleadosV
                .AsNoTracking()
                .Where(x => x.Id == empleadoId)
                .Select(x => new
                {
                    x.Id,
                    Nombre = ((x.Nombres ?? "") + " " + (x.Apellidos ?? "")).Trim(),
                    x.CodigoEmpleado
                })
                .FirstOrDefaultAsync();

            if (empleado == null)
                return Json(new { success = false, message = "No se encontro el colaborador seleccionado." });

            var tiposSubsidios = await _context.TiposSubsidios
                .AsNoTracking()
                .ToDictionaryAsync(x => x.Id, x => x.Nombre ?? $"Tipo {x.Id}");

            var subsidiosData = await _context.SubsidiosEmpleado
                .AsNoTracking()
                .Where(x => x.EmpleadoId == empleadoId)
                .OrderByDescending(x => x.Activo)
                .ThenByDescending(x => x.FechaInicio)
                .ToListAsync();

            var subsidios = subsidiosData
                .Select(x => new
                {
                    x.Id,
                    x.EmpleadoId,
                    x.TipoSubsidioId,
                    TipoSubsidioNombre = tiposSubsidios.TryGetValue(x.TipoSubsidioId, out var tipoNombre)
                        ? tipoNombre
                        : $"Tipo {x.TipoSubsidioId}",
                    FechaInicio = x.FechaInicio.ToString("yyyy-MM-dd"),
                    FechaFin = x.FechaFin.ToString("yyyy-MM-dd"),
                    x.Observacion,
                    x.Activo
                })
                .ToList();

            return Json(new
            {
                success = true,
                empleado,
                subsidios,
                puedeEditar = PuedeEditarRecurso(),
                puedeEliminar = PuedeEliminarRecurso()
            });
        }

        [HttpPost]
        [SecurityFilter("Index")]
        public async Task<IActionResult> GuardarSubsidioEmpleado([FromBody] SubsidioEmpleadoFormViewModel vm)
        {
            try
            {
                if (!PuedeEditarRecurso())
                    return JsonPermisoDenegado("crear o editar subsidios");

                if (vm == null)
                    return Json(new { success = false, message = "La informacion del subsidio es requerida." });

                if (vm.EmpleadoId <= 0)
                    return Json(new { success = false, message = "Debe seleccionar un colaborador valido." });

                if (vm.TipoSubsidioId <= 0)
                    return Json(new { success = false, message = "Debe indicar el tipo de subsidio." });

                var tipoSubsidioValido = await _context.TiposSubsidios
                    .AsNoTracking()
                    .AnyAsync(x => x.Id == vm.TipoSubsidioId && x.Activo);

                if (!tipoSubsidioValido)
                    return Json(new { success = false, message = "Debe seleccionar un tipo de subsidio activo." });

                if (vm.FechaInicio == default || vm.FechaFin == default)
                    return Json(new { success = false, message = "Debe indicar fecha de inicio y fecha fin." });

                if (vm.FechaFin.Date < vm.FechaInicio.Date)
                    return Json(new { success = false, message = "La fecha fin no puede ser menor que la fecha inicio." });

                var existeEmpleado = await _context.Empleados
                    .AsNoTracking()
                    .AnyAsync(x => x.Id == vm.EmpleadoId);

                if (!existeEmpleado)
                    return Json(new { success = false, message = "No se encontro el colaborador seleccionado." });

                SubsidiosEmpleado subsidio;

                if (vm.Id > 0)
                {
                    subsidio = await _context.SubsidiosEmpleado
                        .FirstOrDefaultAsync(x => x.Id == vm.Id && x.EmpleadoId == vm.EmpleadoId);

                    if (subsidio == null)
                        return Json(new { success = false, message = "No se encontro el subsidio seleccionado." });

                    subsidio.TipoSubsidioId = vm.TipoSubsidioId;
                    subsidio.FechaInicio = vm.FechaInicio.Date;
                    subsidio.FechaFin = vm.FechaFin.Date;
                    subsidio.Observacion = string.IsNullOrWhiteSpace(vm.Observacion) ? null : vm.Observacion.Trim();
                    subsidio.ModificadoPor = _userLoggedId;
                    subsidio.ModificadoEn = DateTime.Now;
                }
                else
                {
                    subsidio = new SubsidiosEmpleado
                    {
                        EmpleadoId = vm.EmpleadoId,
                        TipoSubsidioId = vm.TipoSubsidioId,
                        FechaInicio = vm.FechaInicio.Date,
                        FechaFin = vm.FechaFin.Date,
                        Observacion = string.IsNullOrWhiteSpace(vm.Observacion) ? null : vm.Observacion.Trim(),
                        Activo = true,
                        CreadoPor = _userLoggedId,
                        CreadoEn = DateTime.Now
                    };

                    _context.SubsidiosEmpleado.Add(subsidio);
                }

                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Subsidio guardado correctamente." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al guardar subsidio de empleado.");
                return Json(new { success = false, message = "No se pudo guardar el subsidio: " + ex.Message });
            }
        }

        [HttpPost]
        [SecurityFilter("Index")]
        public async Task<IActionResult> AnularSubsidioEmpleado(int id)
        {
            try
            {
                if (!PuedeEliminarRecurso())
                    return JsonPermisoDenegado("anular subsidios");

                var subsidio = await _context.SubsidiosEmpleado.FirstOrDefaultAsync(x => x.Id == id);

                if (subsidio == null)
                    return Json(new { success = false, message = "No se encontro el subsidio seleccionado." });

                subsidio.Activo = false;
                subsidio.ModificadoPor = _userLoggedId;
                subsidio.ModificadoEn = DateTime.Now;

                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Subsidio anulado correctamente." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al anular subsidio de empleado.");
                return Json(new { success = false, message = "No se pudo anular el subsidio: " + ex.Message });
            }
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
