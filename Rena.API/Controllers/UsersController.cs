using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rena.Application.DTOs.Users;
using Rena.Application.Interfaces;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Rena.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UsersController : ControllerBase
    {
        private readonly IUserService _userService;
        private readonly ILogger<UsersController> _logger;
        private readonly IConfiguration _configuration; // ✅ AGREGAR esto

        // ✅ AGREGAR IConfiguration al constructor
        public UsersController(IUserService userService, ILogger<UsersController> logger, IConfiguration configuration)
        {
            _userService = userService;
            _logger = logger;
            _configuration = configuration; // ✅ INYECTAR configuration
        }

        [HttpPost("register")]
        public async Task<ActionResult<UserDto>> Register([FromBody] RegisterDto registerDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                var user = await _userService.RegisterUserAsync(registerDto);
                return Ok(user);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                // ✅ OBTENER EL ERROR COMPLETO DE EF
                var errorMessage = ex.Message;
                var innerMessage = ex.InnerException?.Message;
                var fullError = $"{errorMessage} - {innerMessage}";

                _logger.LogError(ex, "Error de BD en registro: {Error}", fullError);
                return StatusCode(500, new
                {
                    error = fullError,
                    details = "Error de base de datos"
                });
            }
        }

        [HttpPost("login")]
        public async Task<ActionResult<object>> Login([FromBody] LoginDto loginDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                var authResult = await _userService.LoginAsync(loginDto);
                return Ok(authResult);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(new { message = "Credenciales inválidas" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en login para usuario {Email}", loginDto.Email);
                return StatusCode(500, new { message = "Error interno del servidor" });
            }
        }

        [HttpPost("verify-token")]
        [AllowAnonymous]
        public IActionResult VerifyToken([FromBody] VerifyTokenRequest request)
        {
            try
            {
                if (string.IsNullOrEmpty(request.Token))
                {
                    return Ok(new { isValid = false, message = "Token vacío" });
                }

                var tokenHandler = new JwtSecurityTokenHandler();
                var key = Encoding.ASCII.GetBytes(_configuration["Jwt:Secret"]);

                // ✅ VALIDAR TOKEN
                var principal = tokenHandler.ValidateToken(request.Token, new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    ValidateIssuer = false,
                    ValidateAudience = false,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero
                }, out SecurityToken validatedToken);

                var jwtToken = (JwtSecurityToken)validatedToken;

                // ✅ OBTENER CLAIMS DE FORMA SEGURA
                var userIdClaim = principal.FindFirst(ClaimTypes.NameIdentifier);
                var emailClaim = principal.FindFirst(ClaimTypes.Email);

                if (userIdClaim == null || emailClaim == null)
                {
                    return Ok(new
                    {
                        isValid = false,
                        message = "Token no contiene los claims requeridos"
                    });
                }

                return Ok(new
                {
                    isValid = true,
                    userId = userIdClaim.Value,
                    email = emailClaim.Value,
                    expiresAt = jwtToken.ValidTo,
                    message = "Token válido"
                });
            }
            catch (SecurityTokenExpiredException)
            {
                return Ok(new { isValid = false, message = "Token expirado" });
            }
            catch (SecurityTokenInvalidSignatureException)
            {
                return Ok(new { isValid = false, message = "Firma del token inválida" });
            }
            catch (Exception ex)
            {
                return Ok(new
                {
                    isValid = false,
                    message = $"Token inválido: {ex.Message}"
                });
            }
        }


        // ✅ AGREGAR ESTA CLASE FUERA del UsersController
        public class VerifyTokenRequest
        {
            public string Token { get; set; } = string.Empty;
        }


        [HttpGet("{id}")]
        public async Task<ActionResult<UserDto>> GetUserById(Guid id)
        {
            try
            {
                var user = await _userService.GetUserByIdAsync(id);

                if (user == null)
                {
                    return NotFound($"Usuario con ID {id} no encontrado");
                }

                return Ok(user);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener usuario con ID {UserId}", id);
                return StatusCode(500, "Error interno del servidor");
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateUser(Guid id, [FromBody] UpdateUserDto updateUserDto)
        {
            try
            {
                var result = await _userService.UpdateUserProfileAsync(id, updateUserDto);
                return Ok(result);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al actualizar usuario {UserId}", id);
                return BadRequest(new { message = "Error al actualizar usuario" });
            }
        }

        [HttpGet("profile")]
        public async Task<IActionResult> GetUserProfile()
        {
            try
            {
                // Obtener el ID del usuario autenticado
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId) || !Guid.TryParse(userId, out var userGuid))
                {
                    return Unauthorized();
                }

                var user = await _userService.GetUserByIdAsync(userGuid);
                if (user == null)
                {
                    return NotFound();
                }

                return Ok(user);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener perfil de usuario");
                return StatusCode(500, new { message = "Error interno del servidor" });
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteUser(Guid id)
        {
            try
            {
                var result = await _userService.DeleteUserAsync(id);
                if (!result)
                {
                    return NotFound();
                }
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al eliminar usuario {UserId}", id);
                return BadRequest(new { message = "Error al eliminar usuario" });
            }
        }

        



    }
}