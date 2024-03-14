using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace taurus_data.Interfaces
{
    public class ApplicationUser : IApplicationUser
    {
        private readonly IHttpContextAccessor accessor;

        public ApplicationUser(IHttpContextAccessor accessor)
        {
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
    }
}
