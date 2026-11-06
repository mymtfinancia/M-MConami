using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Text.Json;
using taurus_data.Models.Database;
using taurus_cm.Models.RecursosHumanos.ViewModel;

namespace taurus_cm.DataAccess.RecursosHumanos
{
    public class LiquidacionDataAccess
    {
        private readonly credit_managerContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public LiquidacionDataAccess(credit_managerContext context, IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<List<LiquidacionListadoViewModel>> ObtenerListadoAsync()
        {
            return await _context.Liquidaciones
                .Include(x => x.Empleado)
                .Include(x => x.TipoSalida)
                .OrderByDescending(x => x.FechaLiquidacion)
                .ThenByDescending(x => x.Id)
                .Select(x => new LiquidacionListadoViewModel
                {
                    Id = x.Id,
                    EmpleadoId = x.EmpleadoId ?? 0,
                    NombreEmpleado = x.Empleado != null
                        ? ((x.Empleado.Nombres ?? "") + " " + (x.Empleado.Apellidos ?? "")).Trim()
                        : "Sin empleado",
                    CodigoEmpleado = x.Empleado != null ? (x.Empleado.CodigoEmpleado ?? "") : "",
                    FechaLiquidacion = x.FechaLiquidacion,
                    FechaSalida = x.FechaSalida,
                    TipoSalidaNombre = x.TipoSalida != null ? (x.TipoSalida.Nombre ?? "Sin tipo") : "Sin tipo",
                    TotalIngresos = x.TotalIngresos ?? 0,
                    TotalDeducciones = x.TotalDeducciones ?? 0,
                    NetoPagar = x.NetoPagar ?? 0,
                    EstadoProcesoId = x.EstadoProcesoId ?? 0
                })
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<List<LiquidacionEmpleadoSelectorViewModel>> ObtenerEmpleadosAsync()
        {
            return await _context.Empleados
                .Include(x => x.Cargo)
                .Where(x => x.FechaFinalizacion == null)
                .OrderBy(x => x.Nombres)
                .ThenBy(x => x.Apellidos)
                .Select(x => new LiquidacionEmpleadoSelectorViewModel
                {
                    Id = x.Id,
                    NombreCompleto = ((x.Nombres ?? "") + " " + (x.Apellidos ?? "")).Trim(),
                    CodigoEmpleado = x.CodigoEmpleado ?? "",
                    Cargo = x.Cargo != null ? (x.Cargo.Nombre ?? "Sin cargo") : "Sin cargo"
                })
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<List<LiquidacionTipoSalidaSelectorViewModel>> ObtenerTiposSalidaAsync()
        {
            return await _context.TipoSalida
                .Where(x => x.Activo)
                .OrderBy(x => x.Orden)
                .ThenBy(x => x.Nombre)
                .Select(x => new LiquidacionTipoSalidaSelectorViewModel
                {
                    Id = x.Id,
                    Nombre = x.Nombre ?? "",
                    Descripcion = x.Descripcion ?? ""
                })
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<List<LiquidacionConceptoNominaSelectorViewModel>> ObtenerConceptosAjusteAsync()
        {
            var resultado = new List<LiquidacionConceptoNominaSelectorViewModel>();
            await using var connection = _context.Database.GetDbConnection();
            if (connection.State != ConnectionState.Open)
                await connection.OpenAsync();

            await using var command = connection.CreateCommand();
            command.CommandText = "RH.sp_ObtenerConceptosNomina";
            command.CommandType = CommandType.StoredProcedure;

            var pTipo = command.CreateParameter();
            pTipo.ParameterName = "@Tipo";
            pTipo.Value = DBNull.Value;
            command.Parameters.Add(pTipo);

            var pActivos = command.CreateParameter();
            pActivos.ParameterName = "@SoloActivos";
            pActivos.Value = true;
            command.Parameters.Add(pActivos);

            var pVisibles = command.CreateParameter();
            pVisibles.ParameterName = "@SoloVisibles";
            pVisibles.Value = true;
            command.Parameters.Add(pVisibles);

            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var tipo = GetString(reader, "Tipo");
                if (tipo != "I" && tipo != "D")
                    continue;

                var codigo = GetString(reader, "Codigo").Trim();

                resultado.Add(new LiquidacionConceptoNominaSelectorViewModel
                {
                    Id = GetInt(reader, "Id"),
                    Codigo = codigo,
                    Nombre = GetString(reader, "Nombre"),
                    Tipo = tipo
                });
            }

            return resultado;
        }

        public async Task GenerarAsync(
            int empleadoId,
            DateTime fechaSalida,
            int tipoSalidaId,
            DateTime? fechaInicioSalarioPendiente,
            DateTime? fechaFinSalarioPendiente,
            decimal? diasVacacionesPendientes,
            bool aplicaSalarioProporcional,
            bool usarSalarioBase,
            Guid usuarioId,
            string? observacion,
            string? ajustesJson)
        {
            await _context.Database.ExecuteSqlInterpolatedAsync($@"
                EXEC RH.sp_GenerarLiquidacionEmpleado
                    @EmpleadoId = {empleadoId},
                    @FechaSalida = {fechaSalida},
                    @TipoSalidaId = {tipoSalidaId},
                    @FechaInicioSalarioPendiente = {fechaInicioSalarioPendiente},
                    @FechaFinSalarioPendiente = {fechaFinSalarioPendiente},
                    @DiasVacacionesPendientes = {diasVacacionesPendientes},
                    @AplicaSalarioProporcional = {aplicaSalarioProporcional},
                    @UsarSalarioBase = {usarSalarioBase},
                    @GeneradoPorId = {usuarioId},
                    @Observacion = {observacion},
                    @AjustesJson = {ajustesJson}");

            await AplicarReglaAntiguedadEspecialAsync(empleadoId, fechaSalida);
        }

        public async Task AprobarAsync(int liquidacionId, Guid usuarioId)
        {
            await _context.Database.ExecuteSqlInterpolatedAsync($@"
                EXEC RH.sp_AprobarLiquidacion
                    @LiquidacionId = {liquidacionId},
                    @UsuarioId = {usuarioId}");
        }

        public async Task RechazarAsync(int liquidacionId, Guid usuarioId, string? observacion)
        {
            await _context.Database.ExecuteSqlInterpolatedAsync($@"
                EXEC RH.sp_AnularLiquidacion
                    @LiquidacionId = {liquidacionId},
                    @UsuarioId = {usuarioId},
                    @Observacion = {observacion}");
        }

        public async Task<LiquidacionPreviewViewModel?> CalcularAsync(
            int empleadoId,
            DateTime fechaSalida,
            int tipoSalidaId,
            DateTime? fechaInicioSalarioPendiente,
            DateTime? fechaFinSalarioPendiente,
            decimal? diasVacacionesPendientes,
            bool aplicaSalarioProporcional,
            bool usarSalarioBase,
            string? ajustesJson)
        {
            await using var connection = _context.Database.GetDbConnection();
            if (connection.State != ConnectionState.Open)
                await connection.OpenAsync();

            await using var command = connection.CreateCommand();
            command.CommandText = "RH.sp_CalcularLiquidacionEmpleado";
            command.CommandType = CommandType.StoredProcedure;

            var pEmpleado = command.CreateParameter();
            pEmpleado.ParameterName = "@EmpleadoId";
            pEmpleado.Value = empleadoId;
            command.Parameters.Add(pEmpleado);

            var pFecha = command.CreateParameter();
            pFecha.ParameterName = "@FechaSalida";
            pFecha.Value = fechaSalida;
            command.Parameters.Add(pFecha);

            var pTipo = command.CreateParameter();
            pTipo.ParameterName = "@TipoSalidaId";
            pTipo.Value = tipoSalidaId;
            command.Parameters.Add(pTipo);

            var pFechaInicioSalario = command.CreateParameter();
            pFechaInicioSalario.ParameterName = "@FechaInicioSalarioPendiente";
            pFechaInicioSalario.Value = fechaInicioSalarioPendiente ?? (object)DBNull.Value;
            command.Parameters.Add(pFechaInicioSalario);

            var pFechaFinSalario = command.CreateParameter();
            pFechaFinSalario.ParameterName = "@FechaFinSalarioPendiente";
            pFechaFinSalario.Value = fechaFinSalarioPendiente ?? (object)DBNull.Value;
            command.Parameters.Add(pFechaFinSalario);

            var pVacaciones = command.CreateParameter();
            pVacaciones.ParameterName = "@DiasVacacionesPendientes";
            pVacaciones.Value = diasVacacionesPendientes ?? (object)DBNull.Value;
            command.Parameters.Add(pVacaciones);

            var pPreaviso = command.CreateParameter();
            pPreaviso.ParameterName = "@AplicaPreaviso";
            pPreaviso.Value = DBNull.Value;
            command.Parameters.Add(pPreaviso);

            var pAjustes = command.CreateParameter();
            pAjustes.ParameterName = "@AjustesJson";
            pAjustes.Value = string.IsNullOrWhiteSpace(ajustesJson) ? DBNull.Value : ajustesJson;
            command.Parameters.Add(pAjustes);

            var pSalarioProporcional = command.CreateParameter();
            pSalarioProporcional.ParameterName = "@AplicaSalarioProporcional";
            pSalarioProporcional.Value = aplicaSalarioProporcional;
            command.Parameters.Add(pSalarioProporcional);

            var pUsarSalarioBase = command.CreateParameter();
            pUsarSalarioBase.ParameterName = "@UsarSalarioBase";
            pUsarSalarioBase.Value = usarSalarioBase;
            command.Parameters.Add(pUsarSalarioBase);

            await using var reader = await command.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
                return null;

            var modelo = new LiquidacionPreviewViewModel
            {
                EmpleadoId = GetInt(reader, "EmpleadoId"),
                TipoSalidaId = GetInt(reader, "TipoSalidaId"),
                TipoSalidaNombre = GetString(reader, "TipoSalidaNombre"),
                FechaIngreso = GetDateTime(reader, "FechaIngreso"),
                FechaSalida = GetDateTime(reader, "FechaSalida"),
                SalarioPromedio = GetDecimal(reader, "SalarioPromedio6Meses"),
                SalarioDiario = GetDecimal(reader, "SalarioDiarioPromedio"),
                DiasAntiguedad = GetInt(reader, "DiasAntiguedad"),
                AntiguedadAnios = GetDecimal(reader, "AntiguedadAnios"),
                DiasVacacionesPendientes = GetDecimal(reader, "DiasVacacionesPendientes"),
                Vacaciones = GetDecimal(reader, "Vacaciones"),
                DiasAguinaldo = GetDecimal(reader, "DiasAguinaldo"),
                Aguinaldo = GetDecimal(reader, "Aguinaldo"),
                DiasIndemnizacion = GetDecimal(reader, "DiasIndemnizacion"),
                Indemnizacion = GetDecimal(reader, "Indemnizacion"),
                Preaviso = GetDecimal(reader, "Preaviso"),
                DiasSalarioPendiente = GetInt(reader, "DiasSalarioPendiente"),
                SalarioProporcional = GetDecimal(reader, "SalarioProporcional"),
                AplicaSalarioProporcional = aplicaSalarioProporcional,
                INSSVacaciones = GetDecimal(reader, "INSSVacaciones"),
                TotalINSS = GetDecimal(reader, "TotalINSS"),
                TotalIR = GetDecimal(reader, "TotalIR"),
                SaldoPrestamos = GetDecimal(reader, "SaldoPrestamos"),
                OtrasDeducciones = GetDecimal(reader, "OtrasDeducciones"),
                TotalIngresos = GetDecimal(reader, "TotalIngresos"),
                TotalDeducciones = GetDecimal(reader, "TotalDeducciones"),
                NetoPagar = GetDecimal(reader, "NetoPagar"),
                Observacion = GetString(reader, "Observacion")
            };

            await AplicarReglaAntiguedadEspecialAsync(modelo);

            if (modelo.Vacaciones > 0)
                modelo.Ingresos.Add(new LiquidacionConceptoViewModel { Nombre = "Vacaciones pendientes", Monto = modelo.Vacaciones, Tipo = "I" });
            if (modelo.Aguinaldo > 0)
                modelo.Ingresos.Add(new LiquidacionConceptoViewModel { Nombre = "Aguinaldo proporcional", Monto = modelo.Aguinaldo, Tipo = "I" });
            if (modelo.Indemnizacion > 0)
                modelo.Ingresos.Add(new LiquidacionConceptoViewModel { Nombre = "Indemnizacion", Monto = modelo.Indemnizacion, Tipo = "I" });
            if (modelo.Preaviso > 0)
                modelo.Ingresos.Add(new LiquidacionConceptoViewModel { Nombre = "Preaviso", Monto = modelo.Preaviso, Tipo = "I" });
            if (modelo.SalarioProporcional > 0)
                modelo.Ingresos.Add(new LiquidacionConceptoViewModel { Nombre = "Salario proporcional", Monto = modelo.SalarioProporcional, Tipo = "I" });
            if (modelo.INSSVacaciones > 0)
                modelo.Deducciones.Add(new LiquidacionConceptoViewModel { Nombre = "INSS vacaciones", Monto = modelo.INSSVacaciones, Tipo = "D" });
            if (modelo.TotalINSS - modelo.INSSVacaciones > 0)
                modelo.Deducciones.Add(new LiquidacionConceptoViewModel { Nombre = "INSS ingresos laborales", Monto = modelo.TotalINSS - modelo.INSSVacaciones, Tipo = "D" });
            if (modelo.SaldoPrestamos > 0)
                modelo.Deducciones.Add(new LiquidacionConceptoViewModel { Nombre = "Saldo pendiente de prestamos", Monto = modelo.SaldoPrestamos, Tipo = "D" });
            if (modelo.OtrasDeducciones > 0)
                modelo.Deducciones.Add(new LiquidacionConceptoViewModel { Nombre = "Otras deducciones pendientes", Monto = modelo.OtrasDeducciones, Tipo = "D" });

            foreach (var ajuste in ObtenerAjustesManuales(ajustesJson))
            {
                var item = new LiquidacionConceptoViewModel
                {
                    Nombre = ajuste.Concepto,
                    Monto = ajuste.Monto,
                    Tipo = ajuste.Tipo
                };

                if (ajuste.Tipo == "I")
                    modelo.Ingresos.Add(item);
                else
                    modelo.Deducciones.Add(item);
            }

            return modelo;
        }

        private async Task AplicarReglaAntiguedadEspecialAsync(LiquidacionPreviewViewModel modelo)
        {
            if (!modelo.FechaIngreso.HasValue || !modelo.FechaSalida.HasValue)
                return;

            var tipoSalida = await _context.TipoSalida
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == modelo.TipoSalidaId);

            if (tipoSalida == null)
                return;

            var valores = CalcularReglaAntiguedadEspecial(
                modelo.FechaIngreso.Value,
                modelo.FechaSalida.Value,
                modelo.SalarioPromedio,
                modelo.SalarioDiario,
                modelo.Aguinaldo,
                modelo.Indemnizacion,
                tipoSalida.AplicaAguinaldo,
                tipoSalida.AplicaIndemnizacion,
                tipoSalida.DiasIndemnizacionPorAnio);

            if (!valores.Aplica)
                return;

            modelo.DiasAguinaldo = valores.DiasAguinaldo;
            modelo.Aguinaldo = valores.Aguinaldo;
            modelo.DiasIndemnizacion = valores.DiasIndemnizacion;
            modelo.Indemnizacion = valores.Indemnizacion;
            modelo.TotalIngresos = Math.Round(modelo.TotalIngresos + valores.DeltaAguinaldo + valores.DeltaIndemnizacion, 2);
            modelo.NetoPagar = Math.Round(modelo.TotalIngresos - modelo.TotalDeducciones, 2);

            if (!string.IsNullOrWhiteSpace(valores.Observacion))
            {
                modelo.Observacion = AnexarObservacion(modelo.Observacion, valores.Observacion);
            }
        }

        private async Task AplicarReglaAntiguedadEspecialAsync(int empleadoId, DateTime fechaSalida)
        {
            var liquidacion = await _context.Liquidaciones
                .Include(x => x.TipoSalida)
                .Include(x => x.LiquidacionDetalle)
                .Where(x => x.EmpleadoId == empleadoId && x.FechaSalida == fechaSalida.Date)
                .OrderByDescending(x => x.Id)
                .FirstOrDefaultAsync();

            if (liquidacion?.TipoSalida == null || !liquidacion.FechaIngreso.HasValue || !liquidacion.FechaSalida.HasValue)
                return;

            var salarioPromedio = liquidacion.SalarioPromedio ?? 0;
            var salarioDiario = salarioPromedio / 30m;
            var aguinaldoAnterior = liquidacion.Aguinaldo ?? 0;
            var indemnizacionAnterior = liquidacion.Indemnizacion ?? 0;
            var valores = CalcularReglaAntiguedadEspecial(
                liquidacion.FechaIngreso.Value,
                liquidacion.FechaSalida.Value,
                salarioPromedio,
                salarioDiario,
                aguinaldoAnterior,
                indemnizacionAnterior,
                liquidacion.TipoSalida.AplicaAguinaldo,
                liquidacion.TipoSalida.AplicaIndemnizacion,
                liquidacion.TipoSalida.DiasIndemnizacionPorAnio);

            if (!valores.Aplica)
                return;

            liquidacion.DiasAguinaldoPendiente = valores.DiasAguinaldo;
            liquidacion.Aguinaldo = valores.Aguinaldo;
            liquidacion.DiasIndemnizacion = valores.DiasIndemnizacion;
            liquidacion.Indemnizacion = valores.Indemnizacion;
            liquidacion.TotalIngresos = Math.Round((liquidacion.TotalIngresos ?? 0) + valores.DeltaAguinaldo + valores.DeltaIndemnizacion, 2);
            liquidacion.NetoPagar = Math.Round((liquidacion.TotalIngresos ?? 0) - (liquidacion.TotalDeducciones ?? 0), 2);
            liquidacion.TotalPagar = liquidacion.NetoPagar;
            liquidacion.ObservacionCalculo = AnexarObservacion(liquidacion.ObservacionCalculo, valores.Observacion);

            SincronizarDetallePrestacion(liquidacion, "Aguinaldo proporcional", valores.Aguinaldo);
            SincronizarDetallePrestacion(liquidacion, "Indemnizacion", valores.Indemnizacion);

            await _context.SaveChangesAsync();
        }

        private static LiquidacionReglaAntiguedadResult CalcularReglaAntiguedadEspecial(
            DateTime fechaIngreso,
            DateTime fechaSalida,
            decimal salarioPromedio,
            decimal salarioDiario,
            decimal aguinaldoActual,
            decimal indemnizacionActual,
            bool aplicaAguinaldo,
            bool aplicaIndemnizacion,
            decimal diasIndemnizacionPorAnio)
        {
            var ingreso = fechaIngreso.Date;
            var salida = fechaSalida.Date;

            if (salida < ingreso || salida >= ingreso.AddMonths(3))
                return LiquidacionReglaAntiguedadResult.NoAplica;

            var menosDeUnMes = salida < ingreso.AddMonths(1);
            var diasAntiguedad = Math.Max(0, (salida - ingreso).Days + 1);
            var diasAguinaldo = 0m;
            var aguinaldo = 0m;
            var diasIndemnizacion = 0m;
            var indemnizacion = 0m;

            if (aplicaAguinaldo && !menosDeUnMes)
            {
                var inicioPeriodoAguinaldo = ObtenerInicioPeriodoAguinaldo(salida);
                var inicioCalculoAguinaldo = ingreso > inicioPeriodoAguinaldo ? ingreso : inicioPeriodoAguinaldo;
                diasAguinaldo = Math.Max(0, (salida - inicioCalculoAguinaldo).Days + 1);
                aguinaldo = Math.Round((salarioPromedio / 360m) * diasAguinaldo, 2);
            }

            if (aplicaIndemnizacion)
            {
                var diasPorAnio = diasIndemnizacionPorAnio > 0 ? diasIndemnizacionPorAnio : 30m;
                diasIndemnizacion = Math.Round((diasAntiguedad * diasPorAnio) / 360m, 2);
                indemnizacion = Math.Round(salarioDiario * diasIndemnizacion, 2);
            }

            var observacionAguinaldo = menosDeUnMes
                ? "Sin aguinaldo proporcional por antiguedad menor a un mes."
                : "Aguinaldo proporcional aplicado por antiguedad menor a un mes.";

            var observaciones = new List<string> { observacionAguinaldo };
            observaciones.Add(aplicaIndemnizacion
                ? "Indemnizacion proporcional aplicada."
                : "Sin indemnizacion por parametro del tipo de salida.");

            return new LiquidacionReglaAntiguedadResult
            {
                Aplica = true,
                DiasAguinaldo = diasAguinaldo,
                Aguinaldo = aguinaldo,
                DiasIndemnizacion = diasIndemnizacion,
                Indemnizacion = indemnizacion,
                DeltaAguinaldo = aguinaldo - aguinaldoActual,
                DeltaIndemnizacion = indemnizacion - indemnizacionActual,
                Observacion = $"Regla especial menor a un mes: {string.Join(" ", observaciones)}"
            };
        }

        private static DateTime ObtenerInicioPeriodoAguinaldo(DateTime fecha)
        {
            var anioInicio = fecha.Month == 12 ? fecha.Year : fecha.Year - 1;
            return new DateTime(anioInicio, 12, 1);
        }

        private void SincronizarDetallePrestacion(Liquidaciones liquidacion, string observacion, decimal monto)
        {
            var detalle = liquidacion.LiquidacionDetalle
                .FirstOrDefault(x => (x.Observacion ?? string.Empty).Contains(observacion, StringComparison.OrdinalIgnoreCase)
                    || (observacion.Contains("Aguinaldo", StringComparison.OrdinalIgnoreCase)
                        && (x.Observacion ?? string.Empty).Contains("Aguinaldo", StringComparison.OrdinalIgnoreCase)));

            if (monto <= 0)
            {
                if (detalle != null)
                    _context.LiquidacionDetalle.Remove(detalle);

                return;
            }

            if (detalle == null)
            {
                liquidacion.LiquidacionDetalle.Add(new LiquidacionDetalle
                {
                    ConceptoNominaId = 0,
                    Tipo = "I",
                    Monto = monto,
                    Observacion = observacion,
                    CreadoEn = DateTime.Now
                });

                return;
            }

            detalle.Monto = monto;
        }

        private static string AnexarObservacion(string observacionActual, string observacionNueva)
        {
            if (string.IsNullOrWhiteSpace(observacionNueva))
                return observacionActual;

            if (!string.IsNullOrWhiteSpace(observacionActual)
                && observacionActual.Contains(observacionNueva, StringComparison.OrdinalIgnoreCase))
                return observacionActual.Length <= 500 ? observacionActual : observacionActual.Substring(0, 500);

            var observacion = string.IsNullOrWhiteSpace(observacionActual)
                ? observacionNueva
                : $"{observacionActual} | {observacionNueva}";

            return observacion.Length <= 500 ? observacion : observacion.Substring(0, 500);
        }

        private static string FormatearObservacionCalculo(string? observacion)
        {
            if (string.IsNullOrWhiteSpace(observacion))
                return string.Empty;

            var resultado = observacion
                .Replace("Regla especial menor a tres meses", "Regla especial menor a un mes", StringComparison.OrdinalIgnoreCase)
                .Replace("antiguedad menor a tres meses", "antiguedad menor a un mes", StringComparison.OrdinalIgnoreCase);

            return Regex.Replace(resultado, @"C\$\s*([0-9.,]+)", match =>
            {
                var textoMonto = match.Groups[1].Value.Replace(",", "", StringComparison.Ordinal);
                return decimal.TryParse(textoMonto, NumberStyles.Number, CultureInfo.InvariantCulture, out var monto)
                    ? $"C$ {monto:N2}"
                    : match.Value;
            });
        }

        public async Task<LiquidacionDetalleViewModel?> ObtenerDetalleAsync(int liquidacionId)
        {
            var liquidacion = await _context.Liquidaciones
                .Include(x => x.Empleado)
                    .ThenInclude(x => x.Cargo)
                .Include(x => x.TipoSalida)
                .Include(x => x.LiquidacionDetalle)
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == liquidacionId);

            if (liquidacion == null)
                return null;

            var institucion = await _context.DatosInstitucion
                .AsNoTracking()
                .Select(x => new { x.Nombre, x.Eslogan, x.Logo })
                .FirstOrDefaultAsync();

            var modelo = new LiquidacionDetalleViewModel
            {
                Id = liquidacion.Id,
                EmpleadoId = liquidacion.EmpleadoId ?? 0,
                NombreEmpleado = liquidacion.Empleado != null
                    ? ((liquidacion.Empleado.Nombres ?? "") + " " + (liquidacion.Empleado.Apellidos ?? "")).Trim()
                    : "Sin empleado",
                CodigoEmpleado = liquidacion.Empleado?.CodigoEmpleado ?? "",
                Cargo = liquidacion.Empleado?.Cargo?.Nombre ?? "Sin cargo",
                TipoSalidaNombre = liquidacion.TipoSalida?.Nombre ?? "Sin tipo de salida",
                Motivo = liquidacion.Motivo ?? "",
                ObservacionCalculo = FormatearObservacionCalculo(liquidacion.ObservacionCalculo),
                EmpresaNombre = institucion?.Nombre ?? "M&M T-FINANCIA",
                EmpresaEslogan = institucion?.Eslogan ?? "",
                EmpresaLogoDataUri = institucion?.Logo != null && institucion.Logo.Length > 0
                    ? $"data:image/png;base64,{Convert.ToBase64String(institucion.Logo)}"
                    : string.Empty,
                FechaLiquidacion = liquidacion.FechaLiquidacion,
                FechaIngreso = liquidacion.FechaIngreso,
                FechaSalida = liquidacion.FechaSalida,
                SalarioPromedio = liquidacion.SalarioPromedio ?? 0,
                DiasVacacionesPendientes = liquidacion.DiasVacacionesPendientes ?? 0,
                DiasAguinaldoPendiente = liquidacion.DiasAguinaldoPendiente ?? 0,
                Preaviso = liquidacion.Preaviso ?? 0,
                DiasPreaviso = liquidacion.DiasPreaviso ?? 0,
                DiasIndemnizacion = liquidacion.DiasIndemnizacion ?? 0,
                AntiguedadAnios = liquidacion.AntiguedadAnios ?? 0,
                DiasSalarioPendiente = liquidacion.DiasSalarioPendiente ?? 0,
                SalarioPendiente = liquidacion.SalarioPendiente ?? 0,
                VacacionesPendientes = liquidacion.VacacionesPendientes ?? 0,
                Aguinaldo = liquidacion.Aguinaldo ?? 0,
                Indemnizacion = liquidacion.Indemnizacion ?? 0,
                TotalIngresos = liquidacion.TotalIngresos ?? 0,
                TotalDeducciones = liquidacion.TotalDeducciones ?? 0,
                NetoPagar = liquidacion.NetoPagar ?? 0,
                EstadoProcesoId = liquidacion.EstadoProcesoId ?? 0
            };

            modelo.Ingresos = liquidacion.LiquidacionDetalle
                .Where(x => x.Tipo == "I")
                .OrderBy(x => x.Id)
                .Select(x => new LiquidacionConceptoViewModel
                {
                    Nombre = string.IsNullOrWhiteSpace(x.Observacion) ? $"Concepto #{x.ConceptoNominaId}" : x.Observacion,
                    Monto = x.Monto,
                    Tipo = x.Tipo
                })
                .ToList();

            modelo.Deducciones = liquidacion.LiquidacionDetalle
                .Where(x => x.Tipo == "D")
                .OrderBy(x => x.Id)
                .Select(x => new LiquidacionConceptoViewModel
                {
                    Nombre = string.IsNullOrWhiteSpace(x.Observacion) ? $"Concepto #{x.ConceptoNominaId}" : x.Observacion,
                    Monto = x.Monto,
                    Tipo = x.Tipo
                })
                .ToList();

            modelo.SaldoPrestamos = modelo.Deducciones
                .Where(x => x.Nombre.Contains("prestamo", StringComparison.OrdinalIgnoreCase))
                .Sum(x => x.Monto);

            var deduccionesDetalle = modelo.Deducciones.Sum(x => x.Monto);
            var diferenciaDeducciones = modelo.TotalDeducciones - deduccionesDetalle;
            if (diferenciaDeducciones > 0.009m)
            {
                modelo.Deducciones.Add(new LiquidacionConceptoViewModel
                {
                    Nombre = "Otras deducciones",
                    Monto = diferenciaDeducciones,
                    Tipo = "D"
                });
            }

            return modelo;
        }

        private static int GetInt(IDataRecord record, string column)
        {
            var value = record[column];
            return value == DBNull.Value ? 0 : Convert.ToInt32(value);
        }

        private static decimal GetDecimal(IDataRecord record, string column)
        {
            var value = record[column];
            return value == DBNull.Value ? 0 : Convert.ToDecimal(value);
        }

        private static string GetString(IDataRecord record, string column)
        {
            var value = record[column];
            return value == DBNull.Value ? string.Empty : Convert.ToString(value) ?? string.Empty;
        }

        private static DateTime? GetDateTime(IDataRecord record, string column)
        {
            var value = record[column];
            return value == DBNull.Value ? null : Convert.ToDateTime(value);
        }

        private static List<LiquidacionAjusteManualViewModel> ObtenerAjustesManuales(string? ajustesJson)
        {
            if (string.IsNullOrWhiteSpace(ajustesJson))
                return new List<LiquidacionAjusteManualViewModel>();

            try
            {
                return JsonSerializer.Deserialize<List<LiquidacionAjusteManualViewModel>>(
                    ajustesJson,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true })?
                    .Where(x => (x.Tipo == "I" || x.Tipo == "D")
                        && x.Monto > 0
                        && !string.IsNullOrWhiteSpace(x.Concepto))
                    .ToList() ?? new List<LiquidacionAjusteManualViewModel>();
            }
            catch
            {
                return new List<LiquidacionAjusteManualViewModel>();
            }
        }

        private sealed class LiquidacionReglaAntiguedadResult
        {
            public static LiquidacionReglaAntiguedadResult NoAplica { get; } = new();
            public bool Aplica { get; set; }
            public decimal DiasAguinaldo { get; set; }
            public decimal Aguinaldo { get; set; }
            public decimal DiasIndemnizacion { get; set; }
            public decimal Indemnizacion { get; set; }
            public decimal DeltaAguinaldo { get; set; }
            public decimal DeltaIndemnizacion { get; set; }
            public string Observacion { get; set; } = string.Empty;
        }
    }
}
