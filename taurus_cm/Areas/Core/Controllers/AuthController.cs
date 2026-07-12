using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using taurus_data.Models.Database;

namespace taurus_cm.Areas.Core.Controllers
{
    [Area("Core")]
    [AllowAnonymous]
    [Route("Core/[controller]")]
    public class AuthController : Controller
    {
        private readonly SignInManager<IdentityUser> _signInManager;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly credit_managerContext _context;
        private readonly IConfiguration _configuration;

        public AuthController(
            SignInManager<IdentityUser> signInManager,
            UserManager<IdentityUser> userManager,
            credit_managerContext context,
            IConfiguration configuration)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _context = context;
            _configuration = configuration;
        }

        public sealed class LoginRequest
        {
            [Required, EmailAddress]
            public string Email { get; init; } = string.Empty;

            [Required]
            public string Password { get; init; } = string.Empty;
        }

        [HttpPost("Login")]
        [Consumes("application/json")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Datos no válidos.",
                    validationErrors = GetModelStateErrors()
                });
            }

            var email = request.Email.Trim().ToLowerInvariant();

            // 1. Buscar usuario en Identity
            var user = await _userManager.FindByNameAsync(email);

            if (user is null)
            {
                return Unauthorized(new
                {
                    success = false,
                    message = "Credenciales inválidas."
                });
            }

            // 2. Validar contraseña
            var result = await _signInManager.PasswordSignInAsync(
                email,
                request.Password,
                isPersistent: false,
                lockoutOnFailure: false
            );

            if (!result.Succeeded)
            {
                return Unauthorized(new
                {
                    success = false,
                    message = "Credenciales inválidas."
                });
            }

            // 3. Buscar datos del colaborador
            var colaborador = await _context.DatosGeneralesColaborador
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Correo == email);

            if (colaborador is null)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Usuario sin datos de colaborador."
                });
            }

            // 4. Validaciones de estado
            if (colaborador.Estado.HasValue && !colaborador.Estado.Value)
            {
                return Unauthorized(new
                {
                    success = false,
                    message = $"Usuario inactivo."
                });
            }

            // 5. Token
            var tokenResponse = await CreateJwtAsync(user, colaborador);

            return Ok(new
            {
                success = true,
                message = "Login correcto.",
                token = tokenResponse.Token,
                tokenType = "Bearer",
                expiresAt = tokenResponse.ExpiresAtUtc,
                user = new
                {
                    id = user.Id,
                    email = user.Email ?? email,
                    userName = user.UserName ?? email,
                    colaboradorId = colaborador.Id,
                    nombres = colaborador.Nombres,
                    apellidos = colaborador.Apellidos,
                    puesto = colaborador.Puesto,
                    sucursal = colaborador.Sucursal
                }
            });
        }

        private async Task<(string Token, DateTime ExpiresAtUtc)> CreateJwtAsync(IdentityUser user, DatosGeneralesColaborador colaborador)
        {
            var issuer = _configuration["Jwt:Issuer"]!;
            var audience = _configuration["Jwt:Audience"]!;
            var key = _configuration["Jwt:Key"]!;
            var expiresMinutes = int.TryParse(_configuration["Jwt:ExpiresMinutes"], out var m) ? m : 120;

            var roles = await _userManager.GetRolesAsync(user);

            var claims = new List<Claim>
            {
                new(JwtRegisteredClaimNames.Sub, user.Id),
                new(JwtRegisteredClaimNames.Email, user.Email ?? user.UserName ?? string.Empty),
                new(ClaimTypes.NameIdentifier, user.Id),
                new(ClaimTypes.Name, user.UserName ?? user.Email ?? string.Empty),

                // Claims útiles para la app (opcionales)
                new("colaboradorId", colaborador.Id.ToString()),
                new("sucursal", (colaborador.Sucursal).ToString()),
                new("puesto", (colaborador.Puesto).ToString()),
            };

            foreach (var role in roles)
                claims.Add(new Claim(ClaimTypes.Role, role));

            var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
            var creds = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

            var expiresAt = DateTime.UtcNow.AddMinutes(expiresMinutes);

            var jwt = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                notBefore: DateTime.UtcNow,
                expires: expiresAt,
                signingCredentials: creds);

            return (new JwtSecurityTokenHandler().WriteToken(jwt), expiresAt);
        }

        private object[] GetModelStateErrors()
        {
            return ModelState
                .Where(kvp => kvp.Value?.Errors.Count > 0)
                .SelectMany(kvp => kvp.Value!.Errors.Select(e => new
                {
                    field = kvp.Key,
                    message = string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Valor inválido." : e.ErrorMessage
                }))
                .ToArray<object>();
        }
    }
}