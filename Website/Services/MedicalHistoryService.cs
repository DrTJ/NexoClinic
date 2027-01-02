using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace RoyaClinic.Website.Services
{
    public class MedicalHistoryService
    {
        private readonly ClinicDataContext _context;

        public MedicalHistoryService(ClinicDataContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Gets a comprehensive timeline of patient medical history
        /// </summary>
        /// <param name="patientId">The patient ID</param>
        /// <returns>Timeline events ordered by date</returns>
        public async Task<List<TimelineEvent>> GetPatientTimeline(int patientId)
        {
            var timelineEvents = new List<TimelineEvent>();

            // Get appointments and visits
            var appointments = await _context.Appointments
                .Where(a => a.PatientId == patientId)
                .Include(a => a.Service)
                .Include(a => a.Employee)
                .Include(a => a.Visit)
                .OrderByDescending(a => a.StartTime)
                .ToListAsync();

            foreach (var appointment in appointments)
            {
                var timelineEvent = new TimelineEvent
                {
                    EventId = $"appointment-{appointment.AppointmentId}",
                    EventType = "Appointment",
                    Title = $"{appointment.Service?.Name ?? "Service"} with {appointment.Employee?.FirstName} {appointment.Employee?.LastName}",
                    Description = $"Status: {appointment.AppointmentStatus.AppointmentStatusTitle_En}",
                    EventDate = appointment.StartTime,
                    Severity = appointment.AppointmentStatusId == Controllers.AppointmentStatus.Completed_2 ? "Success" :
                             appointment.AppointmentStatusId == Controllers.AppointmentStatus.Cancelled_4 ? "Warning" :
                             appointment.AppointmentStatusId == Controllers.AppointmentStatus.NoShow_5 ? "Danger" : "Info",
                    RelatedEntityId = appointment.AppointmentId,
                    RelatedEntityType = "Appointment"
                };

                if (appointment.Visit != null)
                {
                    timelineEvent.Description += $"\nVisit completed with notes: {appointment.Visit.AdditionalNotes}";
                }

                timelineEvents.Add(timelineEvent);
            }

            // Get medications
            var medications = await _context.PatientMedications
                .Where(m => m.PatientId == patientId && m.IsActive)
                .OrderByDescending(m => m.StartDate)
                .ToListAsync();

            foreach (var medication in medications)
            {
                var timelineEvent = new TimelineEvent
                {
                    EventId = $"medication-{medication.PatientMedicationId}",
                    EventType = "Medication",
                    Title = $"Started {medication.MedicationName}",
                    Description = $"{medication.Dosage} {medication.Frequency}",
                    EventDate = medication.StartDate?.ToDateTime(TimeOnly.MinValue) ?? medication.CreatedAt,
                    Severity = "Info",
                    RelatedEntityId = medication.PatientMedicationId,
                    RelatedEntityType = "Medication"
                };

                if (!string.IsNullOrEmpty(medication.Indication))
                {
                    timelineEvent.Description += $"\nIndication: {medication.Indication}";
                }

                timelineEvents.Add(timelineEvent);

                // Add end date if exists
                if (medication.EndDate.HasValue)
                {
                    timelineEvents.Add(new TimelineEvent
                    {
                        EventId = $"medication-end-{medication.PatientMedicationId}",
                        EventType = "Medication",
                        Title = $"Stopped {medication.MedicationName}",
                        Description = "Medication discontinued",
                        EventDate = medication.EndDate.Value.ToDateTime(TimeOnly.MinValue),
                        Severity = "Secondary",
                        RelatedEntityId = medication.PatientMedicationId,
                        RelatedEntityType = "Medication"
                    });
                }
            }

            // Get allergies
            var allergies = await _context.PatientAllergies
                .Where(a => a.PatientId == patientId && a.IsActive)
                .OrderByDescending(a => a.DiagnosisDate)
                .ToListAsync();

            foreach (var allergy in allergies)
            {
                var timelineEvent = new TimelineEvent
                {
                    EventId = $"allergy-{allergy.PatientAllergyId}",
                    EventType = "Allergy",
                    Title = $"Allergy to {allergy.AllergenName} diagnosed",
                    Description = $"Severity: {allergy.Severity}\nReaction: {allergy.Reaction}",
                    EventDate = allergy.DiagnosisDate?.ToDateTime(TimeOnly.MinValue) ?? allergy.CreatedAt,
                    Severity = allergy.Severity == "Severe" ? "Danger" :
                             allergy.Severity == "Moderate" ? "Warning" : "Info",
                    RelatedEntityId = allergy.PatientAllergyId,
                    RelatedEntityType = "Allergy"
                };

                timelineEvents.Add(timelineEvent);
            }

            // Get family history
            var familyHistory = await _context.PatientFamilyHistories
                .Where(f => f.PatientId == patientId && f.IsActive)
                .OrderByDescending(f => f.CreatedAt)
                .ToListAsync();

            foreach (var history in familyHistory)
            {
                var timelineEvent = new TimelineEvent
                {
                    EventId = $"family-{history.PatientFamilyHistoryId}",
                    EventType = "Family History",
                    Title = $"{history.Relationship} - {history.Condition}",
                    Description = history.IsDeceased ? $"Deceased at age {history.DeceasedAge}" : "Living",
                    EventDate = history.CreatedAt,
                    Severity = "Secondary",
                    RelatedEntityId = history.PatientFamilyHistoryId,
                    RelatedEntityType = "FamilyHistory"
                };

                if (history.DiagnosisAge.HasValue)
                {
                    timelineEvent.Description += $"\nDiagnosed at age {history.DiagnosisAge}";
                }

                timelineEvents.Add(timelineEvent);
            }

            // Sort all events by date (most recent first)
            return timelineEvents.OrderByDescending(e => e.EventDate).ToList();
        }

        /// <summary>
        /// Calculates visit frequency statistics for a patient
        /// </summary>
        /// <param name="patientId">The patient ID</param>
        /// <returns>Visit frequency statistics</returns>
        public async Task<VisitFrequencyStats> GetVisitFrequencyStats(int patientId)
        {
            var appointments = await _context.Appointments
                .Where(a => a.PatientId == patientId && a.AppointmentStatusId == Controllers.AppointmentStatus.Completed_2)
                .OrderBy(a => a.StartTime)
                .ToListAsync();

            if (!appointments.Any())
            {
                return new VisitFrequencyStats
                {
                    TotalVisits = 0,
                    AverageVisitsPerMonth = 0,
                    AverageVisitsPerYear = 0,
                    LastVisitDate = null,
                    NextExpectedVisit = null,
                    VisitPattern = "No visits recorded"
                };
            }

            var totalVisits = appointments.Count;
            var firstVisit = appointments.First().StartTime;
            var lastVisit = appointments.Last().StartTime;
            var totalDays = (lastVisit - firstVisit).TotalDays;

            var averageVisitsPerMonth = totalDays > 0 ? (totalVisits / (totalDays / 30.44)) : 0;
            var averageVisitsPerYear = totalDays > 0 ? (totalVisits / (totalDays / 365.25)) : 0;

            // Calculate visit pattern
            var visitPattern = CalculateVisitPattern(appointments);

            // Estimate next expected visit based on pattern
            var nextExpectedVisit = EstimateNextVisit(appointments, lastVisit);

            return new VisitFrequencyStats
            {
                TotalVisits = totalVisits,
                AverageVisitsPerMonth = Math.Round(averageVisitsPerMonth, 2),
                AverageVisitsPerYear = Math.Round(averageVisitsPerYear, 2),
                LastVisitDate = lastVisit,
                NextExpectedVisit = nextExpectedVisit,
                VisitPattern = visitPattern
            };
        }

        /// <summary>
        /// Tracks treatment progress for a patient
        /// </summary>
        /// <param name="patientId">The patient ID</param>
        /// <returns>Treatment progress summary</returns>
        public async Task<TreatmentProgress> GetTreatmentProgress(int patientId)
        {
            var visits = await _context.Visits
                .Where(v => v.PatientId == patientId)
                .Include(v => v.MainPractitioner)
                .Include(v => v.PatientVisitServices)
                    .ThenInclude(pvs => pvs.Service)
                .OrderBy(v => v.VisitDateTime)
                .ToListAsync();

            var medications = await _context.PatientMedications
                .Where(m => m.PatientId == patientId && m.IsActive)
                .ToListAsync();

            var allergies = await _context.PatientAllergies
                .Where(a => a.PatientId == patientId && a.IsActive)
                .ToListAsync();

            // Group visits by service type (using PatientVisitServices)
            var serviceFrequency = visits
                .SelectMany(v => v.PatientVisitServices.Select(pvs => new { Visit = v, ServiceName = pvs.Service?.Name ?? "Unknown" }))
                .GroupBy(x => x.ServiceName)
                .Select(g => new ServiceTreatment
                {
                    ServiceName = g.Key,
                    VisitCount = g.Count(),
                    LastVisitDate = DateOnly.FromDateTime(g.Max(x => x.Visit.VisitDateTime)),
                    FirstVisitDate = DateOnly.FromDateTime(g.Min(x => x.Visit.VisitDateTime))
                })
                .OrderByDescending(s => s.VisitCount)
                .ToList();

            // Calculate treatment duration
            var treatmentDuration = visits.Any()
                ? (DateTime.UtcNow - visits.Min(v => v.CreatedAt)).TotalDays
                : 0;

            // Identify chronic conditions based on frequency and duration
            var chronicConditions = IdentifyChronicConditions(serviceFrequency, treatmentDuration);

            return new TreatmentProgress
            {
                TotalVisits = visits.Count,
                TreatmentDurationDays = Math.Round(treatmentDuration, 0),
                CurrentMedications = medications.Count(m => !m.EndDate.HasValue || m.EndDate > DateOnly.FromDateTime(DateTime.Today)),
                ActiveAllergies = allergies.Count,
                ServiceTreatments = serviceFrequency,
                ChronicConditions = chronicConditions,
                LastVisitDate = visits.Any() ? DateOnly.FromDateTime(visits.Max(v => v.VisitDateTime)) : null
            };
        }

        /// <summary>
        /// Gets a summary of patient medical history
        /// </summary>
        /// <param name="patientId">The patient ID</param>
        /// <returns>Medical history summary</returns>
        public async Task<MedicalHistorySummary> GetMedicalHistorySummary(long patientId)
        {
            var patient = await _context.Patients.FindAsync(patientId);
            if (patient == null)
            {
                throw new ArgumentException("Patient not found");
            }

            var allergies = await _context.PatientAllergies
                .Where(a => a.PatientId == patientId && a.IsActive)
                .ToListAsync();

            var medications = await _context.PatientMedications
                .Where(m => m.PatientId == patientId && m.IsActive)
                .ToListAsync();

            var familyHistory = await _context.PatientFamilyHistories
                .Where(f => f.PatientId == patientId && f.IsActive)
                .ToListAsync();

            var recentVisits = await _context.Visits
                .Where(v => v.PatientId == patientId)
                .OrderByDescending(v => v.VisitDateTime)
                .Take(5)
                .Include(v => v.PatientVisitServices)
                    .ThenInclude(pvs => pvs.Service)
                .ToListAsync();

            return new MedicalHistorySummary
            {
                PatientId = (int)patientId,
                PatientName = $"{patient.FirstName} {patient.LastName}",
                Allergies = allergies.Select(a => new AllergySummary
                {
                    AllergenName = a.AllergenName,
                    Severity = a.Severity,
                    Reaction = a.Reaction
                }).ToList(),
                CurrentMedications = medications.Where(m => !m.EndDate.HasValue || m.EndDate > DateOnly.FromDateTime(DateTime.Today))
                    .Select(m => new MedicationSummary
                    {
                        MedicationName = m.MedicationName,
                        Dosage = m.Dosage,
                        Frequency = m.Frequency
                    }).ToList(),
                FamilyHistory = familyHistory.Select(f => new FamilyHistorySummary
                {
                    Relationship = f.Relationship,
                    Condition = f.Condition,
                    IsDeceased = f.IsDeceased
                }).ToList(),
                RecentVisits = recentVisits.Select(v => new VisitSummary
                {
                    VisitDate = DateOnly.FromDateTime(v.VisitDateTime),
                    ServiceName = v.PatientVisitServices.FirstOrDefault()?.Service?.Name ?? "Unknown Service",
                    Notes = v.AdditionalNotes
                }).ToList()
            };
        }

        private string CalculateVisitPattern(List<Appointment> appointments)
        {
            if (appointments.Count < 2)
                return "Insufficient data";

            var intervals = new List<double>();
            for (int i = 1; i < appointments.Count; i++)
            {
                var days = (appointments[i].StartTime -
                           appointments[i - 1].StartTime).TotalDays;
                intervals.Add(days);
            }

            var averageInterval = intervals.Average();
            var stdDev = Math.Sqrt(intervals.Sum(i => Math.Pow(i - averageInterval, 2)) / intervals.Count);

            if (stdDev < 7) // Consistent pattern
            {
                if (averageInterval <= 7)
                    return "Weekly visits";
                else if (averageInterval <= 30)
                    return "Monthly visits";
                else if (averageInterval <= 90)
                    return "Quarterly visits";
                else
                    return $"Every {Math.Round(averageInterval / 30, 1)} months";
            }
            else
            {
                return "Irregular visit pattern";
            }
        }

        private DateTime? EstimateNextVisit(List<Appointment> appointments, DateTime lastVisit)
        {
            if (appointments.Count < 2)
                return null;

            // Calculate average interval between last few visits
            var recentAppointments = appointments.TakeLast(Math.Min(5, appointments.Count));
            var intervals = new List<double>();

            for (int i = 1; i < recentAppointments.Count(); i++)
            {
                var days = (recentAppointments.ElementAt(i).StartTime -
                           recentAppointments.ElementAt(i - 1).StartTime).TotalDays;
                intervals.Add(days);
            }

            if (intervals.Any())
            {
                var averageInterval = intervals.Average();
                return lastVisit.AddDays((int)Math.Round(averageInterval));
            }

            return null;
        }

        private List<string> IdentifyChronicConditions(List<ServiceTreatment> services, double treatmentDuration)
        {
            var chronicConditions = new List<string>();

            // Conditions requiring ongoing treatment (> 6 months with frequent visits)
            if (treatmentDuration > 180) // 6 months
            {
                foreach (var service in services.Where(s => s.VisitCount >= 6))
                {
                    var serviceName = service.ServiceName.ToLower();
                    if (serviceName.Contains("physical therapy") || serviceName.Contains("physiotherapy"))
                        chronicConditions.Add("Chronic musculoskeletal condition");
                    else if (serviceName.Contains("cardiac") || serviceName.Contains("heart"))
                        chronicConditions.Add("Cardiovascular condition");
                    else if (serviceName.Contains("neurology") || serviceName.Contains("neuro"))
                        chronicConditions.Add("Neurological condition");
                    else if (serviceName.Contains("orthopedic") || serviceName.Contains("ortho"))
                        chronicConditions.Add("Orthopedic condition");
                }
            }

            return chronicConditions.Distinct().ToList();
        }
    }

    // Data transfer objects for the service
    public class TimelineEvent
    {
        public string EventId { get; set; } = null!;
        public string EventType { get; set; } = null!;
        public string Title { get; set; } = null!;
        public string Description { get; set; } = null!;
        public DateTime EventDate { get; set; }
        public string Severity { get; set; } = "Info"; // Success, Info, Warning, Danger, Secondary
        public long RelatedEntityId { get; set; }
        public string RelatedEntityType { get; set; } = null!;
    }

    public class VisitFrequencyStats
    {
        public int TotalVisits { get; set; }
        public double AverageVisitsPerMonth { get; set; }
        public double AverageVisitsPerYear { get; set; }
        public DateTime? LastVisitDate { get; set; }
        public DateTime? NextExpectedVisit { get; set; }
        public string VisitPattern { get; set; } = null!;
    }

    public class TreatmentProgress
    {
        public int TotalVisits { get; set; }
        public double TreatmentDurationDays { get; set; }
        public int CurrentMedications { get; set; }
        public int ActiveAllergies { get; set; }
        public List<ServiceTreatment> ServiceTreatments { get; set; } = new List<ServiceTreatment>();
        public List<string> ChronicConditions { get; set; } = new List<string>();
        public DateOnly? LastVisitDate { get; set; }
    }

    public class ServiceTreatment
    {
        public string ServiceName { get; set; } = null!;
        public int VisitCount { get; set; }
        public DateOnly FirstVisitDate { get; set; }
        public DateOnly LastVisitDate { get; set; }
    }

    public class MedicalHistorySummary
    {
        public int PatientId { get; set; }
        public string PatientName { get; set; } = null!;
        public List<AllergySummary> Allergies { get; set; } = new List<AllergySummary>();
        public List<MedicationSummary> CurrentMedications { get; set; } = new List<MedicationSummary>();
        public List<FamilyHistorySummary> FamilyHistory { get; set; } = new List<FamilyHistorySummary>();
        public List<VisitSummary> RecentVisits { get; set; } = new List<VisitSummary>();
    }

    public class AllergySummary
    {
        public string AllergenName { get; set; } = null!;
        public string Severity { get; set; } = null!;
        public string? Reaction { get; set; }
    }

    public class MedicationSummary
    {
        public string MedicationName { get; set; } = null!;
        public string? Dosage { get; set; }
        public string? Frequency { get; set; }
    }

    public class FamilyHistorySummary
    {
        public string Relationship { get; set; } = null!;
        public string Condition { get; set; } = null!;
        public bool IsDeceased { get; set; }
    }

    public class VisitSummary
    {
        public DateOnly VisitDate { get; set; }
        public string ServiceName { get; set; } = null!;
        public string? Notes { get; set; }
    }
}
