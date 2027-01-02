using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Authorization;
using RoyaClinic.Website.Models;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Services.Gateways;
using System.Security.Claims;

namespace RoyaClinic.Website.Controllers
{
    [Authorize(Policy = AuthorizationConstants.AdminOnlyPolicy)]
    public class NotificationController : Controller
    {
        private readonly ClinicDataContext _context;
        private readonly NotificationService _notificationService;
        private readonly ClinicScope _scope;
        private readonly IEmailService _email;
        private readonly GatewayService _gateways;

        public NotificationController(ClinicDataContext context, NotificationService notificationService, ClinicScope scope, IEmailService email, GatewayService gateways)
        {
            _scope = scope;
            _email = email;
            _gateways = gateways;
            _context = context;
            _notificationService = notificationService;
        }

        // GET: Notification
        public async Task<IActionResult> Index()
        {
            var month = DateTime.UtcNow.AddDays(-30);
            var counts = await _context.NotificationLogs.Where(n => n.CreatedAt > month).GroupBy(n => n.Status).Select(g => new { g.Key, Count = g.Count() }).ToListAsync();
            return View(new MessagesViewModel
            {
                Clinic = await _context.Clinics.AsNoTracking().FirstOrDefaultAsync(c => c.ClinicId == _scope.ClinicId),
                EmailReady = _email.IsConfigured,
                SmsReady = await _gateways.Active(GatewayKind.Sms) != null,
                Sent = counts.FirstOrDefault(x => x.Key == NotificationService.Sent)?.Count ?? 0,
                Failed = counts.FirstOrDefault(x => x.Key == NotificationService.Failed)?.Count ?? 0
            });
        }

        // POST: Notification/SaveSettings
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveSettings(int? reminderHours, bool remindPayments, string? phone)
        {
            var clinic = await _context.Clinics.FirstOrDefaultAsync(c => c.ClinicId == _scope.ClinicId);
            if (clinic == null)
            {
                return NotFound();
            }
            if (reminderHours is < 1 or > 168 || phone?.Length > 20 || !ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "زمان یادآوری باید بین ۱ و ۱۶۸ ساعت و تلفن حداکثر ۲۰ نویسه باشد";
                return RedirectToAction(nameof(Index));
            }
            (clinic.ReminderHours, clinic.RemindPayments, clinic.Phone) = (reminderHours, remindPayments, phone?.Trim());
            (clinic.UpdatedAt, clinic.UpdatedBy) = (DateTime.UtcNow, long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!));
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "تنظیم یادآوری ذخیره شد";
            return RedirectToAction(nameof(Index));
        }

        // POST: Notification/TestEmail
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public async Task<IActionResult> TestEmail()
        {
            // Only to the person's own address, so this cannot be used to write to others.
            var to = await _context.Users.Where(u => u.Id == int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!)).Select(u => u.Email).FirstAsync();
            try
            {
                await _email.SendEmailAsync(to!, "ایمیل آزمایشی", "<div dir=\"rtl\">ارسال ایمیل درست کار می‌کند.</div>");
                TempData["SuccessMessage"] = $"ایمیل آزمایشی به {to} فرستاده شد";
            }
            catch (EmailException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction(nameof(Index));
        }

        // GET: Notification/Templates
        public async Task<IActionResult> Templates() => View(await _context.NotificationTemplates.AsNoTracking().OrderBy(t => t.TemplateName).ToListAsync());

        // GET: Notification/EditTemplate/5
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public async Task<IActionResult> EditTemplate(int id) => await _context.NotificationTemplates.FindAsync(id) is { } template ? View(template) : NotFound();

        // POST: Notification/EditTemplate/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        [ActionName(nameof(EditTemplate))]
        public async Task<IActionResult> SaveTemplate(int id)
        {
            if (await _context.NotificationTemplates.FindAsync(id) is not { } template)
            {
                return NotFound();
            }
            // The name and the type say when the text is used, so they stay.
            if (!await TryUpdateModelAsync(template, "", t => t.Subject, t => t.Body, t => t.IsActive))
            {
                return View(template);
            }
            (template.UpdatedAt, template.UpdatedBy) = (DateTime.UtcNow, int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!));
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "متن پیام ذخیره شد";
            return RedirectToAction(nameof(Templates));
        }

        // GET: Notification/Logs
        public async Task<IActionResult> Logs(
            string? patientName,
            string? notificationType,
            string? status,
            DateTime? startDate,
            DateTime? endDate,
            int page = 1,
            int pageSize = 50)
        {
            var query = _context.NotificationLogs
                .Include(n => n.Patient)
                .Include(n => n.Template)
                .Include(n => n.Appointment)
                .Include(n => n.Visit)
                .AsQueryable();

            // Apply filters
            if (!string.IsNullOrEmpty(patientName))
            {
                query = query.Where(n =>
                    (n.Patient.FirstName + " " + n.Patient.LastName).Contains(patientName));
            }

            if (!string.IsNullOrEmpty(notificationType))
            {
                query = query.Where(n => n.NotificationType == notificationType);
            }

            if (!string.IsNullOrEmpty(status))
            {
                query = query.Where(n => n.Status == status);
            }

            if (startDate.HasValue)
            {
                query = query.Where(n => n.CreatedAt >= startDate.Value);
            }

            if (endDate.HasValue)
            {
                query = query.Where(n => n.CreatedAt <= endDate.Value);
            }

            // Get total count for pagination
            var totalCount = await query.CountAsync();

            // Apply pagination
            var logs = await query
                .OrderByDescending(n => n.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var model = new NotificationLogsViewModel
            {
                Logs = logs,
                CurrentPage = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                PatientNameFilter = patientName,
                NotificationTypeFilter = notificationType,
                StatusFilter = status,
                StartDateFilter = startDate,
                EndDateFilter = endDate
            };

            return View(model);
        }

        // GET: Notification/LogDetails/5
        public async Task<IActionResult> LogDetails(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var log = await _context.NotificationLogs
                .Include(n => n.Patient)
                .Include(n => n.Template)
                .Include(n => n.Appointment)
                .Include(n => n.Visit)
                .FirstOrDefaultAsync(m => m.LogId == id);

            if (log == null)
            {
                return NotFound();
            }

            return View(log);
        }

        // POST: Notification/ResendNotification/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResendNotification(long id)
        {
            var log = await _context.NotificationLogs.AsNoTracking().FirstOrDefaultAsync(n => n.LogId == id);
            if (log == null)
            {
                return NotFound();
            }
            var result = await _notificationService.SendNotificationAsync(log.PatientId, log.NotificationType, log.Subject ?? "", log.Message,
                log.AppointmentId, log.VisitId, log.TemplateId);
            TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
            return RedirectToAction(nameof(Logs));
        }
    }
}
