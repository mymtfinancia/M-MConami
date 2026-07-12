using Microsoft.EntityFrameworkCore;
using System.Data;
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
            var codigosPermitidos = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "LIQ_BONO",
                "LIQ_COMISION",
                "LIQ_DEPRECIACION",
                "DEDUCCION_INTERNA"
            };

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

            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var tipo = GetString(reader, "Tipo");
                if (tipo != "I" && tipo != "D")
                    continue;

                var codigo = GetString(reader, "Codigo").Trim();
                if (!codigosPermitidos.Contains(codigo))
                    continue;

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
            decimal? diasVacacionesPendientes,
            Guid usuarioId,
            string? observacion,
            string? ajustesJson)
        {
            await _context.Database.ExecuteSqlInterpolatedAsync($@"
                EXEC RH.sp_GenerarLiquidacionEmpleado
                    @EmpleadoId = {empleadoId},
                    @FechaSalida = {fechaSalida},
                    @TipoSalidaId = {tipoSalidaId},
                    @DiasVacacionesPendientes = {diasVacacionesPendientes},
                    @GeneradoPorId = {usuarioId},
                    @Observacion = {observacion},
                    @AjustesJson = {ajustesJson}");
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
            decimal? diasVacacionesPendientes,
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
                DiasSalarioPendiente = GetInt(reader, "DiasSalarioPendiente"),
                SalarioProporcional = GetDecimal(reader, "SalarioProporcional"),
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

            if (modelo.Vacaciones > 0)
                modelo.Ingresos.Add(new LiquidacionConceptoViewModel { Nombre = "Vacaciones pendientes", Monto = modelo.Vacaciones, Tipo = "I" });
            if (modelo.Aguinaldo > 0)
                modelo.Ingresos.Add(new LiquidacionConceptoViewModel { Nombre = "Aguinaldo proporcional", Monto = modelo.Aguinaldo, Tipo = "I" });
            if (modelo.Indemnizacion > 0)
                modelo.Ingresos.Add(new LiquidacionConceptoViewModel { Nombre = "Indemnizacion", Monto = modelo.Indemnizacion, Tipo = "I" });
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
                ObservacionCalculo = liquidacion.ObservacionCalculo ?? "",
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
    }
}
