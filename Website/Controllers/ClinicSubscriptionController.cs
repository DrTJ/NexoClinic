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
    /// <summary>Where the super admin sees which clinics paid, and opens or blocks them.</summary>
    [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
    public class ClinicSubscriptionController : Controller
    {
        private readonly ClinicDataContext _context;
        private readonly SubscriptionService _subscriptions;

        public ClinicSubscriptionController(ClinicDataContext context, ClinicScope scope, SubscriptionService subscriptions)
        {
            scope.UseAllClinics();
            _context = context;
            _subscriptions = subscriptions;
        }

        // GET: ClinicSubscription
        public async Task<IActionResult> Index()
        {
            var now = DateTime.UtcNow;
            var clinics = await _context.Clinics.AsNoTracking().Where(c => !c.IsDeleted).OrderBy(c => c.ClinicTitle).ToListAsync();
            var open = (await _context.ClinicSubscriptions.AsNoTracking()
                .Where(s => (s.Status == SubscriptionStatus.Active && s.EndsAt > now) || (s.Status == SubscriptionStatus.Pending && s.OnlinePaymentId == null))
                .ToListAsync()).ToLookup(s => s.ClinicId);
            ViewBag.Plans = await _context.Plans.AsNoTracking().OrderByDescending(p => p.IsActive).ThenBy(p => p.SortOrder).ThenBy(p => p.Price).ToListAsync();
            return View(clinics.Select(c =>
            {
                var active = open[c.ClinicId].Where(s => s.Status == SubscriptionStatus.Active).ToList();
                return new ClinicSubscriptionRow(c, active.Where(s => s.StartsAt <= now).MaxBy(s => s.StartsAt), active.Max(s => s.EndsAt),
                    open[c.ClinicId].FirstOrDefault(s => s.Status == SubscriptionStatus.Pending));
            }).OrderByDescending(r => r.Waiting != null).ToList());
        }

        // POST: ClinicSubscription/Trial
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Trial(int clinicId, int planId, int days)
        {
            if (await Find(clinicId, planId) is not { } plan)
            {
                return NotFound();
            }
            if (days is < 1 or > 366)
            {
                return Done("مدت باید بین ۱ و ۳۶۶ روز باشد", false);
            }
            if (await SubscriptionService.Running(_context, clinicId, DateTime.UtcNow).AnyAsync(s => s.Kind == SubscriptionKind.Paid))
            {
                return Done("این کلینیک اشتراک پرداخت‌شده دارد", false);
            }
            await _subscriptions.GiveTrial(plan, clinicId, days, UserId);
            return Done($"دوره آزمایشی {days} روزه شروع شد");
        }

        // POST: ClinicSubscription/Record
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Record(int clinicId, int planId, string? note)
        {
            if (await Find(clinicId, planId) is not { } plan || note?.Length > 500)
            {
                return NotFound();
            }
            await _subscriptions.RecordPayment(plan, clinicId, UserId, note?.Trim());
            return Done("پرداخت ثبت و اشتراک فعال شد");
        }

        // POST: ClinicSubscription/Decide/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Decide(int id, bool accept)
        {
            var waiting = await _context.ClinicSubscriptions
                .FirstOrDefaultAsync(s => s.ClinicSubscriptionId == id && s.Status == SubscriptionStatus.Pending && s.OnlinePaymentId == null);
            if (waiting == null)
            {
                return Done("این درخواست دیگر در انتظار نیست", false);
            }
            if (accept)
            {
                await _subscriptions.Confirm(waiting, UserId);
                return Done("واریز تأیید و اشتراک فعال شد");
            }
            waiting.Status = SubscriptionStatus.Cancelled;
            waiting.DecidedBy = UserId;
            await _context.SaveChangesAsync();
            return Done("واریز رد شد");
        }

        // POST: ClinicSubscription/Block/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Block(int id)
        {
            await _subscriptions.Block(id, UserId);
            return Done("کلینیک قفل شد. فقط می‌تواند اطلاعات خود را ببیند و خروجی بگیرد");
        }

        private async Task<Plan?> Find(int clinicId, int planId) =>
            await _context.Clinics.AnyAsync(c => c.ClinicId == clinicId && !c.IsDeleted) ? await _context.Plans.FindAsync(planId) : null;

        private IActionResult Done(string message, bool success = true)
        {
            TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;
            return RedirectToAction(nameof(Index));
        }

        private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }
}
