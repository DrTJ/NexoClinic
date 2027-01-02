using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Authorization;
using RoyaClinic.Website.Services;

namespace RoyaClinic.Website.Controllers
{
    [Authorize(Policy = AuthorizationConstants.ClinicStaffPolicy)]
    public partial class PatientController : Controller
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
                .Include(p => p.PatientDocuments.Where(d => !d.IsDeleted).OrderByDescending(d => d.UploadedAt)).ThenInclude(d => d.DocumentType)
                .FirstOrDefaultAsync(m => m.PatientId == id && !m.IsDeleted);
            if (patient == null)
            {
                return NotFound();
            }

            ViewBag.History = await _medicalHistoryService.Load(patient.PatientId);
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
            ViewBag.ComplementaryInsurances = _context.ComplementaryInsurances.Where(i => i.IsActive && !i.IsDeleted).OrderBy(i => i.InsuranceName).ToList();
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
                // The form says what the number is used for.
                patient.CheckedPhone = patient.Phone;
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
                if (item.Phone != patient.Phone)
                {
                    item.CheckedPhone = patient.Phone;
                }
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


        // POST: Patient/ConfirmPhone/5
        // The clinic asked the patient, and the number is the patient's own.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmPhone(long id, string? phone)
        {
            var patient = await _context.Patients.FirstOrDefaultAsync(p => p.PatientId == id && !p.IsDeleted);
            if (patient == null)
            {
                return NotFound();
            }
            // Only the number that was on the screen. It could have changed again.
            if (phone == patient.Phone)
            {
                patient.CheckedPhone = patient.Phone;
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "شماره تلفن تأیید شد";
            }
            else
            {
                TempData["ErrorMessage"] = "شماره دوباره تغییر کرده است. آن را بررسی کنید";
            }
            return RedirectToAction(nameof(Details), new { id });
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

        private bool PatientExists(long id)
        {
            return _context.Patients.Any(e => e.PatientId == id && !e.IsDeleted);
        }
    }
}
