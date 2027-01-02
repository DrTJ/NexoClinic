using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Authorization;
using RoyaClinic.Website.Models;
using RoyaClinic.Website.Services;
using System.Linq;
using System.Threading.Tasks;

namespace RoyaClinic.Website.Controllers
{
    [Authorize(Policy = AuthorizationConstants.AdminOnlyPolicy)]
    public class NotificationController : Controller
    {
        private readonly ClinicDataContext _context;
        private readonly NotificationService _notificationService;

        public NotificationController(ClinicDataContext context, NotificationService notificationService)
        {
            _context = context;
            _notificationService = notificationService;
        }

        // GET: Notification
        public IActionResult Index()
        {
            return View();
        }

        // GET: Notification/Templates
        public async Task<IActionResult> Templates()
        {
            var templates = await _context.NotificationTemplates
                .OrderBy(t => t.TemplateName)
                .ToListAsync();

            return View(templates);
        }

        // GET: Notification/TemplateDetails/5
        public async Task<IActionResult> TemplateDetails(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var template = await _context.NotificationTemplates
                .FirstOrDefaultAsync(m => m.TemplateId == id);

            if (template == null)
            {
                return NotFound();
            }

            return View(template);
        }

        // GET: Notification/CreateTemplate
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public IActionResult CreateTemplate()
        {
            return View();
        }

        // POST: Notification/CreateTemplate
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public async Task<IActionResult> CreateTemplate(NotificationTemplateViewModel model)
        {
            if (ModelState.IsValid)
            {
                var template = new NotificationTemplate
                {
                    TemplateName = model.TemplateName,
                    Subject = model.Subject,
                    Body = model.Body,
                    NotificationType = model.NotificationType,
                    Language = model.Language,
                    IsActive = model.IsActive,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Add(template);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "قالب اعلان با موفقیت ایجاد شد.";
                return RedirectToAction(nameof(Templates));
            }

            return View(model);
        }

        // GET: Notification/EditTemplate/5
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public async Task<IActionResult> EditTemplate(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var template = await _context.NotificationTemplates.FindAsync(id);
            if (template == null)
            {
                return NotFound();
            }

            var model = new NotificationTemplateViewModel
            {
                TemplateId = template.TemplateId,
                TemplateName = template.TemplateName,
                Subject = template.Subject,
                Body = template.Body,
                NotificationType = template.NotificationType,
                Language = template.Language,
                IsActive = template.IsActive
            };

            return View(model);
        }

        // POST: Notification/EditTemplate/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public async Task<IActionResult> EditTemplate(int id, NotificationTemplateViewModel model)
        {
            if (id != model.TemplateId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var template = await _context.NotificationTemplates.FindAsync(id);
                    if (template == null)
                    {
                        return NotFound();
                    }

                    template.TemplateName = model.TemplateName;
                    template.Subject = model.Subject;
                    template.Body = model.Body;
                    template.NotificationType = model.NotificationType;
                    template.Language = model.Language;
                    template.IsActive = model.IsActive;
                    template.UpdatedAt = DateTime.UtcNow;

                    _context.Update(template);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "قالب اعلان با موفقیت ویرایش شد.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!TemplateExists(model.TemplateId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Templates));
            }

            return View(model);
        }

        // GET: Notification/DeleteTemplate/5
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public async Task<IActionResult> DeleteTemplate(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var template = await _context.NotificationTemplates
                .FirstOrDefaultAsync(m => m.TemplateId == id);

            if (template == null)
            {
                return NotFound();
            }

            return View(template);
        }

        // POST: Notification/DeleteTemplate/5
        [HttpPost, ActionName("DeleteTemplate")]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public async Task<IActionResult> DeleteTemplateConfirmed(int id)
        {
            var template = await _context.NotificationTemplates.FindAsync(id);
            if (template != null)
            {
                _context.NotificationTemplates.Remove(template);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "قالب اعلان با موفقیت حذف شد.";
            }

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
            var log = await _context.NotificationLogs.FindAsync(id);
            if (log == null)
            {
                TempData["ErrorMessage"] = "لاگ اعلان یافت نشد.";
                return RedirectToAction(nameof(Logs));
            }

            try
            {
                var result = await _notificationService.SendNotificationAsync(
                    log.PatientId,
                    log.NotificationType,
                    log.Subject ?? "",
                    log.Message,
                    log.AppointmentId,
                    log.VisitId,
                    log.TemplateId);

                if (result.Succeeded)
                {
                    TempData["SuccessMessage"] = "اعلان با موفقیت دوباره ارسال شد.";
                }
                else
                {
                    TempData["ErrorMessage"] = $"خطا در ارسال اعلان: {result.Message}";
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"خطا در ارسال اعلان: {ex.Message}";
            }

            return RedirectToAction(nameof(LogDetails), new { id });
        }

        // POST: Notification/ProcessPendingNotifications
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessPendingNotifications()
        {
            try
            {
                await _notificationService.ProcessPendingNotificationsAsync();
                TempData["SuccessMessage"] = "اعلان‌های در انتظار پردازش شدند.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"خطا در پردازش اعلان‌ها: {ex.Message}";
            }

            return RedirectToAction(nameof(Index));
        }

        private bool TemplateExists(int id)
        {
            return _context.NotificationTemplates.Any(e => e.TemplateId == id);
        }
    }
}
