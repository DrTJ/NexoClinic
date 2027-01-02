using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Authorization;
using RoyaClinic.Website.Services;

namespace RoyaClinic.Website.Controllers
{
    [Authorize(Policy = AuthorizationConstants.ClinicStaffPolicy)]
    public class PatientController : Controller
    {
        private readonly ClinicDataContext _context;
        private readonly MedicalHistoryService _medicalHistoryService;
        private readonly ExportService _exportService;
        private readonly ClinicBranchService _clinicBranchService;
        private readonly PatientRegistry _registry;

        public PatientController(ClinicDataContext context, MedicalHistoryService medicalHistoryService, ExportService exportService, ClinicBranchService clinicBranchService, PatientRegistry registry)
        {
            _registry = registry;
            _context = context;
            _medicalHistoryService = medicalHistoryService;
            _exportService = exportService;
            _clinicBranchService = clinicBranchService;
        }

        // GET: Patient
        public async Task<IActionResult> Index()
        {
            return View(await _context.Patients
                .Include(p => p.Gender)
                .Include(p => p.Insurance)
                .Include(p => p.ComplementaryInsurance)
                .Where(p => !p.IsDeleted)
                .ToListAsync());
        }

        // GET: Patient/Export
        public async Task<IActionResult> Export(string format = "excel", DateTime? startDate = null, DateTime? endDate = null)
        {
            try
            {
                var fileName = $"patients_{DateTime.Now:yyyyMMdd_HHmmss}";
                byte[] fileBytes;

                switch (format.ToLower())
                {
                    case "excel":
                        fileBytes = await _exportService.ExportPatientsToExcel(startDate, endDate);
                        fileName += ".xlsx";
                        return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);

                    case "csv":
                        var patientsQuery = _context.Patients
                            .Include(p => p.Gender)
                            .Include(p => p.City)
                            .Include(p => p.State)
                            .Include(p => p.Insurance)
                                .ThenInclude(i => i.InsuranceType)
                            .Where(p => !p.IsDeleted);

                        if (startDate.HasValue)
                            patientsQuery = patientsQuery.Where(p => p.CreatedAt >= startDate.Value);
                        if (endDate.HasValue)
                            patientsQuery = patientsQuery.Where(p => p.CreatedAt <= endDate.Value);

                        var headers = new[] { "ID", "First Name", "Last Name", "Phone", "Email", "Date of Birth", "Gender", "Address", "Insurance", "Registration Date", "Active" };
                        fileBytes = await _exportService.ExportToCsv(patientsQuery, headers, p =>
                            new object[] {
                                p.PatientId,
                                p.FirstName,
                                p.LastName,
                                p.Phone,
                                p.Email,
                                p.DateOfBirth.ToString("yyyy-MM-dd"),
                                p.Gender?.GenderName,
                                $"{p.Address}, {p.City?.CityName}, {p.State?.StateName}",
                                p.Insurance?.InsuranceType?.InsuranceTypeTitle,
                                p.CreatedAt.ToString("yyyy-MM-dd"),
                                !p.IsDeleted
                            });
                        fileName += ".csv";
                        return File(fileBytes, "text/csv", fileName);

                    case "pdf":
                        patientsQuery = _context.Patients
                            .Include(p => p.Gender)
                            .Include(p => p.Insurance)
                                .ThenInclude(i => i.InsuranceType)
                            .Where(p => !p.IsDeleted);

                        if (startDate.HasValue)
                            patientsQuery = patientsQuery.Where(p => p.CreatedAt >= startDate.Value);
                        if (endDate.HasValue)
                            patientsQuery = patientsQuery.Where(p => p.CreatedAt <= endDate.Value);

                        headers = new[] { "ID", "Name", "Phone", "Email", "Gender", "Insurance", "Registration" };
                        fileBytes = await _exportService.ExportToPdf(patientsQuery, "Patient List", headers, p =>
                            new object[] {
                                p.PatientId,
                                $"{p.FirstName} {p.LastName}",
                                p.Phone,
                                p.Email ?? "",
                                p.Gender?.GenderName ?? "",
                                p.Insurance?.InsuranceType?.InsuranceTypeTitle ?? "",
                                p.CreatedAt.ToString("yyyy-MM-dd")
                            });
                        fileName += ".pdf";
                        return File(fileBytes, "application/pdf", fileName);

                    default:
                        return BadRequest("Invalid export format. Supported formats: excel, csv, pdf");
                }
            }
            catch (Exception ex)
            {
                // Log the error
                return StatusCode(500, "Error generating export file: " + ex.Message);
            }
        }

