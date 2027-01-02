using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Helpers;
using RoyaClinic.Website.Services.Gateways;

namespace RoyaClinic.Website.Services
{
    /// <summary>What a reminder is about. The names of its templates start with this name and "Reminder".</summary>
    public enum ReminderKind { Appointment, Visit, Payment }

    /// <summary>Messages to patients, by SMS and email. Every message is recorded with what really happened to it.</summary>
    public class NotificationService
    {
        public const string Email = "Email", Sms = "SMS";
        public const string Pending = "Pending", Scheduled = "Scheduled", Sent = "Sent", Failed = "Failed";

        private readonly ClinicDataContext _context;
        private readonly ILogger<NotificationService> _logger;
        private readonly MoneyService _money;
        private readonly GatewayService _gateways;
        private readonly IEmailService _email;

        public NotificationService(ClinicDataContext context, ILogger<NotificationService> logger, MoneyService money, GatewayService gateways, IEmailService email)
        {
            _context = context;
            _logger = logger;
            _money = money;
            _gateways = gateways;
            _email = email;
        }

        /// <summary>Sends one message now, or returns why it was not sent.</summary>
        public async Task<NotificationResult> SendNotificationAsync(long patientId, string notificationType, string subject, string message,
            long? appointmentId = null, long? visitId = null, int? templateId = null)
        {
            var patient = await _context.Patients.Include(p => p.PatientNotificationPreference).FirstOrDefaultAsync(p => p.PatientId == patientId && !p.IsDeleted);
            if (patient == null)
            {
                return NotificationResult.Failure("بیمار پیدا نشد");
            }
            // Nothing is recorded for these, because nothing was tried.
            if (await WhyNot(patient, notificationType) is string reason)
            {
                return NotificationResult.Failure(reason);
            }
            var log = new NotificationLog
            {
                PatientId = patientId, AppointmentId = appointmentId, VisitId = visitId, TemplateId = templateId, NotificationType = notificationType,
                Subject = Shorten(subject, 200), Message = message, Recipient = notificationType == Email ? patient.Email : patient.Phone,
                Status = Pending, CreatedAt = DateTime.UtcNow
            };
            _context.NotificationLogs.Add(log);
            await _context.SaveChangesAsync();
            return await Deliver(log);
        }

        private async Task<string?> WhyNot(Patient patient, string type)
        {
            var wishes = patient.PatientNotificationPreference;
            return type switch
            {
                Sms when wishes?.SmsEnabled == false => "بیمار پیامک نمی‌خواهد",
                Sms when string.IsNullOrWhiteSpace(patient.Phone) => "بیمار شماره موبایل ندارد",
                Sms when await _gateways.Active(GatewayKind.Sms) == null => "ارسال پیامک خاموش است",
                Email when wishes?.EmailEnabled == false => "بیمار ایمیل نمی‌خواهد",
                Email when string.IsNullOrWhiteSpace(patient.Email) => "بیمار ایمیل ندارد",
                Email when !_email.IsConfigured => "ایمیل هنوز تنظیم نشده است",
                Sms or Email => null,
                _ => "این نوع پیام پشتیبانی نمی‌شود"
            };
        }

        private async Task<NotificationResult> Deliver(NotificationLog log)
        {
            string? error = null;
            try
            {
                if (log.NotificationType == Email)
                {
                    var clinic = await _context.Clinics.Where(c => c.ClinicId == log.ClinicId).Select(c => c.ClinicTitle).FirstOrDefaultAsync();
                    await _email.SendEmailAsync(log.Recipient, log.Subject ?? "", ToHtml(log.Message), clinic);
                }
                else if (log.NotificationType == Sms)
                {
                    await _gateways.SendSms(log.Recipient, log.Message);
                }
                else
                {
                    error = "این نوع پیام پشتیبانی نمی‌شود";
                }
            }
            catch (Exception ex) when (ex is EmailException or GatewayException)
            {
                error = ex.Message;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Message {LogId} could not be sent", log.LogId);
                error = "خطای پیش‌بینی‌نشده";
            }
            log.Status = error == null ? Sent : Failed;
            log.SentAt = error == null ? DateTime.UtcNow : null;
            log.ErrorMessage = error == null ? null : Shorten(error, 500);
            await _context.SaveChangesAsync();
            return error == null ? NotificationResult.Success("پیام ارسال شد") : NotificationResult.Failure(error);
        }

