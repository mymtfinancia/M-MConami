using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Globalization;
using System.Text.Json;
using taurus_cm.Models.RecursosHumanos.ViewModel;
using taurus_data.Constants;
using taurus_data.Interfaces;
using taurus_data.Models.Database;
using taurus_data.Models.Vendor;

namespace taurus_cm.DataAccess.RecursosHumanos
{
    public class VacacionesDataAccess
    {
        private readonly credit_managerContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IApplicationUser _applicationUser;

        public VacacionesDataAccess(
            credit_managerContext context,
            IHttpContextAccessor httpContextAccessor,
            IApplicationUser applicationUser)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
            _applicationUser = applicationUser;
        }

        public async Task<VacacionesIndexViewModel> ObtenerInicioAsync(int? sucursalId = null)
        {
            var usuario = ObtenerUsuarioActual();
            var empleadoActual = await ObtenerEmpleadoActualAsync();

            var empleadoIdsVisibles = await ObtenerEmpleadoIdsVisiblesAsync();
            var resumenSolicitudes = await ObtenerSolicitudesPorEmpleadosAgrupadasAsync(empleadoIdsVisibles);
            var sucursalesVisibles = await ObtenerSucursalesVisiblesAsync(empleadoIdsVisibles);

            var modelo = new VacacionesIndexViewModel
            {
                PuedeCrearSolicitud = empleadoActual != null || PuedeGestionarSolicitudes(usuario.IdPuesto),
                PuedeVerBandeja = PuedeVerBandejaSolicitudes(usuario.IdPuesto),
                PuedeSeleccionarEmpleado = PuedeGestionarSolicitudes(usuario.IdPuesto),
                EmpleadoActualId = empleadoActual?.Id,
                SucursalId = sucursalId,
                Sucursales = sucursalesVisibles,
                DiasFeriadosNacionales = await ObtenerDiasFeriadosNacionalesActivosAsync()
            };

            if (empleadoIdsVisibles.Count > 0)
            {
                var empleados = await _context.Empleados
                    .Include(x => x.Cargo)
                    .AsNoTracking()
                    .Where(x => empleadoIdsVisibles.Contains(x.Id)
                        && (!sucursalId.HasValue || sucursalId.Value <= 0 || x.SucursalTrabajoId == sucursalId.Value))
                    .Select(x => new
                    {
                        x.Id,
                        x.CodigoEmpleado,
                        x.Nombres,
                        x.Apellidos,
                        Cargo = x.Cargo != null ? x.Cargo.Nombre : null,
                        x.SucursalTrabajoId,
                        x.FechaIngreso
                    })
                    .ToListAsync();

                var saldos = await _context.VacacionEmpleado
                    .AsNoTracking()
                    .Where(x => empleadoIdsVisibles.Contains(x.EmpleadoId))
                    .GroupBy(x => x.EmpleadoId)
                    .Select(x => new
                    {
                        EmpleadoId = x.Key,
                        SaldoDisponible = x.Sum(y => y.SaldoDias ?? 0),
                        DiasGanados = x.Sum(y => y.DiasGanados),
                        DiasTomados = x.Sum(y => y.DiasTomados)
                    })
                    .ToDictionaryAsync(x => x.EmpleadoId, x => x);

                var diasGanadosDiarios = await _context.VacacionMovimiento
                    .AsNoTracking()
                    .Where(x => x.TipoMovimiento == "GANADO_DIARIO"
                        && ((x.EmpleadoId.HasValue && empleadoIdsVisibles.Contains(x.EmpleadoId.Value))
                            || empleadoIdsVisibles.Contains(x.VacacionEmpleado.EmpleadoId)))
                    .GroupBy(x => x.EmpleadoId ?? x.VacacionEmpleado.EmpleadoId)
                    .Select(x => new
                    {
                        EmpleadoId = x.Key,
                        DiasGanados = x.Sum(y => y.Dias)
                    })
                    .ToDictionaryAsync(x => x.EmpleadoId, x => x.DiasGanados);

                var sucursalesIds = empleados
                    .Where(x => x.SucursalTrabajoId.HasValue)
                    .Select(x => x.SucursalTrabajoId!.Value)
                    .Distinct()
                    .ToList();

                var sucursales = await _context.Sucursal
                    .AsNoTracking()
                    .Where(x => sucursalesIds.Contains(x.Id))
                    .ToDictionaryAsync(x => x.Id, x => x.Nombre);

                modelo.Empleados = empleados
                    .OrderByDescending(x => x.Id == empleadoActual?.Id)
                    .ThenBy(x => x.Nombres)
                    .ThenBy(x => x.Apellidos)
                    .Select(x =>
                    {
                        saldos.TryGetValue(x.Id, out var saldo);
                        diasGanadosDiarios.TryGetValue(x.Id, out var diasGanados);
                        resumenSolicitudes.TryGetValue(x.Id, out var solicitud);

                        return new VacacionEmpleadoListadoViewModel
                        {
                            EmpleadoId = x.Id,
                            NombreEmpleado = $"{x.Nombres} {x.Apellidos}".Trim(),
                            CodigoEmpleado = x.CodigoEmpleado ?? string.Empty,
                            Cargo = x.Cargo ?? "Sin cargo",
                            Sucursal = x.SucursalTrabajoId.HasValue && sucursales.TryGetValue(x.SucursalTrabajoId.Value, out var nombreSucursal)
                                ? nombreSucursal
                                : "Sin sucursal",
                            FechaIngreso = x.FechaIngreso,
                            SaldoDisponible = saldo?.SaldoDisponible ?? 0,
                            DiasGanados = diasGanados,
                            DiasTomados = saldo?.DiasTomados ?? 0,
                            TotalSolicitudes = solicitud?.TotalSolicitudes ?? 0,
                            UltimoEstadoCodigo = solicitud?.UltimoEstadoCodigo ?? string.Empty,
                            UltimoEstadoNombre = solicitud?.UltimoEstadoNombre ?? "Sin solicitudes",
                            EsEmpleadoActual = x.Id == empleadoActual?.Id
                        };
                    })
                    .ToList();
            }

            return modelo;
        }

