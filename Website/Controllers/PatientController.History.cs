using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.Controllers
{
    /// <summary>Medical history: allergies, medications and illnesses in the family.</summary>
    public partial class PatientController
    {
        private long CurrentUserId => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // GET: Patient/MedicalHistory/5
        public Task<IActionResult> MedicalHistory(long id) => HistoryList(id, nameof(MedicalHistory));

        // ---- Allergies

        // GET: Patient/Allergies/5
        public Task<IActionResult> Allergies(long id) => HistoryList(id, nameof(Allergies));

        // GET: Patient/CreateAllergy/5
        public Task<IActionResult> CreateAllergy(long id) => HistoryForm(id, new PatientAllergy { PatientId = id });

        // POST: Patient/CreateAllergy/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName(nameof(CreateAllergy))]
        public Task<IActionResult> AddAllergy(long id) => SaveHistory(id, new PatientAllergy { PatientId = id }, nameof(Allergies));

        // GET: Patient/EditAllergy/5
        public async Task<IActionResult> EditAllergy(int id) => await FindAllergy(id) is { } item ? await HistoryForm(item.PatientId, item) : NotFound();

        // POST: Patient/EditAllergy/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName(nameof(EditAllergy))]
        public async Task<IActionResult> UpdateAllergy(int id) => await FindAllergy(id) is { } item ? await SaveHistory(item.PatientId, item, nameof(Allergies)) : NotFound();

        // POST: Patient/DeleteAllergy/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAllergy(int id)
        {
            if (await FindAllergy(id) is not { } item)
            {
                return NotFound();
            }
            // Kept in the database, because a medical record must stay traceable.
            (item.IsActive, item.UpdatedAt, item.UpdatedBy) = (false, DateTime.UtcNow, CurrentUserId);
            return await HistorySaved(item.PatientId, nameof(Allergies), "حذف شد");
        }

        private Task<PatientAllergy?> FindAllergy(int id) =>
            _context.PatientAllergies.FirstOrDefaultAsync(x => x.PatientAllergyId == id && x.IsActive && !x.Patient.IsDeleted);

        // ---- Medications

        // GET: Patient/Medications/5
        public Task<IActionResult> Medications(long id) => HistoryList(id, nameof(Medications));

        // GET: Patient/CreateMedication/5
        public Task<IActionResult> CreateMedication(long id) => HistoryForm(id, new PatientMedication { PatientId = id });

        // POST: Patient/CreateMedication/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName(nameof(CreateMedication))]
        public Task<IActionResult> AddMedication(long id) => SaveHistory(id, new PatientMedication { PatientId = id }, nameof(Medications));

        // GET: Patient/EditMedication/5
        public async Task<IActionResult> EditMedication(int id) => await FindMedication(id) is { } item ? await HistoryForm(item.PatientId, item) : NotFound();

        // POST: Patient/EditMedication/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName(nameof(EditMedication))]
        public async Task<IActionResult> UpdateMedication(int id) => await FindMedication(id) is { } item ? await SaveHistory(item.PatientId, item, nameof(Medications)) : NotFound();

        // POST: Patient/DeleteMedication/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteMedication(int id)
        {
            if (await FindMedication(id) is not { } item)
            {
                return NotFound();
            }
            // Kept in the database, because a medical record must stay traceable.
            (item.IsActive, item.UpdatedAt, item.UpdatedBy) = (false, DateTime.UtcNow, CurrentUserId);
            return await HistorySaved(item.PatientId, nameof(Medications), "حذف شد");
        }

        private Task<PatientMedication?> FindMedication(int id) =>
            _context.PatientMedications.FirstOrDefaultAsync(x => x.PatientMedicationId == id && x.IsActive && !x.Patient.IsDeleted);

        // ---- Family history

        // GET: Patient/FamilyHistory/5
        public Task<IActionResult> FamilyHistory(long id) => HistoryList(id, nameof(FamilyHistory));

        // GET: Patient/CreateFamilyHistory/5
        public Task<IActionResult> CreateFamilyHistory(long id) => HistoryForm(id, new PatientFamilyHistory { PatientId = id });

        // POST: Patient/CreateFamilyHistory/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName(nameof(CreateFamilyHistory))]
        public Task<IActionResult> AddFamilyHistory(long id) => SaveHistory(id, new PatientFamilyHistory { PatientId = id }, nameof(FamilyHistory));

        // GET: Patient/EditFamilyHistory/5
        public async Task<IActionResult> EditFamilyHistory(int id) => await FindFamilyHistory(id) is { } item ? await HistoryForm(item.PatientId, item) : NotFound();

        // POST: Patient/EditFamilyHistory/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName(nameof(EditFamilyHistory))]
        public async Task<IActionResult> UpdateFamilyHistory(int id) => await FindFamilyHistory(id) is { } item ? await SaveHistory(item.PatientId, item, nameof(FamilyHistory)) : NotFound();

        // POST: Patient/DeleteFamilyHistory/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteFamilyHistory(int id)
        {
            if (await FindFamilyHistory(id) is not { } item)
            {
                return NotFound();
            }
            // Kept in the database, because a medical record must stay traceable.
            (item.IsActive, item.UpdatedAt, item.UpdatedBy) = (false, DateTime.UtcNow, CurrentUserId);
            return await HistorySaved(item.PatientId, nameof(FamilyHistory), "حذف شد");
        }

        private Task<PatientFamilyHistory?> FindFamilyHistory(int id) =>
            _context.PatientFamilyHistories.FirstOrDefaultAsync(x => x.PatientFamilyHistoryId == id && x.IsActive && !x.Patient.IsDeleted);

        // ---- Shared by all three

        private async Task<IActionResult> HistoryList(long patientId, string view)
        {
            if (await HistoryPatient(patientId) is not { } patient)
            {
                return NotFound();
            }
            ViewData["Patient"] = patient;
            return View(view, await _medicalHistoryService.Load(patientId));
        }

        private async Task<IActionResult> HistoryForm(long patientId, object item)
        {
            if (await HistoryPatient(patientId) is not { } patient)
            {
                return NotFound();
            }
            ViewData["Patient"] = patient;
            return View(item.GetType().Name, item);
        }

        private async Task<IActionResult> SaveHistory<T>(long patientId, T item, string list) where T : class
        {
            if (await HistoryPatient(patientId) == null)
            {
                return NotFound();
            }
            // Only these fields come from the form. Who the record belongs to never does.
            _ = item switch
            {
                PatientAllergy a => await TryUpdateModelAsync(a, "", x => x.AllergenName, x => x.AllergenType, x => x.Severity, x => x.Reaction,
                    x => x.FirstReactionDate, x => x.DiagnosisDate, x => x.Notes),
                PatientMedication m => await TryUpdateModelAsync(m, "", x => x.MedicationName, x => x.GenericName, x => x.Dosage, x => x.Frequency, x => x.Route,
                    x => x.StartDate, x => x.EndDate, x => x.PrescribedBy, x => x.Indication, x => x.SideEffects, x => x.Notes),
                PatientFamilyHistory f => await TryUpdateModelAsync(f, "", x => x.Relationship, x => x.Condition, x => x.ConditionType, x => x.DiagnosisAge,
                    x => x.IsDeceased, x => x.DeceasedAge, x => x.Notes),
                _ => throw new ArgumentOutOfRangeException(nameof(item))
            };
            // The patient itself is not in the form.
            ModelState.Remove("Patient");
            Check(item);
            if (!ModelState.IsValid)
            {
                return await HistoryForm(patientId, item);
            }
            var entry = _context.Entry(item);
            var isNew = entry.State == EntityState.Detached;
            entry.Property(isNew ? "CreatedAt" : "UpdatedAt").CurrentValue = DateTime.UtcNow;
            entry.Property(isNew ? "CreatedBy" : "UpdatedBy").CurrentValue = CurrentUserId;
            if (isNew)
            {
                entry.Property("IsActive").CurrentValue = true;
                _context.Add(item);
            }
            return await HistorySaved(patientId, list, "ذخیره شد");
        }

        /// <summary>The database only accepts the values in the lists, and dates must make sense.</summary>
        private void Check(object item)
        {
            void Listed(string field, string? value, IReadOnlyDictionary<string, string> list)
            {
                if (!string.IsNullOrEmpty(value) && !list.ContainsKey(value))
                {
                    ModelState.AddModelError(field, "یکی از گزینه‌ها را انتخاب کنید");
                }
            }
            switch (item)
            {
                case PatientAllergy a:
                    Listed(nameof(a.Severity), a.Severity, HistoryLists.Severities);
                    Listed(nameof(a.AllergenType), a.AllergenType, HistoryLists.AllergenTypes);
                    break;
                case PatientMedication m when m.EndDate < m.StartDate:
                    ModelState.AddModelError(nameof(m.EndDate), "تاریخ پایان پیش از تاریخ شروع است");
                    break;
                case PatientFamilyHistory f:
                    Listed(nameof(f.Relationship), f.Relationship, HistoryLists.Relationships);
                    Listed(nameof(f.ConditionType), f.ConditionType, HistoryLists.ConditionTypes);
                    f.DeceasedAge = f.IsDeceased ? f.DeceasedAge : null;
                    foreach (var (field, age) in new[] { (nameof(f.DiagnosisAge), f.DiagnosisAge), (nameof(f.DeceasedAge), f.DeceasedAge) })
                    {
                        if (age is < 0 or > 130)
                        {
                            ModelState.AddModelError(field, "سن درست نیست");
                        }
                    }
                    break;
            }
        }

        private async Task<IActionResult> HistorySaved(long patientId, string list, string message)
        {
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = message;
            return RedirectToAction(list, new { id = patientId });
        }

        private Task<Patient?> HistoryPatient(long id) => _context.Patients.AsNoTracking().FirstOrDefaultAsync(p => p.PatientId == id && !p.IsDeleted);
    }
}
