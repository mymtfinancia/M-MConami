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

        public async Task CrearDatosGeneralesCliente(DatosGeneralesCliente cliente, SolicitudCredito credito)
        {
            try
            {
                DatosConyugue temDatosConyugue = cliente.Id > 0
                    ? _dbContext.DatosConyugue.Where(c => c.IdCliente == cliente.Id).FirstOrDefault()
                    : null;

                if (cliente.Id == 0)
                {
                    int idSucursal = _dbContext
                        .DatosGeneralesColaboradorV
                        .Where(a => a.Id == cliente.IdPromotor)
                        .FirstOrDefault().Sucursal;

                    cliente.IdCreadoPor = _userId;
                    cliente.CreadoEn = DateTime.Now;
                    cliente.IdModificadoPor = _userId;
                    cliente.ModificadoEn = DateTime.Now;
                    cliente.GuidId = Guid.NewGuid();
                    cliente.IdSucursal = idSucursal;
                    cliente.UrlUbicacion = NormalizarUrlUbicacion(cliente.UrlUbicacion);

                    if (cliente.DatosConyugue != null)
                    {
                        DateTime ahora = DateTime.Now;
                        foreach (var item in cliente.DatosConyugue)
                        {
                            item.IdCreadoPor = _userId;
                            item.CreadoEn = ahora;
                            item.IdModificadoPor = _userId;
                            item.ModificadoEn = ahora;
                        }
                    }

                    await this._dbContext.DatosGeneralesCliente.AddAsync(cliente);
                    await _dbContext.SaveChangesAsync();

                    await GuardarDatosConyugueAsync(cliente, null);
                }
                else if (cliente.Id > 0)
                {
                    DatosGeneralesCliente temCliente = _dbContext.DatosGeneralesCliente.Where(c => c.Id == cliente.Id).FirstOrDefault();

                    int idSucursal = _dbContext
                        .DatosGeneralesColaboradorV
                        .Where(a => a.Id == cliente.IdPromotor)
                        .FirstOrDefault().Sucursal;

                    temCliente.Nombres = cliente.Nombres;
                    temCliente.Apellidos = cliente.Apellidos;
                    temCliente.Cedula = cliente.Cedula;
                    temCliente.IdEstadoCivil = cliente.IdEstadoCivil;
                    temCliente.TelefonoCasa = cliente.TelefonoCasa;
                    temCliente.Celular = cliente.Celular;
                    temCliente.IdCompaniaCelular = cliente.IdCompaniaCelular;
                    temCliente.IdProfesionOficio = cliente.IdProfesionOficio;
                    temCliente.IdTipoCasa = cliente.IdTipoCasa;
                    temCliente.TiempoResidir = cliente.TiempoResidir;
                    temCliente.RequiereFiador = cliente.RequiereFiador;
                    temCliente.DireccionDomicilio = cliente.DireccionDomicilio;
                    temCliente.IdMunicipio = cliente.IdMunicipio;
                    temCliente.IdModificadoPor = _userId;
                    temCliente.ModificadoEn = DateTime.Now;
                    temCliente.IdPromotor = cliente.IdPromotor;
                    temCliente.IdSucursal = idSucursal;
                    temCliente.BarrioComarca = cliente.BarrioComarca;
                    //Nuevas campos agregados
                    temCliente.IdNacionalidad = cliente.IdNacionalidad;
                    temCliente.IdGenero = cliente.IdGenero;
                    temCliente.IdDepartamento = cliente.IdDepartamento;
                    temCliente.NumeroDependientes = cliente.NumeroDependientes;
                    temCliente.ExperienciaCredito = cliente.ExperienciaCredito;
                    temCliente.UrlUbicacion = NormalizarUrlUbicacion(cliente.UrlUbicacion);

                    await _dbContext.SaveChangesAsync();

                    await GuardarDatosConyugueAsync(cliente, temDatosConyugue);
                }
                if (credito != null)
                {
                    //Obtener la sucursal del oficial de credito dueño de la solicitud.
                    int? idSucursal = _dbContext
                        .DatosGeneralesColaboradorV
                        .Where(a => a.Id == credito.IdPromotor)
                        .FirstOrDefault()?.Sucursal;

                    credito.IdCliente = cliente.Id;
                    credito.IdCreadoPor = _userId;
                    credito.CreadoEn = DateTime.Now;
                    credito.IdModificadoPor = _userId;
                    credito.ModificadoEn = DateTime.Now;
                    credito.GuidId = Guid.NewGuid();
                    credito.IdSucursal = idSucursal;
                    credito.MontoSolicitudOriginal = credito.MontoSolicitado;

                    await this._dbContext.SolicitudCredito.AddAsync(credito);

                    if (credito.DatosDelFiador != null)
                    {
                        foreach (var item in credito.DatosDelFiador)
                        {
                            item.IdSolicitudCredito = credito.Id;
                            item.IdCliente = cliente.Id;
                            item.IdCreadoPor = _userId;
                            item.CreadoEn = DateTime.Now;
                            item.IdModificadoPor = _userId;
                            item.ModificadoEn = DateTime.Now;

                            await this._dbContext.DatosDelFiador.AddAsync(item);
                        }
                    }
                    if (credito.DatosDelNegocio != null)
                    {
                        foreach (var item in credito.DatosDelNegocio)
                        {
                            item.Id = 0;
                            item.IdSolicitudCredito = credito.Id;
                            item.IdCliente = cliente.Id;
                            item.IdCreadoPor = _userId;
                            item.CreadoEn = DateTime.Now;
                            item.IdModificadoPor = _userId;
                            item.ModificadoEn = DateTime.Now;

                            await this._dbContext.DatosDelNegocio.AddAsync(item);
                        }
                    }
                    if (credito.Garantias != null && credito.Garantias.Count() > 0)
                    {
                        foreach (var item in credito.Garantias)
                        {
                            item.Id = 0;
                            item.IdCredito = credito.Id;
                            item.CreadoEn = DateTime.Now;
                        }

                        await this._dbContext.Garantias.AddRangeAsync(credito.Garantias);
                    }
                    if (credito.ConsultaCrediticia != null && credito.ConsultaCrediticia.Count() > 0)
                    {
                        foreach (var item in credito.ConsultaCrediticia)
                        {
                            item.Id = 0;
                            item.IdCredito = credito.Id;
                            item.CreadoEn = DateTime.Now;
                        }

                        await this._dbContext.ConsultaCrediticia.AddRangeAsync(credito.ConsultaCrediticia);
                    }
                    if (credito.ReferenciasPersonales != null && credito.ReferenciasPersonales.Any())
                    {
                        foreach (var item in credito.ReferenciasPersonales)
                        {
                            if (!string.IsNullOrEmpty(item.Nombres))
                            {
                                item.IdSolicitudCredito = credito.Id;
                                item.IdCreadoPor = _userId;
                                item.CreadoEn = DateTime.Now;
                                item.IdModificadoPor = _userId;
                                item.ModificadoEn = DateTime.Now;
                                await this._dbContext.ReferenciasPersonales.AddAsync(item);
                            }
                        }
                    }


                    await _dbContext.SaveChangesAsync();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al guardar los datos del cliente");
                throw;
            }
        }
        public async Task ActualizarDatosCliente(DatosGeneralesCliente cliente, SolicitudCredito credito)
        {
            try
            {
                DatosGeneralesCliente temCliente = _dbContext.DatosGeneralesCliente.Where(c => c.Id == cliente.Id).FirstOrDefault();

                if (temCliente == null)
                    throw new Exception("El cliente no existe");

                DatosConyugue temDatosConyugue = _dbContext.DatosConyugue.Where(c => c.IdCliente == temCliente.Id).FirstOrDefault();
                SolicitudCredito temSolicitudCredito = _dbContext.SolicitudCredito.Where(c => c.Id == credito.Id).FirstOrDefault();

                if (temCliente != null)
                {
                    int idSucursal = _dbContext
                        .DatosGeneralesColaboradorV
                        .Where(a => a.Id == cliente.IdPromotor)
                        .FirstOrDefault().Sucursal;

                    temCliente.Nombres = cliente.Nombres;
                    temCliente.Apellidos = cliente.Apellidos;
                    temCliente.Cedula = cliente.Cedula;
                    temCliente.IdEstadoCivil = cliente.IdEstadoCivil;
                    temCliente.TelefonoCasa = cliente.TelefonoCasa;
                    temCliente.Celular = cliente.Celular;
                    temCliente.IdCompaniaCelular = cliente.IdCompaniaCelular;
                    temCliente.IdProfesionOficio = cliente.IdProfesionOficio;
                    temCliente.IdTipoCasa = cliente.IdTipoCasa;
                    temCliente.TiempoResidir = cliente.TiempoResidir;
                    temCliente.RequiereFiador = cliente.RequiereFiador;
                    temCliente.DireccionDomicilio = cliente.DireccionDomicilio;
                    temCliente.IdMunicipio = cliente.IdMunicipio;
                    temCliente.IdModificadoPor = _userId;
                    temCliente.ModificadoEn = DateTime.Now;
                    temCliente.IdPromotor = cliente.IdPromotor;
                    temCliente.IdSucursal = idSucursal;
                    temCliente.BarrioComarca = cliente.BarrioComarca;
                    //Nuevas campos agregados
                    temCliente.IdNacionalidad = cliente.IdNacionalidad;
                    temCliente.IdGenero = cliente.IdGenero;
                    temCliente.IdDepartamento = cliente.IdDepartamento;
                    temCliente.NumeroDependientes = cliente.NumeroDependientes;
                    temCliente.ExperienciaCredito = cliente.ExperienciaCredito;
                    temCliente.UrlUbicacion = NormalizarUrlUbicacion(cliente.UrlUbicacion);

                    await _dbContext.SaveChangesAsync();
                }
                await GuardarDatosConyugueAsync(cliente, temDatosConyugue);

                if (temSolicitudCredito != null)
                {
                    DatosDelFiador temDatosDelFiador = _dbContext.DatosDelFiador.Where(c => c.IdSolicitudCredito == temSolicitudCredito.Id).FirstOrDefault();
                    DatosDelNegocio temDatosDelNegocio = _dbContext.DatosDelNegocio.Where(c => c.IdSolicitudCredito == temSolicitudCredito.Id).FirstOrDefault();

                    if (temSolicitudCredito != null)
                    {
                        //Obtener la sucursal del oficial de credito dueño de la solicitud.
                        int? idSucursal = _dbContext
                            .DatosGeneralesColaboradorV
                            .Where(a => a.Id == credito.IdPromotor)
                            .FirstOrDefault()?.Sucursal;


                        temSolicitudCredito.IdPromotor = credito.IdPromotor;
                        temSolicitudCredito.FechaSolicitud = credito.FechaSolicitud;

                        temSolicitudCredito.MontoSolicitado = credito.MontoSolicitado;
                        temSolicitudCredito.PlazoMeses = credito.PlazoMeses;
                        temSolicitudCredito.TasaMensual = credito.TasaMensual;
                        temSolicitudCredito.MontoDeSeguro = credito.MontoDeSeguro;
                        temSolicitudCredito.IdFormaPago = credito.IdFormaPago;
                        temSolicitudCredito.CuotaCalculada = credito.CuotaCalculada;
                        temSolicitudCredito.Observaciones = credito.Observaciones;
                        temSolicitudCredito.NumeroCuotas = credito.NumeroCuotas;
                        temSolicitudCredito.FecPrimeraCuotaSolicitada = credito.FecPrimeraCuotaSolicitada;
                        temSolicitudCredito.FecDesembolsoSolicitada = credito.FecDesembolsoSolicitada;
                        temSolicitudCredito.ComentarioAprobador = credito.ComentarioAprobador;
                        temSolicitudCredito.ComentarioFinal = credito.ComentarioFinal;
                        temSolicitudCredito.IdSucursal = idSucursal;
                        temSolicitudCredito.Devuelta = false;
                        temSolicitudCredito.DiasCredito = credito.DiasCredito;
                        temSolicitudCredito.IdConsultaCdr = credito.IdConsultaCdr;

                        temSolicitudCredito.ModificadoEn = DateTime.Now;
                        temSolicitudCredito.IdModificadoPor = _userId;

                        await _dbContext.SaveChangesAsync();
                    }
                    if (temDatosDelFiador != null)
                    {
                        DatosDelFiador fiador = credito.DatosDelFiador.FirstOrDefault();

                        if (fiador != null)
                        {
                            temDatosDelFiador.Nombres = fiador.Nombres;
                            temDatosDelFiador.Apellidos = fiador.Apellidos;
                            temDatosDelFiador.Cedula = fiador.Cedula;
                            temDatosDelFiador.LugarTrabajo = fiador.LugarTrabajo;
                            temDatosDelFiador.IngresosMensuales = fiador.IngresosMensuales;
                            temDatosDelFiador.Puesto = fiador.Puesto;
                            temDatosDelFiador.DireccionDomiciliar = fiador.DireccionDomiciliar;
                            temDatosDelFiador.ModificadoEn = DateTime.Now;
                            temDatosDelFiador.IdModificadoPor = _userId;
                            temDatosDelFiador.IdEstadoCivil = fiador.IdEstadoCivil;
                            temDatosDelFiador.IdMunicipio = fiador.IdMunicipio;
                            temDatosDelFiador.IdDepartamento = fiador.IdDepartamento;
                            temDatosDelFiador.Celular = fiador.Celular;

                            await _dbContext.SaveChangesAsync();
                        }
                    }
                    if (temDatosDelNegocio != null)
                    {
                        DatosDelNegocio negocio = credito.DatosDelNegocio.FirstOrDefault();

                        if (negocio != null)
                        {
                            temDatosDelNegocio.IdTipoNegocio = negocio.IdTipoNegocio;
                            temDatosDelNegocio.Antiguedad = negocio.Antiguedad;
                            temDatosDelNegocio.IdActividadEconomica = negocio.IdActividadEconomica;
                            temDatosDelNegocio.DireccionNegocio = negocio.DireccionNegocio;
                            temDatosDelNegocio.ModificadoEn = DateTime.Now;
                            temDatosDelNegocio.IdModificadoPor = _userId;

                            await _dbContext.SaveChangesAsync();
                        }
                    }
                    if (credito.Garantias != null && credito.Garantias.Count() > 0)
                    {
                        List<Garantias> garantiasDel = _dbContext.Garantias.Where(a => a.IdCredito == credito.Id).ToList();
                        _dbContext.Garantias.RemoveRange(garantiasDel);
                        await _dbContext.SaveChangesAsync();

                        foreach (var item in credito.Garantias)
                        {
                            item.Id = 0;
                            item.IdCredito = credito.Id;
                            item.CreadoEn = DateTime.Now;
                        }

                        await this._dbContext.Garantias.AddRangeAsync(credito.Garantias);
                        await _dbContext.SaveChangesAsync();
                    }
                    if (credito.ConsultaCrediticia != null && credito.ConsultaCrediticia.Count() > 0)
                    {
                        List<ConsultaCrediticia> consultasCred = _dbContext.ConsultaCrediticia.Where(a => a.IdCredito == credito.Id).ToList();
                        if (consultasCred != null && consultasCred.Count() > 0)
                        {
                            _dbContext.ConsultaCrediticia.RemoveRange(consultasCred);
                            await _dbContext.SaveChangesAsync();
                        }

                        foreach (var item in credito.ConsultaCrediticia)
                        {
                            item.Id = 0;
                            item.IdCredito = credito.Id;
                            item.CreadoEn = DateTime.Now;
                        }

                        await this._dbContext.ConsultaCrediticia.AddRangeAsync(credito.ConsultaCrediticia);
                        await _dbContext.SaveChangesAsync();
                    }
                }

                if (credito.ReferenciasPersonales == null || !credito.ReferenciasPersonales.Any())
                {
                    var referenciasExistentes = _dbContext.ReferenciasPersonales
                        .Where(a => a.IdSolicitudCredito == credito.Id)
                        .ToList();

                    if (referenciasExistentes.Any())
                    {
                        _dbContext.ReferenciasPersonales.RemoveRange(referenciasExistentes);
                        await _dbContext.SaveChangesAsync();
                    }
                }
                else
                {
                    var referenciasExistentes = _dbContext.ReferenciasPersonales
                        .Where(a => a.IdSolicitudCredito == credito.Id)
                        .ToList();

                    if (referenciasExistentes.Any())
                    {
                        _dbContext.ReferenciasPersonales.RemoveRange(referenciasExistentes);
                        await _dbContext.SaveChangesAsync();
                    }

                    var referenciasValidas = new List<ReferenciasPersonales>();

                    foreach (var item in credito.ReferenciasPersonales)
                    {
                        if (!string.IsNullOrEmpty(item.Nombres))
                        {
                            item.IdSolicitudCredito = credito.Id;
                            item.CreadoEn = DateTime.Now;
                            item.ModificadoEn = DateTime.Now;
                            item.IdCreadoPor = _userId;
                            item.IdModificadoPor = _userId;

                            referenciasValidas.Add(item);
                        }
                    }

                    if (referenciasValidas.Any())
                    {
                        await _dbContext.ReferenciasPersonales.AddRangeAsync(referenciasValidas);
                        await _dbContext.SaveChangesAsync();
                    }
                }

                if (temCliente != null)
                {
                    //Verifica si el promotor del credito cambio. Si es asi, se hace reasignacion de los valores en la cartera
                    //para los creditos de ciclos anteriores pertenecientes al cliente
                    var sqlParameters = new[]
                    {
                        new SqlParameter
                        {
                            ParameterName = "IdCliente",
                            Value = temCliente.Id,
                            SqlDbType = System.Data.SqlDbType.Int
                        }
                    };
                    await _dbContext.SqlQueryAsync<CambiarPromotorResult>("EXEC Credito.CambiarPromotor @IdCliente", sqlParameters);
                }
                await _dbContext.Procedures.SincronizarDesembolsosDelDiaAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al actualizar los datos del cliente");
                throw;
            }
        }

        private static string NormalizarUrlUbicacion(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
                return null;

            return url.Replace("\r", string.Empty)
                .Replace("\n", string.Empty)
                .Replace("\t", string.Empty)
                .Trim();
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

        private async Task GuardarDatosConyugueAsync(DatosGeneralesCliente cliente, DatosConyugue? existente)
        {
            DatosConyugue conyugue = cliente.DatosConyugue?.FirstOrDefault();

            if (conyugue == null)
            {
                conyugue = new DatosConyugue();
            }

            existente ??= _dbContext.DatosConyugue.Where(c => c.IdCliente == cliente.Id).FirstOrDefault();

            if (existente == null)
            {
                DateTime ahora = DateTime.Now;
                existente = new DatosConyugue
                {
                    IdCliente = cliente.Id,
                    IdCreadoPor = _userId,
                    CreadoEn = ahora,
                    IdModificadoPor = _userId,
                    ModificadoEn = ahora
                };

                await _dbContext.DatosConyugue.AddAsync(existente);
            }

            existente.Nombres = NormalizarTexto(conyugue.Nombres);
            existente.Apellidos = NormalizarTexto(conyugue.Apellidos);
            existente.Cedula = NormalizarTexto(conyugue.Cedula);
            existente.LugarTrabajo = NormalizarTexto(conyugue.LugarTrabajo);
            existente.IngresosMensuales = conyugue.IngresosMensuales;
            existente.Celular = NormalizarTexto(conyugue.Celular);
            existente.Puesto = NormalizarTexto(conyugue.Puesto);
            existente.ModificadoEn = DateTime.Now;
            existente.IdModificadoPor = _userId;

            await _dbContext.SaveChangesAsync();
        }

        private static string? NormalizarTexto(string valor)
        {
            return string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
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
