using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Services.Gateways;

namespace RoyaClinic.Website.Services
{
    public sealed record SubscriptionUsage(int Services, long StorageBytes);

    /// <summary>What a clinic bought, whether it may work now, and what its plan allows.</summary>
    public class SubscriptionService
    {
        private readonly ClinicDataContext _context;
        private readonly ClinicScope _scope;
        private readonly GatewayService _gateways;
        private (int? ClinicId, ClinicSubscription? Subscription)? _current;

        public SubscriptionService(ClinicDataContext context, ClinicScope scope, GatewayService gateways)
        {
            _context = context;
            _scope = scope;
            _gateways = gateways;
        }

        /// <summary>The running subscription of the signed-in person's clinic, or null if it is blocked.</summary>
        public async Task<ClinicSubscription?> Current()
        {
            if (_current == null || _current.Value.ClinicId != _scope.ClinicId)
            {
                _current = (_scope.ClinicId, _scope.ClinicId is int id ? await Running(_context, id, DateTime.UtcNow).FirstOrDefaultAsync() : null);
            }
            return _current.Value.Subscription;
        }

        /// <summary>
        /// True if the clinic once had a subscription and now has none. It may still read and export its
        /// records, but not change them. A clinic that never had one has nothing to read.
        /// </summary>
        public async Task<bool> HasEnded() => _scope.ClinicId is int id && await Current() == null
            && await _context.ClinicSubscriptions.IgnoreQueryFilters()
                .AnyAsync(s => s.ClinicId == id && s.Status == SubscriptionStatus.Active && s.StartsAt <= DateTime.UtcNow);

        /// <summary>When the clinic will be blocked, counting periods that are already paid for.</summary>
        public async Task<DateTime?> PaidUntil(int clinicId) => await _context.ClinicSubscriptions.IgnoreQueryFilters()
            .Where(s => s.ClinicId == clinicId && s.Status == SubscriptionStatus.Active && s.EndsAt > DateTime.UtcNow)
            .MaxAsync(s => s.EndsAt);

        // The clinic is always named here, because the super admin and a returning payer have none.
        public static IQueryable<ClinicSubscription> Running(ClinicDataContext db, int clinicId, DateTime now) =>
            db.ClinicSubscriptions.IgnoreQueryFilters()
                .Where(s => s.ClinicId == clinicId && s.Status == SubscriptionStatus.Active && s.StartsAt <= now && s.EndsAt > now)
                .OrderByDescending(s => s.StartsAt);

        public Task<List<Plan>> PlansForSale() =>
            _context.Plans.AsNoTracking().Where(p => p.IsActive).OrderBy(p => p.SortOrder).ThenBy(p => p.Price).ToListAsync();

        public async Task<SubscriptionUsage> Usage() => new(
            await _context.Services.CountAsync(s => s.IsActive),
            await _context.PatientDocuments.Where(d => !d.IsDeleted).SumAsync(d => (long?)d.FileSize) ?? 0);

        /// <summary>Why one more active service is not possible, or null if it is.</summary>
        public async Task<string?> RefuseService()
        {
            var limit = (await Current())?.MaxServices;
            return limit != null && await _context.Services.CountAsync(s => s.IsActive) >= limit
                ? $"اشتراک شما {limit} خدمت فعال دارد. یک خدمت را غیرفعال کنید یا اشتراک بزرگ‌تری بگیرید"
                : null;
        }

        /// <summary>Why a file of this size does not fit, or null if it does.</summary>
        public async Task<string?> RefuseFile(long bytes)
        {
            var limit = (await Current())?.StorageMb;
            return limit != null && (await Usage()).StorageBytes + bytes > limit.Value * 1024L * 1024L
                ? $"فضای فایل اشتراک شما ({limit} مگابایت) پر است. فایلی را حذف کنید یا اشتراک بزرگ‌تری بگیرید"
                : null;
        }

        /// <summary>Starts an online payment and returns the address where the clinic pays.</summary>
        public async Task<string> BuyOnline(Plan plan, int clinicId, int userId, Func<long, string> returnUrl)
        {
            var gateway = await _gateways.Active(GatewayKind.Payment) ?? throw new GatewayException("پرداخت آنلاین خاموش است");
            return await _gateways.StartPayment(gateway, decimal.Ceiling(plan.Price), $"اشتراک {plan.Name}", userId, returnUrl, payment =>
            {
                var subscription = NewPaid(plan, clinicId, userId);
                subscription.OnlinePayment = payment;
                _context.ClinicSubscriptions.Add(subscription);
            });
        }

