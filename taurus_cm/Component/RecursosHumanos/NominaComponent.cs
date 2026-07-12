using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Globalization;
using System.Security.Claims;
using taurus_cm.DataAccess.RecursosHumanos;
using taurus_cm.Models.RecursosHumanos.ViewModel;
using taurus_data.Models.Database;

namespace taurus_cm.Component.RecursosHumanos
{
    public class NominaComponent
    {
        private const int ESTADO_ABIERTA = 1;
        private const int ESTADO_CERRADA = 2;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly NominaDataAccess _nominaData;

        public NominaComponent(credit_managerContext context, IHttpContextAccessor httpContextAccessor)
        {
            _nominaData = new NominaDataAccess(context, httpContextAccessor);
            _httpContextAccessor = httpContextAccessor;
        }

        public List<NominaViewModels.PeriodoNominaViewModel> ObtenerListadoPeriodos()
        {
            var periodos = _nominaData.ObtenerPeriodosConTotales();
            var cultura = new CultureInfo("es-NI");

            return periodos.Select(x =>
            {
                var frecuenciaCalculada = "Especial";
                if (x.FechaInicio != DateOnly.MinValue && x.FechaFin != DateOnly.MinValue)
                {
                    var dias = x.FechaFin.DayNumber - x.FechaInicio.DayNumber + 1;
                    if (dias >= 28) frecuenciaCalculada = "Mensual";
                    else if (dias >= 13 && dias <= 16) frecuenciaCalculada = "Quincenal";
                    else if (dias == 7) frecuenciaCalculada = "Semanal";
                }

                x.NombrePeriodo = x.FechaInicio != DateOnly.MinValue
                    ? x.FechaInicio.ToString("MMMM yyyy", cultura).ToUpper()
                    : "SIN FECHA";

                x.TipoNomina = $"{ObtenerTextoTipoNomina(x.TipoNominaCodigo)} - {frecuenciaCalculada}";

                x.RangoFechas = x.FechaInicio != DateOnly.MinValue && x.FechaFin != DateOnly.MinValue
                    ? $"{x.FechaInicio:dd MMM} - {x.FechaFin:dd MMM}"
                    : "-";

                x.EstadoNombre = x.EstadoId == ESTADO_ABIERTA ? "Abierta" : "Cerrada";

                return x;
            }).ToList();
        }

        public NominaViewModels.GestionNominaViewModel ObtenerGestionNomina(int periodoId)
        {
            var periodo = _nominaData.ObtenerPeriodoPorId(periodoId);
            if (periodo == null) throw new Exception("Periodo no encontrado");

            var cultura = new CultureInfo("es-NI");

            var detalles = _nominaData.ObtenerDetallesNomina(periodoId);
            var fiscales = _nominaData.ObtenerTotalesFiscales(periodoId);

            var modelo = new NominaViewModels.GestionNominaViewModel
            {
                PeriodoId = periodo.Id,
                NombrePeriodo = periodo.FechaInicio.HasValue
                    ? periodo.FechaInicio.Value.ToString("MMMM yyyy", cultura).ToUpper()
                    : "SIN FECHA",
                RangoFechas = periodo.FechaInicio.HasValue && periodo.FechaFin.HasValue
                    ? $"{periodo.FechaInicio.Value:dd/MM/yyyy} - {periodo.FechaFin.Value:dd/MM/yyyy}"
                    : "-",
                FechaPago = periodo.FechaFin.HasValue ? DateOnly.FromDateTime(periodo.FechaFin.Value) : DateOnly.MinValue,
                TipoNomina = periodo.TipoNomina ?? "EMPLEADO",
                TipoNominaTexto = ObtenerTextoTipoNomina(periodo.TipoNomina ?? "EMPLEADO"),
                EstadoId = periodo.EstadoId ?? 0,
                EstadoNombre = periodo.EstadoId == ESTADO_ABIERTA ? "Abierta" : "Procesada",
                Detalles = detalles,
                TotalIngresosGeneral = detalles.Sum(x => x.Ingresos),
                TotalDeduccionesGeneral = detalles.Sum(x => x.Deducciones),
                TotalINSSLaboral = fiscales.InssLab,
                TotalINSSPatronal = fiscales.InssPat,
                TotalIR = fiscales.Ir,
                TotalINATEC = fiscales.Ina
            };

            return modelo;
        }

