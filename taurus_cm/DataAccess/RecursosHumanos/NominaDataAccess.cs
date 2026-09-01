using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System;
using System.Data;

using taurus_cm.Models.RecursosHumanos.ViewModel;
using taurus_data.Models.Database;

namespace taurus_cm.DataAccess.RecursosHumanos
{
    public class NominaDataAccess
    {
        private readonly credit_managerContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;
        public NominaDataAccess(credit_managerContext context, IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
        }

        public List<NominaPeriodos> ObtenerTodos()
        {
            return _context.NominaPeriodos
                .Include(x => x.CicloSalarial)
                .OrderByDescending(x => x.FechaInicio)
                .AsNoTracking()
                .ToList();
        }

        public List<NominaViewModels.PeriodoNominaViewModel> ObtenerPeriodosConTotales()
        {
            var query = from p in _context.NominaPeriodos
                        let ingresos = _context.Set<NominaEmpleados>()
                            .Where(ne => ne.NominaPeriodoId == p.Id)
                            .Sum(ne => ne.TotalIngresos) ?? 0
                        let deducciones = _context.Set<NominaEmpleados>()
                            .Where(ne => ne.NominaPeriodoId == p.Id)
                            .Sum(ne => ne.TotalDeducciones) ?? 0
                        orderby p.FechaInicio descending
                        select new NominaViewModels.PeriodoNominaViewModel
                        {
                            Id = p.Id,
                            FechaInicio = p.FechaInicio.HasValue ? DateOnly.FromDateTime(p.FechaInicio.Value) : DateOnly.MinValue,
                            FechaFin = p.FechaFin.HasValue ? DateOnly.FromDateTime(p.FechaFin.Value) : DateOnly.MinValue,
                            TipoNominaCodigo = p.TipoNomina ?? "EMPLEADO",
                            EstadoId = p.EstadoId ?? 0,
                            TotalIngresos = ingresos,
                            TotalDeducciones = deducciones
                        };

            return query.AsNoTracking().ToList();
        }

        public NominaPeriodos? ObtenerPeriodoPorId(int id)
        {
            return _context.NominaPeriodos
                .AsNoTracking()
                .FirstOrDefault(x => x.Id == id);
        }

        public NominaPeriodos? ObtenerUltimoPeriodo(string tipoNomina = "EMPLEADO")
        {
            tipoNomina = string.IsNullOrWhiteSpace(tipoNomina)
                ? "EMPLEADO"
                : tipoNomina.Trim().ToUpperInvariant();

            return _context.NominaPeriodos
                .Where(x => (x.TipoNomina ?? "EMPLEADO") == tipoNomina)
                .OrderByDescending(x => x.FechaFin)
                .FirstOrDefault();
        }

        public List<CiclosSalariales> ObtenerCiclosActivos()
        {
            return _context.CiclosSalariales
                .Where(x => x.Activo == true)
                .AsNoTracking()
                .ToList();
        }

        public bool ExistePeriodoEnFechas(DateOnly inicio, DateOnly fin, string tipoNomina)
        {
            tipoNomina = NormalizarTipoNomina(tipoNomina);

            return _context.NominaPeriodos.Any(x =>
                ((x.TipoNomina ?? "EMPLEADO").Trim().ToUpper()) == tipoNomina
                && (
                    (inicio >= DateOnly.FromDateTime(x.FechaInicio.Value) && inicio <= DateOnly.FromDateTime(x.FechaFin.Value))
                    || (fin >= DateOnly.FromDateTime(x.FechaInicio.Value) && fin <= DateOnly.FromDateTime(x.FechaFin.Value))
                ));
        }

        public bool ExisteNominaAbierta(int estadoAbiertoId, string tipoNomina)
        {
            tipoNomina = NormalizarTipoNomina(tipoNomina);

            return _context.NominaPeriodos.Any(x =>
                x.EstadoId == estadoAbiertoId
                && ((x.TipoNomina ?? "EMPLEADO").Trim().ToUpper()) == tipoNomina);
        }