        /// <summary>
        /// Sends messages that were planned for now, or that were interrupted when the site restarted. Very old ones are
        /// closed instead, because a late reminder only confuses a patient.
        /// </summary>
        public async Task<int> ProcessPendingNotificationsAsync()
        {
            var now = DateTime.UtcNow;
            // A message of the last minutes may be on its way from another page.
            var waiting = await _context.NotificationLogs
                .Where(n => (n.Status == Pending && n.CreatedAt < now.AddMinutes(-10)) || (n.Status == Scheduled && n.ScheduledAt <= now))
                .OrderBy(n => n.CreatedAt).Take(50).ToListAsync();
            var sent = 0;
            foreach (var log in waiting)
            {
                if ((log.ScheduledAt ?? log.CreatedAt) < now.AddHours(-12))
                {
                    (log.Status, log.ErrorMessage) = (Failed, "زمان این پیام گذشته است");
                    await _context.SaveChangesAsync();
                }
                else if ((await Deliver(log)).Succeeded)
                {
                    sent++;
                }
            }
            return sent;
        }

        // ---- Reminders

        public async Task<NotificationResult> RemindOfAppointment(long id)
        {
            var a = await _context.Appointments.Include(x => x.Patient).Include(x => x.Employee).Include(x => x.Service).FirstOrDefaultAsync(x => x.AppointmentId == id);
            if (a == null)
            {
                return NotificationResult.Failure("نوبت پیدا نشد");
            }
            var values = await ClinicValues(a.ClinicId, a.ClinicBranchId);
            values["PatientName"] = $"{a.Patient.FirstName} {a.Patient.LastName}";
            values["AppointmentDate"] = PersianDateHelper.GregorianToPersian(a.StartTime);
            values["AppointmentTime"] = a.StartTime.ToString("HH:mm");
            values["DoctorName"] = $"{a.Employee.FirstName} {a.Employee.LastName}";
            values["ServiceName"] = a.Service.Name;
            var result = await Remind(ReminderKind.Appointment, a.PatientId, values, appointmentId: id);
            if (result.Succeeded)
            {
                (a.ReminderSent, a.ReminderSentAt) = (true, DateTime.UtcNow);
                await _context.SaveChangesAsync();
            }
            return result;
        }

        public async Task<NotificationResult> RemindOfVisit(long id)
        {
            var v = await _context.Visits.Include(x => x.Patient).Include(x => x.MainPractitioner).FirstOrDefaultAsync(x => x.VisitId == id);
            if (v == null)
            {
                return NotificationResult.Failure("ویزیت پیدا نشد");
            }
            var values = await ClinicValues(v.ClinicId, v.ClinicBranchId);
            values["PatientName"] = $"{v.Patient.FirstName} {v.Patient.LastName}";
            values["VisitDate"] = PersianDateHelper.GregorianToPersian(v.VisitDateTime);
            values["VisitTime"] = v.VisitDateTime.ToString("HH:mm");
            values["DoctorName"] = $"{v.MainPractitioner.FirstName} {v.MainPractitioner.LastName}";
            return await Remind(ReminderKind.Visit, v.PatientId, values, visitId: id);
        }

        public async Task<NotificationResult> RemindOfPayment(long billId)
        {
            var b = await _context.Bills.Include(x => x.Patient).Include(x => x.Service).Include(x => x.BillPayments).FirstOrDefaultAsync(x => x.Id == billId);
            if (b == null)
            {
                return NotificationResult.Failure("صورتحساب پیدا نشد");
            }
            var values = await ClinicValues(b.ClinicId, b.ClinicBranchId);
            values["PatientName"] = $"{b.Patient.FirstName} {b.Patient.LastName}";
            values["BillNumber"] = b.BillNumber ?? b.Id.ToString();
            values["Amount"] = _money.Format(b.PatientPayAmount - b.BillPayments.Sum(p => p.TotalPaid));
            values["DueDate"] = b.DueDate == null ? "" : PersianDateHelper.GregorianToPersian(b.DueDate.Value);
            values["ServiceName"] = b.Service?.Name ?? "";
            return await Remind(ReminderKind.Payment, b.PatientId, values);
        }

