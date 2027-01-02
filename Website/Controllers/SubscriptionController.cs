using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Authorization;
using RoyaClinic.Website.Filters;
using RoyaClinic.Website.Models;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Services.Gateways;

namespace RoyaClinic.Website.Controllers
{
    /// <summary>What a clinic has, and where its administrator buys more. Open to a blocked clinic.</summary>
    [Authorize(Policy = AuthorizationConstants.ClinicStaffPolicy)]
    [AllowWithoutSubscription]
    public class SubscriptionController : Controller
    {
        private readonly ClinicDataContext _context;
        private readonly ClinicScope _scope;
        private readonly SubscriptionService _subscriptions;
        private readonly GatewayService _gateways;

        public SubscriptionController(ClinicDataContext context, ClinicScope scope, SubscriptionService subscriptions, GatewayService gateways)
        {
            _context = context;
            _scope = scope;
            _subscriptions = subscriptions;
            _gateways = gateways;
        }

        // GET: Subscription
        public async Task<IActionResult> Index()
        {
            if (_scope.ClinicId is not int clinicId)
            {
                return User.IsInRole(AuthorizationConstants.SuperAdminRole) ? RedirectToAction("Index", "ClinicSubscription") : NotFound();
            }
            var page = new SubscriptionPageViewModel
            {
                ClinicTitle = await _context.Clinics.Where(c => c.ClinicId == clinicId).Select(c => c.ClinicTitle).SingleAsync(),
                Current = await _subscriptions.Current(),
                HasEnded = await _subscriptions.HasEnded(),
                PaidUntil = await _subscriptions.PaidUntil(clinicId),
                WaitingTransfer = await _context.ClinicSubscriptions.AsNoTracking()
                    .FirstOrDefaultAsync(s => s.Status == SubscriptionStatus.Pending && s.OnlinePaymentId == null),
                Usage = await _subscriptions.Usage(),
                Plans = await _context.Plans.AsNoTracking().Where(p => p.IsActive).OrderBy(p => p.SortOrder).ThenBy(p => p.Price).ToListAsync(),
                History = await _context.ClinicSubscriptions.AsNoTracking().Where(s => s.Status == SubscriptionStatus.Active)
                    .OrderByDescending(s => s.StartsAt).Take(20).ToListAsync(),
                OnlinePayment = await _gateways.Active(GatewayKind.Payment) != null,
                TransferInstructions = await _gateways.BankTransferInstructions(),
                MayBuy = User.IsInRole(AuthorizationConstants.AdminRole) || User.IsInRole(AuthorizationConstants.SuperAdminRole)
            };
            // A clinic that never had a subscription cannot use the menus, so it does not see them.
            return View(page.Current == null && !page.HasEnded ? "Blocked" : "Index", page);
        }

        // POST: Subscription/Buy
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = AuthorizationConstants.AdminOnlyPolicy)]
        public async Task<IActionResult> Buy(int planId, string? note)
        {
            if (_scope.ClinicId is not int clinicId
                || await _context.Plans.AsNoTracking().FirstOrDefaultAsync(p => p.PlanId == planId && p.IsActive) is not { } plan)
            {
                return NotFound();
            }
            if (await _gateways.Active(GatewayKind.Payment) != null)
            {
                try
                {
                    return Redirect(await _subscriptions.BuyOnline(plan, clinicId, UserId,
                        id => Url.Action("Return", "OnlinePayment", new { id }, Request.Scheme)!));
                }
                catch (GatewayException ex)
                {
                    TempData["ErrorMessage"] = ex.Message;
                    return RedirectToAction(nameof(Index));
                }
            }
            if (string.IsNullOrWhiteSpace(note) || note.Length > 500)
            {
                TempData["ErrorMessage"] = "شماره پیگیری و تاریخ واریز را بنویسید (حداکثر ۵۰۰ نویسه)";
                return RedirectToAction(nameof(Index));
            }
            await _subscriptions.BuyByTransfer(plan, clinicId, UserId, note.Trim());
            TempData["SuccessMessage"] = "واریز شما ثبت شد. بعد از تأیید، اشتراک فعال می‌شود";
            return RedirectToAction(nameof(Index));
        }

        private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }
}