        public void CrearPeriodoNomina(DateOnly fechaInicio, DateOnly fechaFin, int cicloId, string usuarioId, string tipoNomina)
        {
            tipoNomina = NormalizarTipoNomina(tipoNomina);
            var pFechaInicio = fechaInicio.ToDateTime(TimeOnly.MinValue);
            var pFechaFin = fechaFin.ToDateTime(TimeOnly.MinValue);

            _context.Database.ExecuteSqlRaw(
                "EXEC RH.SP_CrearPeriodoNomina @FechaInicio = {0}, @FechaFin = {1}, @CicloId = {2}, @UsuarioId = {3}, @TipoNomina = {4}",
                pFechaInicio, pFechaFin, cicloId, usuarioId, tipoNomina);
        }

        private static string NormalizarTipoNomina(string? tipoNomina)
        {
            var tipo = (tipoNomina ?? "EMPLEADO").Trim().ToUpperInvariant();
            return tipo is "EMPLEADO" or "COMISION" or "PERIODO_PRUEBA" ? tipo : "EMPLEADO";
        }

        public List<NominaViewModels.DetalleEmpleadoNominaViewModel> ObtenerDetallesNomina(int periodoId)
        {
            var fiscales = _context.Set<NominaEmpleados>()
                .Where(ne => ne.NominaPeriodoId == periodoId)
                .Select(ne => new
                {
                    ne.Id,
                    BaseInss = ne.InssMovimientos.Select(x => x.BaseCalculo).FirstOrDefault() ?? 0,
                    InssLaboral = ne.InssMovimientos.Select(x => x.AporteEmpleado).FirstOrDefault() ?? 0,
                    InssPatronal = ne.InssMovimientos.Select(x => x.AportePatronal).FirstOrDefault() ?? 0,
                    Ir = ne.IrMovimientos.Select(x => x.MontoRetenido).FirstOrDefault() ?? 0
                })
                .ToDictionary(x => x.Id, x => x);

            var query = _context.Set<NominaEmpleados>()
                .Include(ne => ne.Empleado)
                .ThenInclude(e => e.Cargo)
                .Include(ne => ne.NominaDetalle)
                .Where(ne => ne.NominaPeriodoId == periodoId)
                .Select(ne => new
                {
                    NominaEmpleadoId = ne.Id,
                    ne.EmpleadoId,
                    Nombre = ne.Empleado.Nombres,
                    Apellido = ne.Empleado.Apellidos,
                    ne.Empleado.CodigoEmpleado,
                    CodigoInss = ne.Empleado.Inss,
                    Cargo = ne.Empleado.Cargo.Nombre,
                    ne.Empleado.SucursalTrabajoId,
                    SalarioBase = ne.SalarioBase ?? 0,
                    BonoFijo = ne.Bonofijo ?? 0,
                    Ingresos = ne.TotalIngresos ?? 0,
                    Deducciones = ne.TotalDeducciones ?? 0,
                    IngresosBase = ne.TotalIngresosBase ?? 0,
                    IngresosBono = ne.TotalIngresosBono ?? 0,
                    DeduccionesBase = ne.TotalDeduccionesBase ?? 0,
                    DeduccionesBono = ne.TotalDeduccionesBono ?? 0,
                    NetoBase = ne.NetoBase ?? 0,
                    NetoBono = ne.NetoBono ?? 0
                })
                .AsNoTracking();

            var datos = query.ToList();
            var sucursalIds = datos
                .Where(x => x.SucursalTrabajoId.HasValue)
                .Select(x => x.SucursalTrabajoId!.Value)
                .Distinct()
                .ToList();

            var sucursales = _context.Sucursal
                .AsNoTracking()
                .Where(x => sucursalIds.Contains(x.Id))
                .ToDictionary(x => x.Id, x => x.Nombre);

            return datos.Select(x =>
            {
                fiscales.TryGetValue(x.NominaEmpleadoId, out var fiscal);

                return new NominaViewModels.DetalleEmpleadoNominaViewModel
                {
                    NominaEmpleadoId = x.NominaEmpleadoId,
                    EmpleadoId = x.EmpleadoId,
                    NombreCompleto = $"{x.Nombre} {x.Apellido}".Trim(),
                    CodigoEmpleado = x.CodigoEmpleado,
                    CodigoInss = x.CodigoInss ?? string.Empty,
                    Cargo = x.Cargo ?? "Sin Cargo",
                    SucursalTrabajoId = x.SucursalTrabajoId,
                    Sucursal = x.SucursalTrabajoId.HasValue && sucursales.TryGetValue(x.SucursalTrabajoId.Value, out var sucursal)
                        ? sucursal
                        : "Sin sucursal",
                    SalarioBase = x.SalarioBase,
                    BonoFijo = x.BonoFijo,
                    Ingresos = x.Ingresos,
                    Deducciones = x.Deducciones,
                    IngresosBase = x.IngresosBase,
                    IngresosBono = x.IngresosBono,
                    DeduccionesBase = x.DeduccionesBase,
                    DeduccionesBono = x.DeduccionesBono,
                    NetoBase = x.NetoBase,
                    NetoBono = x.NetoBono,
                    BaseInss = fiscal?.BaseInss ?? 0,
                    InssLaboral = fiscal?.InssLaboral ?? 0,
                    InssPatronal = fiscal?.InssPatronal ?? 0,
                    Ir = fiscal?.Ir ?? 0
                };
            }).OrderBy(x => x.NombreCompleto).ToList();
        }

