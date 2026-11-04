using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using taurus_cm.Models.RecursosHumanos.ViewModel;
using taurus_data.Constants;
using taurus_data.Interfaces;
using taurus_data.Models.Database;
using taurus_data.Models.Vendor;

namespace taurus_cm.DataAccess.RecursosHumanos
{
    public class AdelantoAguinaldoDataAccess
    {
        private readonly credit_managerContext _context;
        private readonly IApplicationUser _applicationUser;

        public AdelantoAguinaldoDataAccess(
            credit_managerContext context,
            IApplicationUser applicationUser)
        {
            _context = context;
            _applicationUser = applicationUser;
        }

        public async Task<AdelantoAguinaldoIndexViewModel> ObtenerIndexAsync(int? anio, int? sucursalTrabajoId)
        {
            var empleadoIds = await ObtenerEmpleadoIdsVisiblesAsync();
            var usuario = ObtenerUsuarioActual();
            var puedeGestionar = PuedeGestionarAdelantos(usuario.IdPuesto);
            var puedeConfirmarCaja = PuedeConfirmarCajaAdelantos(usuario.IdPuesto);
            var anioConsulta = anio ?? DateTime.Today.Year;

            var modelo = new AdelantoAguinaldoIndexViewModel
            {
                Anio = anioConsulta,
                PuedeCrearSolicitud = PuedeSolicitarAdelantos(usuario.IdPuesto),
                PuedeAprobarSolicitud = puedeGestionar,
                PuedeRechazarSolicitud = puedeGestionar,
                PuedeConfirmarCaja = puedeConfirmarCaja,
                EsUsuarioCaja = usuario.IdPuesto == (int)EnumPuestos.Cajero,
                Cajas = puedeConfirmarCaja ? await ObtenerCajasDisponiblesAsync() : new(),
                Sucursales = await _context.Sucursal
                    .AsNoTracking()
                    .OrderBy(x => x.Nombre)
                    .Select(x => new DeduccionSucursalFiltroViewModel
                    {
                        Id = x.Id,
                        Nombre = x.Nombre ?? string.Empty
                    })
                    .ToListAsync()
            };

            if (modelo.EsUsuarioCaja)
                modelo.IdCajaPredeterminada = modelo.Cajas.FirstOrDefault()?.IdCaja;

            if (empleadoIds.Count == 0)
                return modelo;

            var empleadosQuery = _context.Empleados
                .Include(x => x.Cargo)
                .AsNoTracking()
                .Where(x => empleadoIds.Contains(x.Id))
                .Where(x => x.EstadoId == 2)
                .Where(x => !sucursalTrabajoId.HasValue || x.SucursalTrabajoId == sucursalTrabajoId.Value);

            var empleados = await empleadosQuery
                .Select(x => new
                {
                    x.Id,
                    x.CodigoEmpleado,
                    x.Nombres,
                    x.Apellidos,
                    x.SucursalTrabajoId
                })
                .OrderBy(x => x.Nombres)
                .ThenBy(x => x.Apellidos)
                .ToListAsync();

            var sucursalIds = empleados
                .Where(x => x.SucursalTrabajoId.HasValue)
                .Select(x => x.SucursalTrabajoId!.Value)
                .Distinct()
                .ToList();

            var sucursales = sucursalIds.Count == 0
                ? new Dictionary<int, string?>()
                : await _context.Sucursal
                    .AsNoTracking()
                    .Where(x => sucursalIds.Contains(x.Id))
                    .ToDictionaryAsync(x => x.Id, x => x.Nombre);

            modelo.Empleados = empleados
                .Select(x => new AdelantoAguinaldoEmpleadoSelectViewModel
                {
                    Id = x.Id,
                    CodigoEmpleado = x.CodigoEmpleado ?? string.Empty,
                    NombreEmpleado = $"{x.Nombres} {x.Apellidos}".Trim(),
                    Sucursal = x.SucursalTrabajoId.HasValue && sucursales.TryGetValue(x.SucursalTrabajoId.Value, out var sucursal)
                        ? sucursal ?? "Sin sucursal"
                        : "Sin sucursal"
                })
                .ToList();

            modelo.Solicitudes = await ObtenerSolicitudesAsync(empleadoIds, anioConsulta, sucursalTrabajoId);

            return modelo;
        }