        public string ObtenerTextoUltimoPeriodo(string tipoNomina = "EMPLEADO")
        {
            var ultimo = _nominaData.ObtenerUltimoPeriodo(NormalizarTipoNomina(tipoNomina));
            if (ultimo != null && ultimo.FechaFin.HasValue && ultimo.FechaInicio.HasValue)
            {
                var cultura = new CultureInfo("es-NI");
                var mesAnio = ultimo.FechaFin.Value.ToString("MMMM yyyy", cultura).ToUpper();
                var diaInicio = ultimo.FechaInicio.Value.Day;
                var diaFin = ultimo.FechaFin.Value.Day;

                if (diaFin == 15) return $"PRIMERA QUINCENA {mesAnio}";
                if (diaFin >= 28 && diaInicio >= 16) return $"SEGUNDA QUINCENA {mesAnio}";

                return $"MES DE {mesAnio}";
            }

            return "NINGUNO";
        }

        public DateTime? ObtenerFechaFinUltimoPeriodo(string tipoNomina = "EMPLEADO")
        {
            return _nominaData.ObtenerUltimoPeriodo(NormalizarTipoNomina(tipoNomina))?.FechaFin;
        }

        public List<SelectListItem> ObtenerSelectorCiclos()
        {
            var ciclos = _nominaData.ObtenerCiclosActivos();
            return ciclos.Select(c => new SelectListItem { Value = c.Id.ToString(), Text = c.Nombre }).ToList();
        }

        public void CrearNuevoPeriodo(NominaViewModels.CrearPeriodoViewModel modelo)
        {
            if (modelo.FechaFin < modelo.FechaInicio)
                throw new Exception("La fecha fin no puede ser menor a la fecha inicio.");

            modelo.TipoNomina = NormalizarTipoNomina(modelo.TipoNomina);

            if (_nominaData.ExisteNominaAbierta(ESTADO_ABIERTA, modelo.TipoNomina))
                throw new Exception($"Ya existe una {ObtenerTextoTipoNomina(modelo.TipoNomina)} abierta. Debes cerrarla antes de crear otra del mismo tipo.");

            if (_nominaData.ExistePeriodoEnFechas(modelo.FechaInicio, modelo.FechaFin, modelo.TipoNomina))
                throw new Exception($"Las fechas seleccionadas se solapan con otra {ObtenerTextoTipoNomina(modelo.TipoNomina)} existente.");

            var userId = _httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value
                         ?? _httpContextAccessor.HttpContext?.User?.FindFirst("sub")?.Value;

            if (string.IsNullOrEmpty(userId))
                throw new UnauthorizedAccessException("No se pudo identificar al usuario actual.");

            _nominaData.CrearPeriodoNomina(modelo.FechaInicio, modelo.FechaFin, modelo.CicloId, userId, modelo.TipoNomina);
        }

        public async Task GenerarNominaAsync(int periodoId)
        {
            var periodo = _nominaData.ObtenerPeriodoPorId(periodoId);
            if (periodo == null) throw new Exception("Periodo no encontrado");

            if (periodo.EstadoId != ESTADO_ABIERTA)
                throw new Exception("Solo se puede generar nómina para periodos abiertos.");

            var userIdString = _httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value
                               ?? _httpContextAccessor.HttpContext?.User?.FindFirst("sub")?.Value;

            if (string.IsNullOrEmpty(userIdString) || !Guid.TryParse(userIdString, out var usuarioGuid))
                throw new UnauthorizedAccessException("No se pudo identificar al usuario actual.");

            var error = await _nominaData.CalcularNominaPeriodoAsync(periodoId, usuarioGuid);

            if (!string.IsNullOrEmpty(error)) throw new Exception(error);
        }

        public async Task CerrarNominaAsync(int periodoId)
        {
            var periodo = _nominaData.ObtenerPeriodoPorId(periodoId);
            if (periodo == null) throw new Exception("Periodo no encontrado");

            if (periodo.EstadoId == ESTADO_CERRADA)
                throw new Exception("Esta nómina ya se encuentra cerrada.");

            var userIdString = _httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value
                               ?? _httpContextAccessor.HttpContext?.User?.FindFirst("sub")?.Value;

            if (string.IsNullOrEmpty(userIdString) || !Guid.TryParse(userIdString, out var usuarioGuid))
                throw new UnauthorizedAccessException("No se pudo identificar al usuario actual.");

            await _nominaData.CerrarPeriodoNominaAsync(periodoId, usuarioGuid);
        }

