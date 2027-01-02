using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace RoyaClinic.Website.Services
{
    public class VisitService
    {
        public const string Planned = "Scheduled", Completed = "Completed";

        private readonly ClinicDataContext _context;

        private readonly MoneyService _money;
        private readonly PriceService _prices;

        public VisitService(ClinicDataContext context, MoneyService money, PriceService prices)
        {
            _prices = prices;
            _money = money;
            _context = context;
        }

        /// <summary>
        /// Creates a visit from a completed appointment
        /// </summary>
        /// <param name="appointmentId">The appointment ID to create visit from</param>
        /// <param name="createdBy">User ID who is creating the visit</param>
        /// <returns>The created visit</returns>
        public async Task<Visit> CreateVisitFromAppointment(long appointmentId, long createdBy)
        {
            var appointment = await _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Employee)
                .Include(a => a.Service)
                .FirstOrDefaultAsync(a => a.AppointmentId == appointmentId);

            if (appointment == null)
            {
                throw new ArgumentException("Appointment not found.");
            }

            // Check if appointment is completed
            if (appointment.AppointmentStatusId != Controllers.AppointmentStatus.Completed_2)
            {
                throw new InvalidOperationException("Cannot create visit from non-completed appointment.");
            }

            // Check if visit already exists for this appointment
            var existingVisit = await _context.Visits
                .FirstOrDefaultAsync(v => v.AppointmentId == appointmentId);

            if (existingVisit != null)
            {
                throw new InvalidOperationException($"A visit already exists for appointment ID {appointmentId}.");
            }

            // Create the visit
            var visit = new Visit
            {
                PatientId = appointment.PatientId,
                MainPractitionerId = appointment.EmployeeId,
                AppointmentId = appointmentId,
                ClinicBranchId = appointment.ClinicBranchId,
                VisitTypeId = (int)VisitTypeEnum.InitialConsultation, // Default to initial consultation
                VisitDateTime = appointment.StartTime,
                Description = $"Visit created from appointment {appointmentId}",
                PrescriptionCode = null,
                PrescriptionDetails = "",
                AdditionalNotes = "",
                ServicesReceivedSummary = appointment.Service?.Name ?? "Service not specified",
                Diagnosis = "",
                Treatment = "",
                // The appointment is completed, so the visit has taken place and can be billed.
                VisitStatus = "Completed",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = createdBy
            };

            _context.Visits.Add(visit);
            await _context.SaveChangesAsync();

            // Add the appointment's service to the visit
            if (appointment.ServiceId > 0)
            {
                await AddServicesToVisit(visit.VisitId, new List<long> { appointment.ServiceId }, createdBy);
            }

            return visit;
        }

        /// <summary>
        /// Adds multiple services to an existing visit
        /// </summary>
        /// <param name="visitId">The visit ID</param>
        /// <param name="serviceIds">List of service IDs to add</param>
        /// <param name="createdBy">User ID who is adding the services</param>
        public async Task AddServicesToVisit(long visitId, List<long> serviceIds, long createdBy)
        {
            var visit = await _context.Visits.FindAsync(visitId);
            if (visit == null)
            {
                throw new ArgumentException("Visit not found.");
            }

            // Get existing services for this visit
            var existingServiceIds = await _context.PatientVisitServices
                .Where(pvs => pvs.VisitId == visitId)
                .Select(pvs => pvs.ServiceId)
                .ToListAsync();

            // Add new services that aren't already linked
            var newServiceIds = serviceIds.Except(existingServiceIds).ToList();

            if (newServiceIds.Any())
            {
                var services = await _context.Services
                    .Where(s => newServiceIds.Contains(s.ServiceId) && s.IsActive)
                    .ToListAsync();

                foreach (var service in services)
                {
                    var patientVisitService = new PatientVisitService
                    {
                        VisitId = visitId,
                        ServiceId = service.ServiceId,
                        EmployeeId = visit.MainPractitionerId,
                        Description = "",
                        CreatedAt = DateTime.UtcNow,
                        CreatedBy = createdBy
                    };

                    _context.PatientVisitServices.Add(patientVisitService);
                }

                await _context.SaveChangesAsync();

                // Update the visit summary
                await GenerateVisitSummary(visitId);
            }
        }

        /// <summary>
        /// Calculates the duration of a visit based on appointment duration or services
        /// </summary>
        /// <param name="visitId">The visit ID</param>
        /// <returns>Duration in minutes</returns>
        public async Task<int> CalculateVisitDuration(long visitId)
        {
            var visit = await _context.Visits
                .Include(v => v.Appointment)
                    .ThenInclude(a => a.Service)
                .Include(v => v.PatientVisitServices)
                    .ThenInclude(pvs => pvs.Service)
                .FirstOrDefaultAsync(v => v.VisitId == visitId);

            if (visit == null)
            {
                throw new ArgumentException("Visit not found.");
            }

            // If visit has an appointment, use appointment duration
            if (visit.Appointment?.Service != null)
            {
                return visit.Appointment.Service.Duration;
            }

            // Otherwise, sum up service durations
            var totalDuration = await _context.PatientVisitServices
                .Where(pvs => pvs.VisitId == visitId)
                .Join(_context.Services,
                    pvs => pvs.ServiceId,
                    s => s.ServiceId,
                    (pvs, s) => s.Duration)
                .SumAsync();

            return totalDuration > 0 ? totalDuration : 30; // Default 30 minutes if no services
        }

        /// <summary>
        /// Generates a summary of services received during the visit
        /// </summary>
        /// <param name="visitId">The visit ID</param>
        /// <returns>Generated summary string</returns>
        public async Task<string> GenerateVisitSummary(long visitId)
        {
            var visit = await _context.Visits
                .Include(v => v.PatientVisitServices)
                    .ThenInclude(pvs => pvs.Service)
                .FirstOrDefaultAsync(v => v.VisitId == visitId);

            if (visit == null)
            {
                throw new ArgumentException("Visit not found.");
            }

            if (!visit.PatientVisitServices.Any())
            {
                return "No services recorded";
            }

            var serviceNames = visit.PatientVisitServices
                .Where(pvs => pvs.Service != null)
                .Select(pvs => pvs.Service!.Name)
                .ToList();

            var summary = string.Join(", ", serviceNames);
            var totalCost = (await _prices.Load(visit.PatientId)).Total(visit);

            // Update the visit's ServicesReceivedSummary field
            visit.ServicesReceivedSummary = $"{summary} (Total: {_money.Format(totalCost)})";
            await _context.SaveChangesAsync();

            return visit.ServicesReceivedSummary;
        }

        /// <summary>
        /// Updates visit details and regenerates summary
        /// </summary>
        /// <param name="visitId">The visit ID</param>
        /// <param name="description">New description</param>
        /// <param name="prescriptionCode">Prescription code</param>
        /// <param name="prescriptionDetails">Prescription details</param>
        /// <param name="additionalNotes">Additional notes</param>
        /// <param name="visitTypeId">Visit type ID</param>
        /// <param name="updatedBy">User ID making the update</param>
        public async Task UpdateVisitDetails(long visitId, string description, string? prescriptionCode,
            string prescriptionDetails, string additionalNotes, int visitTypeId, long updatedBy, DateTime? plannedFor = null)
        {
            var visit = await _context.Visits.FindAsync(visitId);
            if (visit == null)
            {
                throw new ArgumentException("Visit not found.");
            }

            visit.Description = description;
            visit.PrescriptionCode = prescriptionCode;
            visit.PrescriptionDetails = prescriptionDetails;
            visit.AdditionalNotes = additionalNotes;
            visit.VisitTypeId = visitTypeId;
            // A visit that took place keeps its time. A planned one can move.
            if (visit.VisitStatus != Completed && plannedFor is { } time && time != default)
            {
                visit.VisitDateTime = time;
            }
            visit.UpdatedAt = DateTime.UtcNow;
            visit.UpdatedBy = updatedBy;

            await _context.SaveChangesAsync();
        }

        /// <summary>
        /// Removes a service from a visit
        /// </summary>
        /// <param name="visitId">The visit ID</param>
        /// <param name="serviceId">The service ID to remove</param>
        public async Task RemoveServiceFromVisit(long visitId, long serviceId)
        {
            var patientVisitService = await _context.PatientVisitServices
                .FirstOrDefaultAsync(pvs => pvs.VisitId == visitId && pvs.ServiceId == serviceId);

            if (patientVisitService != null)
            {
                _context.PatientVisitServices.Remove(patientVisitService);
                await _context.SaveChangesAsync();

                // Regenerate summary after removal
                await GenerateVisitSummary(visitId);
            }
        }

        /// <summary>
        /// Gets visit statistics for a patient
        /// </summary>
        /// <param name="patientId">The patient ID</param>
        /// <returns>Visit statistics</returns>
        public async Task<PatientVisitStatistics> GetPatientVisitStatistics(long patientId)
        {
            var visits = await _context.Visits
                .Where(v => v.PatientId == patientId)
                .Include(v => v.PatientVisitServices)
                    .ThenInclude(pvs => pvs.Service)
                .ToListAsync();

            var prices = await _prices.Load(patientId);
            var durations = new List<int>();
            foreach (var visit in visits)
                durations.Add(await CalculateVisitDuration(visit.VisitId));

            return new PatientVisitStatistics
            {
                TotalVisits = visits.Count,
                TotalSpent = visits.Sum(prices.Total),
                LastVisitDate = visits.Max(v => (DateTime?)v.VisitDateTime),
                AverageVisitDuration = durations.Count == 0 ? 0 : durations.Average()
            };
        }
    }

    public enum VisitTypeEnum
    {
        // IDs in the VisitTypes table
        InitialConsultation = 1,
        FollowUp = 2,
        Emergency = 3,
        Other = 4,
        CheckUp = 5
    }

    public class PatientVisitStatistics
    {
        public int TotalVisits { get; set; }
        public decimal TotalSpent { get; set; }
        public DateTime? LastVisitDate { get; set; }
        public double AverageVisitDuration { get; set; }
    }
}