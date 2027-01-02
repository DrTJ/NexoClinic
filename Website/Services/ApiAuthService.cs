using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Services.Databases;
using RoyaClinic.Website.Models.Api;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace RoyaClinic.Website.Services
{
    public class ApiAuthService
    {
        private readonly UserManager<AspNetUser> _userManager;
        private readonly SignInManager<AspNetUser> _signInManager;
        private readonly IConfiguration _configuration;
        private readonly ILogger<ApiAuthService> _logger;
        private readonly DatabaseConnectionStore _databases;

        public ApiAuthService(
            UserManager<AspNetUser> userManager,
            SignInManager<AspNetUser> signInManager,
            IConfiguration configuration,
            ILogger<ApiAuthService> logger,
            DatabaseConnectionStore databases)
        {
            _databases = databases;
            _userManager = userManager;
            _signInManager = signInManager;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<AuthResponseDto> LoginAsync(LoginDto loginDto)
        {
            var response = new AuthResponseDto();

            try
            {
                var user = await _userManager.FindByEmailAsync(loginDto.Email);
                if (user == null)
                {
                    response.Success = false;
                    response.Message = "Invalid email or password";
                    return response;
                }

                var result = await _signInManager.CheckPasswordSignInAsync(user, loginDto.Password, lockoutOnFailure: true);
                if (!result.Succeeded)
                {
                    response.Success = false;
                    response.Message = "Invalid email or password";
                    return response;
                }

                // Generate JWT token
                var token = await GenerateJwtToken(user);

                var roles = await _userManager.GetRolesAsync(user);

                response.Success = true;
                response.Message = "Login successful";
                response.Token = token;
                response.ExpiresAt = DateTime.Now.AddMinutes(
                    int.Parse(_configuration["Jwt:ExpiryInMinutes"] ?? "60"));
                response.User = new UserDto
                {
                    UserId = user.Id,
                    UserName = user.UserName ?? user.Email,
                    Email = user.Email ?? "",
                    Roles = roles.ToList()
                };
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = "Login failed. Please try again.";
                _logger.LogError(ex, "API login failed unexpectedly");
            }

            return response;
        }

        private string GetSigningKey() => _configuration["Jwt:Key"]
            ?? throw new InvalidOperationException("Jwt:Key is not configured.");

        private async Task<string> GenerateJwtToken(AspNetUser user)
        {
            var roles = await _userManager.GetRolesAsync(user);
            var claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, user.Email ?? ""),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString())
            };
            claims.AddRange(DatabaseSignIn.ClaimsFor(user, _databases.Stamp));

            foreach (var role in roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(
                GetSigningKey()));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"] ?? "RoyaClinic",
                audience: _configuration["Jwt:Audience"] ?? "RoyaClinicAPI",
                claims: claims,
                expires: DateTime.Now.AddMinutes(int.Parse(_configuration["Jwt:ExpiryInMinutes"] ?? "60")),
                signingCredentials: creds);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        public async Task<bool> ValidateUserToken(string userId, string token)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user == null)
                    return false;

                var tokenHandler = new JwtSecurityTokenHandler();
                var key = Encoding.UTF8.GetBytes(GetSigningKey());

                tokenHandler.ValidateToken(token, new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidIssuer = _configuration["Jwt:Issuer"] ?? "RoyaClinic",
                    ValidAudience = _configuration["Jwt:Audience"] ?? "RoyaClinicAPI",
                    ClockSkew = TimeSpan.Zero
                }, out _);

                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