        public async Task<NominaViewModels.VerDetalleNominaViewModel> ObtenerDetalleEmpleadoAsync(int nominaEmpleadoId)
        {
            var datos = await _nominaData.ObtenerNominaEmpleadoCompleta(nominaEmpleadoId);

            if (datos == null) throw new Exception("Registro de nómina no encontrado.");

            var nomina = datos.Value.Nomina;
            var periodo = datos.Value.Periodo;

            var vm = new NominaViewModels.VerDetalleNominaViewModel
            {
                NominaEmpleadoId = nomina.Id,
                PeriodoId = nomina.NominaPeriodoId,
                NombreEmpleado = $"{nomina.Empleado.Nombres} {nomina.Empleado.Apellidos}",
                CodigoEmpleado = nomina.Empleado.CodigoEmpleado,
                Cargo = nomina.Empleado.Cargo?.Nombre ?? "N/D",
                Iniciales = ObtenerIniciales($"{nomina.Empleado.Nombres} {nomina.Empleado.Apellidos}"),
                NombrePeriodo = periodo?.FechaInicio?.ToString("MMMM yyyy", new CultureInfo("es-NI")).ToUpper() ?? "",
                FechaPago = periodo?.FechaFin?.ToString("dd/MM/yyyy") ?? "",
                TotalIngresosBase = nomina.TotalIngresosBase ?? 0,
                TotalIngresosBono = nomina.TotalIngresosBono ?? 0,
                TotalDeduccionesBase = nomina.TotalDeduccionesBase ?? 0,
                TotalDeduccionesBono = nomina.TotalDeduccionesBono ?? 0,
                TotalIngresos = nomina.TotalIngresos ?? 0,
                TotalDeducciones = nomina.TotalDeducciones ?? 0
            };

            var fInicio = periodo.FechaInicio.HasValue ? DateOnly.FromDateTime(periodo.FechaInicio.Value) : DateOnly.MinValue;
            var fFin = periodo.FechaFin.HasValue ? DateOnly.FromDateTime(periodo.FechaFin.Value) : DateOnly.MinValue;
            var tipoNomina = periodo.TipoNomina ?? "EMPLEADO";

            var extras = await _nominaData.ObtenerHorasExtrasPorPeriodo(nomina.EmpleadoId, fInicio, fFin);
            var bonos = await _nominaData.ObtenerBonificacionesPorPeriodo(nomina.EmpleadoId, fInicio, fFin, tipoNomina);

            foreach (var he in extras)
                vm.ListaIngresos.Add(new NominaViewModels.ConceptoNominaViewModel
                {
                    Nombre = "Horas Extras",
                    Detalle = $"{he.Horas} hrs",
                    Monto = 0
                });

            foreach (var b in bonos)
                vm.ListaIngresos.Add(new NominaViewModels.ConceptoNominaViewModel
                {
                    Nombre = b.Concepto ?? "Bonificación",
                    Monto = b.Monto ?? 0
                });

            var salarioBaseCalculado = nomina.SalarioBase ?? 0;

            if (salarioBaseCalculado > 0)
                vm.ListaIngresos.Insert(0, new NominaViewModels.ConceptoNominaViewModel
                {
                    Nombre = "Salario Base / Ordinario",
                    Monto = salarioBaseCalculado
                });

            if (nomina.Bonofijo.GetValueOrDefault() > 0)
                vm.ListaIngresos.Add(new NominaViewModels.ConceptoNominaViewModel
                {
                    Nombre = "Viatico",
                    Monto = nomina.Bonofijo.GetValueOrDefault()
                });

            var inss = await _nominaData.ObtenerINSSMovimiento(nomina.Id);
            if (inss != null)
            {
                vm.ListaDeducciones.Add(new NominaViewModels.ConceptoNominaViewModel
                {
                    Nombre = "INSS Laboral",
                    Detalle = "7%",
                    Monto = inss.AporteEmpleado ?? 0
                });

                vm.AportesPatronales.Add(new NominaViewModels.ConceptoNominaViewModel
                {
                    Nombre = "INSS Patronal",
                    Detalle = "22.5%",
                    Monto = inss.AportePatronal ?? 0
                });
                if (inss.BaseCalculo.HasValue)
                    vm.AportesPatronales.Add(new NominaViewModels.ConceptoNominaViewModel
                    {
                        Nombre = "INATEC",
                        Detalle = "2%",
                        Monto = inss.BaseCalculo.Value * 0.02m
                    });
            }

            var ir = await _nominaData.ObtenerIRMovimiento(nomina.Id);
            if (ir != null && ir.MontoRetenido > 0)
                vm.ListaDeducciones.Add(new NominaViewModels.ConceptoNominaViewModel
                {
                    Nombre = "Impuesto sobre la Renta (IR)",
                    Monto = ir.MontoRetenido ?? 0
                });

            var deduccionesVarias = await _nominaData.ObtenerDeduccionesPorPeriodo(nomina.EmpleadoId, fInicio, fFin);
            foreach (var d in deduccionesVarias)
            {
                var montoAplicado = (d.MontoAplicadoBase ?? 0) + (d.MontoAplicadoBono ?? 0);
                vm.ListaDeducciones.Add(new NominaViewModels.ConceptoNominaViewModel
                {
                    Nombre = d.Concepto ?? "Deducción Varias",
                    Monto = montoAplicado > 0 ? montoAplicado : d.Monto ?? 0
                });
            }

            CuadrarDetalleConTotales(vm);

            return vm;
        }