        public async Task<string?> CalcularNominaPeriodoAsync(int nominaPeriodoId, Guid usuarioId)
        {
            try
            {
                var parameterreturnValue = new SqlParameter
                {
                    ParameterName = "returnValue",
                    Direction = ParameterDirection.Output,
                    SqlDbType = SqlDbType.Int
                };

                var sqlParameters = new[]
                {
                new SqlParameter
                {
                    ParameterName = "NominaPeriodoId",
                    Value = nominaPeriodoId,
                    SqlDbType = SqlDbType.Int
                },
                new SqlParameter
                {
                    ParameterName = "UsuarioId",
                    Value = usuarioId,
                    SqlDbType = SqlDbType.UniqueIdentifier
                },
                parameterreturnValue
            };

                await _context.Database.ExecuteSqlRawAsync(
                    "EXEC @returnValue = [RH].[SP_CalcularNominaPeriodo] @NominaPeriodoId = @NominaPeriodoId, @UsuarioId = @UsuarioId",
                    sqlParameters);

                if ((int)parameterreturnValue.Value != 0)
                    return $"El proceso retornó el código de error: {parameterreturnValue.Value}";

                return null;
            }
            catch (SqlException ex)
            {
                return ex.Message;
            }
            catch (Exception ex)
            {
                return $"Error inesperado al calcular nómina: {ex.Message}";
            }
        }

        public async Task CerrarPeriodoNominaAsync(int nominaPeriodoId, Guid usuarioId)
        {
            await _context.Database.ExecuteSqlRawAsync(
                "EXEC RH.SP_CerrarPeriodoNomina @NominaPeriodoId = {0}, @UsuarioId = {1}",
                nominaPeriodoId, usuarioId);
        }

        public async Task<(NominaEmpleados Nomina, NominaPeriodos Periodo)?> ObtenerNominaEmpleadoCompleta(
            int nominaEmpleadoId)
        {
            var nomina = await _context.Set<NominaEmpleados>()
                .Include(ne => ne.Empleado)
                .ThenInclude(e => e.Cargo)
                .Include(ne => ne.NominaDetalle)
                .AsNoTracking()
                .FirstOrDefaultAsync(ne => ne.Id == nominaEmpleadoId);

            if (nomina == null) return null;

            var periodo = await _context.NominaPeriodos
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == nomina.NominaPeriodoId);

            return (nomina, periodo);
        }

