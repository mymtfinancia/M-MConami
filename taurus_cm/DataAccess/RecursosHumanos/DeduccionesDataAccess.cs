using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using taurus_cm.Models.RecursosHumanos.ViewModel;
using taurus_data.Constants;
using taurus_data.Interfaces;
using taurus_data.Models.Database;

namespace taurus_cm.DataAccess.RecursosHumanos
{
    public class DeduccionesDataAccess
    {
        private readonly credit_managerContext _context;
        private readonly IApplicationUser _applicationUser;

        public DeduccionesDataAccess(
            credit_managerContext context,
            IApplicationUser applicationUser)
        {
            _context = context;
            _applicationUser = applicationUser;
        }

        public async Task<DeduccionesIndexViewModel> ObtenerInicioAsync()
        {
            var usuario = ObtenerUsuarioActual();
            var empleadoActual = await ObtenerEmpleadoActualAsync();
            var empleadoIds = await ObtenerEmpleadoIdsVisiblesAsync();

            var modelo = new DeduccionesIndexViewModel
            {
                PuedeCrearRegistro = empleadoActual != null || PuedeGestionarDeducciones(usuario.IdPuesto),
                PuedeSeleccionarEmpleado = PuedeGestionarDeducciones(usuario.IdPuesto),
                EmpleadoActualId = empleadoActual?.Id,
                Conceptos = await ObtenerConceptosMovimientoAsync()
            };

            if (empleadoIds.Count == 0)
                return modelo;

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
                    x.SucursalTrabajoId,
                    x.FechaIngreso,
                    x.Bonofijo,
                    x.ViaticoExtra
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

            var deducciones = await _context.Deducciones
                .AsNoTracking()
                .Where(x => empleadoIds.Contains(x.EmpleadoId))
                .GroupBy(x => x.EmpleadoId)
                .Select(x => new
                {
                    EmpleadoId = x.Key,
                    TotalActivas = x.Count(y => y.Activa),
                    MontoActivo = x.Where(y => y.Activa).Sum(y => y.Monto ?? 0),
                    UltimaFecha = x.Max(y => (DateTime?)y.Fecha)
                })
                .ToDictionaryAsync(x => x.EmpleadoId, x => x);

            modelo.Empleados = empleados
                .OrderByDescending(x => x.Id == empleadoActual?.Id)
                .ThenBy(x => x.Nombres)
                .ThenBy(x => x.Apellidos)
                .Select(x =>
                {
                    deducciones.TryGetValue(x.Id, out var resumenDeduccion);

                    return new DeduccionEmpleadoListadoViewModel
                    {
                        EmpleadoId = x.Id,
                        NombreEmpleado = $"{x.Nombres} {x.Apellidos}".Trim(),
                        CodigoEmpleado = x.CodigoEmpleado ?? string.Empty,
                        Cargo = x.Cargo ?? "Sin cargo",
                        Sucursal = x.SucursalTrabajoId.HasValue && sucursales.TryGetValue(x.SucursalTrabajoId.Value, out var sucursal)
                            ? sucursal
                            : "Sin sucursal",
                        FechaIngreso = x.FechaIngreso,
                        BonoFijo = x.Bonofijo ?? 0,
                        ViaticoExtra = x.ViaticoExtra,
                        TotalDeduccionesActivas = resumenDeduccion?.TotalActivas ?? 0,
                        MontoDeduccionesActivas = resumenDeduccion?.MontoActivo ?? 0,
                        TotalPrestamosActivos = 0,
                        SaldoPrestamosActivos = 0,
                        UltimoMovimiento = resumenDeduccion?.UltimaFecha,
                        EsEmpleadoActual = x.Id == empleadoActual?.Id
                    };
                })
                .ToList();

            return modelo;
        }

