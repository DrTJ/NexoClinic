using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RoyaClinic.DAL.Models;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace RoyaClinic.Website.Services
{
    public class ReminderBackgroundService : IHostedService, IDisposable
    {
        private readonly ILogger<ReminderBackgroundService> _logger;
        private readonly IServiceProvider _serviceProvider;
        private Timer? _timer;
        private bool _isRunning = false;

        // Run every 15 minutes
        private readonly TimeSpan _checkInterval = TimeSpan.FromMinutes(15);

        public ReminderBackgroundService(
            ILogger<ReminderBackgroundService> logger,
            IServiceProvider serviceProvider)
        {
            _logger = logger;
            _serviceProvider = serviceProvider;
        }

        public Task StartAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Reminder Background Service is starting.");

            _timer = new Timer(DoWork, null, TimeSpan.Zero, _checkInterval);

            return Task.CompletedTask;
        }

        private async void DoWork(object? state)
        {
            if (_isRunning)
            {
                _logger.LogWarning("Reminder background service is already running, skipping this execution.");
                return;
            }

            _isRunning = true;

            try
            {
                _logger.LogInformation("Reminder background service is checking for reminders to send.");

                List<int> clinics;
                using (var scope = _serviceProvider.CreateScope())
                {
                    scope.ServiceProvider.GetRequiredService<ClinicScope>().UseAllClinics();
                    clinics = await scope.ServiceProvider.GetRequiredService<ClinicDataContext>().Clinics
                        .Where(c => !c.IsDeleted).Select(c => c.ClinicId).ToListAsync();
                }

                foreach (var clinicId in clinics)
                {
                    using var scope = _serviceProvider.CreateScope();
                    scope.ServiceProvider.GetRequiredService<ClinicScope>().UseClinic(clinicId);
                    var context = scope.ServiceProvider.GetRequiredService<ClinicDataContext>();
                    var notificationService = scope.ServiceProvider.GetRequiredService<NotificationService>();

                    await ProcessAppointmentRemindersAsync(context, notificationService);
                    await ProcessVisitRemindersAsync(context, notificationService);
                    await ProcessPaymentRemindersAsync(context, notificationService);
                    await notificationService.ProcessPendingNotificationsAsync();
                }

                _logger.LogInformation("Reminder background service completed successfully.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while processing reminders in background service.");
            }
            finally
            {
                _isRunning = false;
            }
        }

        /// <summary>
        /// Processes appointment reminders that need to be sent
        /// </summary>
        private async Task ProcessAppointmentRemindersAsync(ClinicDataContext context, NotificationService notificationService)
        {
            try
            {
                // Get appointments that need reminders (24 hours before, not already sent)
                var appointmentsNeedingReminders = await context.Appointments
                    .Where(a => !a.ReminderSent &&
                               a.AppointmentStatusId == GetCompletedStatusId(context) && // Only for completed appointments
                               a.StartTime > DateTime.UtcNow && // Future appointments only
                               a.StartTime <= DateTime.UtcNow.AddHours(25) && // Within 25 hours
                               a.StartTime > DateTime.UtcNow.AddHours(23)) // But not within 23 hours (to avoid duplicates)
                    .Include(a => a.Patient)
                    .Include(a => a.Service)
                    .Include(a => a.Employee)
                    .ToListAsync();

                _logger.LogInformation($"Found {appointmentsNeedingReminders.Count} appointments needing reminders.");

                foreach (var appointment in appointmentsNeedingReminders)
                {
                    try
                    {
                        var result = await notificationService.SendAppointmentReminderAsync(appointment.AppointmentId, 24);

                        if (result.Succeeded)
                        {
                            _logger.LogInformation($"Successfully sent reminder for appointment {appointment.AppointmentId}");
                        }
                        else
                        {
                            _logger.LogWarning($"Failed to send reminder for appointment {appointment.AppointmentId}: {result.Message}");
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, $"Error sending reminder for appointment {appointment.AppointmentId}");
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing appointment reminders");
            }
        }

        /// <summary>
        /// Processes visit reminders that need to be sent
        /// </summary>
        private async Task ProcessVisitRemindersAsync(ClinicDataContext context, NotificationService notificationService)
        {
            try
            {
                // Get visits that need reminders (7 days before, for follow-up visits)
                var visitsNeedingReminders = await context.Visits
                    .Where(v => v.VisitDateTime > DateTime.UtcNow && // Future visits only
                               v.VisitDateTime <= DateTime.UtcNow.AddDays(8) && // Within 8 days
                               v.VisitDateTime > DateTime.UtcNow.AddDays(6) && // But not within 6 days (to avoid duplicates)
                               v.VisitTypeId == GetFollowUpVisitTypeId(context)) // Only follow-up visits
                    .Include(v => v.Patient)
                    .Include(v => v.MainPractitioner)
                    .ToListAsync();

                _logger.LogInformation($"Found {visitsNeedingReminders.Count} visits needing reminders.");

                foreach (var visit in visitsNeedingReminders)
                {
                    try
                    {
                        // Check if reminder was already sent (you might want to add a ReminderSent field to Visit model)
                        var existingReminder = await context.NotificationLogs
                            .AnyAsync(n => n.VisitId == visit.VisitId &&
                                         n.NotificationType == "Email" &&
                                         n.Subject.Contains("یادآوری ویزیت"));

                        if (!existingReminder)
                        {
                            var result = await notificationService.SendVisitReminderAsync(visit.VisitId, 7);

                            if (result.Succeeded)
                            {
                                _logger.LogInformation($"Successfully sent reminder for visit {visit.VisitId}");
                            }
                            else
                            {
                                _logger.LogWarning($"Failed to send reminder for visit {visit.VisitId}: {result.Message}");
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, $"Error sending reminder for visit {visit.VisitId}");
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing visit reminders");
            }
        }

        /// <summary>
        /// Processes payment reminders for overdue bills
        /// </summary>
        private async Task ProcessPaymentRemindersAsync(ClinicDataContext context, NotificationService notificationService)
        {
            try
            {
                // Get bills that are overdue and haven't had reminders sent recently
                var overdueBills = await context.Bills
                    .Where(b => b.DueDate < DateTime.UtcNow &&
                               b.BillStatusId != GetPaidStatusId(context) && // Not paid
                               b.BillStatusId != GetCancelledStatusId(context)) // Not cancelled
                    .Include(b => b.Patient)
                    .Include(b => b.BillStatus)
                    .ToListAsync();

                // Filter bills that haven't had payment reminders in the last 7 days
                var billsNeedingReminders = new List<Bill>();
                foreach (var bill in overdueBills)
                {
                    var lastReminder = await context.NotificationLogs
                        .Where(n => n.PatientId == bill.PatientId &&
                                  n.Subject.Contains("یادآوری پرداخت") &&
                                  n.CreatedAt > DateTime.UtcNow.AddDays(-7))
                        .OrderByDescending(n => n.CreatedAt)
                        .FirstOrDefaultAsync();

                    if (lastReminder == null)
                    {
                        billsNeedingReminders.Add(bill);
                    }
                }

                _logger.LogInformation($"Found {billsNeedingReminders.Count} bills needing payment reminders.");

                foreach (var bill in billsNeedingReminders)
                {
                    try
                    {
                        var result = await notificationService.SendPaymentReminderAsync(bill.Id);

                        if (result.Succeeded)
                        {
                            _logger.LogInformation($"Successfully sent payment reminder for bill {bill.Id}");
                        }
                        else
                        {
                            _logger.LogWarning($"Failed to send payment reminder for bill {bill.Id}: {result.Message}");
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, $"Error sending payment reminder for bill {bill.Id}");
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing payment reminders");
            }
        }

        /// <summary>
        /// Gets the ID of the completed appointment status
        /// </summary>
        private int? GetCompletedStatusId(ClinicDataContext context)
        {
            // This is a simplified version - in production, you might cache this or get it from configuration
            return context.AppointmentStatuses
                .Where(s => s.AppointmentStatusId == Controllers.AppointmentStatus.Completed_2)
                .Select(s => s.AppointmentStatusId)
                .FirstOrDefault();
        }

        /// <summary>
        /// Gets the ID of the follow-up visit type
        /// </summary>
        private int? GetFollowUpVisitTypeId(ClinicDataContext context)
        {
            // This is a simplified version - in production, you might cache this or get it from configuration
            return context.VisitTypes
                .Where(vt => vt.TypeName.Contains("Follow") || vt.TypeName.Contains("پیگیری"))
                .Select(vt => vt.VisitTypeId)
                .FirstOrDefault();
        }

        /// <summary>
        /// Gets the ID of the paid bill status
        /// </summary>
        private int? GetPaidStatusId(ClinicDataContext context)
        {
            // This is a simplified version - in production, you might cache this or get it from configuration
            return context.BillStatuses
                .Where(bs => bs.StatusName == "Paid" || bs.StatusName.Contains("پرداخت"))
                .Select(bs => bs.BillStatusId)
                .FirstOrDefault();
        }

        /// <summary>
        /// Gets the ID of the cancelled bill status
        /// </summary>
        private int? GetCancelledStatusId(ClinicDataContext context)
        {
            // This is a simplified version - in production, you might cache this or get it from configuration
            return context.BillStatuses
                .Where(bs => bs.StatusName == "Cancelled" || bs.StatusName.Contains("لغو"))
                .Select(bs => bs.BillStatusId)
                .FirstOrDefault();
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Reminder Background Service is stopping.");

            _timer?.Change(Timeout.Infinite, 0);

            return Task.CompletedTask;
        }

        public void Dispose()
        {
            _timer?.Dispose();
        }
    }
}