        private static void CuadrarDetalleConTotales(NominaViewModels.VerDetalleNominaViewModel vm)
        {
            const decimal tolerancia = 0.01m;

            var ingresosVisibles = vm.ListaIngresos.Sum(x => x.Monto);
            var diferenciaIngresos = Math.Round(vm.TotalIngresos - ingresosVisibles, 2);

            if (Math.Abs(diferenciaIngresos) > tolerancia)
            {
                vm.ListaIngresos.Add(new NominaViewModels.ConceptoNominaViewModel
                {
                    Nombre = diferenciaIngresos > 0
                        ? "Ingresos aplicados en cálculo"
                        : "Ajuste de ingresos",
                    Detalle = "Diferencia contra total de nómina",
                    Monto = diferenciaIngresos
                });
            }

            var deduccionesVisibles = vm.ListaDeducciones.Sum(x => x.Monto);
            var diferenciaDeducciones = Math.Round(vm.TotalDeducciones - deduccionesVisibles, 2);

            if (Math.Abs(diferenciaDeducciones) > tolerancia)
            {
                vm.ListaDeducciones.Add(new NominaViewModels.ConceptoNominaViewModel
                {
                    Nombre = diferenciaDeducciones > 0
                        ? "Deducciones aplicadas en cálculo"
                        : "Ajuste de deducciones",
                    Detalle = "Diferencia contra total de nómina",
                    Monto = diferenciaDeducciones
                });
            }
        }

        public async Task<NominaViewModels.ReporteInssNominaViewModel> ObtenerReporteInssAsync(int periodoId)
        {
            var gestion = ObtenerGestionNomina(periodoId);
            var resumenReporte = await _nominaData.ObtenerResumenReporteInssAsync(periodoId);

            return new NominaViewModels.ReporteInssNominaViewModel
            {
                PeriodoId = gestion.PeriodoId,
                NombrePeriodo = gestion.NombrePeriodo,
                RangoFechas = gestion.RangoFechas,
                EstadoNombre = gestion.EstadoNombre,
                Filas = gestion.Detalles
                    .OrderBy(x => x.NombreCompleto)
                    .Select(x =>
                    {
                        resumenReporte.TryGetValue(x.NominaEmpleadoId, out var resumen);

                        return new NominaViewModels.ReporteInssFilaViewModel
                        {
                            NominaEmpleadoId = x.NominaEmpleadoId,
                            EmpleadoId = x.EmpleadoId,
                            CodigoEmpleado = x.CodigoEmpleado,
                            NombreEmpleado = x.NombreCompleto,
                            Cargo = x.Cargo,
                            SalarioBase = x.SalarioBase,
                            IngresosBase = x.IngresosBase,
                            Bonificaciones = resumen?.Bonificaciones ?? 0,
                            Deducciones = resumen?.Deducciones ?? 0,
                            DeduccionesBase = x.DeduccionesBase,
                            BaseInss = x.BaseInss,
                            InssLaboral = x.InssLaboral,
                            InssPatronal = x.InssPatronal,
                            Inatec = x.BaseInss * 0.02m
                        };
                    })
                    .ToList()
            };
        }