        public async Task<DeduccionEmpleadoDetalleViewModel?> ObtenerDetalleEmpleadoAsync(int empleadoId)
        {
            if (!await PuedeVerEmpleadoAsync(empleadoId))
                throw new UnauthorizedAccessException("No tienes permisos para ver este colaborador.");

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

            var deducciones = await _context.Deducciones
                .AsNoTracking()
                .Where(x => x.EmpleadoId == empleadoId)
                .OrderByDescending(x => x.Fecha)
                .ThenByDescending(x => x.Id)
                .Select(x => new DeduccionRegistroListadoViewModel
                {
                    Id = x.Id,
                    Fecha = x.Fecha,
                    FechaInicio = x.FechaInicio,
                    FechaFin = x.FechaFin,
                    Monto = x.Monto ?? 0,
                    Concepto = x.Concepto ?? string.Empty,
                    TipoAplicacion = x.TipoAplicacion ?? string.Empty,
                    TipoDeduccion = x.TipoDeduccion ?? string.Empty,
                    TipoNomina = x.TipoNomina ?? "EMPLEADO",
                    Porcentaje = x.Porcentaje,
                    MontoAplicadoBase = x.MontoAplicadoBase ?? 0,
                    MontoAplicadoBono = x.MontoAplicadoBono ?? 0,
                    AfectaIr = x.AfectaIr ?? false,
                    PrestacionesLey = x.PrestacionesLey,
                    Aprobado = x.Aprobado ?? false,
                    Activa = x.Activa,
                    PuedeDescartar = x.Activa
                })
                .ToListAsync();

            return new DeduccionEmpleadoDetalleViewModel
            {
                EmpleadoId = empleado.Id,
                NombreEmpleado = $"{empleado.Nombres} {empleado.Apellidos}".Trim(),
                CodigoEmpleado = empleado.CodigoEmpleado ?? string.Empty,
                Cargo = empleado.Cargo?.Nombre ?? "Sin cargo",
                Sucursal = sucursal ?? "Sin sucursal",
                FechaIngreso = empleado.FechaIngreso,
                SalarioBase = empleado.SalarioBase,
                BonoFijo = empleado.Bonofijo ?? 0,
                ViaticoExtra = empleado.ViaticoExtra,
                PuedeCrearRegistro = await PuedeCrearRegistroParaEmpleadoAsync(empleado.Id),
                PuedeDescartarRegistro = await PuedeCrearRegistroParaEmpleadoAsync(empleado.Id),
                Deducciones = deducciones,
                Prestamos = new List<PrestamoListadoViewModel>(),
                Conceptos = await ObtenerConceptosMovimientoAsync()
            };
        }

