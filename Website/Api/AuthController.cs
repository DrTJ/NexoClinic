using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Hosting;
using RoyaClinic.Website.Models.Api;
using RoyaClinic.Website.Services;

namespace RoyaClinic.Website.Api
{
    [Route("api/v{version:apiVersion}/[controller]")]
    [ApiController]
    [ApiVersion("1.0")]
    public class AuthController : ControllerBase
    {
        private readonly ApiAuthService _authService;
        private readonly ILogger<AuthController> _logger;

        public AuthController(ApiAuthService authService, ILogger<AuthController> logger)
        {
            _authService = authService;
            _logger = logger;
        }

        /// <summary>
        /// Authenticate user and return JWT token
        /// </summary>
        [AllowAnonymous]
        [HttpPost("login")]
        [ProducesResponseType(typeof(AuthResponseDto), 200)]
        [ProducesResponseType(typeof(AuthResponseDto), 400)]
        public async Task<IActionResult> Login([FromBody] LoginDto loginDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new AuthResponseDto
                {
                    Success = false,
                    Message = "Invalid login data"
                });
            }

            try
            {
                var result = await _authService.LoginAsync(loginDto);

                if (result.Success)
                {
                    return Ok(result);
                }
                else
                {
                    _logger.LogWarning("Login failed for email: {Email}", loginDto.Email);
                    return BadRequest(result);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during login for email: {Email}", loginDto.Email);
                
                var isDevelopment = HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment();
                return StatusCode(500, new AuthResponseDto
                {
                    Success = false,
                    Message = "Error during authentication."
                });
            }
        }

        /// <summary>
        /// Validate JWT token
        /// </summary>
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        [HttpPost("validate")]
        [ProducesResponseType(typeof(ApiResponse<bool>), 200)]
        public async Task<IActionResult> ValidateToken([FromBody] string token)
        {
            try
            {
                // Extract user ID from token claims
                var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
                if (userIdClaim == null)
                {
                    return Ok(new ApiResponse<bool>
                    {
                        Success = false,
                        Message = "Invalid token",
                        Data = false
                    });
                }

                var isValid = await _authService.ValidateUserToken(userIdClaim.Value, token);

                return Ok(new ApiResponse<bool>
                {
                    Success = true,
                    Message = isValid ? "Token is valid" : "Token is invalid",
                    Data = isValid
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating token");
                
                var isDevelopment = HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment();
                return StatusCode(500, new ApiResponse<bool>
                {
                    Success = false,
                    Message = $"Token validation failed: {ex.Message}",
                    Data = false,
                    Errors = new List<string> 
                    { 
                        ex.Message,
                        isDevelopment ? ex.StackTrace : null
                    }.Where(e => !string.IsNullOrEmpty(e)).ToList()
                });
            }
        }
    }
}