        public async Task<DataTableAjaxResult<VacacionEmpleadoListadoViewModel>> ObtenerSaldosDatatableAsync(
            DataTableAjaxRequest dataTableRequest,
            int? sucursalId = null)
        {
            var dataTable = dataTableRequest.GetProcessed();
            var modelo = await ObtenerInicioAsync(sucursalId);
            var filas = modelo.Empleados.ToList();
            var totalGlobal = filas.Count;

            if (!string.IsNullOrWhiteSpace(dataTable.Search))
            {
                var search = dataTable.Search.Trim();
                filas = filas
                    .Where(x =>
                        x.NombreEmpleado.Contains(search, StringComparison.OrdinalIgnoreCase)
                        || x.CodigoEmpleado.Contains(search, StringComparison.OrdinalIgnoreCase)
                        || x.Cargo.Contains(search, StringComparison.OrdinalIgnoreCase)
                        || x.Sucursal.Contains(search, StringComparison.OrdinalIgnoreCase)
                        || x.UltimoEstadoNombre.Contains(search, StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            var totalFiltrado = filas.Count;
            filas = OrdenarSaldosVacaciones(filas, dataTable.SortColumnName, dataTable.SortAscending);

            var data = filas
                .Skip(dataTable.Start)
                .Take(dataTable.Length)
                .ToList();

            return new DataTableAjaxResult<VacacionEmpleadoListadoViewModel>
            {
                Draw = dataTable.Draw,
                RecordsTotal = totalGlobal,
                RecordsFiltered = totalFiltrado,
                Data = data
            };
        }

        public async Task<List<VacacionEmpleadoListadoViewModel>> ObtenerSaldosExcelAsync(int? sucursalId = null)
        {
            var modelo = await ObtenerInicioAsync(sucursalId);
            return modelo.Empleados
                .OrderBy(x => x.Sucursal)
                .ThenBy(x => x.NombreEmpleado)
                .ToList();
        }

        public async Task<List<VacacionEmpleadoListadoViewModel>> ObtenerTopSaldosAltosAsync(int? sucursalId = null)
        {
            var modelo = await ObtenerInicioAsync(sucursalId);
            return modelo.TopSaldosAltos;
        }

        public async Task<List<DiaFeriadoNacionalVacacionesViewModel>> ObtenerDiasFeriadosNacionalesActivosAsync()
        {
            return await _context.DiasFeriadosNacionales
                .AsNoTracking()
                .Where(x => x.Activo)
                .OrderBy(x => x.Mes)
                .ThenBy(x => x.Dia)
                .Select(x => new DiaFeriadoNacionalVacacionesViewModel
                {
                    Mes = x.Mes,
                    Dia = x.Dia,
                    Nombre = x.Nombre
                })
                .ToListAsync();
        }

        public async Task<VacacionesBandejaViewModel> ObtenerBandejaAsync(int? empleadoId = null)
        {
            var usuario = ObtenerUsuarioActual();

            if (!PuedeVerBandejaSolicitudes(usuario.IdPuesto))
                throw new UnauthorizedAccessException("No tienes permisos para ver solicitudes de vacaciones.");

            var empleadoIdsVisibles = await ObtenerEmpleadoIdsVisiblesAsync();

            if (empleadoId.HasValue && empleadoId.Value > 0)
            {
                if (!empleadoIdsVisibles.Contains(empleadoId.Value))
                    throw new UnauthorizedAccessException("No tienes permisos para gestionar solicitudes de este colaborador.");

                empleadoIdsVisibles = new HashSet<int> { empleadoId.Value };
            }

            var solicitudes = await ObtenerSolicitudesPorEmpleadosAsync(empleadoIdsVisibles);
            var puedeGestionar = PuedeGestionarSolicitudes(usuario.IdPuesto);

            if (usuario.IdPuesto == (int)EnumPuestos.Cajero)
            {
                solicitudes = solicitudes
                    .Where(x => string.Equals(x.EstadoCodigo, "APROBADO", StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            string empleadoFiltroNombre = string.Empty;

            if (empleadoId.HasValue && empleadoId.Value > 0)
            {
                empleadoFiltroNombre = await _context.Empleados
                    .AsNoTracking()
                    .Where(x => x.Id == empleadoId.Value)
                    .Select(x => ((x.Nombres ?? "") + " " + (x.Apellidos ?? "")).Trim())
                    .FirstOrDefaultAsync() ?? string.Empty;
            }

            return new VacacionesBandejaViewModel
            {
                PuedeGestionar = puedeGestionar,
                PuedeDescargarComprobante = puedeGestionar || usuario.IdPuesto == (int)EnumPuestos.Cajero,
                Solicitudes = solicitudes,
                EmpleadoFiltroId = empleadoId,
                EmpleadoFiltroNombre = empleadoFiltroNombre
            };
        }

        public async Task<VacacionesCargaInicialViewModel> ObtenerCargaInicialAsync(int? anio = null)
        {
            var usuario = ObtenerUsuarioActual();

            if (!PuedeGestionarSolicitudes(usuario.IdPuesto))
                throw new UnauthorizedAccessException("No tienes permisos para cargar saldos iniciales de vacaciones.");

            var anioConsulta = anio.GetValueOrDefault(DateTime.Today.Year);
            var referencia = $"SALDO-INICIAL-{anioConsulta}";
            var empleadoIdsVisibles = await ObtenerEmpleadoIdsVisiblesAsync();

            var empleados = await _context.Empleados
                .Include(x => x.Cargo)
                .AsNoTracking()
                .Where(x => empleadoIdsVisibles.Contains(x.Id) && x.EstadoId == 2)
                .Select(x => new
                {
                    x.Id,
                    x.CodigoEmpleado,
                    x.Nombres,
                    x.Apellidos,
                    Cargo = x.Cargo != null ? x.Cargo.Nombre : null,
                    x.SucursalTrabajoId
                })
                .ToListAsync();

            var sucursalIds = empleados
                .Where(x => x.SucursalTrabajoId.HasValue)
                .Select(x => x.SucursalTrabajoId!.Value)
                .Distinct()
                .ToList();

            var sucursales = await _context.Sucursal
                .AsNoTracking()
                .Where(x => sucursalIds.Contains(x.Id))
                .ToDictionaryAsync(x => x.Id, x => x.Nombre);

            var saldos = await _context.VacacionEmpleado
                .AsNoTracking()
                .Where(x => empleadoIdsVisibles.Contains(x.EmpleadoId) && x.Anio == anioConsulta)
                .Select(x => new
                {
                    x.Id,
                    x.EmpleadoId,
                    SaldoActual = x.SaldoDias ?? 0
                })
                .ToListAsync();

            var vacacionEmpleadoIds = saldos.Select(x => x.Id).ToList();

            var cargasIniciales = await _context.VacacionMovimiento
                .AsNoTracking()
                .Where(x => vacacionEmpleadoIds.Contains(x.VacacionEmpleadoId)
                    && x.TipoMovimiento == "SALDO_INICIAL"
                    && x.Referencia == referencia)
                .GroupBy(x => x.VacacionEmpleadoId)
                .Select(x => new
                {
                    VacacionEmpleadoId = x.Key,
                    Dias = x.Sum(y => y.Dias),
                    Fecha = x.Max(y => y.CreadoEn)
                })
                .ToDictionaryAsync(x => x.VacacionEmpleadoId, x => x);

            var saldoPorEmpleado = saldos.ToDictionary(x => x.EmpleadoId, x => x);

            return new VacacionesCargaInicialViewModel
            {
                Anio = anioConsulta,
                Empleados = empleados
                    .OrderBy(x => sucursales.TryGetValue(x.SucursalTrabajoId ?? 0, out var sucursal) ? sucursal : string.Empty)
                    .ThenBy(x => x.Nombres)
                    .ThenBy(x => x.Apellidos)
                    .Select(x =>
                    {
                        saldoPorEmpleado.TryGetValue(x.Id, out var saldo);
                        var tieneCarga = false;
                        decimal? diasCargaInicial = null;
                        DateTime? fechaCargaInicial = null;

                        if (saldo != null && cargasIniciales.TryGetValue(saldo.Id, out var cargaInicial))
                        {
                            tieneCarga = true;
                            diasCargaInicial = cargaInicial.Dias;
                            fechaCargaInicial = cargaInicial.Fecha;
                        }

                        return new VacacionCargaInicialEmpleadoViewModel
                        {
                            EmpleadoId = x.Id,
                            CodigoEmpleado = x.CodigoEmpleado ?? string.Empty,
                            NombreEmpleado = $"{x.Nombres} {x.Apellidos}".Trim(),
                            Cargo = x.Cargo ?? "Sin cargo",
                            Sucursal = x.SucursalTrabajoId.HasValue && sucursales.TryGetValue(x.SucursalTrabajoId.Value, out var nombreSucursal)
                                ? nombreSucursal
                                : "Sin sucursal",
                            SaldoActual = saldo?.SaldoActual ?? 0,
                            TieneCargaInicial = tieneCarga,
                            DiasCargaInicial = diasCargaInicial,
                            FechaCargaInicial = fechaCargaInicial
                        };
                    })
                    .ToList()
            };
        }

        public async Task CargarSaldoInicialAsync(int empleadoId, int anio, decimal dias, Guid usuarioId, string? observacion)
        {
            var usuario = ObtenerUsuarioActual();

            if (!PuedeGestionarSolicitudes(usuario.IdPuesto))
                throw new UnauthorizedAccessException("No tienes permisos para cargar saldos iniciales de vacaciones.");

            if (empleadoId <= 0)
                throw new InvalidOperationException("Debes seleccionar un colaborador.");

            if (anio <= 0)
                throw new InvalidOperationException("El año es requerido.");

            if (dias <= 0)
                throw new InvalidOperationException("Los días de saldo inicial deben ser mayores a cero.");

            if (!await PuedeVerEmpleadoAsync(empleadoId))
                throw new UnauthorizedAccessException("No tienes permisos para cargar saldo inicial a este colaborador.");

            var referencia = $"SALDO-INICIAL-{anio}";
            var existeCargaInicial = await _context.VacacionMovimiento
                .Include(x => x.VacacionEmpleado)
                .AsNoTracking()
                .AnyAsync(x => x.VacacionEmpleado.EmpleadoId == empleadoId
                    && x.VacacionEmpleado.Anio == anio
                    && x.TipoMovimiento == "SALDO_INICIAL"
                    && x.Referencia == referencia);

            if (existeCargaInicial)
                throw new InvalidOperationException("Este colaborador ya tiene carga inicial para el año seleccionado.");

            await _context.Database.ExecuteSqlInterpolatedAsync($@"
                EXEC RH.sp_CargarSaldoInicialVacacion
                    @EmpleadoId = {empleadoId},
                    @Anio = {anio},
                    @Dias = {dias},
                    @UsuarioId = {usuarioId},
                    @Observacion = {observacion}");
        }

        public async Task<VacacionesControlMensualViewModel> ObtenerControlMensualAsync(int? anio = null, int? mes = null, int? sucursalId = null)
        {
            var usuario = ObtenerUsuarioActual();

            if (!PuedeGestionarSolicitudes(usuario.IdPuesto))
                throw new UnauthorizedAccessException("No tienes permisos para consultar el control mensual de vacaciones.");

            var fecha = DateTime.Today;
            var anioConsulta = anio.GetValueOrDefault(fecha.Year);
            var mesConsulta = mes.GetValueOrDefault(fecha.Month);
            var inicioMes = new DateTime(anioConsulta, mesConsulta, 1);
            var finMes = inicioMes.AddMonths(1).AddDays(-1);

            var empleadoIdsVisibles = await ObtenerEmpleadoIdsVisiblesAsync();

            var empleadosBase = await _context.Empleados
                .Include(x => x.Cargo)
                .AsNoTracking()
                .Where(x => empleadoIdsVisibles.Contains(x.Id) && x.EstadoId == 2)
                .Select(x => new
                {
                    x.Id,
                    x.CodigoEmpleado,
                    x.Nombres,
                    x.Apellidos,
                    Cargo = x.Cargo != null ? x.Cargo.Nombre : null,
                    x.SucursalTrabajoId
                })
                .ToListAsync();

            var sucursalIds = empleadosBase
                .Where(x => x.SucursalTrabajoId.HasValue)
                .Select(x => x.SucursalTrabajoId!.Value)
                .Distinct()
                .ToList();

            var sucursales = await _context.Sucursal
                .AsNoTracking()
                .Where(x => sucursalIds.Contains(x.Id))
                .Select(x => new SucursalFiltroVacacionesViewModel
                {
                    Id = x.Id,
                    Nombre = x.Nombre
                })
                .OrderBy(x => x.Nombre)
                .ToListAsync();

            if (sucursalId.HasValue && sucursalId.Value > 0)
            {
                empleadosBase = empleadosBase
                    .Where(x => x.SucursalTrabajoId == sucursalId.Value)
                    .ToList();
            }

            var empleadosIds = empleadosBase.Select(x => x.Id).ToList();

            var saldos = await _context.VacacionEmpleado
                .AsNoTracking()
                .Where(x => empleadosIds.Contains(x.EmpleadoId))
                .GroupBy(x => x.EmpleadoId)
                .Select(x => new
                {
                    EmpleadoId = x.Key,
                    Saldo = x.Sum(y => y.SaldoDias ?? 0)
                })
                .ToDictionaryAsync(x => x.EmpleadoId, x => x.Saldo);

            var movimientosMes = await _context.VacacionMovimiento
                .AsNoTracking()
                .Where(x => x.EmpleadoId.HasValue
                    && empleadosIds.Contains(x.EmpleadoId.Value)
                    && x.FechaMovimiento >= inicioMes
                    && x.FechaMovimiento <= finMes)
                .GroupBy(x => x.EmpleadoId!.Value)
                .Select(x => new
                {
                    EmpleadoId = x.Key,
                    Recibidos = x.Sum(y => y.TipoMovimiento == "GANADO_DIARIO" || y.TipoMovimiento == "AJUSTE_CIERRE" || y.TipoMovimiento == "AJUSTE_MANUAL" ? y.Dias : 0),
                    Tomados = x.Sum(y => y.TipoMovimiento == "TOMADO" ? y.Dias : 0)
                })
                .ToDictionaryAsync(x => x.EmpleadoId, x => x);

            var solicitudesMes = (await ObtenerSolicitudesRawAsync())
                .Where(x => empleadosIds.Contains(x.EmpleadoId)
                    && x.FechaInicio <= finMes
                    && x.FechaFin >= inicioMes)
                .GroupBy(x => x.EmpleadoId)
                .ToDictionary(x => x.Key, x => x.Sum(y => y.DiasSolicitados));

            var sucursalDic = sucursales.ToDictionary(x => x.Id, x => x.Nombre);

            return new VacacionesControlMensualViewModel
            {
                Anio = anioConsulta,
                Mes = mesConsulta,
                SucursalId = sucursalId,
                NombreMes = inicioMes.ToString("MMMM yyyy", new CultureInfo("es-NI")).ToUpperInvariant(),
                Sucursales = sucursales,
                Filas = empleadosBase
                    .OrderBy(x => sucursalDic.TryGetValue(x.SucursalTrabajoId ?? 0, out var s) ? s : string.Empty)
                    .ThenBy(x => x.Nombres)
                    .ThenBy(x => x.Apellidos)
                    .Select(x =>
                    {
                        movimientosMes.TryGetValue(x.Id, out var movimiento);
                        solicitudesMes.TryGetValue(x.Id, out var solicitado);
                        saldos.TryGetValue(x.Id, out var saldo);

                        return new VacacionesControlMensualFilaViewModel
                        {
                            EmpleadoId = x.Id,
                            CodigoEmpleado = x.CodigoEmpleado ?? string.Empty,
                            NombreEmpleado = $"{x.Nombres} {x.Apellidos}".Trim(),
                            Cargo = x.Cargo ?? "Sin cargo",
                            Sucursal = x.SucursalTrabajoId.HasValue && sucursalDic.TryGetValue(x.SucursalTrabajoId.Value, out var sucursal)
                                ? sucursal
                                : "Sin sucursal",
                            DiasRecibidos = movimiento?.Recibidos ?? 0,
                            DiasSolicitados = solicitado,
                            DiasTomados = movimiento?.Tomados ?? 0,
                            SaldoDisponible = saldo
                        };
                    })
                    .ToList()
            };
        }

        public async Task<VacacionEmpleadoDetalleViewModel?> ObtenerDetalleEmpleadoAsync(int empleadoId)
        {
            if (!await PuedeVerEmpleadoAsync(empleadoId))
                throw new UnauthorizedAccessException("No tienes permisos para ver el detalle de vacaciones de este colaborador.");

            return await ConstruirDetalleEmpleadoAsync(empleadoId);
        }

        public async Task CrearSolicitudAsync(
            int? empleadoId,
            DateTime fechaInicio,
            DateTime fechaFin,
            string? observacionEmpleado,
            Guid usuarioId,
            decimal? diasSolicitadosManual,
            string? detalleJson = null)
        {
            var empleadoSeleccionadoId = await ResolverEmpleadoSolicitudAsync(empleadoId);
            var detalle = ConstruirDetalleSolicitudVacacion(detalleJson);

            if (detalle.Rows.Count > 0)
            {
                await _context.Database.ExecuteSqlRawAsync(
                    @"EXEC RH.sp_GuardarSolicitudVacacion
                        @SolicitudVacacionId,
                        @EmpleadoId,
                        @FechaInicio,
                        @FechaFin,
                        @ObservacionEmpleado,
                        @UsuarioId,
                        @MotivoAjuste,
                        @Detalle",
                    new SqlParameter("@SolicitudVacacionId", SqlDbType.Int) { Value = DBNull.Value },
                    new SqlParameter("@EmpleadoId", SqlDbType.Int) { Value = empleadoSeleccionadoId },
                    new SqlParameter("@FechaInicio", SqlDbType.Date) { Value = fechaInicio.Date },
                    new SqlParameter("@FechaFin", SqlDbType.Date) { Value = fechaFin.Date },
                    new SqlParameter("@ObservacionEmpleado", SqlDbType.NVarChar, 500) { Value = (object?)observacionEmpleado ?? DBNull.Value },
                    new SqlParameter("@UsuarioId", SqlDbType.UniqueIdentifier) { Value = usuarioId },
                    new SqlParameter("@MotivoAjuste", SqlDbType.NVarChar, 500) { Value = DBNull.Value },
                    new SqlParameter("@Detalle", SqlDbType.Structured)
                    {
                        TypeName = "RH.SolicitudVacacionDetalleType",
                        Value = detalle
                    });

                return;
            }

            await _context.Database.ExecuteSqlInterpolatedAsync($@"
                EXEC RH.sp_CrearSolicitudVacacion
                    @EmpleadoId = {empleadoSeleccionadoId},
                    @FechaInicio = {fechaInicio.Date},
                    @FechaFin = {fechaFin.Date},
                    @ObservacionEmpleado = {observacionEmpleado},
                    @UsuarioId = {usuarioId},
                    @DiasSolicitadosManual = {diasSolicitadosManual}");
        }

        private static DataTable ConstruirDetalleSolicitudVacacion(string? detalleJson)
        {
            var table = new DataTable();
            table.Columns.Add("Fecha", typeof(DateTime));
            table.Columns.Add("Dias", typeof(decimal));
            table.Columns.Add("Observacion", typeof(string));

            if (string.IsNullOrWhiteSpace(detalleJson))
                return table;

            var detalle = JsonSerializer.Deserialize<List<SolicitudVacacionDetalleInputViewModel>>(
                detalleJson,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new();

            foreach (var item in detalle)
            {
                if (item.Fecha == default)
                    continue;

                if (item.Dias < 0.01m || item.Dias > 1m)
                    throw new InvalidOperationException("Cada dia de vacaciones debe estar entre 0.01 y 1.");

                table.Rows.Add(item.Fecha.Date, item.Dias, (object?)item.Observacion ?? DBNull.Value);
            }

            return table;
        }

        public async Task AprobarSolicitudAsync(int solicitudVacacionId, Guid usuarioId, string? observacionRevision)
        {
            await ValidarAccesoGestionSolicitudAsync(solicitudVacacionId, "aprobar");

            await _context.Database.ExecuteSqlInterpolatedAsync($@"
                EXEC RH.sp_AprobarSolicitudVacacion
                    @SolicitudVacacionId = {solicitudVacacionId},
                    @UsuarioId = {usuarioId},
                    @ObservacionRevision = {observacionRevision}");
        }

        public async Task RechazarSolicitudAsync(int solicitudVacacionId, Guid usuarioId, string? observacionRevision)
        {
            await ValidarAccesoGestionSolicitudAsync(solicitudVacacionId, "rechazar");

            await _context.Database.ExecuteSqlInterpolatedAsync($@"
                EXEC RH.sp_RechazarSolicitudVacacion
                    @SolicitudVacacionId = {solicitudVacacionId},
                    @UsuarioId = {usuarioId},
                    @ObservacionRevision = {observacionRevision}");
        }

        public async Task AnularSolicitudAsync(int solicitudVacacionId, Guid usuarioId, string? observacionRevision)
        {
            await ValidarAccesoGestionSolicitudAsync(solicitudVacacionId, "anular");

            await _context.Database.ExecuteSqlInterpolatedAsync($@"
                EXEC RH.sp_AnularSolicitudVacacion
                    @SolicitudVacacionId = {solicitudVacacionId},
                    @UsuarioId = {usuarioId},
                    @ObservacionRevision = {observacionRevision}");
        }

        public async Task<SolicitudVacacionDetalleViewModel?> ObtenerDetalleSolicitudAprobadaAsync(int solicitudVacacionId)
        {
            var solicitud = (await ObtenerSolicitudesRawAsync())
                .FirstOrDefault(x => x.Id == solicitudVacacionId);

            if (solicitud == null)
                return null;

            if (!await PuedeVerEmpleadoAsync(solicitud.EmpleadoId))
                throw new UnauthorizedAccessException("No tienes permisos para ver el detalle de esta solicitud.");

            if (!string.Equals(solicitud.EstadoCodigo, "APROBADO", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("El detalle solo esta disponible para solicitudes aprobadas.");

            var empleado = await _context.Empleados
                .Include(x => x.Cargo)
                .AsNoTracking()
                .Where(x => x.Id == solicitud.EmpleadoId)
                .Select(x => new
                {
                    x.CodigoEmpleado,
                    x.Nombres,
                    x.Apellidos,
                    x.SucursalTrabajoId
                })
                .FirstOrDefaultAsync();

            var sucursal = empleado?.SucursalTrabajoId.HasValue == true
                ? await _context.Sucursal
                    .AsNoTracking()
                    .Where(x => x.Id == empleado.SucursalTrabajoId.Value)
                    .Select(x => x.Nombre)
                    .FirstOrDefaultAsync()
                : null;

            var detalle = await _context.SqlQueryAsync<SolicitudVacacionDetalleDiaViewModel>(
                @"
                IF OBJECT_ID('RH.SolicitudVacacionDetalle', 'U') IS NULL
                BEGIN
                    SELECT
                        CAST(NULL AS DATE) AS Fecha,
                        CAST(0 AS DECIMAL(10,4)) AS Dias,
                        CAST('' AS NVARCHAR(250)) AS Observacion
                    WHERE 1 = 0;
                END
                ELSE
                BEGIN
                    SELECT
                        SVD.Fecha,
                        SVD.Dias,
                        ISNULL(SVD.Observacion, '') AS Observacion
                    FROM RH.SolicitudVacacionDetalle SVD
                    WHERE SVD.SolicitudVacacionId = @SolicitudVacacionId
                    ORDER BY SVD.Fecha;
                END",
                new object[]
                {
                    new SqlParameter("@SolicitudVacacionId", SqlDbType.Int) { Value = solicitudVacacionId }
                });

            return new SolicitudVacacionDetalleViewModel
            {
                Id = solicitud.Id,
                NombreEmpleado = empleado != null ? $"{empleado.Nombres} {empleado.Apellidos}".Trim() : "Sin colaborador",
                CodigoEmpleado = empleado?.CodigoEmpleado ?? string.Empty,
                Sucursal = sucursal ?? "Sin sucursal",
                FechaInicio = solicitud.FechaInicio,
                FechaFin = solicitud.FechaFin,
                DiasSolicitados = solicitud.DiasSolicitados,
                ObservacionEmpleado = solicitud.ObservacionEmpleado ?? string.Empty,
                Detalle = detalle
            };
        }

        public async Task<VacacionSolicitudComprobanteViewModel?> ObtenerComprobanteSolicitudAsync(int solicitudVacacionId)
        {
            var solicitud = (await ObtenerSolicitudesRawAsync())
                .FirstOrDefault(x => x.Id == solicitudVacacionId);

            if (solicitud == null)
                return null;

            if (!await PuedeVerEmpleadoAsync(solicitud.EmpleadoId))
                throw new UnauthorizedAccessException("No tienes permisos para ver el comprobante de esta solicitud.");

            if (!string.Equals(solicitud.EstadoCodigo, "APROBADO", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("El comprobante solo está disponible para solicitudes aprobadas.");

            var empleado = await _context.Empleados
                .Include(x => x.Cargo)
                .AsNoTracking()
                .Where(x => x.Id == solicitud.EmpleadoId)
                .Select(x => new
                {
                    x.Id,
                    x.CodigoEmpleado,
                    x.Nombres,
                    x.Apellidos,
                    Cargo = x.Cargo != null ? x.Cargo.Nombre : null,
                    x.SucursalTrabajoId
                })
                .FirstOrDefaultAsync();

            if (empleado == null)
                return null;

            var sucursal = empleado.SucursalTrabajoId.HasValue
                ? await _context.Sucursal
                    .AsNoTracking()
                    .Where(x => x.Id == empleado.SucursalTrabajoId.Value)
                    .Select(x => x.Nombre)
                    .FirstOrDefaultAsync()
                : null;

            var institucion = await _context.DatosInstitucion
                .AsNoTracking()
                .Select(x => new
                {
                    x.Nombre,
                    x.Acronimo,
                    x.Eslogan,
                    x.TelefonoSucursal,
                    x.Celular,
                    x.Logo
                })
                .FirstOrDefaultAsync();

            return new VacacionSolicitudComprobanteViewModel
            {
                Id = solicitud.Id,
                EmpleadoId = solicitud.EmpleadoId,
                EmpresaNombre = institucion?.Nombre ?? "M&M T-Financia",
                EmpresaAcronimo = institucion?.Acronimo ?? string.Empty,
                EmpresaEslogan = institucion?.Eslogan ?? string.Empty,
                EmpresaTelefono = institucion?.TelefonoSucursal ?? institucion?.Celular ?? string.Empty,
                EmpresaLogoDataUri = institucion?.Logo != null && institucion.Logo.Length > 0
                    ? $"data:image/png;base64,{Convert.ToBase64String(institucion.Logo)}"
                    : string.Empty,
                NombreEmpleado = $"{empleado.Nombres} {empleado.Apellidos}".Trim(),
                CodigoEmpleado = empleado.CodigoEmpleado ?? string.Empty,
                Cargo = empleado.Cargo ?? "Sin cargo",
                Sucursal = sucursal ?? "Sin sucursal",
                FechaSolicitud = solicitud.FechaSolicitud,
                FechaInicio = solicitud.FechaInicio,
                FechaFin = solicitud.FechaFin,
                DiasSolicitados = solicitud.DiasSolicitados,
                EstadoCodigo = solicitud.EstadoCodigo ?? string.Empty,
                EstadoNombre = solicitud.EstadoNombre ?? string.Empty,
                ObservacionEmpleado = solicitud.ObservacionEmpleado ?? string.Empty,
                ObservacionRevision = solicitud.ObservacionRevision ?? string.Empty,
                FechaResolucion = solicitud.FechaResolucion
            };
        }

        public bool UsuarioActualPuedeDescargarComprobanteCaja()
        {
            var usuario = ObtenerUsuarioActual();
            return usuario.IdPuesto == (int)EnumPuestos.Cajero;
        }

        private Usuarios ObtenerUsuarioActual()
        {
            return _applicationUser.UsuarioLogeado
                ?? throw new InvalidOperationException("No se pudo determinar el usuario autenticado.");
        }

        private async Task<Empleados?> ObtenerEmpleadoActualAsync()
        {
            var userId = _applicationUser.SystemUserId;

            return await _context.Empleados
                .Include(x => x.Cargo)
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.UsuarioVinculadoId == userId.ToString());
        }

        private async Task<int> ResolverEmpleadoSolicitudAsync(int? empleadoId)
        {
            var usuario = ObtenerUsuarioActual();
            var empleadoActual = await ObtenerEmpleadoActualAsync();

            if (!PuedeGestionarSolicitudes(usuario.IdPuesto))
            {
                if (empleadoActual == null)
                    throw new InvalidOperationException("El usuario actual no tiene un colaborador vinculado.");

                return empleadoActual.Id;
            }

            if (!empleadoId.HasValue || empleadoId.Value <= 0)
                throw new InvalidOperationException("Debes seleccionar un colaborador para crear la solicitud.");

            if (!await PuedeVerEmpleadoAsync(empleadoId.Value))
                throw new UnauthorizedAccessException("No tienes permisos para crear solicitudes para este colaborador.");

            return empleadoId.Value;
        }

        private async Task<bool> PuedeVerEmpleadoAsync(int empleadoId)
        {
            var visibles = await ObtenerEmpleadoIdsVisiblesAsync();
            return visibles.Contains(empleadoId);
        }

        private async Task<HashSet<int>> ObtenerEmpleadoIdsVisiblesAsync()
        {
            var usuario = ObtenerUsuarioActual();
            var query = _context.Empleados
                .AsNoTracking()
                .Where(x => x.EstadoId == 2)
                .AsQueryable();

            if (usuario.IdPuesto == (int)EnumPuestos.GerenteGeneral
                || usuario.IdPuesto == (int)EnumPuestos.SuperAdministrador)
            {
                return await query.Select(x => x.Id).ToHashSetAsync();
            }

            if (usuario.IdPuesto == (int)EnumPuestos.GerenteRegional)
            {
                var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
                var idsSucursal = sucursalesAsignadas.Select(x => x.IdSucursal).ToList();

                return await query
                    .Where(x => x.SucursalTrabajoId.HasValue && idsSucursal.Contains(x.SucursalTrabajoId.Value))
                    .Select(x => x.Id)
                    .ToHashSetAsync();
            }

            if (usuario.IdPuesto == (int)EnumPuestos.SupervisorDeCreditos
                || usuario.IdPuesto == (int)EnumPuestos.GerenteOperativa
                || usuario.IdPuesto == (int)EnumPuestos.Cajero)
            {
                return await query
                    .Where(x => x.SucursalTrabajoId == usuario.IdSucursal)
                    .Select(x => x.Id)
                    .ToHashSetAsync();
            }

            var empleadoActual = await ObtenerEmpleadoActualAsync();

            return empleadoActual != null
                ? new HashSet<int> { empleadoActual.Id }
                : new HashSet<int>();
        }

        private async Task<List<SucursalFiltroVacacionesViewModel>> ObtenerSucursalesVisiblesAsync(HashSet<int> empleadoIdsVisibles)
        {
            return await _context.Sucursal
                .AsNoTracking()
                .Select(x => new SucursalFiltroVacacionesViewModel
                {
                    Id = x.Id,
                    Nombre = x.Nombre ?? "N/A"
                })
                .OrderBy(x => x.Nombre)
                .ToListAsync();
        }

        private static List<VacacionEmpleadoListadoViewModel> OrdenarSaldosVacaciones(
            List<VacacionEmpleadoListadoViewModel> filas,
            string? sortColumn,
            bool ascending)
        {
            IOrderedEnumerable<VacacionEmpleadoListadoViewModel> ordenado = (sortColumn ?? string.Empty).ToLowerInvariant() switch
            {
                "nombreempleado" => ascending ? filas.OrderBy(x => x.NombreEmpleado) : filas.OrderByDescending(x => x.NombreEmpleado),
                "sucursal" => ascending ? filas.OrderBy(x => x.Sucursal) : filas.OrderByDescending(x => x.Sucursal),
                "fechaingreso" => ascending ? filas.OrderBy(x => x.FechaIngreso) : filas.OrderByDescending(x => x.FechaIngreso),
                "saldodisponible" => ascending ? filas.OrderBy(x => x.SaldoDisponible) : filas.OrderByDescending(x => x.SaldoDisponible),
                "diasganados" => ascending ? filas.OrderBy(x => x.DiasGanados) : filas.OrderByDescending(x => x.DiasGanados),
                "diastomados" => ascending ? filas.OrderBy(x => x.DiasTomados) : filas.OrderByDescending(x => x.DiasTomados),
                "totalsolicitudes" => ascending ? filas.OrderBy(x => x.TotalSolicitudes) : filas.OrderByDescending(x => x.TotalSolicitudes),
                "ultimoestadonombre" => ascending ? filas.OrderBy(x => x.UltimoEstadoNombre) : filas.OrderByDescending(x => x.UltimoEstadoNombre),
                _ => ascending ? filas.OrderBy(x => x.NombreEmpleado) : filas.OrderByDescending(x => x.NombreEmpleado)
            };

            return ordenado.ToList();
        }

        private bool PuedeGestionarSolicitudes(int idPuesto)
        {
            return idPuesto == (int)EnumPuestos.SuperAdministrador
                || idPuesto == (int)EnumPuestos.GerenteGeneral
                || idPuesto == (int)EnumPuestos.GerenteRegional
                || idPuesto == (int)EnumPuestos.SupervisorDeCreditos
                || idPuesto == (int)EnumPuestos.GerenteOperativa;
        }

        private bool PuedeVerBandejaSolicitudes(int idPuesto)
        {
            return PuedeGestionarSolicitudes(idPuesto)
                || idPuesto == (int)EnumPuestos.Cajero;
        }

        private async Task ValidarAccesoGestionSolicitudAsync(int solicitudVacacionId, string accion)
        {
            var usuario = ObtenerUsuarioActual();

            if (!PuedeGestionarSolicitudes(usuario.IdPuesto))
                throw new UnauthorizedAccessException("No tienes permisos para gestionar solicitudes de vacaciones.");

            var solicitud = (await ObtenerSolicitudesRawAsync())
                .FirstOrDefault(x => x.Id == solicitudVacacionId);

            if (solicitud == null)
                throw new InvalidOperationException("No se encontró la solicitud de vacaciones.");

            var visibles = await ObtenerEmpleadoIdsVisiblesAsync();

            if (!visibles.Contains(solicitud.EmpleadoId))
                throw new UnauthorizedAccessException("No tienes permisos para gestionar esta solicitud.");

            var estadoCodigo = (solicitud.EstadoCodigo ?? string.Empty).ToUpperInvariant();
            var esPendiente = estadoCodigo == "PENDIENTE" || estadoCodigo == "GENERADO";
            var empleadoActualId = (await ObtenerEmpleadoActualAsync())?.Id;

            switch (accion)
            {
                case "aprobar":
                    if (!esPendiente)
                        throw new InvalidOperationException("Solo se pueden aprobar solicitudes pendientes.");

                    if (solicitud.EmpleadoId == empleadoActualId)
                        throw new InvalidOperationException("No puedes aprobar tu propia solicitud.");
                    break;

                case "rechazar":
                    if (!esPendiente)
                        throw new InvalidOperationException("Solo se pueden rechazar solicitudes pendientes.");
                    break;

                case "anular":
                    if (estadoCodigo != "APROBADO")
                        throw new InvalidOperationException("Solo se pueden anular solicitudes aprobadas.");
                    break;
            }
        }

        private async Task<VacacionEmpleadoDetalleViewModel?> ConstruirDetalleEmpleadoAsync(int empleadoId)
        {
            var empleado = await _context.Empleados
                .Include(x => x.Cargo)
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == empleadoId);

            if (empleado == null)
                return null;

            var sucursal = empleado.SucursalTrabajoId.HasValue
                ? await _context.Sucursal
                    .AsNoTracking()
                    .Where(x => x.Id == empleado.SucursalTrabajoId.Value)
                    .Select(x => x.Nombre)
                    .FirstOrDefaultAsync()
                : null;

            var saldos = await _context.VacacionEmpleado
                .Where(x => x.EmpleadoId == empleadoId)
                .OrderByDescending(x => x.Anio)
                .Select(x => new VacacionSaldoResumenViewModel
                {
                    VacacionEmpleadoId = x.Id,
                    Anio = x.Anio,
                    DiasGanados = x.DiasGanados,
                    DiasTomados = x.DiasTomados,
                    DiasPagados = x.DiasPagados,
                    DiasLiquidados = x.DiasLiquidados,
                    SaldoDias = x.SaldoDias ?? 0,
                    CreadoEn = x.CreadoEn,
                    ActualizadoEn = x.ActualizadoEn
                })
                .AsNoTracking()
                .ToListAsync();

            var movimientos = await _context.VacacionMovimiento
                .Include(x => x.VacacionEmpleado)
                .Where(x => x.EmpleadoId == empleadoId || x.VacacionEmpleado.EmpleadoId == empleadoId)
                .OrderByDescending(x => x.FechaMovimiento)
                .ThenByDescending(x => x.Id)
                .Take(100)
                .Select(x => new VacacionMovimientoViewModel
                {
                    Id = x.Id,
                    Anio = x.VacacionEmpleado.Anio,
                    FechaMovimiento = x.FechaMovimiento,
                    TipoMovimiento = x.TipoMovimiento,
                    Dias = x.Dias,
                    Referencia = x.Referencia ?? string.Empty,
                    Observacion = x.Observacion ?? string.Empty,
                    EsCierreMensual = x.EsCierreMensual,
                    CreadoEn = x.CreadoEn
                })
                .AsNoTracking()
                .ToListAsync();

            var diasGanadosDiariosTotal = await _context.VacacionMovimiento
                .AsNoTracking()
                .Where(x => x.TipoMovimiento == "GANADO_DIARIO"
                    && (x.EmpleadoId == empleadoId || x.VacacionEmpleado.EmpleadoId == empleadoId))
                .SumAsync(x => (decimal?)x.Dias) ?? 0;

            return new VacacionEmpleadoDetalleViewModel
            {
                EmpleadoId = empleado.Id,
                NombreEmpleado = $"{empleado.Nombres} {empleado.Apellidos}".Trim(),
                CodigoEmpleado = empleado.CodigoEmpleado ?? string.Empty,
                Cargo = empleado.Cargo?.Nombre ?? "Sin cargo",
                Sucursal = sucursal ?? "Sin sucursal",
                FechaIngreso = empleado.FechaIngreso,
                SaldoTotalDias = saldos.Sum(x => x.SaldoDias),
                DiasGanadosTotal = diasGanadosDiariosTotal,
                DiasTomadosTotal = saldos.Sum(x => x.DiasTomados),
                DiasPagadosTotal = saldos.Sum(x => x.DiasPagados),
                DiasLiquidadosTotal = saldos.Sum(x => x.DiasLiquidados),
                PuedeCrearSolicitud = await PuedeCrearSolicitudParaEmpleadoAsync(empleado.Id),
                SaldosPorAnio = saldos,
                Movimientos = movimientos
            };
        }

        private async Task<bool> PuedeCrearSolicitudParaEmpleadoAsync(int empleadoId)
        {
            var usuario = ObtenerUsuarioActual();

            if (PuedeGestionarSolicitudes(usuario.IdPuesto))
                return await PuedeVerEmpleadoAsync(empleadoId);

            var empleadoActual = await ObtenerEmpleadoActualAsync();
            return empleadoActual != null && empleadoActual.Id == empleadoId;
        }

        private async Task<List<VacacionSolicitudListadoViewModel>> ObtenerSolicitudesPorEmpleadoAsync(int empleadoId)
        {
            return await ObtenerSolicitudesPorEmpleadosAsync(new HashSet<int> { empleadoId });
        }

        private async Task<List<VacacionSolicitudListadoViewModel>> ObtenerSolicitudesPorEmpleadosAsync(HashSet<int> empleadoIds)
        {
            if (empleadoIds.Count == 0)
                return new List<VacacionSolicitudListadoViewModel>();

            var solicitudes = (await ObtenerSolicitudesRawAsync())
                .Where(x => empleadoIds.Contains(x.EmpleadoId))
                .OrderByDescending(x => x.FechaSolicitud)
                .ThenByDescending(x => x.Id)
                .ToList();

            var empleados = await _context.Empleados
                .Include(x => x.Cargo)
                .AsNoTracking()
                .Where(x => empleadoIds.Contains(x.Id))
                .Select(x => new
                {
                    x.Id,
                    x.CodigoEmpleado,
                    x.Nombres,
                    x.Apellidos,
                    Cargo = x.Cargo != null ? x.Cargo.Nombre : null,
                    x.SucursalTrabajoId
                })
                .ToListAsync();

            var sucursalesIds = empleados
                .Where(x => x.SucursalTrabajoId.HasValue)
                .Select(x => x.SucursalTrabajoId!.Value)
                .Distinct()
                .ToList();

            var sucursales = await _context.Sucursal
                .AsNoTracking()
                .Where(x => sucursalesIds.Contains(x.Id))
                .ToDictionaryAsync(x => x.Id, x => x.Nombre);

            return solicitudes
                .Select(x =>
                {
                    var empleado = empleados.FirstOrDefault(e => e.Id == x.EmpleadoId);
                    var estadoCodigo = x.EstadoCodigo ?? string.Empty;
                    return new VacacionSolicitudListadoViewModel
                    {
                        Id = x.Id,
                        EmpleadoId = x.EmpleadoId,
                        NombreEmpleado = empleado != null ? $"{empleado.Nombres} {empleado.Apellidos}".Trim() : "Sin colaborador",
                        CodigoEmpleado = empleado?.CodigoEmpleado ?? string.Empty,
                        Cargo = empleado?.Cargo ?? "Sin cargo",
                        Sucursal = empleado?.SucursalTrabajoId.HasValue == true
                            && sucursales.TryGetValue(empleado.SucursalTrabajoId.Value, out var nombreSucursal)
                                ? nombreSucursal
                                : "Sin sucursal",
                        FechaSolicitud = x.FechaSolicitud,
                        FechaInicio = x.FechaInicio,
                        FechaFin = x.FechaFin,
                        DiasSolicitados = x.DiasSolicitados,
                        EstadoProcesoId = x.EstadoProcesoId,
                        EstadoCodigo = estadoCodigo,
                        EstadoNombre = x.EstadoNombre ?? estadoCodigo,
                        ObservacionEmpleado = x.ObservacionEmpleado ?? string.Empty,
                        ObservacionRevision = x.ObservacionRevision ?? string.Empty,
                        FechaResolucion = x.FechaResolucion,
                        CreadoEn = x.CreadoEn,
                        ModificadoEn = x.ModificadoEn
                    };
                })
                .ToList();
        }

        private async Task<List<SolicitudVacacionQueryRow>> ObtenerSolicitudesRawAsync()
        {
            const string sql = @"
                SELECT
                    SV.Id,
                    SV.EmpleadoId,
                    SV.FechaSolicitud,
                    SV.FechaInicio,
                    SV.FechaFin,
                    SV.DiasSolicitados,
                    SV.EstadoProcesoId,
                    EPR.Codigo AS EstadoCodigo,
                    EPR.Nombre AS EstadoNombre,
                    SV.ObservacionEmpleado,
                    SV.ObservacionRevision,
                    SV.FechaResolucion,
                    SV.CreadoEn,
                    SV.ModificadoEn
                FROM RH.SolicitudVacacion SV
                INNER JOIN RH.EstadoProcesoRH EPR
                    ON EPR.Id = SV.EstadoProcesoId";

            return await _context.SqlQueryAsync<SolicitudVacacionQueryRow>(sql);
        }

        private async Task<Dictionary<int, SolicitudResumenPorEmpleado>> ObtenerSolicitudesPorEmpleadosAgrupadasAsync(HashSet<int> empleadoIds)
        {
            if (empleadoIds.Count == 0)
                return new Dictionary<int, SolicitudResumenPorEmpleado>();

            return (await ObtenerSolicitudesRawAsync())
                .Where(x => empleadoIds.Contains(x.EmpleadoId))
                .GroupBy(x => x.EmpleadoId)
                .ToDictionary(
                    x => x.Key,
                    x =>
                    {
                        var ultima = x
                            .OrderByDescending(y => y.FechaSolicitud)
                            .ThenByDescending(y => y.Id)
                            .First();

                        return new SolicitudResumenPorEmpleado
                        {
                            TotalSolicitudes = x.Count(),
                            UltimoEstadoCodigo = ultima.EstadoCodigo ?? string.Empty,
                            UltimoEstadoNombre = ultima.EstadoNombre ?? "Sin estado"
                        };
                    });
        }

        private sealed class SolicitudVacacionQueryRow
        {
            public int Id { get; set; }
            public int EmpleadoId { get; set; }
            public DateTime FechaSolicitud { get; set; }
            public DateTime FechaInicio { get; set; }
            public DateTime FechaFin { get; set; }
            public decimal DiasSolicitados { get; set; }
            public int EstadoProcesoId { get; set; }
            public string? EstadoCodigo { get; set; }
            public string? EstadoNombre { get; set; }
            public string? ObservacionEmpleado { get; set; }
            public string? ObservacionRevision { get; set; }
            public DateTime? FechaResolucion { get; set; }
            public DateTime? CreadoEn { get; set; }
            public DateTime? ModificadoEn { get; set; }
        }

        private sealed class SolicitudResumenPorEmpleado
        {
            public int TotalSolicitudes { get; set; }
            public string UltimoEstadoCodigo { get; set; } = string.Empty;
            public string UltimoEstadoNombre { get; set; } = string.Empty;
        }
    }
}
