using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.WebSockets;
using System.Text;
using System.Threading.Tasks;
using taurus_data.Models.Database;

namespace taurus_data.Repositories.Colaborador
{
    public class GestionarColaboradorRepository : Repository<DatosGeneralesColaborador>, IGestionarColaboradorRepository
    {
        private readonly ILogger _logger;

        public GestionarColaboradorRepository(credit_managerContext _dbContext, IHttpContextAccessor accessor, ILogger logger) : base(_dbContext, accessor)
        {
            _logger = logger;
        }

        public async Task<bool> ExisteUsuarioPorEmail(string email)
        {
            email = email.ToLower();
            return await _dbContext.DatosGeneralesColaborador.AnyAsync(x => x.Correo == email);
        }

        public async Task<DatosGeneralesColaborador?> CrearColaboradorAsync(DatosGeneralesColaborador entry, string password, UserManager<IdentityUser> _userManager, IUserStore<IdentityUser> _userStore, IUserEmailStore<IdentityUser> _emailStore)
        {
            IdentityUser user = null;

            try
            {
                //Creando usuario en Identity Framework.
                user = CreateUser();
                await _userStore.SetUserNameAsync(user, entry.Correo, CancellationToken.None);
                await _emailStore.SetEmailAsync(user, entry.Correo, CancellationToken.None);
                var result = await _userManager.CreateAsync(user, password);

                //Agredando a base de datos.
                if (result.Succeeded)
                {
                    entry.UserId = await _userManager.GetUserIdAsync(user);
                    var tracker = await _dbContext.DatosGeneralesColaborador.AddAsync(entry);
                    return tracker.Entity;
                }
                else
                {
                    _logger.LogError("Error al crear el usuario IdentityFramework {Correo}: {@Result}", entry.Correo, result);
                    return null;
                }
            }
            catch (Exception ex)
            {
                if (user is not null)
                {
                    try
                    {
                        await _userManager.DeleteAsync(user);
                    }
                    catch(Exception ex2)
                    {
                        _logger.LogError(ex2, "Error al eliminar el usuario Identity Framework creado.");
                    }
                }

                _logger.LogError(ex, "Error al crear el colaborador.");
                throw;
            }
        }

        public async Task<bool> ModificarColaboradorAsync(DatosGeneralesColaborador entry)
        {
            try
            {                
                var item = await _dbContext.DatosGeneralesColaborador.FindAsync(entry.Id);
                if (item is not null)
                {
                    item.Nombres = entry.Nombres;
                    item.Apellidos = entry.Apellidos;
                    item.Cedula = entry.Cedula;
                    item.Puesto = entry.Puesto;
                    item.Sucursal = entry.Sucursal;
                    item.Estado = entry.Estado;
                    item.AccesoDomingo = entry.AccesoDomingo;
                    item.GestionaCreditos = entry.GestionaCreditos;
                    item.NombreEnRecibo= entry.NombreEnRecibo;
                    item.Celular = entry.Celular;
                    item.AplicaDispensa = entry.AplicaDispensa;
                                        
                    await _dbContext.SaveChangesAsync();
                }


                string updateNombre = @$"UPDATE c SET c.Promotor = col.Nombres + ' ' + col.Apellidos
                    FROM Credito.Cartera c
                    INNER JOIN Colaborador.DatosGeneralesColaborador col ON col.Id = c.IdPromotor
                    WHERE col.Id = {entry.Id};";
                await _dbContext.Database.ExecuteSqlRawAsync(updateNombre);
                await _dbContext.SaveChangesAsync();

                return item is not null;
            }
            catch(Exception ex)
            {
                _logger.LogError(ex, "Error al modificar al colaborador.");
                throw;
            }
        }

        public async Task<List<DatosGeneralesColaboradorV>> ObtenerTodos()
        {
            return await _dbContext.DatosGeneralesColaboradorV.ToListAsync();
        }

        public async Task<DatosGeneralesColaboradorV?> ObtenerDeVista(int id)
        {
            return await _dbContext.DatosGeneralesColaboradorV.Where(v => v.Id == id).FirstOrDefaultAsync();
        }

        private IdentityUser CreateUser()
        {
            try
            {
                return Activator.CreateInstance<IdentityUser>();
            }
            catch
            {
                throw new InvalidOperationException($"Can't create an instance of '{nameof(IdentityUser)}'. " +
                    $"Ensure that '{nameof(IdentityUser)}' is not an abstract class and has a parameterless constructor, or alternatively " +
                    $"override the register page in /Areas/Identity/Pages/Account/Register.cshtml");
            }
        }
        public async Task<bool> LiberarUsuario(DatosGeneralesColaborador entry) {
            try
            {
                var item = await _dbContext.DatosGeneralesColaborador.FindAsync(entry.Id);
                if (item is not null)
                {
                    item.IdEstado = 1;
                    await _dbContext.SaveChangesAsync();
                }
                return item is not null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al liberar al colaborador");
                throw;
            }
        }
    }
}