        public async Task<NominaViewModels.ReporteNominaBaseBonoViewModel> ObtenerReporteBaseBonoAsync(int periodoId, int? sucursalId = null)
        {
            var gestion = ObtenerGestionNomina(periodoId);
            var resumenReporte = await _nominaData.ObtenerResumenReporteInssAsync(periodoId);
            var sucursales = gestion.Detalles
                .Where(x => x.SucursalTrabajoId.HasValue)
                .GroupBy(x => new { Id = x.SucursalTrabajoId!.Value, x.Sucursal })
                .OrderBy(x => x.Key.Sucursal)
                .Select(x => new NominaViewModels.SucursalFiltroViewModel
                {
                    Id = x.Key.Id,
                    Nombre = x.Key.Sucursal
                })
                .ToList();

            var detalles = gestion.Detalles.AsEnumerable();
            if (sucursalId.HasValue && sucursalId.Value > 0)
                detalles = detalles.Where(x => x.SucursalTrabajoId == sucursalId.Value);

            var sucursalSeleccionada = sucursales.FirstOrDefault(x => x.Id == sucursalId);

            return new NominaViewModels.ReporteNominaBaseBonoViewModel
            {
                PeriodoId = gestion.PeriodoId,
                NombrePeriodo = gestion.NombrePeriodo,
                RangoFechas = gestion.RangoFechas,
                EstadoNombre = gestion.EstadoNombre,
                SucursalId = sucursalId,
                SucursalNombre = sucursalSeleccionada?.Nombre ?? "Todas las sucursales",
                Sucursales = sucursales,
                Filas = detalles
                    .OrderBy(x => x.NombreCompleto)
                    .Select(x =>
                    {
                        resumenReporte.TryGetValue(x.NominaEmpleadoId, out var resumen);
                        var totalIngresosDistribucion = x.IngresosBase + x.IngresosBono;
                        var inssBase = x.InssLaboral;
                        var inssBono = 0m;
                        var irBase = totalIngresosDistribucion > 0
                            ? Math.Round(x.Ir * (x.IngresosBase / totalIngresosDistribucion), 2)
                            : x.Ir;
                        var irBono = x.Ir - irBase;

                        return new NominaViewModels.ReporteNominaBaseBonoFilaViewModel
                        {
                            NominaEmpleadoId = x.NominaEmpleadoId,
                            CodigoEmpleado = x.CodigoEmpleado,
                            NombreEmpleado = x.NombreCompleto,
                            Cargo = x.Cargo,
                            SucursalTrabajoId = x.SucursalTrabajoId,
                            Sucursal = x.Sucursal,
                            SalarioBase = x.SalarioBase,
                            BonoFijo = x.BonoFijo,
                            Bonificaciones = resumen?.Bonificaciones ?? 0,
                            Deducciones = resumen?.Deducciones ?? 0,
                            InssLaboral = x.InssLaboral,
                            Ir = x.Ir,
                            NetoBase = x.NetoBase,
                            NetoBono = x.NetoBono,
                            BaseSalarioMensual = x.SalarioBase * 2,
                            BaseValorPagar = x.IngresosBase,
                            BaseTotalIngresos = x.IngresosBase,
                            BaseInssLaboral = inssBase,
                            BaseOtrasDeducciones = (resumen?.OtrasBase ?? 0) + irBase,
                            BaseAdelanto = resumen?.AdelantoBase ?? 0,
                            BasePrestamo = resumen?.PrestamoBase ?? 0,
                            BonoSalarioMensual = x.BonoFijo * 2,
                            BonoValorPagar = x.IngresosBono,
                            BonoTotalIngresos = x.IngresosBono,
                            BonoInssLaboral = inssBono,
                            BonoOtrasDeducciones = (resumen?.OtrasBono ?? 0) + irBono,
                            BonoAdelanto = resumen?.AdelantoBono ?? 0,
                            BonoPrestamo = resumen?.PrestamoBono ?? 0
                        };
                    })
                    .ToList()
            };
        }

