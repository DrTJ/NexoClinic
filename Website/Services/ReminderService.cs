using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using AppointmentStatus = RoyaClinic.Website.Controllers.AppointmentStatus;
using RoyaClinic.Website.Helpers;

namespace RoyaClinic.Website.Services
{
    /// <summary>Finds which patients of one clinic need a reminder now.</summary>
    public class ReminderService
    {
        // Any other status means that the patient is still expected.
        private static readonly int[] Closed = { AppointmentStatus.Completed_2, AppointmentStatus.Cancelled_4, AppointmentStatus.NoShow_5 };

        private readonly ClinicDataContext _context;
        private readonly ClinicScope _scope;
        private readonly NotificationService _notifications;
        private readonly ILogger<ReminderService> _logger;

        public ReminderService(ClinicDataContext context, ClinicScope scope, NotificationService notifications, ILogger<ReminderService> logger)
        {
            _context = context;
            _scope = scope;
            _notifications = notifications;
            _logger = logger;
        }

        /// <param name="now">The clinic's own time, like the appointments.</param>
        public async Task Run(DateTime now)
        {
            var clinicId = _scope.ClinicId ?? throw new InvalidOperationException("Reminders need a clinic");
            var clinic = await _context.Clinics.AsNoTracking().FirstOrDefaultAsync(c => c.ClinicId == clinicId && !c.IsDeleted);
            // Nobody gets a message at night, or from a clinic that is blocked.
            if (clinic == null || now.Hour is < 8 or >= 21 || !await SubscriptionService.Running(_context, clinicId, DateTime.UtcNow).AnyAsync())
            {
                return;
            }
            await _notifications.ProcessPendingNotificationsAsync();
            if (clinic.ReminderHours is int hours)
            {
                await Appointments(now, hours);
                await Visits(now, hours);
            }
            if (clinic.RemindPayments)
            {
                await Payments();
            }
        }

        private async Task Appointments(DateTime now, int hours)
        {
            var (until, justBooked, yesterday) = (now.AddHours(hours), DateTime.UtcNow.AddHours(-3), DateTime.UtcNow.AddDays(-1));
            var ids = await _context.Appointments
                .Where(a => !a.ReminderSent && a.StartTime > now && a.StartTime <= until && !Closed.Contains(a.AppointmentStatusId) && !a.Patient.IsDeleted
                    // Somebody who booked just now does not need a reminder yet.
                    && a.CreatedAt < justBooked
                    // After three failures in a day, trying again does not help.
                    && _context.NotificationLogs.Count(n => n.AppointmentId == a.AppointmentId && n.Status == NotificationService.Failed && n.CreatedAt > yesterday) < 3)
                .OrderBy(a => a.StartTime).Select(a => a.AppointmentId).Take(200).ToListAsync();
            await Send(ids, _notifications.RemindOfAppointment, "appointment");
        }

        /// <summary>Planned visits without an appointment of their own.</summary>
        private async Task Visits(DateTime now, int hours)
        {
            var (until, justBooked) = (now.AddHours(hours), DateTime.UtcNow.AddHours(-3));
            var ids = await _context.Visits
                .Where(v => v.VisitStatus == VisitService.Planned && v.AppointmentId == null && v.VisitDateTime > now && v.VisitDateTime <= until && v.CreatedAt < justBooked
                    && !v.Patient.IsDeleted && !_context.NotificationLogs.Any(n => n.VisitId == v.VisitId && n.Status == NotificationService.Sent)
                    && _context.NotificationLogs.Count(n => n.VisitId == v.VisitId && n.Status == NotificationService.Failed) < 3)
                .OrderBy(v => v.VisitDateTime).Select(v => v.VisitId).Take(200).ToListAsync();
            await Send(ids, _notifications.RemindOfVisit, "visit");
        }

        /// <summary>At most one message a week for each patient, and three in three months.</summary>
        private async Task Payments()
        {
            var now = DateTime.UtcNow;
            var (oldest, day, week, season) = (now.AddDays(-180), now.AddDays(-1), now.AddDays(-7), now.AddDays(-90));
            var payment = $"{ReminderKind.Payment}Reminder";
            var logs = _context.NotificationLogs.Where(n => n.Template!.TemplateName.StartsWith(payment));
            var bills = await _context.Bills
                .Where(b => b.DueDate < now && b.DueDate > oldest && !b.Patient.IsDeleted
                    && b.BillStatusId != BillingStatus.Paid && b.BillStatusId != BillingStatus.Cancelled && b.BillStatusId != BillingStatus.Refunded
                    && b.PatientPayAmount > (b.BillPayments.Sum(p => (decimal?)p.TotalPaid) ?? 0)
                    && !logs.Any(n => n.PatientId == b.PatientId && (n.CreatedAt > day || (n.Status == NotificationService.Sent && n.CreatedAt > week)))
                    && logs.Count(n => n.PatientId == b.PatientId && n.Status == NotificationService.Sent && n.CreatedAt > season) < 3)
                .OrderBy(b => b.DueDate).Select(b => new { b.Id, b.PatientId }).Take(500).ToListAsync();
            await Send(bills.DistinctBy(b => b.PatientId).Take(50).Select(b => b.Id), _notifications.RemindOfPayment, "payment");
        }

        private async Task Send(IEnumerable<long> ids, Func<long, Task<NotificationResult>> send, string what)
        {
            foreach (var id in ids)
            {
                try
                {
                    await send(id);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "The {What} reminder for {Id} failed", what, id);
                    _context.ChangeTracker.Clear();
                }
            }
        }
    }
}