        public async Task<AdelantoAguinaldoCalculoViewModel> CalcularAsync(
            int empleadoId,
            int anio,
            string tipoCalculo,
            DateTime? fechaReferencia)
        {
            if (!await PuedeVerEmpleadoAsync(empleadoId))
                throw new UnauthorizedAccessException("No tienes permisos para consultar este colaborador.");

            var filas = await _context.SqlQueryAsync<AdelantoAguinaldoCalculoViewModel>(
                "EXEC RH.sp_CalcularAdelantoAguinaldoEmpleado @EmpleadoId, @Anio, @TipoCalculo, @FechaReferencia",
                new object[]
                {
                    new SqlParameter("@EmpleadoId", empleadoId),
                    new SqlParameter("@Anio", anio),
                    new SqlParameter("@TipoCalculo", "AL_DIA"),
                    new SqlParameter("@FechaReferencia", DBNull.Value)
                });

            return filas.FirstOrDefault()
                ?? throw new InvalidOperationException("No se pudo calcular el adelanto de aguinaldo.");
        }

        public async Task CrearAsync(CrearAdelantoAguinaldoViewModel vm, Guid usuarioId)
        {
            if (!PuedeSolicitarAdelantos(ObtenerUsuarioActual().IdPuesto))
                throw new UnauthorizedAccessException("No tienes permisos para crear adelantos de aguinaldo.");

            if (!await PuedeVerEmpleadoAsync(vm.EmpleadoId))
                throw new UnauthorizedAccessException("No tienes permisos para registrar adelantos para este colaborador.");

            await _context.Database.ExecuteSqlRawAsync(
                "EXEC RH.sp_CrearSolicitudAdelantoAguinaldo @EmpleadoId, @Anio, @TipoCalculo, @FechaReferencia, @MontoSolicitado, @Observacion, @UsuarioId",
                new object[]
                {
                    new SqlParameter("@EmpleadoId", vm.EmpleadoId),
                    new SqlParameter("@Anio", vm.Anio),
                    new SqlParameter("@TipoCalculo", "AL_DIA"),
                    new SqlParameter("@FechaReferencia", DBNull.Value),
                    new SqlParameter("@MontoSolicitado", vm.MontoSolicitado),
                    new SqlParameter("@Observacion", (object?)vm.Observacion ?? DBNull.Value),
                    new SqlParameter("@UsuarioId", usuarioId)
                });
        }

        public async Task AprobarAsync(RevisarAdelantoAguinaldoViewModel vm, Guid usuarioId)
        {
            if (!PuedeGestionarAdelantos(ObtenerUsuarioActual().IdPuesto))
                throw new UnauthorizedAccessException("No tienes permisos para aprobar adelantos de aguinaldo.");

            var solicitud = await ObtenerSolicitudRevisionAsync(vm.SolicitudId);
            if (!await PuedeVerEmpleadoAsync(solicitud.EmpleadoId))
                throw new UnauthorizedAccessException("No tienes permisos para aprobar esta solicitud.");

            await _context.Database.ExecuteSqlRawAsync(
                "EXEC RH.sp_AprobarSolicitudAdelantoAguinaldo @SolicitudId, @UsuarioId, @ObservacionRevision",
                new object[]
                {
                    new SqlParameter("@SolicitudId", vm.SolicitudId),
                    new SqlParameter("@UsuarioId", usuarioId),
                    new SqlParameter("@ObservacionRevision", (object?)vm.ObservacionRevision ?? DBNull.Value)
                });
        }

        public async Task RechazarAsync(RevisarAdelantoAguinaldoViewModel vm, Guid usuarioId)
        {
            if (!PuedeGestionarAdelantos(ObtenerUsuarioActual().IdPuesto))
                throw new UnauthorizedAccessException("No tienes permisos para rechazar adelantos de aguinaldo.");

            var solicitud = await ObtenerSolicitudRevisionAsync(vm.SolicitudId);
            if (!await PuedeVerEmpleadoAsync(solicitud.EmpleadoId))
                throw new UnauthorizedAccessException("No tienes permisos para rechazar esta solicitud.");

            await _context.Database.ExecuteSqlRawAsync(
                "EXEC RH.sp_RechazarSolicitudAdelantoAguinaldo @SolicitudId, @UsuarioId, @ObservacionRevision",
                new object[]
                {
                    new SqlParameter("@SolicitudId", vm.SolicitudId),
                    new SqlParameter("@UsuarioId", usuarioId),
                    new SqlParameter("@ObservacionRevision", (object?)vm.ObservacionRevision ?? DBNull.Value)
                });
        }

