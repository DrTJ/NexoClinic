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

    /// <summary>For an action that is sent as a form but only reads, such as a search or an export.</summary>
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class ReadsOnlyAttribute : Attribute
    {
    }

    /// <summary>
    /// Blocks a clinic without a running subscription, in the pages and in the API. Its records are
    /// kept, and after a subscription has ended they can still be read and exported. This relies on GET
    /// actions not changing records. The super admin is never blocked.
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
            var request = context.HttpContext.Request;
            var ended = await _subscriptions.HasEnded();
            if (ended && (HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method)
                || context.ActionDescriptor.EndpointMetadata.OfType<ReadsOnlyAttribute>().Any()))
            {
                await next();
                return;
            }
            const string message = "اشتراک کلینیک تمام شده است. اطلاعات را می‌توانید ببینید و خروجی بگیرید، اما نه تغییر دهید";
            if (ended && context.Controller is Controller page)
            {
                page.TempData["ErrorMessage"] = message;
            }
            // Scripts would take the page after a redirect for a success.
            var script = request.Headers.XRequestedWith == "XMLHttpRequest" || request.HasJsonContentType();
            context.Result = script || request.Path.StartsWithSegments("/api")
                ? new ObjectResult(new { success = false, message = script ? message : "The clinic has no active subscription" }) { StatusCode = StatusCodes.Status402PaymentRequired }
                : new RedirectToActionResult("Index", "Subscription", null);
        }
    }
}
