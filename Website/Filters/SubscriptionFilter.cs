using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Authorization;
using RoyaClinic.Website.Services;

namespace RoyaClinic.Website.Filters
{
    /// <summary>For pages that a clinic needs before it has paid, such as the payment page.</summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public sealed class AllowWithoutSubscriptionAttribute : Attribute
    {
    }

    /// <summary>
    /// Blocks a clinic without a running subscription, in the pages and in the API. Its records are
    /// kept. The super admin is never blocked.
    /// </summary>
    public class SubscriptionFilter : IAsyncActionFilter
    {
        private readonly ClinicScope _scope;
        private readonly SubscriptionService _subscriptions;

        public SubscriptionFilter(ClinicScope scope, SubscriptionService subscriptions)
        {
            _scope = scope;
            _subscriptions = subscriptions;
        }

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var user = context.HttpContext.User;
            if (user.Identity?.IsAuthenticated != true || _scope.ClinicId == null || user.IsInRole(AuthorizationConstants.SuperAdminRole)
                || context.ActionDescriptor.EndpointMetadata.OfType<AllowWithoutSubscriptionAttribute>().Any()
                || await _subscriptions.Current() != null)
            {
                await next();
                return;
            }
            context.Result = context.HttpContext.Request.Path.StartsWithSegments("/api")
                ? new ObjectResult(new { success = false, message = "The clinic has no active subscription" }) { StatusCode = StatusCodes.Status402PaymentRequired }
                : new RedirectToActionResult("Index", "Subscription", null);
        }
    }
}
