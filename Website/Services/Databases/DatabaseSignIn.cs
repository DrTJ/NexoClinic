using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.Services.Databases
{
    /// <summary>
    /// Ties every sign-in to the database it was made in. User numbers repeat between databases,
    /// so without this a session could continue as somebody else after a switch.
    /// </summary>
    public static class DatabaseSignIn
    {
        public const string ClaimType = "clinic_db";

        public static async Task ValidateCookie(CookieValidatePrincipalContext context)
        {
            if (!IsCurrent(context.Principal, context.HttpContext))
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
                return;
            }
            await SecurityStampValidator.ValidatePrincipalAsync(context);
        }

        public static Task ValidateToken(TokenValidatedContext context)
        {
            if (!IsCurrent(context.Principal, context.HttpContext))
            {
                context.Fail("The token was issued for another database.");
            }
            return Task.CompletedTask;
        }

        private static bool IsCurrent(ClaimsPrincipal? user, HttpContext http) =>
            user?.FindFirstValue(ClaimType) == http.RequestServices.GetRequiredService<DatabaseConnectionStore>().Stamp;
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
            identity.AddClaim(new Claim(DatabaseSignIn.ClaimType, _store.Stamp));
            return identity;
        }
    }
}