        public async Task<DeduccionesCreditosActivosViewModel> ObtenerCreditosActivosAsync()
        {
            var empleadoIds = await ObtenerEmpleadoIdsVisiblesAsync();
            var modelo = new DeduccionesCreditosActivosViewModel
            {
                PuedeCrearRegistro = PuedeGestionarDeducciones(ObtenerUsuarioActual().IdPuesto),
                Conceptos = await ObtenerConceptosMovimientoAsync(),
                TieneNominaEmpleadoAbierta = await _context.NominaPeriodos
                    .AsNoTracking()
                    .AnyAsync(x => x.EstadoId == 1 && (x.TipoNomina ?? "EMPLEADO") == "EMPLEADO"),
                TieneNominaEmpleadoCalculada = await _context.NominaPeriodos
                    .AsNoTracking()
                    .Where(x => x.EstadoId == 1 && (x.TipoNomina ?? "EMPLEADO") == "EMPLEADO")
                    .Join(
                        _context.NominaEmpleados.AsNoTracking(),
                        periodo => periodo.Id,
                        nominaEmpleado => nominaEmpleado.NominaPeriodoId,
                        (periodo, nominaEmpleado) => nominaEmpleado.Id)
                    .AnyAsync()
            };

            if (empleadoIds.Count == 0)
                return modelo;

            const string sql = @"
                IF OBJECT_ID('Credito.Cartera', 'U') IS NULL
                   OR OBJECT_ID('Credito.PlanDePago', 'U') IS NULL
                BEGIN
                    SELECT
                        CAST(0 AS INT) AS EmpleadoId,
                        CAST('' AS NVARCHAR(50)) AS CodigoEmpleado,
                        CAST('' AS NVARCHAR(250)) AS NombreEmpleado,
                        CAST('' AS NVARCHAR(150)) AS Cargo,
                        CAST('' AS NVARCHAR(150)) AS Sucursal,
                        CAST('' AS NVARCHAR(50)) AS Cedula,
                        CAST(0 AS INT) AS CreditoId,
                        CAST('' AS NVARCHAR(50)) AS CodigoCredito,
                        CAST(NULL AS INT) AS NumeroCuota,
                        CAST(NULL AS DATETIME) AS FechaCuota,
                        CAST(0 AS INT) AS NominaPeriodoId,
                        CAST(NULL AS DATETIME) AS NominaFechaInicio,
                        CAST(NULL AS DATETIME) AS NominaFechaFin,
                        CAST(0 AS DECIMAL(18,2)) AS SalarioBase,
                        CAST(0 AS DECIMAL(18,2)) AS BonoFijo,
                        CAST(0 AS DECIMAL(18,2)) AS BonificacionesActivas,
                        CAST(0 AS DECIMAL(18,2)) AS DeduccionesActivas,
                        CAST(0 AS DECIMAL(18,2)) AS SaldoCredito,
                        CAST(0 AS DECIMAL(18,2)) AS MontoCuota,
                        CAST(0 AS DECIMAL(18,2)) AS MontoPendienteCuota,
                        CAST(0 AS DECIMAL(18,2)) AS MontoCuotaSugerido
                    WHERE 1 = 0;
                    RETURN;
                END;

                SELECT
                    E.Id AS EmpleadoId,
                    ISNULL(E.CodigoEmpleado, '') AS CodigoEmpleado,
                    LTRIM(RTRIM(CONCAT(ISNULL(E.Nombres, ''), ' ', ISNULL(E.Apellidos, '')))) AS NombreEmpleado,
                    ISNULL(CG.Nombre, 'Sin cargo') AS Cargo,
                    ISNULL(S.Nombre, 'Sin sucursal') AS Sucursal,
                    ISNULL(E.Cedula, '') AS Cedula,
                    C.IdCredito AS CreditoId,
                    ISNULL(C.CodigoCredito, CONVERT(NVARCHAR(50), C.IdCredito)) AS CodigoCredito,
                    P.NumeroCuota,
                    P.FechaPago AS FechaCuota,
                    NOM.NominaPeriodoId,
                    NOM.FechaInicio AS NominaFechaInicio,
                    NOM.FechaFin AS NominaFechaFin,
                    CAST(ISNULL(NOM.SalarioBasePeriodo, 0) AS DECIMAL(18,2)) AS SalarioBase,
                    CAST(ISNULL(NOM.BonoFijoPeriodo, 0) AS DECIMAL(18,2)) AS BonoFijo,
                    CAST(
                        CASE
                            WHEN ISNULL(NOM.BonificacionesPeriodo, 0) > ISNULL(BN.TotalBonificaciones, 0)
                            THEN ISNULL(NOM.BonificacionesPeriodo, 0)
                            ELSE ISNULL(BN.TotalBonificaciones, 0)
                        END
                    AS DECIMAL(18,2)) AS BonificacionesActivas,
                    CAST(
                        CASE
                            WHEN ISNULL(NOM.TotalDeduccionesPeriodo, 0) > ISNULL(DE.TotalDeducciones, 0)
                            THEN ISNULL(NOM.TotalDeduccionesPeriodo, 0)
                            ELSE ISNULL(DE.TotalDeducciones, 0)
                        END
                    AS DECIMAL(18,2)) AS DeduccionesActivas,
                    CAST(ISNULL(C.Saldo, 0) AS DECIMAL(18,2)) AS SaldoCredito,
                    CAST(ISNULL(P.Cuota, 0) AS DECIMAL(18,2)) AS MontoCuota,
                    CAST(CASE WHEN ISNULL(P.MontoPendiente, 0) > 0 THEN P.MontoPendiente ELSE 0 END AS DECIMAL(18,2)) AS MontoPendienteCuota,
                    CAST(
                        CASE
                            WHEN C.Saldo <= 0 OR P.Id IS NULL THEN 0
                            WHEN C.Saldo <
                                CASE WHEN ISNULL(P.MontoPendiente, 0) > 0 THEN P.MontoPendiente ELSE P.Cuota END
                            THEN C.Saldo
                            ELSE CASE WHEN ISNULL(P.MontoPendiente, 0) > 0 THEN P.MontoPendiente ELSE P.Cuota END
                        END
                    AS DECIMAL(18,2)) AS MontoCuotaSugerido
                FROM RH.Empleados E
                INNER JOIN Credito.Cartera C
                    ON REPLACE(REPLACE(ISNULL(C.Cedula, ''), '-', ''), ' ', '')
                     = REPLACE(REPLACE(ISNULL(E.Cedula, ''), '-', ''), ' ', '')
                OUTER APPLY
                (
                    SELECT TOP 1
                        PP.Id,
                        PP.NumeroCuota,
                        PP.FechaPago,
                        PP.Cuota,
                        PP.MontoPendiente
                    FROM Credito.PlanDePago PP
                    WHERE PP.IdCredito = C.IdCredito
                      AND PP.IdEstadoCuota = 1
                    ORDER BY PP.FechaPago, PP.NumeroCuota, PP.Id
                ) P
                LEFT JOIN RH.Cargos CG
                    ON CG.Id = E.CargoId
                LEFT JOIN Catalogo.Sucursal S
                    ON S.Id = E.SucursalTrabajoId
                OUTER APPLY
                (
                    SELECT TOP 1
                        NP.Id AS NominaPeriodoId,
                        NP.FechaInicio,
                        NP.FechaFin,
                        NE.SalarioBase AS SalarioBasePeriodo,
                        NE.BonoFijo AS BonoFijoPeriodo,
                        CASE
                            WHEN ISNULL(NE.TotalIngresos, ISNULL(NE.TotalIngresosBase, 0) + ISNULL(NE.TotalIngresosBono, 0)) - ISNULL(NE.SalarioBase, 0) - ISNULL(NE.BonoFijo, 0) > 0
                            THEN ISNULL(NE.TotalIngresos, ISNULL(NE.TotalIngresosBase, 0) + ISNULL(NE.TotalIngresosBono, 0)) - ISNULL(NE.SalarioBase, 0) - ISNULL(NE.BonoFijo, 0)
                            ELSE 0
                        END AS BonificacionesPeriodo,
                        ISNULL(NE.TotalDeducciones, 0) AS TotalDeduccionesPeriodo
                    FROM RH.NominaEmpleados NE
                    INNER JOIN RH.NominaPeriodos NP
                        ON NP.Id = NE.NominaPeriodoId
                    WHERE NE.EmpleadoId = E.Id
                      AND ISNULL(NP.TipoNomina, 'EMPLEADO') = 'EMPLEADO'
                      AND NP.EstadoId = 1
                    ORDER BY ISNULL(NP.FechaInicio, NP.CreadoEn) DESC, NP.Id DESC
                ) NOM
                OUTER APPLY
                (
                    SELECT SUM(ISNULL(B.Monto, 0)) AS TotalBonificaciones
                    FROM RH.Bonificaciones B
                    WHERE B.EmpleadoId = E.Id
                      AND ISNULL(B.Activa, 1) = 1
                      AND ISNULL(B.Aprobado, 0) = 1
                      AND ISNULL(B.TipoNomina, 'EMPLEADO') = 'EMPLEADO'
                      AND
                      (
                          NOM.FechaInicio IS NULL
                          OR
                          (
                              ISNULL(B.TipoBonificacion, 'UNICA') = 'UNICA'
                              AND B.Fecha BETWEEN NOM.FechaInicio AND NOM.FechaFin
                          )
                          OR
                          (
                              ISNULL(B.TipoBonificacion, 'UNICA') = 'CICLICA'
                              AND NOM.FechaFin >= ISNULL(B.FechaInicio, B.Fecha)
                              AND NOM.FechaInicio <= ISNULL(B.FechaFin, NOM.FechaFin)
                          )
                      )
                ) BN
                OUTER APPLY
                (
                    SELECT SUM(ISNULL(D.Monto, 0)) AS TotalDeducciones
                    FROM RH.Deducciones D
                    WHERE D.EmpleadoId = E.Id
                      AND ISNULL(D.Activa, 1) = 1
                      AND ISNULL(D.Aprobado, 0) = 1
                      AND ISNULL(D.TipoNomina, 'EMPLEADO') = 'EMPLEADO'
                      AND
                      (
                          NOM.FechaInicio IS NULL
                          OR
                          (
                              ISNULL(D.TipoDeduccion, 'UNICA') = 'UNICA'
                              AND D.Fecha BETWEEN NOM.FechaInicio AND NOM.FechaFin
                          )
                          OR
                          (
                              ISNULL(D.TipoDeduccion, 'UNICA') IN ('CICLICA', 'PORCENTUAL')
                              AND NOM.FechaFin >= ISNULL(D.FechaInicio, D.Fecha)
                              AND NOM.FechaInicio <= ISNULL(D.FechaFin, NOM.FechaFin)
                          )
                      )
                ) DE
                WHERE E.EstadoId = 2
                  AND ISNULL(E.Cedula, '') <> ''
                  AND NOM.NominaPeriodoId IS NOT NULL
                  AND C.Saldo > 0
                  AND P.Id IS NOT NULL
                  AND NOT EXISTS
                  (
                      SELECT 1
                      FROM RH.Deducciones DA
                      WHERE DA.EmpleadoId = E.Id
                        AND ISNULL(DA.Activa, 1) = 1
                        AND ISNULL(DA.Aprobado, 0) = 1
                        AND ISNULL(DA.TipoDeduccion, 'UNICA') = 'UNICA'
                        AND ISNULL(DA.TipoNomina, 'EMPLEADO') = 'EMPLEADO'
                        AND DA.Fecha BETWEEN NOM.FechaInicio AND NOM.FechaFin
                        AND DA.Concepto = CONCAT('Pago de prestamo - ', ISNULL(C.CodigoCredito, CONVERT(NVARCHAR(50), C.IdCredito)))
                  )
                ORDER BY S.Nombre, E.Nombres, E.Apellidos, P.FechaPago;";

            var filas = await _context.SqlQueryAsync<DeduccionCreditoActivoViewModel>(sql);

            modelo.Creditos = filas
                .Where(x => empleadoIds.Contains(x.EmpleadoId))
                .Where(x => x.MontoCuotaSugerido > 0)
                .ToList();

            return modelo;
        }

