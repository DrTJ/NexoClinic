using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.Services.Databases
{
    /// <summary>
    /// Ties every sign-in to the database and the clinic it was made in. User numbers repeat
    /// between databases, so without this a session could continue as somebody else after a
    /// switch. An account that is moved to another clinic or deleted is signed out at once.
    /// </summary>
    public static class DatabaseSignIn
    {
        public const string ClaimType = "clinic_db";

        public static async Task ValidateCookie(CookieValidatePrincipalContext context)
        {
            if (!await IsCurrent(context.Principal, context.HttpContext))
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
                return;
            }
            await SecurityStampValidator.ValidatePrincipalAsync(context);
        }

        public static async Task ValidateToken(TokenValidatedContext context)
        {
            if (!await IsCurrent(context.Principal, context.HttpContext))
            {
                context.Fail("The token was issued for another database or clinic.");
            }
        }

        private static async Task<bool> IsCurrent(ClaimsPrincipal? user, HttpContext http)
        {
            if (user?.FindFirstValue(ClaimType) != http.RequestServices.GetRequiredService<DatabaseConnectionStore>().Stamp
                || !int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            {
                return false;
            }
            var account = await http.RequestServices.GetRequiredService<ClinicDataContext>().Users
                .Where(u => u.Id == userId).Select(u => new { u.ClinicId }).FirstOrDefaultAsync();
            return account != null && account.ClinicId?.ToString() == user.FindFirstValue(ClinicScope.ClaimType);
        }

        /// <summary>The claims that only the system may set.</summary>
        public static IEnumerable<Claim> ClaimsFor(AspNetUser user, string stamp)
        {
            yield return new Claim(ClaimType, stamp);
            if (user.ClinicId.HasValue)
            {
                yield return new Claim(ClinicScope.ClaimType, user.ClinicId.Value.ToString());
            }
        }

        public static bool IsReserved(string claimType) =>
            claimType is ClaimType or ClinicScope.ClaimType or ClaimTypes.Role or ClaimTypes.NameIdentifier or ClaimTypes.Name or "role" or "sub"
            || claimType == new ClaimsIdentityOptions().SecurityStampClaimType;
    }

    public class DatabaseClaimsPrincipalFactory : UserClaimsPrincipalFactory<AspNetUser, AspNetRole>
    {
        private readonly DatabaseConnectionStore _store;

        public DatabaseClaimsPrincipalFactory(
            UserManager<AspNetUser> users, RoleManager<AspNetRole> roles, IOptions<IdentityOptions> options, DatabaseConnectionStore store)
            : base(users, roles, options) => _store = store;

        protected override async Task<ClaimsIdentity> GenerateClaimsAsync(AspNetUser user)
        {
            var identity = await base.GenerateClaimsAsync(user);
            foreach (var claim in identity.Claims.Where(c => c.Type is DatabaseSignIn.ClaimType or ClinicScope.ClaimType).ToList())
            {
                identity.RemoveClaim(claim);
            }
            identity.AddClaims(DatabaseSignIn.ClaimsFor(user, _store.Stamp));
            return identity;
        }
    }
}
