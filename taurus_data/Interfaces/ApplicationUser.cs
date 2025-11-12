using HarfBuzzSharp;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using taurus_data.Constants;
using taurus_data.Models.Database;
using taurus_data.Models.ModelDTO;

namespace taurus_data.Interfaces
{
    public class ApplicationUser : IApplicationUser
    {
        private readonly IHttpContextAccessor accessor;
        private readonly credit_managerContext _context;
        private readonly IMemoryCache _cache;
        public ApplicationUser(IHttpContextAccessor accessor, credit_managerContext context, IMemoryCache cache)
        {
            _context = context;
            this.accessor = accessor;
            _cache = cache;
        }

        public ClaimsPrincipal GetUser()
        {
            return accessor?.HttpContext?.User;
        }

        public Guid SystemUserId
        {
            get
            {
                if (!string.IsNullOrEmpty(accessor.HttpContext.User.FindFirst(ClaimTypes.NameIdentifier).Value + ""))
                {
                    return new Guid(accessor.HttpContext.User.FindFirst(ClaimTypes.NameIdentifier).Value);
                }

                return Guid.Empty;
            }
        }

        public Usuarios UsuarioLogeado
        {
            get
            {
                return _context.Usuarios.FirstOrDefault(a => a.UserId == SystemUserId);
            }
        }

        public async Task<List<SucursalAsignadaDto>> ObtenerSucursalesAsignadasAsync(bool forceRefresh = false)
        {
            var userId = SystemUserId;

            // Intentar obtener del cache
            if (!forceRefresh && _cache.TryGetValue($"SucursalesAsignadas_{userId}", out List<SucursalAsignadaDto> cached))
                return cached;

            // Si no está en cache o se fuerza refresh, consulta la base de datos
            var lista = new List<SucursalAsignadaDto>();

            var sql = @"
                SELECT sa.IdSucursal, s.Nombre, sa.Activo
                FROM Colaborador.DatosGeneralesColaborador dc
                INNER JOIN Colaborador.SucursalesAsignadasGerenteRegional sa 
                    ON dc.Id = sa.IdGerente
                INNER JOIN Catalogo.Sucursal s 
                    ON sa.IdSucursal = s.Id
                WHERE dc.UserId = @UserId and sa.Activo = 1
            ";

            using (SqlConnection conn = new SqlConnection(_context.Database.GetConnectionString()))
            {
                await conn.OpenAsync();

                using (SqlCommand command = new SqlCommand(sql, conn))
                {
                    command.Parameters.AddWithValue("@UserId", userId);

                    using (SqlDataReader reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            lista.Add(new SucursalAsignadaDto
                            {
                                IdSucursal = (int)reader["IdSucursal"],
                                Nombre = reader["Nombre"].ToString(),
                                Activo = (bool)reader["Activo"]
                            });
                        }
                    }
                }
            }

            // Guardar en cache durante 10 minutos 
            _cache.Set($"SucursalesAsignadas_{userId}", lista, TimeSpan.FromMinutes(10));

            return lista;
        }

        public void InvalidarCacheSucursales(Guid userId)
        {
            _cache.Remove($"SucursalesAsignadas_{userId}");
        }

    }
}