        /// <summary>One message for each reminder: an SMS if possible, otherwise an email.</summary>
        private async Task<NotificationResult> Remind(ReminderKind kind, long patientId, Dictionary<string, string> values, long? appointmentId = null, long? visitId = null)
        {
            var wishes = await _context.Patients.Where(p => p.PatientId == patientId).Select(p => p.PatientNotificationPreference).FirstOrDefaultAsync();
            if (wishes != null && !(kind switch { ReminderKind.Appointment => wishes.AppointmentReminders, ReminderKind.Visit => wishes.VisitReminders, _ => wishes.PaymentReminders }))
            {
                return NotificationResult.Failure("بیمار این یادآوری را نمی‌خواهد");
            }
            var prefix = $"{kind}Reminder";
            var templates = (await _context.NotificationTemplates.AsNoTracking().Where(t => t.IsActive && t.TemplateName.StartsWith(prefix)).OrderBy(t => t.TemplateName).ToListAsync())
                .GroupBy(t => t.NotificationType).Select(g => g.First()).OrderByDescending(t => t.NotificationType == Sms).ToList();
            var reasons = new List<string>();
            foreach (var template in templates)
            {
                var result = await SendNotificationAsync(patientId, template.NotificationType, Fill(template.Subject, values), Fill(template.Body, values),
                    appointmentId, visitId, template.TemplateId);
                if (result.Succeeded)
                {
                    return result;
                }
                reasons.Add(result.Message);
            }
            return NotificationResult.Failure(reasons.Count == 0 ? "متن فعالی برای این یادآوری وجود ندارد" : string.Join("؛ ", reasons));
        }

        private async Task<Dictionary<string, string>> ClinicValues(int clinicId, int branchId)
        {
            var clinic = await _context.Clinics.Where(c => c.ClinicId == clinicId).Select(c => new { c.ClinicTitle, c.Phone }).FirstAsync();
            var address = await _context.ClinicBranches.Where(b => b.ClinicBranchId == branchId).Select(b => b.Address).FirstOrDefaultAsync();
            return new() { ["ClinicName"] = clinic.ClinicTitle, ["ClinicPhone"] = clinic.Phone ?? "", ["ClinicAddress"] = address ?? "" };
        }

        /// <summary>
        /// Writes the values into a text. A line about something the clinic has not filled in, such as its phone number, is left
        /// out. Values are encoded in HTML texts, because a name must never become part of the page.
        /// </summary>
        public static string Fill(string text, IReadOnlyDictionary<string, string> values)
        {
            var html = IsHtml(text);
            var lines = text.ReplaceLineEndings("\n").Split('\n');
            return string.Join("\n", lines
                .Where(line => lines.Length == 1 || !Regex.Matches(line, @"\{\{(\w+)\}\}").Any(m => values.TryGetValue(m.Groups[1].Value, out var v) && string.IsNullOrWhiteSpace(v)))
                .Select(line => Regex.Replace(line, @"\{\{(\w+)\}\}", m => values.TryGetValue(m.Groups[1].Value, out var v) ? html ? WebUtility.HtmlEncode(v) : v : m.Value)));
        }

        private static bool IsHtml(string text) => Regex.IsMatch(text, @"<(div|p|br|table|span|h\d)\b", RegexOptions.IgnoreCase);

        private static string ToHtml(string message) => IsHtml(message) ? message
            : $"<div dir=\"rtl\" style=\"font-family: Tahoma, Arial, sans-serif; line-height: 1.8\">{WebUtility.HtmlEncode(message).Replace("\n", "<br>")}</div>";

        /// <summary>A recorded message as plain text, for the log page.</summary>
        public static string ToText(string message) => !IsHtml(message) ? message
            : string.Join("\n", WebUtility.HtmlDecode(Regex.Replace(message, "<[^>]+>", "")).Split('\n').Select(l => l.Trim()).Where(l => l != ""));

        private static string Shorten(string text, int length) => text.Length <= length ? text : text[..length];
    }

    public class NotificationResult
    {
        public bool Succeeded { get; }
        public string Message { get; }

        private NotificationResult(bool succeeded, string message) => (Succeeded, Message) = (succeeded, message);

        public static NotificationResult Success(string message) => new(true, message);

        public static NotificationResult Failure(string message) => new(false, message);
    }
}