        public async Task<NominaViewModels.ReporteNominaCompletaViewModel> ObtenerReporteCompletoAsync(int periodoId, int? sucursalId = null)
        {
            var periodo = _nominaData.ObtenerPeriodoPorId(periodoId);
            if (periodo == null) throw new Exception("Periodo no encontrado");

            var cultura = new CultureInfo("es-NI");
            var nominas = await _nominaData.ObtenerNominasPorPeriodoAsync(periodoId);
            var detallesResumen = _nominaData.ObtenerDetallesNomina(periodoId);
            var detallesPorNomina = detallesResumen.ToDictionary(x => x.NominaEmpleadoId, x => x);
            var sucursales = detallesResumen
                .Where(x => x.SucursalTrabajoId.HasValue)
                .GroupBy(x => new { Id = x.SucursalTrabajoId!.Value, x.Sucursal })
                .OrderBy(x => x.Key.Sucursal)
                .Select(x => new NominaViewModels.SucursalFiltroViewModel
                {
                    Id = x.Key.Id,
                    Nombre = x.Key.Sucursal
                })
                .ToList();

            if (sucursalId.HasValue && sucursalId.Value > 0)
            {
                nominas = nominas
                    .Where(x => detallesPorNomina.TryGetValue(x.Id, out var resumen)
                        && resumen.SucursalTrabajoId == sucursalId.Value)
                    .ToList();
            }

            var sucursalSeleccionada = sucursales.FirstOrDefault(x => x.Id == sucursalId);

            var modelo = new NominaViewModels.ReporteNominaCompletaViewModel
            {
                PeriodoId = periodo.Id,
                NombrePeriodo = periodo.FechaInicio?.ToString("MMMM yyyy", cultura).ToUpper() ?? "SIN FECHA",
                RangoFechas = periodo.FechaInicio.HasValue && periodo.FechaFin.HasValue
                    ? $"{periodo.FechaInicio.Value:dd/MM/yyyy} - {periodo.FechaFin.Value:dd/MM/yyyy}"
                    : "-",
                EstadoNombre = periodo.EstadoId == ESTADO_ABIERTA ? "Abierta" : "Cerrada",
                SucursalId = sucursalId,
                SucursalNombre = sucursalSeleccionada?.Nombre ?? "Todas las sucursales",
                Sucursales = sucursales
            };

            foreach (var nomina in nominas)
            {
                var detalle = await ObtenerDetalleEmpleadoAsync(nomina.Id);
                var inss = nomina.InssMovimientos.FirstOrDefault();
                var ir = nomina.IrMovimientos.FirstOrDefault();
                detallesPorNomina.TryGetValue(nomina.Id, out var resumen);

                modelo.Empleados.Add(new NominaViewModels.ReporteNominaCompletaEmpleadoViewModel
                {
                    NominaEmpleadoId = nomina.Id,
                    EmpleadoId = nomina.EmpleadoId,
                    CodigoEmpleado = nomina.Empleado.CodigoEmpleado ?? string.Empty,
                    NombreEmpleado = $"{nomina.Empleado.Nombres} {nomina.Empleado.Apellidos}".Trim(),
                    Cargo = nomina.Empleado.Cargo?.Nombre ?? "Sin cargo",
                    SucursalTrabajoId = resumen?.SucursalTrabajoId,
                    Sucursal = resumen?.Sucursal ?? "Sin sucursal",
                    SalarioBase = nomina.SalarioBase ?? 0,
                    BonoFijo = nomina.Bonofijo ?? 0,
                    TotalIngresos = nomina.TotalIngresos ?? 0,
                    TotalDeducciones = nomina.TotalDeducciones ?? 0,
                    NetoPagar = nomina.NetoPagar ?? 0,
                    BaseInss = inss?.BaseCalculo ?? 0,
                    InssLaboral = inss?.AporteEmpleado ?? 0,
                    InssPatronal = inss?.AportePatronal ?? 0,
                    Ir = ir?.MontoRetenido ?? 0,
                    Ingresos = detalle.ListaIngresos,
                    Deducciones = detalle.ListaDeducciones,
                    AportesPatronales = detalle.AportesPatronales
                });
            }

            return modelo;
        }

        private string ObtenerIniciales(string nombre)
        {
            if (string.IsNullOrWhiteSpace(nombre)) return "EM";
            var parts = nombre.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2) return $"{parts[0][0]}{parts[1][0]}".ToUpper();
            return parts[0].Substring(0, Math.Min(2, parts[0].Length)).ToUpper();
        }

        private static string NormalizarTipoNomina(string? tipoNomina)
        {
            var tipo = (tipoNomina ?? "EMPLEADO").Trim().ToUpperInvariant();
            return tipo is "EMPLEADO" or "COMISION" ? tipo : "EMPLEADO";
        }

        private static string ObtenerTextoTipoNomina(string? tipoNomina)
        {
            return NormalizarTipoNomina(tipoNomina) switch
            {
                "COMISION" => "Nómina de comisión",
                _ => "Nómina de empleado"
            };
        }
    }
}
