using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rena.Application.DTOs.Products;
using Rena.Application.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace Rena.API.Controllers;

[ApiController]
[Route("api/[controller]")]
//[Authorize]
public class ProductsController : ControllerBase
{
    private readonly IProductService _productService;
    private readonly ILogger<ProductsController> _logger;

    public ProductsController(IProductService productService, ILogger<ProductsController> logger)
    {
        _productService = productService;
        _logger = logger;
    }

    // ✅ MÉTODO AUXILIAR PARA OBTENER USER ID DEL TOKEN
    //private Guid GetAuthenticatedUserId()
    //{
    //    var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

    //    if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
    //    {
    //        throw new UnauthorizedAccessException("Usuario no autenticado o token inválido");
    //    }

    //    return userId;
    //}
    private Guid GetAuthenticatedUserId()
    {
        //Console.WriteLine($"🔹 User.Identity.IsAuthenticated: {User.Identity.IsAuthenticated}");
        //Console.WriteLine($"🔹 User.Claims count: {User.Claims.Count()}");

        //foreach (var claim in User.Claims)
        //{
        //    Console.WriteLine($"🔹 Claim: {claim.Type} = {claim.Value}");
        //}

        //var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        //Console.WriteLine($"🔹 userIdClaim: {userIdClaim}");

        //if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
        //{
        //    throw new UnauthorizedAccessException("Usuario no autenticado o token inválido");
        //}

        //return userId;
        // DEBUG MEJORADO
        _logger.LogInformation("🔐 Verificando autenticación...");
        _logger.LogInformation($"🔹 User.Identity.IsAuthenticated: {User.Identity?.IsAuthenticated}");
        _logger.LogInformation($"🔹 User.Identity.Name: {User.Identity?.Name}");
        _logger.LogInformation($"🔹 User.Claims count: {User.Claims.Count()}");

        foreach (var claim in User.Claims)
        {
            _logger.LogInformation($"🔹 Claim: {claim.Type} = {claim.Value}");
        }

        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        _logger.LogInformation($"🔹 userIdClaim encontrado: {userIdClaim}");

        if (string.IsNullOrEmpty(userIdClaim))
        {
            _logger.LogError("❌ No se encontró el claim NameIdentifier en el token");
            throw new UnauthorizedAccessException("Usuario no autenticado o token inválido");
        }

        if (!Guid.TryParse(userIdClaim, out var userId))
        {
            _logger.LogError($"❌ No se pudo parsear el userId: {userIdClaim}");
            throw new UnauthorizedAccessException("Formato de userId inválido en el token");
        }

        _logger.LogInformation($"✅ userId obtenido correctamente: {userId}");
        return userId;
    }


    [HttpGet]
    [AllowAnonymous] // ✅ Permitir acceso sin autenticación
    public async Task<ActionResult<IEnumerable<ProductDto>>> GetAllProducts()
    {
        try
        {
            var products = await _productService.GetAllProductsAsync();
            return Ok(products);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener todos los productos");
            return StatusCode(500, "Error interno del servidor");
        }
    }

    [HttpGet("{id}")]
    [AllowAnonymous] // ✅ Permitir acceso sin autenticación
    public async Task<ActionResult<ProductDto>> GetProductById(Guid id)
    {
        try
        {
            var product = await _productService.GetProductByIdAsync(id);

            if (product == null)
            {
                return NotFound($"Producto con ID {id} no encontrado");
            }

            return Ok(product);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener producto con ID {ProductId}", id);
            return StatusCode(500, "Error interno del servidor");
        }
    }

    [HttpGet("user/{userId}")]
    [AllowAnonymous] // ✅ Permitir acceso sin autenticación
    public async Task<ActionResult<IEnumerable<ProductDto>>> GetProductsByUser(Guid userId)
    {
        try
        {
            var products = await _productService.GetProductsByUserAsync(userId);
            return Ok(products);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener productos del usuario {UserId}", userId);
            return StatusCode(500, "Error interno del servidor");
        }
    }

    [HttpGet("my-products")]
    public async Task<ActionResult<IEnumerable<ProductDto>>> GetMyProducts()
    {
        try
        {
            var userId = GetAuthenticatedUserId(); // ✅ Usar usuario real del token
            var products = await _productService.GetProductsByUserAsync(userId);
            return Ok(products);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener productos del usuario autenticado");
            return StatusCode(500, "Error interno del servidor");
        }
    }

    [HttpGet("user/{userId}/count")]
    [AllowAnonymous]
    public async Task<ActionResult<int>> GetUserProductsCount(Guid userId)
    {
        try
        {
            var products = await _productService.GetProductsByUserAsync(userId);
            return Ok(products.Count());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al contar productos del usuario {UserId}", userId);
            return StatusCode(500, "Error interno del servidor");
        }
    }

