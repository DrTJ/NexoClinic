using RoyaClinic.Website.Services.Gateways;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RoyaClinic.DAL.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Mail;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace RoyaClinic.Website.Services
{
    public class NotificationService
    {
        private readonly ClinicDataContext _context;
        private readonly ILogger<NotificationService> _logger;

        private readonly MoneyService _money;
        private readonly GatewayService _gateways;

        public NotificationService(ClinicDataContext context, ILogger<NotificationService> logger, MoneyService money, GatewayService gateways)
        {
            _gateways = gateways;
            _money = money;
            _context = context;
            _logger = logger;
        }

        /// <summary>
        /// Sends a notification to a patient
        /// </summary>
        public async Task<NotificationResult> SendNotificationAsync(
            long patientId,
            string notificationType, // Email, SMS, Push
            string subject,
            string message,
            long? appointmentId = null,
            long? visitId = null,
            int? templateId = null,
            DateTime? scheduledAt = null)
        {
            try
            {
                var patient = await _context.Patients
                    .Include(p => p.PatientNotificationPreference)
                    .FirstOrDefaultAsync(p => p.PatientId == patientId);

                if (patient == null)
                {
                    return NotificationResult.Failure("Patient not found");
                }

                // Check patient notification preferences
                var preferences = patient.PatientNotificationPreference;
                if (!IsNotificationAllowed(notificationType, preferences))
                {
                    _logger.LogInformation($"Notification blocked by patient preferences. Patient: {patientId}, Type: {notificationType}");
                    return NotificationResult.Failure("Notification blocked by patient preferences");
                }

                // Get recipient contact info
                string recipient = GetRecipientContact(patient, notificationType);
                if (string.IsNullOrEmpty(recipient))
                {
                    return NotificationResult.Failure("No valid contact information found for patient");
                }

                // Without this, every run of the reminder job would record another failure.
                if (notificationType.Equals("sms", StringComparison.OrdinalIgnoreCase) && await _gateways.Active(GatewayKind.Sms) == null)
                {
                    return NotificationResult.Failure("SMS is switched off");
                }

                // Create notification log
                var notificationLog = new NotificationLog
                {
                    PatientId = patientId,
                    AppointmentId = appointmentId,
                    VisitId = visitId,
                    TemplateId = templateId,
                    NotificationType = notificationType,
                    Subject = subject,
                    Message = message,
                    Recipient = recipient,
                    Status = scheduledAt.HasValue ? "Scheduled" : "Pending",
                    ScheduledAt = scheduledAt,
                    CreatedAt = DateTime.UtcNow
                };

                _context.NotificationLogs.Add(notificationLog);
                await _context.SaveChangesAsync();

                // If not scheduled, send immediately
                if (!scheduledAt.HasValue)
                {
                    return await ProcessNotificationAsync(notificationLog.LogId);
                }

                return NotificationResult.Success($"Notification scheduled for {scheduledAt.Value:yyyy-MM-dd HH:mm}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending notification to patient {PatientId}", patientId);
                return NotificationResult.Failure($"Error sending notification: {ex.Message}");
            }
        }

        /// <summary>
        /// Sends appointment reminder notification
        /// </summary>
        public async Task<NotificationResult> SendAppointmentReminderAsync(long appointmentId, int hoursBefore = 24)
        {
            try
            {
                var appointment = await _context.Appointments
                    .Include(a => a.Patient)
                    .Include(a => a.Service)
                    .Include(a => a.Employee)
                    .FirstOrDefaultAsync(a => a.AppointmentId == appointmentId);

                if (appointment == null)
                {
                    return NotificationResult.Failure("Appointment not found");
                }

                // Get the appropriate template
                var template = await _context.NotificationTemplates
                    .FirstOrDefaultAsync(t => t.TemplateName == $"AppointmentReminder{hoursBefore}h" && t.IsActive);

                if (template == null)
                {
                    // Fallback to generic template
                    template = await _context.NotificationTemplates
                        .FirstOrDefaultAsync(t => t.TemplateName == "AppointmentReminder24h" && t.IsActive);
                }

                if (template == null)
                {
                    return NotificationResult.Failure("No active appointment reminder template found");
                }

                // Replace template placeholders
                string subject = ReplaceAppointmentPlaceholders(template.Subject, appointment);
                string message = ReplaceAppointmentPlaceholders(template.Body, appointment);

                // Send notification
                var result = await SendNotificationAsync(
                    appointment.PatientId,
                    template.NotificationType,
                    subject,
                    message,
                    appointmentId: appointmentId,
                    templateId: template.TemplateId);

                if (result.Succeeded)
                {
                    // Update appointment reminder status
                    appointment.ReminderSent = true;
                    appointment.ReminderSentAt = DateTime.UtcNow;
                    await _context.SaveChangesAsync();
                }

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending appointment reminder for appointment {AppointmentId}", appointmentId);
                return NotificationResult.Failure($"Error sending appointment reminder: {ex.Message}");
            }
        }

        /// <summary>
        /// Sends visit reminder notification
        /// </summary>
        public async Task<NotificationResult> SendVisitReminderAsync(long visitId, int daysBefore = 7)
        {
            try
            {
                var visit = await _context.Visits
                    .Include(v => v.Patient)
                    .Include(v => v.MainPractitioner)
                    .FirstOrDefaultAsync(v => v.VisitId == visitId);

                if (visit == null)
                {
                    return NotificationResult.Failure("Visit not found");
                }

                // Get the appropriate template
                var template = await _context.NotificationTemplates
                    .FirstOrDefaultAsync(t => t.TemplateName == "VisitReminder" && t.IsActive);

                if (template == null)
                {
                    return NotificationResult.Failure("No active visit reminder template found");
                }

                // Replace template placeholders
                string subject = ReplaceVisitPlaceholders(template.Subject, visit);
                string message = ReplaceVisitPlaceholders(template.Body, visit);

                // Send notification
                return await SendNotificationAsync(
                    visit.PatientId,
                    template.NotificationType,
                    subject,
                    message,
                    visitId: visitId,
                    templateId: template.TemplateId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending visit reminder for visit {VisitId}", visitId);
                return NotificationResult.Failure($"Error sending visit reminder: {ex.Message}");
            }
        }

        /// <summary>
        /// Sends payment reminder notification
        /// </summary>
        public async Task<NotificationResult> SendPaymentReminderAsync(long billId)
        {
            try
            {
                var bill = await _context.Bills
                    .Include(b => b.Patient)
                    .Include(b => b.BillStatus)
                    .FirstOrDefaultAsync(b => b.Id == billId);

                if (bill == null)
                {
                    return NotificationResult.Failure("Bill not found");
                }

                // Get the appropriate template
                var template = await _context.NotificationTemplates
                    .FirstOrDefaultAsync(t => t.TemplateName == "PaymentReminder" && t.IsActive);

                if (template == null)
                {
                    return NotificationResult.Failure("No active payment reminder template found");
                }

                // Replace template placeholders
                string subject = ReplaceBillPlaceholders(template.Subject, bill);
                string message = ReplaceBillPlaceholders(template.Body, bill);

                // Send notification
                return await SendNotificationAsync(
                    bill.PatientId,
                    template.NotificationType,
                    subject,
                    message,
                    templateId: template.TemplateId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending payment reminder for bill {BillId}", billId);
                return NotificationResult.Failure($"Error sending payment reminder: {ex.Message}");
            }
        }

        /// <summary>
        /// Processes pending notifications (called by background service)
        /// </summary>
        public async Task ProcessPendingNotificationsAsync()
        {
            try
            {
                var pendingNotifications = await _context.NotificationLogs
                    .Where(n => n.Status == "Pending" ||
                               (n.Status == "Scheduled" && n.ScheduledAt <= DateTime.UtcNow))
                    .OrderBy(n => n.CreatedAt)
                    .Take(50) // Process in batches
                    .ToListAsync();

                foreach (var notification in pendingNotifications)
                {
                    await ProcessNotificationAsync(notification.LogId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing pending notifications");
            }
        }

        /// <summary>
        /// Processes a single notification
        /// </summary>
        private async Task<NotificationResult> ProcessNotificationAsync(long logId)
        {
            try
            {
                var notification = await _context.NotificationLogs.FindAsync(logId);
                if (notification == null)
                {
                    return NotificationResult.Failure("Notification log not found");
                }

                if (notification.Status == "Sent")
                {
                    return NotificationResult.Success("Notification already sent");
                }

                // Send the notification based on type
                bool sendResult = false;
                string errorMessage = null;

                switch (notification.NotificationType.ToLower())
                {
                    case "email":
                        (sendResult, errorMessage) = await SendEmailAsync(notification);
                        break;
                    case "sms":
                        (sendResult, errorMessage) = await SendSMSAsync(notification);
                        break;
                    case "push":
                        (sendResult, errorMessage) = await SendPushNotificationAsync(notification);
                        break;
                    default:
                        errorMessage = $"Unsupported notification type: {notification.NotificationType}";
                        break;
                }

                // Update notification status
                notification.Status = sendResult ? "Sent" : "Failed";
                notification.ErrorMessage = errorMessage;
                notification.SentAt = sendResult ? DateTime.UtcNow : (DateTime?)null;

                await _context.SaveChangesAsync();

                return sendResult
                    ? NotificationResult.Success("Notification sent successfully")
                    : NotificationResult.Failure(errorMessage ?? "Unknown error");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing notification {LogId}", logId);
                return NotificationResult.Failure($"Error processing notification: {ex.Message}");
            }
        }

        /// <summary>
        /// Sends an email notification
        /// </summary>
        private async Task<(bool success, string errorMessage)> SendEmailAsync(NotificationLog notification)
        {
            try
            {
                // TODO: Replace with actual email service integration (SendGrid, SMTP, etc.)
                // For now, just log the email that would be sent

                _logger.LogInformation("EMAIL WOULD BE SENT - To: {Recipient}, Subject: {Subject}",
                    notification.Recipient, notification.Subject);

                // Simulate email sending delay
                await Task.Delay(100);

                // In a real implementation, you would use:
                // var emailService = new EmailService();
                // return await emailService.SendEmailAsync(notification.Recipient, notification.Subject, notification.Message);

                return (true, null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending email notification");
                return (false, ex.Message);
            }
        }

        /// <summary>
        /// Sends an SMS notification
        /// </summary>
        private async Task<(bool success, string errorMessage)> SendSMSAsync(NotificationLog notification)
        {
            try
            {
                await _gateways.SendSms(notification.Recipient, notification.Message ?? "");
                return (true, null);
            }
            catch (GatewayException ex)
            {
                return (false, ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending SMS notification");
                return (false, ex.Message);
            }
        }

        /// <summary>
        /// Sends a push notification
        /// </summary>
        private async Task<(bool success, string errorMessage)> SendPushNotificationAsync(NotificationLog notification)
        {
            try
            {
                // TODO: Replace with actual push notification service (Firebase, OneSignal, etc.)
                // For now, just log the push notification that would be sent

                _logger.LogInformation("PUSH NOTIFICATION WOULD BE SENT - To: {Recipient}, Message: {Message}",
                    notification.Recipient, notification.Message?.Substring(0, Math.Min(50, notification.Message.Length)));

                // Simulate push notification sending delay
                await Task.Delay(100);

                return (true, null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending push notification");
                return (false, ex.Message);
            }
        }

        /// <summary>
        /// Checks if notification is allowed based on patient preferences
        /// </summary>
        private bool IsNotificationAllowed(string notificationType, PatientNotificationPreference? preferences)
        {
            if (preferences == null) return true; // Default to allowed if no preferences set

            switch (notificationType.ToLower())
            {
                case "email":
                    return preferences.EmailEnabled;
                case "sms":
                    return preferences.SmsEnabled;
                case "push":
                    return preferences.PushEnabled;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Gets the appropriate contact information for the notification type
        /// </summary>
        private string GetRecipientContact(Patient patient, string notificationType)
        {
            switch (notificationType.ToLower())
            {
                case "email":
                    return patient.Email ?? "";
                case "sms":
                    return patient.Phone ?? "";
                case "push":
                    // For push notifications, you might use device tokens or user IDs
                    return patient.PatientId.ToString();
                default:
                    return "";
            }
        }

        /// <summary>
        /// Replaces appointment-related placeholders in templates
        /// </summary>
        private string ReplaceAppointmentPlaceholders(string template, Appointment appointment)
        {
            return template
                .Replace("{{PatientName}}", $"{appointment.Patient.FirstName} {appointment.Patient.LastName}")
                .Replace("{{AppointmentDate}}", appointment.StartTime.ToString("yyyy/MM/dd"))
                .Replace("{{AppointmentTime}}", appointment.StartTime.ToString("HH:mm"))
                .Replace("{{DoctorName}}", $"{appointment.Employee.FirstName} {appointment.Employee.LastName}")
                .Replace("{{ServiceName}}", appointment.Service.Name)
                .Replace("{{ClinicAddress}}", "آدرس کلینیک رویا") // TODO: Get from clinic settings
                .Replace("{{ClinicPhone}}", "021-12345678"); // TODO: Get from clinic settings
        }

        /// <summary>
        /// Replaces visit-related placeholders in templates
        /// </summary>
        private string ReplaceVisitPlaceholders(string template, Visit visit)
        {
            return template
                .Replace("{{PatientName}}", $"{visit.Patient.FirstName} {visit.Patient.LastName}")
                .Replace("{{VisitDate}}", visit.VisitDateTime.ToString("yyyy/MM/dd"))
                .Replace("{{DoctorName}}", $"{visit.MainPractitioner.FirstName} {visit.MainPractitioner.LastName}")
                .Replace("{{ClinicAddress}}", "آدرس کلینیک رویا") // TODO: Get from clinic settings
                .Replace("{{ClinicPhone}}", "021-12345678"); // TODO: Get from clinic settings
        }

        /// <summary>
        /// Replaces bill-related placeholders in templates
        /// </summary>
        private string ReplaceBillPlaceholders(string template, Bill bill)
        {
            return template
                .Replace("{{PatientName}}", $"{bill.Patient.FirstName} {bill.Patient.LastName}")
                .Replace("{{BillNumber}}", bill.BillNumber ?? bill.Id.ToString())
                .Replace("{{Amount}}", _money.Format(bill.TotalCost))
                .Replace("{{DueDate}}", bill.DueDate?.ToString("yyyy/MM/dd") ?? "نامشخص")
                .Replace("{{ServiceName}}", bill.Service?.Name ?? "خدمات درمانی")
                .Replace("{{ClinicPhone}}", "021-12345678"); // TODO: Get from clinic settings
        }
    }

    /// <summary>
    /// Result class for notification operations
    /// </summary>
    public class NotificationResult
    {
        public bool Succeeded { get; private set; }
        public string Message { get; private set; }

        private NotificationResult(bool succeeded, string message)
        {
            Succeeded = succeeded;
            Message = message;
        }

        public static NotificationResult Success(string message = "Operation completed successfully")
        {
            return new NotificationResult(true, message);
        }

        public static NotificationResult Failure(string message)
        {
            return new NotificationResult(false, message);
        }
    }
}