        /// <summary>The clinic says that it has transferred the money. The super admin decides.</summary>
        public async Task BuyByTransfer(Plan plan, int clinicId, int userId, string note)
        {
            // A new message replaces the one that is still waiting.
            foreach (var waiting in await _context.ClinicSubscriptions.Where(s => s.ClinicId == clinicId
                && s.Status == SubscriptionStatus.Pending && s.OnlinePaymentId == null).ToListAsync())
            {
                waiting.Status = SubscriptionStatus.Cancelled;
            }
            var subscription = NewPaid(plan, clinicId, userId);
            subscription.Note = note;
            _context.ClinicSubscriptions.Add(subscription);
            await _context.SaveChangesAsync();
        }

        private static ClinicSubscription NewPaid(Plan plan, int clinicId, int userId)
        {
            var subscription = new ClinicSubscription
            {
                ClinicId = clinicId, Kind = SubscriptionKind.Paid, Status = SubscriptionStatus.Pending, CreatedAt = DateTime.UtcNow, CreatedBy = userId
            };
            subscription.CopyTerms(plan);
            return subscription;
        }

        // ---- The super admin, who works on every clinic

        /// <summary>A payment that reached the platform outside the website.</summary>
        public async Task RecordPayment(Plan plan, int clinicId, int userId, string? note)
        {
            var subscription = NewPaid(plan, clinicId, userId);
            subscription.Note = note;
            _context.ClinicSubscriptions.Add(subscription);
            await Confirm(subscription, userId);
        }

        public async Task Confirm(ClinicSubscription subscription, int userId)
        {
            subscription.DecidedBy = userId;
            await Activate(_context, subscription, DateTime.UtcNow);
            await _context.SaveChangesAsync();
        }

        /// <summary>Opens a clinic without payment, from now and for this many days.</summary>
        public async Task GiveTrial(Plan plan, int clinicId, int days, int userId)
        {
            var now = DateTime.UtcNow;
            foreach (var running in await Running(_context, clinicId, now).ToListAsync())
            {
                if (running.Kind == SubscriptionKind.Paid)
                {
                    throw new InvalidOperationException("The clinic has a paid subscription");
                }
                running.EndsAt = now;
            }
            var trial = new ClinicSubscription
            {
                ClinicId = clinicId, Kind = SubscriptionKind.Trial, Status = SubscriptionStatus.Active,
                StartsAt = now, EndsAt = now.AddDays(days), CreatedAt = now, CreatedBy = userId, DecidedBy = userId
            };
            trial.CopyTerms(plan);
            (trial.Price, trial.Days) = (0, days);
            _context.ClinicSubscriptions.Add(trial);
            await _context.SaveChangesAsync();
        }

        /// <summary>Blocks a clinic now. Later periods that were already paid for are cancelled too.</summary>
        public async Task Block(int clinicId, int userId)
        {
            var now = DateTime.UtcNow;
            foreach (var subscription in await _context.ClinicSubscriptions.IgnoreQueryFilters()
                .Where(s => s.ClinicId == clinicId && s.Status == SubscriptionStatus.Active && s.EndsAt > now).ToListAsync())
            {
                if (subscription.StartsAt > now)
                {
                    subscription.Status = SubscriptionStatus.Cancelled;
                }
                else
                {
                    subscription.EndsAt = now;
                }
                subscription.DecidedBy = userId;
            }
            await _context.SaveChangesAsync();
        }

        /// <summary>
        /// Starts a paid period, without saving. It follows a period that is already paid for. A trial
        /// ends at that moment, because the clinic should get what it paid for.
        /// </summary>
        public static async Task Activate(ClinicDataContext db, ClinicSubscription subscription, DateTime now)
        {
            var others = await db.ClinicSubscriptions.IgnoreQueryFilters()
                .Where(s => s.ClinicId == subscription.ClinicId && s.Status == SubscriptionStatus.Active && s.EndsAt > now).ToListAsync();
            foreach (var trial in others.Where(s => s.Kind == SubscriptionKind.Trial))
            {
                trial.EndsAt = now;
            }
            var start = others.Where(s => s.Kind == SubscriptionKind.Paid).Max(s => s.EndsAt) ?? now;
            subscription.Status = SubscriptionStatus.Active;
            subscription.StartsAt = start;
            subscription.EndsAt = start.AddDays(subscription.Days);
        }
    }
}
