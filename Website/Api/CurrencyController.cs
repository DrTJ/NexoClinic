using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RoyaClinic.Website.Authorization;
using RoyaClinic.Website.Models.Api;
using RoyaClinic.Website.Services;

namespace RoyaClinic.Website.Api
{
    /// <summary>The currency of every amount in the API.</summary>
    [Route("api/v{version:apiVersion}/[controller]")]
    [ApiController]
    [ApiVersion("1.0")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Policy = AuthorizationConstants.ClinicStaffPolicy)]
    public class CurrencyController : ControllerBase
    {
        private readonly MoneyService _money;

        public CurrencyController(MoneyService money) => _money = money;

        /// <summary>
        /// Current currency. Send its id as currencyId with any amount, so that a request prepared
        /// before a currency change is not read in the new money.
        /// </summary>
        [HttpGet]
        public IActionResult Get()
        {
            var c = _money.Current;
            return Ok(new ApiResponse<object>
            {
                Success = true,
                Data = new { c.CurrencyId, c.Title, c.DecimalPlaces, c.ValueInToman }
            });
        }
    }
}