        public async Task<List<HorasExtras>> ObtenerHorasExtrasPorPeriodo(int empleadoId, DateOnly inicio, DateOnly fin)
        {
            return await _context.HorasExtras
                .Where(x => x.EmpleadoId == empleadoId && x.Aprobado == true && DateOnly.FromDateTime(x.Fecha) >= inicio && DateOnly.FromDateTime(x.Fecha) <= fin)
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<List<Bonificaciones>> ObtenerBonificacionesPorPeriodo(
            int empleadoId,
            DateOnly inicio,
            DateOnly fin,
            string tipoNomina)
        {
            tipoNomina = string.IsNullOrWhiteSpace(tipoNomina)
                ? "EMPLEADO"
                : tipoNomina.Trim().ToUpperInvariant();

            return await _context.Bonificaciones
                .Where(x =>
                    x.EmpleadoId == empleadoId
                    && x.Aprobado == true
                    && (x.TipoNomina ?? "EMPLEADO") == tipoNomina
                    && (
                        (
                            (x.TipoBonificacion ?? "UNICA") == "UNICA"
                            && DateOnly.FromDateTime(x.Fecha) >= inicio
                            && DateOnly.FromDateTime(x.Fecha) <= fin
                        )
                        ||
                        (
                            (x.TipoBonificacion ?? "UNICA") == "CICLICA"
                            && DateOnly.FromDateTime((x.FechaInicio ?? x.Fecha)) <= fin
                            && DateOnly.FromDateTime((x.FechaFin ?? x.Fecha)) >= inicio
                        )
                    ))
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<List<Deducciones>> ObtenerDeduccionesPorPeriodo(
        int empleadoId,
        DateOnly inicio,
        DateOnly fin,
        string tipoNomina)
        {
            tipoNomina = NormalizarTipoNomina(tipoNomina);

            return await _context.Deducciones
                .Where(x =>
                    x.EmpleadoId == empleadoId
                    && x.Aprobado == true
                    && (x.TipoNomina ?? "EMPLEADO") == tipoNomina
                    && (x.Activa || ((x.MontoAplicadoBase ?? 0) + (x.MontoAplicadoBono ?? 0)) > 0)
                    &&

                    (
                        /* =========================================
                           DEDUCCIONES CON RANGO
                           ========================================= */
                        (
                            x.FechaInicio != null
                            && x.FechaFin != null

                            && DateOnly.FromDateTime(x.FechaInicio.Value) <= fin
                            && DateOnly.FromDateTime(x.FechaFin.Value) >= inicio
                        )

                        ||

                        /* =========================================
                           DEDUCCION UNICA
                           ========================================= */
                        (
                            x.FechaInicio == null
                            && x.FechaFin == null

                            && DateOnly.FromDateTime(x.Fecha) >= inicio
                            && DateOnly.FromDateTime(x.Fecha) <= fin
                        )
                    )
                )
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<InssMovimientos?> ObtenerINSSMovimiento(int nominaEmpleadoId)
        {
            return await _context.InssMovimientos
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.NominaEmpleadoId == nominaEmpleadoId);
        }

        public async Task<Dictionary<int, NominaReporteInssResumenRow>> ObtenerResumenReporteInssAsync(int periodoId)
        {
            const string sql = @"
                SELECT
                    NE.Id AS NominaEmpleadoId,
                    ISNULL(B.TotalBonificaciones, 0) AS Bonificaciones,
                    ISNULL(D.TotalDeducciones, 0) AS Deducciones,
                    ISNULL(D.AdelantoBase, 0) AS AdelantoBase,
                    ISNULL(D.AdelantoBono, 0) AS AdelantoBono,
                    ISNULL(D.PrestamoBase, 0) AS PrestamoBase,
                    ISNULL(D.PrestamoBono, 0) AS PrestamoBono,
                    ISNULL(D.OtrasBase, 0) AS OtrasBase,
                    ISNULL(D.OtrasBono, 0) AS OtrasBono
                FROM RH.NominaEmpleados NE
                INNER JOIN RH.NominaPeriodos NP
                    ON NP.Id = NE.NominaPeriodoId
                OUTER APPLY
                (
                    SELECT
                        SUM(ISNULL(BN.Monto, 0)) AS TotalBonificaciones
                    FROM RH.Bonificaciones BN
                    WHERE BN.EmpleadoId = NE.EmpleadoId
                      AND ISNULL(BN.Aprobado, 0) = 1
                      AND ISNULL(BN.Activa, 1) = 1
                      AND ISNULL(BN.TipoNomina, 'EMPLEADO') = ISNULL(NP.TipoNomina, 'EMPLEADO')
                      AND
                      (
                          (ISNULL(BN.TipoBonificacion, 'UNICA') = 'UNICA'
                              AND BN.Fecha BETWEEN NP.FechaInicio AND NP.FechaFin)
                          OR
                          (ISNULL(BN.TipoBonificacion, 'UNICA') = 'CICLICA'
                              AND NP.FechaFin >= ISNULL(BN.FechaInicio, BN.Fecha)
                              AND NP.FechaInicio <= ISNULL(BN.FechaFin, NP.FechaFin))
                      )
                ) B
                OUTER APPLY
                (
                    SELECT
                        SUM(ISNULL(DE.MontoAplicadoBase, 0) + ISNULL(DE.MontoAplicadoBono, 0)) AS TotalDeducciones,
                        SUM(CASE
                            WHEN UPPER(CONCAT(ISNULL(DE.Referencia, ''), ' ', ISNULL(DE.Concepto, ''))) LIKE '%ADELANTO%'
                            THEN ISNULL(DE.MontoAplicadoBase, 0) ELSE 0 END) AS AdelantoBase,
                        SUM(CASE
                            WHEN UPPER(CONCAT(ISNULL(DE.Referencia, ''), ' ', ISNULL(DE.Concepto, ''))) LIKE '%ADELANTO%'
                            THEN ISNULL(DE.MontoAplicadoBono, 0) ELSE 0 END) AS AdelantoBono,
                        SUM(CASE
                            WHEN UPPER(CONCAT(ISNULL(DE.Referencia, ''), ' ', ISNULL(DE.Concepto, ''))) LIKE '%PRESTAMO%'
                              OR UPPER(CONCAT(ISNULL(DE.Referencia, ''), ' ', ISNULL(DE.Concepto, ''))) LIKE '%PRÉSTAMO%'
                            THEN ISNULL(DE.MontoAplicadoBase, 0) ELSE 0 END) AS PrestamoBase,
                        SUM(CASE
                            WHEN UPPER(CONCAT(ISNULL(DE.Referencia, ''), ' ', ISNULL(DE.Concepto, ''))) LIKE '%PRESTAMO%'
                              OR UPPER(CONCAT(ISNULL(DE.Referencia, ''), ' ', ISNULL(DE.Concepto, ''))) LIKE '%PRÉSTAMO%'
                            THEN ISNULL(DE.MontoAplicadoBono, 0) ELSE 0 END) AS PrestamoBono,
                        SUM(CASE
                            WHEN UPPER(CONCAT(ISNULL(DE.Referencia, ''), ' ', ISNULL(DE.Concepto, ''))) NOT LIKE '%ADELANTO%'
                             AND UPPER(CONCAT(ISNULL(DE.Referencia, ''), ' ', ISNULL(DE.Concepto, ''))) NOT LIKE '%PRESTAMO%'
                             AND UPPER(CONCAT(ISNULL(DE.Referencia, ''), ' ', ISNULL(DE.Concepto, ''))) NOT LIKE '%PRÉSTAMO%'
                            THEN ISNULL(DE.MontoAplicadoBase, 0) ELSE 0 END) AS OtrasBase,
                        SUM(CASE
                            WHEN UPPER(CONCAT(ISNULL(DE.Referencia, ''), ' ', ISNULL(DE.Concepto, ''))) NOT LIKE '%ADELANTO%'
                             AND UPPER(CONCAT(ISNULL(DE.Referencia, ''), ' ', ISNULL(DE.Concepto, ''))) NOT LIKE '%PRESTAMO%'
                             AND UPPER(CONCAT(ISNULL(DE.Referencia, ''), ' ', ISNULL(DE.Concepto, ''))) NOT LIKE '%PRÉSTAMO%'
                            THEN ISNULL(DE.MontoAplicadoBono, 0) ELSE 0 END) AS OtrasBono
                    FROM RH.Deducciones DE
                    WHERE DE.EmpleadoId = NE.EmpleadoId
                      AND ISNULL(DE.Aprobado, 0) = 1
                      AND
                      (
                          (DE.TipoDeduccion = 'UNICA'
                              AND DE.Fecha BETWEEN NP.FechaInicio AND NP.FechaFin)
                          OR
                          (DE.TipoDeduccion IN ('CICLICA', 'PORCENTUAL')
                              AND NP.FechaFin >= ISNULL(DE.FechaInicio, DE.Fecha)
                              AND NP.FechaInicio <= ISNULL(DE.FechaFin, NP.FechaFin))
                      )
                ) D
                WHERE NE.NominaPeriodoId = @PeriodoId;";

            var rows = await _context.SqlQueryAsync<NominaReporteInssResumenRow>(
                sql,
                new object[] { new SqlParameter("@PeriodoId", periodoId) });

            return rows.ToDictionary(x => x.NominaEmpleadoId, x => x);
        }

        public async Task<IrMovimientos?> ObtenerIRMovimiento(int nominaEmpleadoId)
        {
            var total = await _context.IrMovimientos
                .AsNoTracking()
                .Where(x => x.NominaEmpleadoId == nominaEmpleadoId)
                .SumAsync(x => x.MontoRetenido ?? 0);

            if (total <= 0)
                return null;

            return new IrMovimientos
            {
                NominaEmpleadoId = nominaEmpleadoId,
                MontoRetenido = total
            };
        }

        public (decimal InssLab, decimal InssPat, decimal Ir,decimal Ina) ObtenerTotalesFiscales(int periodoId)
        {
            var inss = _context.InssMovimientos
                .Where(x => x.NominaEmpleado.NominaPeriodoId == periodoId)
                .GroupBy(x => 1)
                .Select(g => new
                {
                    Laboral = g.Sum(x => x.AporteEmpleado),
                    Patronal = g.Sum(x => x.AportePatronal),
                    INATEC = g.Sum(x => (x.BaseCalculo ?? 0) * 0.02m)
                }).FirstOrDefault();

            var ir = _context.IrMovimientos
                .Where(x => x.NominaEmpleado.NominaPeriodoId == periodoId)
                .Sum(x => x.MontoRetenido);

            return (inss?.Laboral ?? 0, inss?.Patronal ?? 0, ir ?? 0, inss?.INATEC ?? 0);
        }

        public async Task<List<NominaEmpleados>> ObtenerNominasPorPeriodoAsync(int periodoId)
        {
            return await _context.Set<NominaEmpleados>()
                .Include(ne => ne.Empleado)
                .ThenInclude(e => e.Cargo)
                .Include(ne => ne.NominaDetalle)
                .Include(ne => ne.InssMovimientos)
                .Include(ne => ne.IrMovimientos)
                .Where(ne => ne.NominaPeriodoId == periodoId)
                .AsNoTracking()
                .OrderBy(ne => ne.Empleado.Nombres)
                .ThenBy(ne => ne.Empleado.Apellidos)
                .ToListAsync();
        }

        public class NominaReporteInssResumenRow
        {
            public int NominaEmpleadoId { get; set; }
            public decimal Bonificaciones { get; set; }
            public decimal Deducciones { get; set; }
            public decimal AdelantoBase { get; set; }
            public decimal AdelantoBono { get; set; }
            public decimal PrestamoBase { get; set; }
            public decimal PrestamoBono { get; set; }
            public decimal OtrasBase { get; set; }
            public decimal OtrasBono { get; set; }
        }
    }
}