        private async Task<List<AdelantoAguinaldoSolicitudViewModel>> ObtenerSolicitudesAsync(
            HashSet<int> empleadoIds,
            int anio,
            int? sucursalTrabajoId)
        {
            if (empleadoIds.Count == 0)
                return new List<AdelantoAguinaldoSolicitudViewModel>();

            var puedeConfirmarCaja = PuedeConfirmarCajaAdelantos(ObtenerUsuarioActual().IdPuesto);

            var parametrosEmpleado = empleadoIds
                .Select((_, i) => $"@EmpleadoId{i}")
                .ToList();

            var parametros = empleadoIds
                .Select((id, i) => new SqlParameter($"@EmpleadoId{i}", id))
                .Cast<object>()
                .ToList();

            parametros.Add(new SqlParameter("@Anio", anio));
            parametros.Add(new SqlParameter("@SucursalTrabajoId", (object?)sucursalTrabajoId ?? DBNull.Value));

            var sql = $@"
                SELECT
                    AA.Id,
                    AA.EmpleadoId,
                    ISNULL(E.CodigoEmpleado, '') AS CodigoEmpleado,
                    ISNULL(E.Inss, '') AS CodigoInss,
                    LTRIM(RTRIM(CONCAT(ISNULL(E.Nombres, ''), ' ', ISNULL(E.Apellidos, '')))) AS NombreEmpleado,
                    ISNULL(C.Nombre, 'Sin cargo') AS Cargo,
                    ISNULL(S.Nombre, 'Sin sucursal') AS Sucursal,
                    E.SucursalTrabajoId,
                    AA.Anio,
                    AA.TipoCalculo,
                    AA.FechaSolicitud,
                    AA.FechaInicioPeriodo,
                    AA.FechaCorteCalculo,
                    AA.SalarioMensualAguinaldo,
                    AA.DiasLaborados,
                    AA.MesesLaborados,
                    AA.MontoSolicitado,
                    ISNULL(EP.Codigo, '') AS EstadoCodigo,
                    ISNULL(EP.Nombre, '') AS EstadoNombre,
                    ISNULL(AA.Observacion, '') AS Observacion,
                    ISNULL(AA.ObservacionRevision, '') AS ObservacionRevision,
                    LTRIM(RTRIM(CONCAT(ISNULL(RH.Nombres, ''), ' ', ISNULL(RH.Apellidos, '')))) AS AprobadoPor,
                    ISNULL(AA.CajaConfirmada, 0) AS CajaConfirmada,
                    AA.CajaConfirmadaPorId,
                    AA.CajaConfirmadaEn,
                    ISNULL(AA.CajaConfirmacionObservacion, '') AS CajaConfirmacionObservacion,
                    AA.IdCaja,
                    CAST(0 AS bit) AS PuedeConfirmarCaja
                FROM RH.AdelantoAguinaldoSolicitudes AA
                INNER JOIN RH.Empleados E
                    ON E.Id = AA.EmpleadoId
                LEFT JOIN RH.Cargos C
                    ON C.Id = E.CargoId
                LEFT JOIN Catalogo.Sucursal S
                    ON S.Id = E.SucursalTrabajoId
                LEFT JOIN RH.EstadoProcesoRH EP
                    ON EP.Id = AA.EstadoProcesoId
                LEFT JOIN Colaborador.DatosGeneralesColaborador RH
                    ON RH.UserId = AA.RevisadoPorId
                WHERE AA.EmpleadoId IN ({string.Join(",", parametrosEmpleado)})
                  AND AA.Anio = @Anio
                  AND (@SucursalTrabajoId IS NULL OR E.SucursalTrabajoId = @SucursalTrabajoId)
                ORDER BY AA.Id DESC";

            var solicitudes = await _context.SqlQueryAsync<AdelantoAguinaldoSolicitudViewModel>(
                sql,
                parametros.ToArray());

            solicitudes.ForEach(x => x.PuedeConfirmarCaja = puedeConfirmarCaja && x.EsAprobado && !x.CajaConfirmada);
            return solicitudes;
        }

        public async Task ConfirmarCajaAsync(ConfirmarCajaAdelantoAguinaldoViewModel vm, Guid usuarioId)
        {
            if (!PuedeConfirmarCajaAdelantos(ObtenerUsuarioActual().IdPuesto))
                throw new UnauthorizedAccessException("No tienes permisos para confirmar entregas desde caja.");

            var cajas = await ObtenerCajasDisponiblesAsync();
            if (!cajas.Any(x => x.IdCaja == vm.IdCaja))
                throw new UnauthorizedAccessException("La caja seleccionada no esta disponible para tu usuario.");

            await _context.Database.ExecuteSqlRawAsync(
                "EXEC RH.sp_ConfirmarCajaSolicitudAdelantoAguinaldo @SolicitudId, @IdCaja, @UsuarioId, @Observacion",
                new object[]
                {
                    new SqlParameter("@SolicitudId", vm.SolicitudId),
                    new SqlParameter("@IdCaja", vm.IdCaja),
                    new SqlParameter("@UsuarioId", usuarioId),
                    new SqlParameter("@Observacion", (object?)vm.Observacion ?? DBNull.Value)
                });
        }

