using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.Services
{
    /// <param name="Kind">Visit, Appointment, Medication or Allergy.</param>
    public sealed record HistoryEvent(DateTime Date, string Kind, string Title, IReadOnlyList<(string Label, string Text)> Details, string? Url = null);

    public class PatientHistory
    {
        public long PatientId { get; init; }
        public List<PatientAllergy> Allergies { get; init; } = new();
        public List<PatientMedication> Medications { get; init; } = new();
        public List<PatientFamilyHistory> Family { get; init; } = new();
        /// <summary>Newest first.</summary>
        public List<HistoryEvent> Events { get; init; } = new();
        public int Visits { get; init; }

        public int CurrentMedications => Medications.Count(IsCurrent);

        public static bool IsCurrent(PatientMedication m) => m.EndDate == null || m.EndDate >= DateOnly.FromDateTime(DateTime.Today);
    }

    /// <summary>
    /// What this clinic knows about a patient's health. It only shows what somebody recorded. It
    /// does not guess illnesses or dates, because staff could take a guess for a diagnosis.
    /// </summary>
    public class MedicalHistoryService
    {
        private readonly ClinicDataContext _context;

        public MedicalHistoryService(ClinicDataContext context) => _context = context;

        public async Task<PatientHistory> Load(long patientId)
        {
            var allergies = (await _context.PatientAllergies.AsNoTracking().Where(a => a.PatientId == patientId && a.IsActive).ToListAsync())
                .OrderBy(a => a.Severity switch { "Severe" => 0, "Moderate" => 1, _ => 2 }).ThenBy(a => a.AllergenName).ToList();
            var medications = (await _context.PatientMedications.AsNoTracking().Where(m => m.PatientId == patientId && m.IsActive).ToListAsync())
                .OrderByDescending(PatientHistory.IsCurrent).ThenByDescending(m => m.StartDate).ToList();
            var family = await _context.PatientFamilyHistories.AsNoTracking().Where(f => f.PatientId == patientId && f.IsActive).OrderBy(f => f.Relationship).ToListAsync();
            var visits = await _context.Visits.AsNoTracking().Where(v => v.PatientId == patientId)
                .Select(v => new
                {
                    v.VisitId, v.VisitDateTime, v.Diagnosis, v.Treatment, v.PrescriptionDetails, v.AppointmentId,
                    v.MainPractitioner.FirstName, v.MainPractitioner.LastName, Services = v.PatientVisitServices.Select(s => s.Service.Name).ToList()
                }).ToListAsync();
            var appointments = await _context.Appointments.AsNoTracking().Where(a => a.PatientId == patientId)
                .Select(a => new
                {
                    a.AppointmentId, a.StartTime, Service = a.Service.Name, a.Employee.FirstName, a.Employee.LastName, Status = a.AppointmentStatus.AppointmentStatusTitle
                }).ToListAsync();

            static List<(string, string)> Details(params (string Label, string? Text)[] all) =>
                all.Where(d => !string.IsNullOrWhiteSpace(d.Text)).Select(d => (d.Label, d.Text!)).ToList();
            static DateTime At(DateOnly? date, DateTime created) => date?.ToDateTime(TimeOnly.MinValue) ?? DateTime.SpecifyKind(created, DateTimeKind.Utc).ToLocalTime();

            // An appointment with a visit would be the same event twice.
            var visited = visits.Where(v => v.AppointmentId != null).Select(v => v.AppointmentId!.Value).ToHashSet();
            var events = visits.Select(v => new HistoryEvent(v.VisitDateTime, "Visit", $"ویزیت {v.FirstName} {v.LastName}",
                    Details(("خدمات", string.Join("، ", v.Services)), ("تشخیص", v.Diagnosis), ("درمان", v.Treatment), ("نسخه", v.PrescriptionDetails)), $"/Visit/Details/{v.VisitId}"))
                .Concat(appointments.Where(a => !visited.Contains(a.AppointmentId)).Select(a => new HistoryEvent(a.StartTime, "Appointment", $"نوبت {a.Service}",
                    Details(("کارمند", $"{a.FirstName} {a.LastName}"), ("وضعیت", a.Status)), $"/Appointment/Details/{a.AppointmentId}")))
                .Concat(medications.Select(m => new HistoryEvent(At(m.StartDate, m.CreatedAt), "Medication", $"شروع {m.MedicationName}",
                    Details(("دوز", m.Dosage), ("دفعات", m.Frequency), ("برای", m.Indication)))))
                .Concat(medications.Where(m => m.EndDate != null && !PatientHistory.IsCurrent(m)).Select(m => new HistoryEvent(At(m.EndDate, m.CreatedAt), "Medication", $"پایان {m.MedicationName}", Details())))
                .Concat(allergies.Select(a => new HistoryEvent(At(a.DiagnosisDate, a.CreatedAt), "Allergy", $"ثبت آلرژی به {a.AllergenName}",
                    Details(("شدت", HistoryLists.Severities.Text(a.Severity)), ("واکنش", a.Reaction)))))
                .OrderByDescending(e => e.Date).ToList();

            return new PatientHistory { PatientId = patientId, Allergies = allergies, Medications = medications, Family = family, Events = events, Visits = visits.Count };
        }
    }
}
