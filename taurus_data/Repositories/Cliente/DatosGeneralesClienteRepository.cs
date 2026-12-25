using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using taurus_data.Interfaces;
using taurus_data.Models.Cliente;
using taurus_data.Models.Database;

namespace taurus_data.Repositories
{
    public class DatosGeneralesClienteRepository : Repository<DatosGeneralesCliente>, IDatosGeneralesClienteRepository
    {
        private readonly ILogger _logger;
        public DatosGeneralesClienteRepository(credit_managerContext _dbContext, IHttpContextAccessor _accessor, ILogger logger)
            : base(_dbContext, _accessor)
        {
            _logger = logger;
        }

        public async Task<ModeloCliente> ObtenerDatosCredito(int id, int idSolicitud)
        {
            ModeloCliente modelo = new();

            try
            {
                modelo.DatosGeneralesCliente = await _dbContext.DatosGeneralesCliente.Where(a => a.Id == id).FirstOrDefaultAsync();
                modelo.DatosConyugue = await _dbContext.DatosConyugue.Where(a => a.IdCliente == id).FirstOrDefaultAsync();
                //
                modelo.DatosDelNegocio = await _dbContext.DatosDelNegocio.Where(a => a.IdCliente == id && a.IdSolicitudCredito == idSolicitud).FirstOrDefaultAsync();
                modelo.DatosDelFiador = await _dbContext.DatosDelFiador.Where(a => a.IdCliente == id && a.IdSolicitudCredito == idSolicitud).FirstOrDefaultAsync();
                modelo.Garantias = await _dbContext.Garantias.Where(a => a.IdCredito == idSolicitud).ToListAsync();
                modelo.ConsultaCrediticia = await _dbContext.ConsultaCrediticia.Where(a => a.IdCredito == idSolicitud).ToListAsync();
                modelo.ReferenciasPersonales = await _dbContext.ReferenciasPersonales.Where(a => a.IdSolicitudCredito == idSolicitud).ToListAsync();

                modelo.DatosConyugue ??= new DatosConyugue();
                modelo.DatosDelNegocio ??= new DatosDelNegocio();
                modelo.DatosDelFiador ??= new DatosDelFiador();
                modelo.SolicitudCredito = await _dbContext.SolicitudCredito.Where(a => a.IdCliente == id && a.Id == idSolicitud).FirstOrDefaultAsync();                
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener los datos del cliente");
                throw;
            }

            if (modelo.DatosGeneralesCliente == null)
                modelo = new ModeloCliente();

            return modelo;
        }

        public async Task RecalcularTotalesInformacionFinancieraAsync(int idSolicitud, CancellationToken cancellationToken)
        {
            await _dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"EXEC Credito.RecalcularTotalesInformacionFinanciera @IdSolicitudCredito = {idSolicitud}", cancellationToken);
        }

        public async Task<SP_CalcularCuotaResult> CalcularCuota(int modalidad, decimal capital, decimal seguro, decimal interesMensual,
            decimal plazoMeses, decimal cuotaDigitada, int diasDeCredito)
        {
            SP_CalcularCuotaResult model = new();

            try
            {
                using SqlConnection conn = new(_dbContext.Database.GetConnectionString());
                await conn.OpenAsync();

                using SqlCommand command = conn.CreateCommand();
                command.CommandText = "Credito.SP_CalcularCuota";
                command.CommandType = System.Data.CommandType.StoredProcedure;

                command.Parameters.AddWithValue("@Modalidad", modalidad);
                command.Parameters.AddWithValue("@Capital", capital);
                command.Parameters.AddWithValue("@Seguro", seguro);
                command.Parameters.AddWithValue("@InteresMensual", interesMensual);
                command.Parameters.AddWithValue("@PlazoMeses", plazoMeses);
                command.Parameters.AddWithValue("@CuotaDigitada", cuotaDigitada);
                command.Parameters.AddWithValue("@DiasDeCredito", diasDeCredito);

                using SqlDataReader reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    model.NumeroCuotas = (int)reader["NumeroCuotas"];
                    model.InteresMensual = (decimal)reader["InteresMensual"];
                    model.Cuota = (decimal)reader["Cuota"];
                    model.Modalidad = reader["Modalidad"] + "";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al realizar el calculo de una cuota!");
                throw;
            }

            return model;
        }

