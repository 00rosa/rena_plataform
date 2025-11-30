using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Rena.Domain.Entities;
using Rena.Domain.Interfaces;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Rena.Infrastructure.Services
{
    public class JwtTokenGenerator : IJwtTokenGenerator
    {
        private readonly IConfiguration _configuration;

        public JwtTokenGenerator(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public string GenerateToken(User user)
        {
            try
            {
                // ✅ VERIFICAR QUE LA CLAVE EXISTE
                var secret = _configuration["Jwt:Secret"];
                if (string.IsNullOrEmpty(secret))
                {
                    throw new Exception("JWT Secret no configurado");
                }

                var key = Encoding.ASCII.GetBytes(secret);

                // ✅ CREAR CLAIMS CORRECTAMENTE
                var claims = new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                    new Claim(ClaimTypes.Email, user.Email),
                    new Claim(ClaimTypes.Name, user.Name ?? ""),
                    new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
                };

                // ✅ CREAR TOKEN DESCRIPTOR
                var tokenDescriptor = new SecurityTokenDescriptor
                {
                    Subject = new ClaimsIdentity(claims),
                    Expires = DateTime.UtcNow.AddHours(24),
                    SigningCredentials = new SigningCredentials(
                        new SymmetricSecurityKey(key),
                        SecurityAlgorithms.HmacSha256)
                };

                var tokenHandler = new JwtSecurityTokenHandler();
                var token = tokenHandler.CreateToken(tokenDescriptor);
                var tokenString = tokenHandler.WriteToken(token);

                // ✅ LOG PARA DEBUG
                Console.WriteLine($"🔹 Token generado para: {user.Email}");
                Console.WriteLine($"🔹 Token: {tokenString}");

                return tokenString;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"🔴 Error generando token: {ex.Message}");
                throw;
            }
        }
    }
}