using System.Data;
using System.Text.Json;
using Dapper;
using Microsoft.Data.SqlClient;
using taurus_cm.Models.Cliente;

namespace taurus_cm.DataAccess.Cliente
{
    public sealed class ClienteGuardadoDataAccess(IConfiguration configuration)
    {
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
