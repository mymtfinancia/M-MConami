using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using taurus_data.Constants;
using taurus_data.Models.Database;

namespace taurus_data.Interfaces
{
    public class ApplicationUser : IApplicationUser
    {
        private readonly IHttpContextAccessor accessor;
        private readonly credit_managerContext _context;

        public ApplicationUser(IHttpContextAccessor accessor, credit_managerContext context)
        {
            _context = context;
            this.accessor = accessor;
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
    }
}
