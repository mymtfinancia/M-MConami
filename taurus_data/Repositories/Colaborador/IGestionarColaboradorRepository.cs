using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using taurus_data.Models.Database;

namespace taurus_data.Repositories.Colaborador
{
    public interface IGestionarColaboradorRepository : IRepository<DatosGeneralesColaborador>
    {
        public Task<bool> ExisteUsuarioPorEmail(string email);
        public Task<DatosGeneralesColaborador?> CrearColaboradorAsync(DatosGeneralesColaborador entry, string password, UserManager<IdentityUser> _userManager, IUserStore<IdentityUser> _userStore, IUserEmailStore<IdentityUser> _emailStore);
        public Task<bool> ModificarColaboradorAsync(DatosGeneralesColaborador entry);
        public Task<List<DatosGeneralesColaboradorV>> ObtenerTodos();
        public Task<DatosGeneralesColaboradorV?> ObtenerDeVista(int id);
        public Task<bool> LiberarUsuario(DatosGeneralesColaborador entry);
    }
}
