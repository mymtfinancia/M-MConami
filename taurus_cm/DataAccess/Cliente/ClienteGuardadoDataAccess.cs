using System.Data;
using System.Text.Json;
using Dapper;
using Microsoft.Data.SqlClient;
using taurus_cm.Models.Cliente;

namespace taurus_cm.DataAccess.Cliente
{
    public sealed class ClienteGuardadoDataAccess(IConfiguration configuration)
    {
        public async Task<InformacionFinancieraInput?> ObtenerInformacionFinancieraAsync(
            int idCliente, int idSolicitud, Guid usuarioId, string accion, CancellationToken cancellationToken)
        {
            await using var conexion = new SqlConnection(configuration.GetConnectionString("DefaultConnection"));
            await conexion.OpenAsync(cancellationToken);
            await using var transaccion = await conexion.BeginTransactionAsync(IsolationLevel.RepeatableRead, cancellationToken);
            var comando = new CommandDefinition("Credito.ObtenerInformacionFinanciera",
                new { IdCliente = idCliente, IdSolicitud = idSolicitud, UsuarioId = usuarioId, Accion = accion, IncluirTotales = true },
                transaction: transaccion, commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken);
            using var resultados = await conexion.QueryMultipleAsync(comando);
            if (await resultados.ReadSingleAsync<int?>() is null)
                return null;

            var informacion = new InformacionFinancieraInput
            {
                Datos = await resultados.ReadSingleOrDefaultAsync<DatosFinancierosInput>() ?? new(),
                Estacionalidad = await resultados.ReadSingleOrDefaultAsync<EstacionalidadVentasInput>() ?? new(),
                Compras = await resultados.ReadSingleOrDefaultAsync<FrecuenciaComprasInput>() ?? new(),
                Ventas = (await resultados.ReadAsync<DetalleVentaMensualInput>()).ToList(),
                Resultados = await resultados.ReadSingleOrDefaultAsync<TotalesFinancierosResult>() ?? new()
            };
            await transaccion.CommitAsync(cancellationToken);
            return informacion;
        }

        public async Task<GuardarClienteResult> GuardarAsync(
            GuardarClienteRequest request,
            OperacionGuardadoCliente operacion,
            Guid usuarioId,
            int edad,
            CancellationToken cancellationToken)
        {
            var datos = JsonSerializer.Serialize(new
            {
                Operacion = (int)operacion,
                request.SolicitudGuardado,
                Accion = request.Accion?.Trim().ToLowerInvariant() ?? string.Empty,
                request.Cliente,
                request.Credito,
                request.GeoData
            });

            var parametros = new DynamicParameters();
            parametros.Add("@Datos", datos, DbType.String, size: -1);
            parametros.Add("@UsuarioId", usuarioId, DbType.Guid);
            parametros.Add("@Edad", edad, DbType.Int32);
            var comando = new CommandDefinition(
                "Cliente.GuardarFichaYSolicitud",
                parametros,
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken);

            await using var conexion = new SqlConnection(configuration.GetConnectionString("DefaultConnection"));
            return await conexion.QuerySingleAsync<GuardarClienteResult>(comando);
        }
    }
}