    [HttpGet("search")]
    [AllowAnonymous]
    public async Task<ActionResult<IEnumerable<ProductDto>>> SearchProducts(
        [FromQuery] string q,
        [FromQuery] Guid? categoryId = null)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(q))
            {
                return BadRequest("El término de búsqueda no puede estar vacío");
            }

            var products = await _productService.SearchProductsAsync(q, categoryId);
            return Ok(products);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al buscar productos con término {SearchTerm}", q);
            return StatusCode(500, "Error interno del servidor");
        }
    }

    [HttpPost("debug-auth")]
    [Authorize]
    public IActionResult DebugAuth()
    {
        var debugInfo = new
        {
            IsAuthenticated = User.Identity?.IsAuthenticated,
            UserName = User.Identity?.Name,
            Claims = User.Claims.Select(c => new { c.Type, c.Value }).ToList(),
            UserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
        };

        return Ok(debugInfo);
    }

    [HttpPost("debug")]
    [AllowAnonymous]
    public async Task<ActionResult> DebugCreateProduct([FromBody] object rawData)
    {
        try
        {
            Console.WriteLine("🔍 RAW DATA RECIBIDO:");
            Console.WriteLine(rawData.ToString());

            // Verificar si el JSON se puede deserializar correctamente
            var json = rawData.ToString();
            var createProductDto = System.Text.Json.JsonSerializer.Deserialize<CreateProductDto>(json);

            if (createProductDto == null)
            {
                return BadRequest(new { error = "No se pudo deserializar el JSON" });
            }

            // Validar modelo
            if (!TryValidateModel(createProductDto))
            {
                return BadRequest(new
                {
                    error = "Modelo inválido",
                    errors = ModelState.Values.SelectMany(v => v.Errors)
                });
            }

            return Ok(new
            {
                success = true,
                message = "JSON válido",
                data = createProductDto
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new
            {
                error = "Error procesando JSON",
                message = ex.Message
            });
        }
    }

    [HttpPost]
    //[Authorize]
    [AllowAnonymous]
    public async Task<ActionResult<ProductDto>> CreateProduct([FromBody] CreateProductDto createProductDto)
    {
        //try
        //{
        //    if (!ModelState.IsValid)
        //    {
        //        return BadRequest(ModelState);
        //    }

        //    // ✅ CORREGIDO: Obtener usuario REAL del token JWT
        //    var userId = GetAuthenticatedUserId();

        //    var product = await _productService.CreateProductAsync(createProductDto, userId);

        //    return CreatedAtAction(nameof(GetProductById), new { id = product.Id }, product);
        //}
        //catch (UnauthorizedAccessException ex)
        //{
        //    return Unauthorized(ex.Message);
        //}
        //catch (KeyNotFoundException ex)
        //{
        //    return BadRequest(ex.Message);
        //}
        //catch (Exception ex)
        //{
        //    _logger.LogError(ex, "Error al crear producto");
        //    return StatusCode(500, "Error interno del servidor");
        //}
        try
        {
            _logger.LogInformation("🚀 Iniciando creación de producto...");

            if (!ModelState.IsValid)
            {
                _logger.LogWarning("❌ ModelState inválido: {@ModelState}", ModelState);
                return BadRequest(ModelState);
            }

            // Obtener usuario del token
            var userId = GetAuthenticatedUserId();
            _logger.LogInformation($"🔹 Creando producto para usuario: {userId}");

            var product = await _productService.CreateProductAsync(createProductDto, userId);
            _logger.LogInformation($"✅ Producto creado exitosamente: {product.Id}");

            return CreatedAtAction(nameof(GetProductById), new { id = product.Id }, product);
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogWarning(ex, "❌ No autorizado para crear producto");
            return Unauthorized(ex.Message);
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "❌ Recurso no encontrado al crear producto");
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Error al crear producto");
            return StatusCode(500, "Error interno del servidor");
        }
    }

    [HttpPut("{id}")]
    [Authorize]
    public async Task<ActionResult<ProductDto>> UpdateProduct(
        Guid id,
        [FromBody] UpdateProductDto updateProductDto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            // ✅ CORREGIDO: Usar usuario real
            var userId = GetAuthenticatedUserId();

            var product = await _productService.UpdateProductAsync(id, updateProductDto, userId);

            return Ok(product);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(ex.Message);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al actualizar producto con ID {ProductId}", id);
            return StatusCode(500, "Error interno del servidor");
        }
    }

    [HttpPut("{id}/status")]
    [Authorize]
    public async Task<ActionResult> UpdateProductStatus(
        Guid id,
        [FromBody] UpdateProductStatusDto statusDto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            // ✅ CORREGIDO: Usar usuario real
            var userId = GetAuthenticatedUserId();

            var result = await _productService.ToggleProductStatusAsync(
                id, userId, statusDto.NewStatus);

            if (!result)
                return NotFound("Producto no encontrado o no autorizado");

            return Ok(new { message = "Estado actualizado correctamente" });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al actualizar estado del producto {ProductId}", id);
            return StatusCode(500, "Error interno del servidor");
        }
    }

    [HttpDelete("{id}")]
    [Authorize]
    public async Task<ActionResult> DeleteProduct(Guid id)
    {
        try
        {
            // ✅ CORREGIDO: Usar usuario real
            var userId = GetAuthenticatedUserId();

            var result = await _productService.DeleteProductAsync(id, userId);

            if (!result)
            {
                return NotFound($"Producto con ID {id} no encontrado o no autorizado");
            }

            return NoContent();
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al eliminar producto con ID {ProductId}", id);
            return StatusCode(500, "Error interno del servidor");
        }
    }

    [HttpPost("create-test")]
    [AllowAnonymous]
    public async Task<ActionResult> CreateProductTest([FromBody] CreateProductDto createProductDto)
    {
        try
        {
            // ✅ REEMPLAZA ESTE ID POR UNO REAL DE TU BD
            var testUserId = Guid.Parse("AQUI-PON-EL-ID-REAL-DE-USUARIO");

            // O MEJOR: usa el primer usuario disponible
            // var testUser = await _userService.GetFirstUserAsync();
            // var testUserId = testUser?.Id ?? throw new Exception("No hay usuarios en la BD");

            var product = await _productService.CreateProductAsync(createProductDto, testUserId);
            return Ok(new
            {
                success = true,
                message = "Producto creado exitosamente (sin autenticación)",
                product = product
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new
            {
                success = false,
                error = ex.Message
            });
        }
    }
}

    public class UpdateProductStatusDto
{
    [Required]
    public Rena.Domain.Enums.ProductStatus NewStatus { get; set; }
}