        public async Task<List<EmpleadoSelectVM>> ObtenerEmpleadosParaFormularioAsync()
        {
            var empleadoIds = await ObtenerEmpleadoIdsVisiblesAsync();

            if (empleadoIds.Count == 0)
                return new List<EmpleadoSelectVM>();

            var empleados = await _context.Empleados
                .AsNoTracking()
                .Where(x => empleadoIds.Contains(x.Id))
                .Select(x => new
                {
                    x.Id,
                    x.CodigoEmpleado,
                    x.Nombres,
                    x.Apellidos,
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

            return empleados
                .OrderBy(x => x.Nombres)
                .ThenBy(x => x.Apellidos)
                .Select(x => new EmpleadoSelectVM
                {
                    Id = x.Id,
                    Codigo = x.CodigoEmpleado ?? string.Empty,
                    Sucursal = x.SucursalTrabajoId.HasValue && sucursales.TryGetValue(x.SucursalTrabajoId.Value, out var sucursal)
                        ? sucursal
                        : "Sin sucursal",
                    Nombre = $"{x.CodigoEmpleado} - {x.Nombres} {x.Apellidos}".Trim()
                })
                .ToList();
        }

        public async Task CrearRegistroAsync(DeduccionCreateViewModel vm, Guid usuarioId)
        {
            var empleadoId = await ResolverEmpleadoIdAsync(vm.EmpleadoId);

            ValidarModelo(vm);
            await ValidarTipoNominaPermitidoAsync(empleadoId, vm.TipoNomina);
            await ValidarTipoAplicacionPermitidaAsync(empleadoId, vm.TipoAplicacion, vm.TipoNomina);

            if (vm.TipoNomina is "EMPLEADO" or "PERIODO_PRUEBA")
                await ValidarProteccionMinimaNominaAsync(empleadoId, vm.FechaInicio.Date, vm.TipoAplicacion, vm.Monto);

            switch (vm.TipoDeduccion)
            {
                case "UNICA":
                    await _context.Database.ExecuteSqlInterpolatedAsync($@"
                        EXEC RH.SP_CrearDeduccionUnica
                            @EmpleadoId={empleadoId},
                            @Fecha={vm.FechaInicio.Date},
                            @Monto={vm.Monto},
                            @Concepto={vm.Concepto},
                            @AfectaIR={vm.AfectaIR},
                            @TipoAplicacion={vm.TipoAplicacion},
                            @TipoNomina={vm.TipoNomina},
                            @PrestacionesLey={vm.PrestacionesLey}");
                    break;

                case "CICLICA":
                    await _context.Database.ExecuteSqlInterpolatedAsync($@"
                        EXEC RH.SP_CrearDeduccionCiclica
                            @EmpleadoId={empleadoId},
                            @FechaInicio={vm.FechaInicio.Date},
                            @FechaFin={vm.FechaFin},
                            @Monto={vm.Monto},
                            @Concepto={vm.Concepto},
                            @AfectaIR={vm.AfectaIR},
                            @TipoAplicacion={vm.TipoAplicacion},
                            @TipoNomina={vm.TipoNomina},
                            @PrestacionesLey={vm.PrestacionesLey}");
                    break;

                default:
                    throw new InvalidOperationException("Tipo de deduccion invalido.");
            }
        }

        public async Task<List<TipoNominaDisponibleDeduccionViewModel>> ObtenerTiposNominaDisponiblesAsync(int empleadoId)
        {
            if (!await PuedeVerEmpleadoAsync(empleadoId))
                throw new UnauthorizedAccessException("No tienes permisos para consultar este colaborador.");

            var empleado = await _context.Empleados
                .AsNoTracking()
                .Where(x => x.Id == empleadoId)
                .Select(x => new
                {
                    x.Id,
                    x.PeriodoPrueba
                })
                .FirstOrDefaultAsync();

            if (empleado == null)
                throw new InvalidOperationException("El colaborador no existe.");

            var tienePeriodoPruebaAbierto = empleado.PeriodoPrueba
                && await _context.NominaPeriodos
                    .AsNoTracking()
                    .AnyAsync(x => x.EstadoId == 1 && (x.TipoNomina ?? "EMPLEADO") == "PERIODO_PRUEBA");

            if (tienePeriodoPruebaAbierto)
            {
                return new List<TipoNominaDisponibleDeduccionViewModel>
                {
                    new() { Codigo = "PERIODO_PRUEBA", Nombre = "Nomina periodo de prueba" }
                };
            }

            return new List<TipoNominaDisponibleDeduccionViewModel>
            {
                new() { Codigo = "EMPLEADO", Nombre = "Nomina empleado" },
                new() { Codigo = "COMISION", Nombre = "Nomina comision" }
            };
        }

        public async Task DescartarRegistroAsync(int deduccionId, string? motivo)
        {
            var registro = await _context.Deducciones
                .AsNoTracking()
                .Where(x => x.Id == deduccionId)
                .Select(x => new
                {
                    x.Id,
                    x.EmpleadoId,
                    x.Activa,
                    x.TipoDeduccion
                })
                .FirstOrDefaultAsync();

            if (registro == null)
                throw new InvalidOperationException("La deduccion no existe.");

            if (!await PuedeCrearRegistroParaEmpleadoAsync(registro.EmpleadoId))
                throw new UnauthorizedAccessException("No tienes permisos para descartar esta deduccion.");

            if (!registro.Activa)
                throw new InvalidOperationException("La deduccion ya esta descartada.");

            if (registro.TipoDeduccion == "PORCENTUAL")
                throw new InvalidOperationException("Las deducciones porcentuales deben ajustarse directamente en su configuracion.");

            await _context.Database.ExecuteSqlInterpolatedAsync($@"
                EXEC RH.SP_DescartarDeduccion
                    @DeduccionId={deduccionId},
                    @Motivo={motivo}");
        }

        private async Task ValidarProteccionMinimaNominaAsync(
            int empleadoId,
            DateTime fechaProceso,
            string tipoAplicacion,
            decimal monto)
        {
            var configuracion = await _context.DatosInstitucion
                .AsNoTracking()
                .Select(x => new
                {
                    x.PorcentageActivo,
                    x.PorcentageMinimoNomina
                })
                .FirstOrDefaultAsync();

            if (configuracion?.PorcentageActivo != true)
                return;

            var proyecciones = await _context.SqlQueryAsync<DeduccionAdelantoSalarioRowViewModel>(
                "EXEC RH.SP_ProyectarAdelantoSalario @FechaProceso, @SucursalTrabajoId, @EmpleadoId",
                new object[]
                {
                    new SqlParameter("@FechaProceso", fechaProceso.Date),
                    new SqlParameter("@SucursalTrabajoId", DBNull.Value),
                    new SqlParameter("@EmpleadoId", empleadoId)
                });

            var proyeccion = proyecciones.FirstOrDefault();

            if (proyeccion == null)
                throw new InvalidOperationException("No se pudo proyectar el disponible del colaborador para validar la deduccion.");

            var disponiblePorAplicacion = tipoAplicacion switch
            {
                "BASE" => proyeccion.NetoBase,
                "BONO" => proyeccion.NetoBono,
                "MIXTO" => proyeccion.NetoDisponible,
                _ => 0
            };

            if (monto > disponiblePorAplicacion)
                throw new InvalidOperationException("El monto supera el disponible del tipo de aplicacion seleccionado.");

            var porcentajeMinimo = Math.Clamp(configuracion.PorcentageMinimoNomina, 0, 100);
            var ingresosPeriodo = proyeccion.IngresosBase + proyeccion.IngresosBono;
            var minimoRetenido = Math.Round(ingresosPeriodo * porcentajeMinimo / 100m, 2);
            var disponibleGlobal = proyeccion.NetoDisponible - minimoRetenido;

            if (disponibleGlobal < 0)
                disponibleGlobal = 0;

            if (monto > disponibleGlobal)
            {
                throw new InvalidOperationException(
                    $"El monto supera el disponible permitido. La configuracion exige dejar al colaborador al menos el {porcentajeMinimo}% de su nomina proyectada (C$ {minimoRetenido:N2}). Disponible maximo: C$ {disponibleGlobal:N2}.");
            }
        }

        private async Task<int> ResolverEmpleadoIdAsync(int empleadoId)
        {
            var usuario = ObtenerUsuarioActual();
            var empleadoActual = await ObtenerEmpleadoActualAsync();

            if (!PuedeGestionarDeducciones(usuario.IdPuesto))
            {
                if (empleadoActual == null)
                    throw new InvalidOperationException("Tu usuario no tiene un colaborador vinculado.");

                return empleadoActual.Id;
            }

            if (empleadoId <= 0)
                throw new InvalidOperationException("Debes seleccionar un colaborador.");

            if (!await PuedeVerEmpleadoAsync(empleadoId))
                throw new UnauthorizedAccessException("No tienes permisos para registrar deducciones para este colaborador.");

            return empleadoId;
        }

        private static void ValidarModelo(DeduccionCreateViewModel vm)
        {
            vm.TipoDeduccion = (vm.TipoDeduccion ?? string.Empty).Trim().ToUpperInvariant();
            vm.TipoAplicacion = (vm.TipoAplicacion ?? string.Empty).Trim().ToUpperInvariant();
            vm.TipoNomina = string.IsNullOrWhiteSpace(vm.TipoNomina)
                ? "EMPLEADO"
                : vm.TipoNomina.Trim().ToUpperInvariant();

            if (string.IsNullOrWhiteSpace(vm.TipoDeduccion))
                throw new InvalidOperationException("Debes indicar el tipo de deduccion.");

            if (string.IsNullOrWhiteSpace(vm.Concepto))
                throw new InvalidOperationException("Debes indicar el concepto.");

            if (vm.Monto <= 0)
                throw new InvalidOperationException("El monto debe ser mayor a cero.");

            if (vm.FechaInicio == default)
                throw new InvalidOperationException("Debes indicar la fecha de inicio.");

            if (vm.TipoAplicacion is not ("BASE" or "BONO" or "MIXTO"))
                throw new InvalidOperationException("Tipo de aplicacion invalido.");

            if (vm.TipoNomina is not ("EMPLEADO" or "COMISION" or "PERIODO_PRUEBA"))
                throw new InvalidOperationException("Tipo de nomina invalido.");

            if (vm.TipoNomina == "COMISION" && vm.TipoAplicacion != "BONO")
                throw new InvalidOperationException("Las deducciones de nomina comision solo pueden aplicarse al viatico.");

            if (vm.TipoDeduccion == "CICLICA")
            {
                if (!vm.FechaFin.HasValue)
                    throw new InvalidOperationException("Debes indicar la fecha final para la deduccion ciclica.");

                if (vm.FechaFin.Value.Date < vm.FechaInicio.Date)
                    throw new InvalidOperationException("La fecha final no puede ser menor a la inicial.");
            }

            if (vm.TipoDeduccion is not ("UNICA" or "CICLICA"))
                throw new InvalidOperationException("Tipo de deduccion invalido.");
        }

        private async Task ValidarTipoNominaPermitidoAsync(int empleadoId, string tipoNomina)
        {
            var tiposPermitidos = await ObtenerTiposNominaDisponiblesAsync(empleadoId);

            if (!tiposPermitidos.Any(x => x.Codigo == tipoNomina))
                throw new InvalidOperationException("La nomina destino seleccionada no esta disponible para este colaborador.");
        }

        private async Task ValidarTipoAplicacionPermitidaAsync(int empleadoId, string tipoAplicacion, string tipoNomina)
        {
            if (tipoNomina == "COMISION")
                return;

            if (tipoAplicacion == "BASE")
                return;

            var viatico = await _context.Empleados
                .AsNoTracking()
                .Where(x => x.Id == empleadoId)
                .Select(x => (x.Bonofijo ?? 0) + x.ViaticoExtra)
                .FirstOrDefaultAsync();

            if (viatico <= 0)
                throw new InvalidOperationException("Este colaborador no tiene viatico. La deduccion solo puede aplicarse al salario base.");
        }

        private async Task<List<ConceptoMovimientoRhViewModel>> ObtenerConceptosMovimientoAsync()
        {
            const string sql = @"
                IF OBJECT_ID('RH.ConceptosMovimientoRH', 'U') IS NULL
                BEGIN
                    SELECT
                        CAST(0 AS INT) AS Id,
                        CAST('DEDUCCION' AS VARCHAR(20)) AS TipoMovimiento,
                        CAST('' AS VARCHAR(50)) AS Codigo,
                        CAST('' AS NVARCHAR(150)) AS Nombre,
                        CAST(0 AS INT) AS Orden
                    WHERE 1 = 0;
                END
                ELSE
                BEGIN
                    SELECT
                        Id,
                        TipoMovimiento,
                        Codigo,
                        Nombre,
                        Orden
                    FROM RH.ConceptosMovimientoRH
                    WHERE TipoMovimiento = 'DEDUCCION'
                      AND Activo = 1
                      AND Codigo <> 'PRESTAMO'
                      AND Codigo <> 'ADELANTO'
                    ORDER BY Orden, Nombre;
                END";

            var conceptos = await _context.SqlQueryAsync<ConceptoMovimientoRhViewModel>(sql);

            if (conceptos.Count > 0)
                return conceptos;

            return new List<ConceptoMovimientoRhViewModel>
            {
                new() { TipoMovimiento = "DEDUCCION", Codigo = "DEDUCCION_INTERNA", Nombre = "Deduccion interna", Orden = 2 },
                new() { TipoMovimiento = "DEDUCCION", Codigo = "EMBARGO", Nombre = "Embargo", Orden = 3 },
                new() { TipoMovimiento = "DEDUCCION", Codigo = "OTROS", Nombre = "Otros", Orden = 99 }
            };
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
                || usuario.IdPuesto == (int)EnumPuestos.GerenteOperativa)
            {
                return await query
                    .Where(x => x.SucursalTrabajoId == usuario.IdSucursal)
                    .Select(x => x.Id)
                    .ToHashSetAsync();
            }

            var empleadoActual = await ObtenerEmpleadoActualAsync();
            return empleadoActual != null ? new HashSet<int> { empleadoActual.Id } : new HashSet<int>();
        }

        private bool PuedeGestionarDeducciones(int idPuesto)
        {
            return idPuesto == (int)EnumPuestos.SuperAdministrador
                || idPuesto == (int)EnumPuestos.GerenteGeneral
                || idPuesto == (int)EnumPuestos.GerenteRegional
                || idPuesto == (int)EnumPuestos.SupervisorDeCreditos
                || idPuesto == (int)EnumPuestos.GerenteOperativa;
        }

        private async Task<bool> PuedeVerEmpleadoAsync(int empleadoId)
        {
            var visibles = await ObtenerEmpleadoIdsVisiblesAsync();
            return visibles.Contains(empleadoId);
        }

        private async Task<bool> PuedeCrearRegistroParaEmpleadoAsync(int empleadoId)
        {
            var usuario = ObtenerUsuarioActual();

            if (PuedeGestionarDeducciones(usuario.IdPuesto))
                return await PuedeVerEmpleadoAsync(empleadoId);

            var empleadoActual = await ObtenerEmpleadoActualAsync();
            return empleadoActual != null && empleadoActual.Id == empleadoId;
        }

        private async Task<List<PrestamoEmpleadoQueryRow>> ObtenerPrestamosRawAsync()
        {
            const string sql = @"
                SELECT
                    PE.Id,
                    PE.EmpleadoId,
                    PE.Fecha,
                    PE.Monto,
                    PE.Cuotas,
                    PE.CuotaMonto,
                    PE.Saldo,
                    PE.TipoAplicacion,
                    PE.Frecuencia,
                    PE.Observacion,
                    EPR.Codigo AS EstadoCodigo,
                    EPR.Nombre AS EstadoNombre,
                    ISNULL(X.CuotasPagadas, 0) AS CuotasPagadas,
                    ISNULL(X.CuotasPendientes, 0) AS CuotasPendientes,
                    X.ProximoVencimiento
                FROM RH.PrestamosEmpleados PE
                LEFT JOIN RH.EstadoProcesoRH EPR
                    ON EPR.Id = PE.EstadoProcesoId
                OUTER APPLY
                (
                    SELECT
                        SUM(CASE WHEN PD.Pagado = 1 THEN 1 ELSE 0 END) AS CuotasPagadas,
                        SUM(CASE WHEN PD.Pagado = 0 THEN 1 ELSE 0 END) AS CuotasPendientes,
                        MIN(CASE WHEN PD.Pagado = 0 THEN PD.FechaVencimiento END) AS ProximoVencimiento
                    FROM RH.PrestamosDetalle PD
                    WHERE PD.PrestamoEmpleadoId = PE.Id
                ) X";

            return await _context.SqlQueryAsync<PrestamoEmpleadoQueryRow>(sql);
        }

        private static DateTime? MaxDate(DateTime? first, DateTime? second)
        {
            if (!first.HasValue)
                return second;

            if (!second.HasValue)
                return first;

            return first >= second ? first : second;
        }

        private sealed class PrestamoEmpleadoQueryRow
        {
            public int Id { get; set; }
            public int EmpleadoId { get; set; }
            public DateTime Fecha { get; set; }
            public decimal Monto { get; set; }
            public int Cuotas { get; set; }
            public decimal CuotaMonto { get; set; }
            public decimal Saldo { get; set; }
            public string? TipoAplicacion { get; set; }
            public string? Frecuencia { get; set; }
            public string? Observacion { get; set; }
            public string? EstadoCodigo { get; set; }
            public string? EstadoNombre { get; set; }
            public int CuotasPagadas { get; set; }
            public int CuotasPendientes { get; set; }
            public DateTime? ProximoVencimiento { get; set; }
        }
    }
}