        /// <summary>
        /// Obtiene el resumen crediticio para el cliente pasado como parametro.
        /// </summary>
        /// <param name="id">Id del cliente</param>
        /// <returns></returns>
        public async Task<ModeloCliente> ObtenerResumenCliente(int id)
        {
            ModeloCliente modelo = new();

            try
            {
                modelo.DatosGeneralesCliente = await _dbContext.DatosGeneralesCliente.Where(a => a.Id == id).FirstOrDefaultAsync();
                modelo.DatosConyugue = await _dbContext.DatosConyugue.Where(a => a.IdCliente == id).FirstOrDefaultAsync();
                modelo.DatosDelNegocio = await _dbContext.DatosDelNegocio
                    .Where(a => a.IdCliente == id && a.IdTipoNegocio > 0).OrderByDescending(a => a.IdSolicitudCredito).FirstOrDefaultAsync();
                modelo.Garantias = new List<Garantias>();
                modelo.ReferenciasPersonales = new List<ReferenciasPersonales>();

                //Obtener la ultima solicitud de credito que el cliente ha tramitado
                SolicitudCredito cred = _dbContext.SolicitudCredito.Where(a => a.IdCliente == id).OrderByDescending(a => a.Id).FirstOrDefault();
                if (cred != null)
                {
                    //Trasaladar las garantias del ultimo credito.
                    modelo.Garantias = _dbContext.Garantias.Where(a => a.IdCredito == cred.Id).ToList();
                    modelo.ReferenciasPersonales = _dbContext.ReferenciasPersonales.Where(a => a.IdSolicitudCredito == cred.Id).ToList();
                }

                modelo.SolicitudCredito = new SolicitudCredito();
                modelo.Garantias ??= new List<Garantias>();
                modelo.DatosDelFiador = new DatosDelFiador();
                modelo.DatosDelNegocio ??= new DatosDelNegocio();
                modelo.DatosConyugue ??= new DatosConyugue();
                modelo.ReferenciasPersonales ??= new List<ReferenciasPersonales>();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener los datos del cliente");
                throw;
            }

            if (modelo.DatosGeneralesCliente == null)
                modelo = new ModeloCliente();

            return modelo;
        }

        public async Task<InformacionClienteV> ObtenerInfoCliente(int id)
        {
            return await _dbContext.InformacionClienteV.Where(a => a.Id == id).FirstOrDefaultAsync();
        }

        /// <summary>
        /// Obtiene un listado de todos los clientes con creditos activos
        /// </summary>
        /// <returns></returns>
        public async Task<IEnumerable<InformacionClienteV>> ObtenerInfoClienteMultiple()
        {
            return await _dbContext.InformacionClienteV.ToListAsync();
        }

        /// <summary>
        /// Obtiene todos los creditos activos para el id del cliente pasado como parametro.
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public async Task<IEnumerable<SolicitudCreditoV>> ObtenerCreditosPorCliente(int id)
        {
            return await _dbContext.SolicitudCreditoV.Where(a => a.IdCliente == id && a.IdEstado == 4).ToListAsync();
        }

        public async Task<IEnumerable<DatosGeneralesColaboradorV>> ObtenerColaboradores()
        {
            return await _dbContext.DatosGeneralesColaboradorV.ToListAsync();
        }

        public async Task<IEnumerable<CarteraV>> ObtenerCarteraCliente(int idCliente)
        {
            return await _dbContext.CarteraV.Where(a => a.IdCliente == idCliente).ToListAsync();
        }

        public async Task<DatosGeneralesCliente> ObtenerClientePorCedula(string cedula)
        {
            DatosGeneralesCliente cliente = await _dbContext.DatosGeneralesCliente.Where(a => a.Cedula.Equals(cedula)).FirstOrDefaultAsync();

            cliente = cliente ?? new DatosGeneralesCliente();
            return cliente;
        }
    }
}
