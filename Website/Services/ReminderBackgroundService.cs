using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.Services
{
    /// <summary>Sends the reminders of every clinic, every 15 minutes. A problem in one clinic does not stop the others.</summary>
    public class ReminderBackgroundService : BackgroundService
    {
        private readonly ILogger<ReminderBackgroundService> _logger;
        private readonly IServiceProvider _services;

        public ReminderBackgroundService(ILogger<ReminderBackgroundService> logger, IServiceProvider services)
        {
            _logger = logger;
            _services = services;
        }

        protected override async Task ExecuteAsync(CancellationToken stopping)
        {
            using var timer = new PeriodicTimer(TimeSpan.FromMinutes(15));
            do
            {
                try
                {
                    await RunAll(DateTime.Now, stopping);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogError(ex, "The reminders could not be checked");
                }
            }
            while (await timer.WaitForNextTickAsync(stopping));
        }

        public async Task RunAll(DateTime now, CancellationToken stopping = default)
        {
            List<int> clinics;
            using (var scope = _services.CreateScope())
            {
                scope.ServiceProvider.GetRequiredService<ClinicScope>().UseAllClinics();
                clinics = await scope.ServiceProvider.GetRequiredService<ClinicDataContext>().Clinics
                    .Where(c => !c.IsDeleted).Select(c => c.ClinicId).ToListAsync(stopping);
            }
            foreach (var clinicId in clinics)
            {
                stopping.ThrowIfCancellationRequested();
                try
                {
                    using var scope = _services.CreateScope();
                    scope.ServiceProvider.GetRequiredService<ClinicScope>().UseClinic(clinicId);
                    await scope.ServiceProvider.GetRequiredService<ReminderService>().Run(now);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "The reminders of clinic {ClinicId} failed", clinicId);
                }
            }
        }
    }
}