        public async Task<List<AdelantoAguinaldoSolicitudViewModel>> ObtenerSolicitudesAprobadasExportAsync(
            int anio,
            int? sucursalTrabajoId)
        {
            var solicitudes = await ObtenerSolicitudesAsync(
                await ObtenerEmpleadoIdsVisiblesAsync(),
                anio,
                sucursalTrabajoId);

            return solicitudes
                .Where(x => x.EsAprobado)
                .OrderBy(x => x.Sucursal)
                .ThenBy(x => x.NombreEmpleado)
                .ToList();
        }

        private async Task<List<AdelantoCajaDisponibleViewModel>> ObtenerCajasDisponiblesAsync()
        {
            var usuario = ObtenerUsuarioActual();
            var query = _context.Cajas.AsNoTracking().Where(x => x.IdTipoCaja == 1 && x.IdEstado == 1);

            if (usuario.IdPuesto == (int)EnumPuestos.GerenteRegional)
            {
                var sucursales = await _applicationUser.ObtenerSucursalesAsignadasAsync();
                var ids = sucursales.Select(x => x.IdSucursal).ToList();
                query = query.Where(x => ids.Contains(x.IdSucursal));
            }
            else if (usuario.IdPuesto != (int)EnumPuestos.GerenteGeneral && usuario.IdPuesto != (int)EnumPuestos.SuperAdministrador)
            {
                query = query.Where(x => x.IdSucursal == usuario.IdSucursal);
            }

            return await query.OrderBy(x => x.IdSucursalNavigation.Nombre)
                .Select(x => new AdelantoCajaDisponibleViewModel
                {
                    IdCaja = x.Id,
                    IdSucursal = x.IdSucursal,
                    Sucursal = x.IdSucursalNavigation.Nombre ?? $"Sucursal {x.IdSucursal}"
                }).ToListAsync();
        }

        private static bool PuedeConfirmarCajaAdelantos(int idPuesto)
        {
            return idPuesto == (int)EnumPuestos.SuperAdministrador
                || idPuesto == (int)EnumPuestos.GerenteGeneral
                || idPuesto == (int)EnumPuestos.GerenteRegional
                || idPuesto == (int)EnumPuestos.GerenteOperativa
                || idPuesto == (int)EnumPuestos.Cajero;
        }

        private async Task<SolicitudRevisionRow> ObtenerSolicitudRevisionAsync(int solicitudId)
        {
            var filas = await _context.SqlQueryAsync<SolicitudRevisionRow>(
                @"SELECT
                      AA.Id,
                      AA.EmpleadoId,
                      ISNULL(EP.Codigo, '') AS EstadoCodigo
                  FROM RH.AdelantoAguinaldoSolicitudes AA
                  LEFT JOIN RH.EstadoProcesoRH EP
                    ON EP.Id = AA.EstadoProcesoId
                  WHERE AA.Id = @SolicitudId",
                new object[]
                {
                    new SqlParameter("@SolicitudId", solicitudId)
                });

            var solicitud = filas.FirstOrDefault()
                ?? throw new InvalidOperationException("La solicitud no existe.");

            if (solicitud.EstadoCodigo is not ("PENDIENTE" or "GENERADO"))
                throw new InvalidOperationException("Solo se pueden revisar solicitudes pendientes.");

            return solicitud;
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
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.UsuarioVinculadoId == userId.ToString());
        }

        private async Task<HashSet<int>> ObtenerEmpleadoIdsVisiblesAsync()
        {
            var usuario = ObtenerUsuarioActual();
            var query = _context.Empleados.AsNoTracking().AsQueryable();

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
            return empleadoActual != null ? new HashSet<int> { empleadoActual.Id } : new HashSet<int>();
        }

        private async Task<bool> PuedeVerEmpleadoAsync(int empleadoId)
        {
            var visibles = await ObtenerEmpleadoIdsVisiblesAsync();
            return visibles.Contains(empleadoId);
        }

        private bool PuedeGestionarAdelantos(int idPuesto)
        {
            return idPuesto == (int)EnumPuestos.SuperAdministrador
                || idPuesto == (int)EnumPuestos.GerenteGeneral
                || idPuesto == (int)EnumPuestos.GerenteRegional
                || idPuesto == (int)EnumPuestos.SupervisorDeCreditos
                || idPuesto == (int)EnumPuestos.GerenteOperativa;
        }

        private bool PuedeSolicitarAdelantos(int idPuesto)
        {
            return idPuesto != (int)EnumPuestos.Cajero
                && (PuedeGestionarAdelantos(idPuesto) || idPuesto > 0);
        }

        private sealed class SolicitudRevisionRow
        {
            public int Id { get; set; }
            public int EmpleadoId { get; set; }
            public string EstadoCodigo { get; set; } = string.Empty;
        }
    }
}