        // GET: Patient/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var patient = await _context.Patients
                .Include(p => p.City)
                .Include(p => p.State)
                .Include(p => p.Gender)
                .Include(p => p.Insurance)
                .Include(p => p.ComplementaryInsurance)
                .FirstOrDefaultAsync(m => m.PatientId == id && !m.IsDeleted);
            if (patient == null)
            {
                return NotFound();
            }

            return View(patient);
        }


        // GET: Patient/Create
        public IActionResult Create()
        {
            LoadLists();
            return View();
        }

        // POST: Patient/Lookup
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Lookup(Patient patient, IdentityType identityType)
        {
            var result = await _registry.Lookup(identityType, patient.NationalCode);
            if (result.Status == RegistryStatus.AlreadyHere)
            {
                TempData["ErrorMessage"] = result.Message;
                return RedirectToAction(nameof(Edit), new { id = result.Patient!.PatientId });
            }
            // Only the number was asked about, so the empty fields are not mistakes yet.
            ModelState.Clear();
            return ShowResult(nameof(Create), patient, identityType, result);
        }

        private IActionResult ShowResult(string view, Patient patient, IdentityType identityType, RegistryResult result)
        {
            if (result.Status == RegistryStatus.Review)
            {
                PatientRegistry.Fill(patient, result.Person!);
                // The form would otherwise show what was typed.
                ModelState.Clear();
                ViewBag.Reviewed = true;
            }
            else if (result.Status is RegistryStatus.InvalidNumber or RegistryStatus.AlreadyHere)
            {
                ModelState.AddModelError(nameof(Patient.NationalCode), result.Message);
            }
            if (patient.FirstVisitDate == default)
            {
                patient.FirstVisitDate = DateTime.Now;
                ModelState.Remove(nameof(Patient.FirstVisitDate));
            }
            ViewBag.RegistryMessage = result.Message;
            ViewBag.IdentityType = identityType;
            LoadLists(view == nameof(Edit) ? patient.StateId : null);
            return View(view, patient);
        }

        private void LoadLists(int? stateId = null)
        {
            ViewBag.Cities = _context.Cities.Where(c => stateId == null || stateId == 0 || c.StateId == stateId).OrderBy(c => c.CityName).ToList();
            ViewBag.States = _context.States.OrderBy(s => s.StateName).ToList();
            ViewBag.Genders = _context.Genders.ToList();
            ViewBag.Insurances = _context.Insurances.Where(i => i.IsActive && !i.IsDeleted && i.InsuranceTypeId == 1).OrderBy(i => i.InsuranceName).ToList();
            ViewBag.ComplementaryInsurances = _context.Insurances.Where(i => i.IsActive && !i.IsDeleted && i.InsuranceTypeId == 2).OrderBy(i => i.InsuranceName).ToList();
        }

        // POST: Patient/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("PatientCode,NationalCode,FirstName,LastName,Email,Phone,DateOfBirth,DateOfBirthShamsi,Address,Address2,CityId,StateId,PostalCode,Notes,MedicalHistory,EmergencyContact,EmergencyPhone,FatherName,InsuranceNumber,GenderId,InsuranceId,ComplementaryInsuranceId,FirstVisitDate,CreatedBy")] Patient patient, IdentityType identityType = IdentityType.NationalCode, bool reviewed = false)
        {
            // A patient without a number is registered in this clinic only.
            ModelState.Remove(nameof(Patient.NationalCode));
            if (ModelState.IsValid)
            {
                patient.CreatedAt = DateTime.UtcNow;
                if (patient.FirstVisitDate == default(DateTime))
                {
                    patient.FirstVisitDate = DateTime.UtcNow;
                }
                var result = await _registry.Save(patient, identityType, reviewed);
                if (result.Status != RegistryStatus.Ok)
                {
                    return ShowResult(nameof(Create), patient, identityType, result);
                }
                TempData["SuccessMessage"] = $"بیمار {patient.FirstName} {patient.LastName} با موفقیت ایجاد شد.";
                return RedirectToAction(nameof(Index));
            }
            
            LoadLists();
            return View(patient);
        }


        // GET: Patient/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var patient = await _context.Patients.FirstOrDefaultAsync(p => p.PatientId == id && !p.IsDeleted);
            if (patient == null)
            {
                return NotFound();
            }
            
            LoadLists(patient.StateId);
            ViewBag.IdentityType = (await _context.People.FindAsync(patient.PersonId))?.IdentityType;
            return View(patient);
        }

        // POST: Patient/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, Patient patient, IdentityType identityType = IdentityType.NationalCode, bool reviewed = false)
        {
            ModelState.Remove(nameof(Patient.NationalCode));
            // The registration is found by its number. The form does not choose it.
            patient.PersonId = null;
            ViewBag.IdentityType = identityType;
            if (id != patient.PatientId)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                LoadLists();
                return View(patient);
            }

            try
            {
                var item = _context.Patients.FirstOrDefault(w => w.PatientId == id && !w.IsDeleted);
                if (item == null)
                {
                    return NotFound();
                }

                item.PatientCode = patient.PatientCode;
                item.NationalCode = patient.NationalCode;
                item.FirstName = patient.FirstName;
                item.LastName = patient.LastName;
                item.Email = patient.Email;
                item.Phone = patient.Phone;
                item.DateOfBirth = patient.DateOfBirth;
                item.DateOfBirthShamsi = patient.DateOfBirthShamsi;
                item.Address = patient.Address;
                item.Address2 = patient.Address2;
                item.CityId = patient.CityId;
                item.StateId = patient.StateId;
                item.PostalCode = patient.PostalCode;
                item.Notes = patient.Notes;
                item.MedicalHistory = patient.MedicalHistory;
                item.EmergencyContact = patient.EmergencyContact;
                item.EmergencyPhone = patient.EmergencyPhone;
                item.FatherName = patient.FatherName;
                item.InsuranceNumber = patient.InsuranceNumber;
                item.GenderId = patient.GenderId;
                item.InsuranceId = patient.InsuranceId;
                item.ComplementaryInsuranceId = patient.ComplementaryInsuranceId;
                item.FirstVisitDate = patient.FirstVisitDate;
                item.UpdatedBy = patient.UpdatedBy;
                item.UpdatedAt = DateTime.UtcNow;

                var result = await _registry.Save(item, identityType, reviewed);
                if (result.Status != RegistryStatus.Ok)
                {
                    _context.ChangeTracker.Clear();
                    return ShowResult(nameof(Edit), patient, identityType, result);
                }
                TempData["SuccessMessage"] = $"بیمار {patient.FirstName} {patient.LastName} با موفقیت ویرایش شد.";
            }
            catch (Exception ex) when (ex is not ClinicBoundaryException)
            {
                if (!PatientExists(patient.PatientId))
                {
                    return NotFound();
                }

                TempData["ErrorMessage"] = "خطایی در ویرایش بیمار رخ داد.";
                return BadRequest("Something went wrong.");
            }

            return RedirectToAction(nameof(Index));
        }


        // POST: Patient/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(long id)
        {
            try
            {
                var patient = await _context.Patients.FindAsync(id);
                if (patient != null && !patient.IsDeleted)
                {
                    // Soft delete - mark as deleted instead of removing from database
                    patient.IsDeleted = true;
                    patient.DeletedAt = DateTime.UtcNow;
                    // TODO: Set DeletedBy to current user ID when authentication is implemented
                    // patient.DeletedBy = GetCurrentUserId();
                    
                    _context.Update(patient);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = $"بیمار {patient.FirstName} {patient.LastName} با موفقیت حذف شد.";
                }
                else
                {
                    TempData["ErrorMessage"] = "بیمار مورد نظر یافت نشد.";
                }
            }
            catch (Exception)
            {
                TempData["ErrorMessage"] = "خطایی در حذف بیمار رخ داد.";
                // Log the exception if you have logging configured
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: Patient/GetCitiesByState
        [HttpGet]
        public IActionResult GetCitiesByState(int stateId)
        {
            var cities = _context.Cities
                .Where(c => c.StateId == stateId)
                .OrderBy(c => c.CityName)
                .Select(c => new { c.CityId, c.CityName })
                .ToList();

            return Json(cities);
        }

        // GET: Patient/MedicalHistory/5
        public async Task<IActionResult> MedicalHistory(int id)
        {
            var patient = await _context.Patients
                .FirstOrDefaultAsync(p => p.PatientId == id && !p.IsDeleted);

            if (patient == null)
            {
                return NotFound();
            }

            var timeline = await _medicalHistoryService.GetPatientTimeline(id);
            var frequencyStats = await _medicalHistoryService.GetVisitFrequencyStats(id);
            var treatmentProgress = await _medicalHistoryService.GetTreatmentProgress(id);

            ViewData["Patient"] = patient;
            ViewData["Timeline"] = timeline;
            ViewData["FrequencyStats"] = frequencyStats;
            ViewData["TreatmentProgress"] = treatmentProgress;

            return View();
        }

        // GET: Patient/Allergies/5
        public async Task<IActionResult> Allergies(int id)
        {
            var patient = await _context.Patients
                .FirstOrDefaultAsync(p => p.PatientId == id && !p.IsDeleted);

            if (patient == null)
            {
                return NotFound();
            }

            var allergies = await _context.PatientAllergies
                .Where(a => a.PatientId == id)
                .OrderByDescending(a => a.CreatedAt)
                .ToListAsync();

            ViewData["Patient"] = patient;
            return View(allergies);
        }

        // GET: Patient/CreateAllergy/5
        public async Task<IActionResult> CreateAllergy(int id)
        {
            var patient = await _context.Patients
                .FirstOrDefaultAsync(p => p.PatientId == id && !p.IsDeleted);

            if (patient == null)
            {
                return NotFound();
            }

            ViewData["Patient"] = patient;
            return View(new PatientAllergy { PatientId = id });
        }

        // POST: Patient/CreateAllergy/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateAllergy(int id, PatientAllergy allergy)
        {
            if (id != allergy.PatientId)
            {
                return NotFound();
            }

            var patient = await _context.Patients
                .FirstOrDefaultAsync(p => p.PatientId == id && !p.IsDeleted);

            if (patient == null)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                allergy.CreatedAt = DateTime.UtcNow;
                allergy.CreatedBy = (long)(int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "1"));

                _context.Add(allergy);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Allergy record created successfully.";
                return RedirectToAction("Allergies", new { id });
            }

            ViewData["Patient"] = patient;
            return View(allergy);
        }

        // GET: Patient/EditAllergy/5
        public async Task<IActionResult> EditAllergy(int id)
        {
            var allergy = await _context.PatientAllergies
                .Include(a => a.Patient)
                .FirstOrDefaultAsync(a => a.PatientAllergyId == id);

            if (allergy == null)
            {
                return NotFound();
            }

            return View(allergy);
        }

        // POST: Patient/EditAllergy/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditAllergy(int id, PatientAllergy allergy)
        {
            if (id != allergy.PatientAllergyId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    allergy.UpdatedAt = DateTime.UtcNow;
                    allergy.UpdatedBy = long.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "1");

                    _context.Update(allergy);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Allergy record updated successfully.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!AllergyExists(allergy.PatientAllergyId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction("Allergies", new { id = allergy.PatientId });
            }
            return View(allergy);
        }

        // POST: Patient/DeleteAllergy/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAllergy(int id)
        {
            var allergy = await _context.PatientAllergies.FindAsync(id);
            if (allergy != null)
            {
                allergy.IsActive = false;
                allergy.UpdatedAt = DateTime.UtcNow;
                allergy.UpdatedBy = long.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "1");

                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Allergy record deactivated successfully.";
            }

            return RedirectToAction("Allergies", new { id = allergy?.PatientId });
        }

        // GET: Patient/Medications/5
        public async Task<IActionResult> Medications(int id)
        {
            var patient = await _context.Patients
                .FirstOrDefaultAsync(p => p.PatientId == id && !p.IsDeleted);

            if (patient == null)
            {
                return NotFound();
            }

            var medications = await _context.PatientMedications
                .Where(m => m.PatientId == id)
                .OrderByDescending(m => m.StartDate)
                .ToListAsync();

            ViewData["Patient"] = patient;
            return View(medications);
        }

        // GET: Patient/CreateMedication/5
        public async Task<IActionResult> CreateMedication(int id)
        {
            var patient = await _context.Patients
                .FirstOrDefaultAsync(p => p.PatientId == id && !p.IsDeleted);

            if (patient == null)
            {
                return NotFound();
            }

            ViewData["Patient"] = patient;
            return View(new PatientMedication { PatientId = id });
        }

        // POST: Patient/CreateMedication/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateMedication(int id, PatientMedication medication)
        {
            if (id != medication.PatientId)
            {
                return NotFound();
            }

            var patient = await _context.Patients
                .FirstOrDefaultAsync(p => p.PatientId == id && !p.IsDeleted);

            if (patient == null)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                medication.CreatedAt = DateTime.UtcNow;
                medication.CreatedBy = long.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "1");

                _context.Add(medication);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Medication record created successfully.";
                return RedirectToAction("Medications", new { id });
            }

            ViewData["Patient"] = patient;
            return View(medication);
        }

        // GET: Patient/EditMedication/5
        public async Task<IActionResult> EditMedication(int id)
        {
            var medication = await _context.PatientMedications
                .Include(m => m.Patient)
                .FirstOrDefaultAsync(m => m.PatientMedicationId == id);

            if (medication == null)
            {
                return NotFound();
            }

            return View(medication);
        }

        // POST: Patient/EditMedication/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditMedication(int id, PatientMedication medication)
        {
            if (id != medication.PatientMedicationId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    medication.UpdatedAt = DateTime.UtcNow;
                    medication.UpdatedBy = long.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "1");

                    _context.Update(medication);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Medication record updated successfully.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!MedicationExists(medication.PatientMedicationId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction("Medications", new { id = medication.PatientId });
            }
            return View(medication);
        }

        // POST: Patient/DeleteMedication/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteMedication(int id)
        {
            var medication = await _context.PatientMedications.FindAsync(id);
            if (medication != null)
            {
                medication.IsActive = false;
                medication.EndDate = DateOnly.FromDateTime(DateTime.Today);
                medication.UpdatedAt = DateTime.UtcNow;
                medication.UpdatedBy = long.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "1");

                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Medication record deactivated successfully.";
            }

            return RedirectToAction("Medications", new { id = medication?.PatientId });
        }

        // GET: Patient/FamilyHistory/5
        public async Task<IActionResult> FamilyHistory(int id)
        {
            var patient = await _context.Patients
                .FirstOrDefaultAsync(p => p.PatientId == id && !p.IsDeleted);

            if (patient == null)
            {
                return NotFound();
            }

            var familyHistory = await _context.PatientFamilyHistories
                .Where(f => f.PatientId == id)
                .OrderByDescending(f => f.CreatedAt)
                .ToListAsync();

            ViewData["Patient"] = patient;
            return View(familyHistory);
        }

        // GET: Patient/CreateFamilyHistory/5
        public async Task<IActionResult> CreateFamilyHistory(int id)
        {
            var patient = await _context.Patients
                .FirstOrDefaultAsync(p => p.PatientId == id && !p.IsDeleted);

            if (patient == null)
            {
                return NotFound();
            }

            ViewData["Patient"] = patient;
            return View(new PatientFamilyHistory { PatientId = id });
        }

        // POST: Patient/CreateFamilyHistory/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateFamilyHistory(int id, PatientFamilyHistory familyHistory)
        {
            if (id != familyHistory.PatientId)
            {
                return NotFound();
            }

            var patient = await _context.Patients
                .FirstOrDefaultAsync(p => p.PatientId == id && !p.IsDeleted);

            if (patient == null)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                familyHistory.CreatedAt = DateTime.UtcNow;
                familyHistory.CreatedBy = long.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "1");

                _context.Add(familyHistory);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Family history record created successfully.";
                return RedirectToAction("FamilyHistory", new { id });
            }

            ViewData["Patient"] = patient;
            return View(familyHistory);
        }

        // GET: Patient/EditFamilyHistory/5
        public async Task<IActionResult> EditFamilyHistory(int id)
        {
            var familyHistory = await _context.PatientFamilyHistories
                .Include(f => f.Patient)
                .FirstOrDefaultAsync(f => f.PatientFamilyHistoryId == id);

            if (familyHistory == null)
            {
                return NotFound();
            }

            return View(familyHistory);
        }

        // POST: Patient/EditFamilyHistory/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditFamilyHistory(int id, PatientFamilyHistory familyHistory)
        {
            if (id != familyHistory.PatientFamilyHistoryId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    familyHistory.UpdatedAt = DateTime.UtcNow;
                    familyHistory.UpdatedBy = long.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "1");

                    _context.Update(familyHistory);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Family history record updated successfully.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!FamilyHistoryExists(familyHistory.PatientFamilyHistoryId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction("FamilyHistory", new { id = familyHistory.PatientId });
            }
            return View(familyHistory);
        }

        // POST: Patient/DeleteFamilyHistory/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteFamilyHistory(int id)
        {
            var familyHistory = await _context.PatientFamilyHistories.FindAsync(id);
            if (familyHistory != null)
            {
                familyHistory.IsActive = false;
                familyHistory.UpdatedAt = DateTime.UtcNow;
                familyHistory.UpdatedBy = long.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "1");

                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Family history record deactivated successfully.";
            }

            return RedirectToAction("FamilyHistory", new { id = familyHistory?.PatientId });
        }

        private bool AllergyExists(int id)
        {
            return _context.PatientAllergies.Any(e => e.PatientAllergyId == id);
        }

        private bool MedicationExists(int id)
        {
            return _context.PatientMedications.Any(e => e.PatientMedicationId == id);
        }

        private bool FamilyHistoryExists(int id)
        {
            return _context.PatientFamilyHistories.Any(e => e.PatientFamilyHistoryId == id);
        }

        private bool PatientExists(long id)
        {
            return _context.Patients.Any(e => e.PatientId == id && !e.IsDeleted);
        }
    }
}
