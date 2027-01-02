using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Models;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Authorization;
using System.Linq;
using System.Threading.Tasks;
using RoyaClinic.Website.Helpers;

namespace RoyaClinic.Website.Controllers
{
    [Authorize(Policy = AuthorizationConstants.MedicalStaffPolicy)]
    public class VisitController : Controller
    {
        private readonly ClinicDataContext _context;
        private readonly VisitService _visitService;
        private readonly BillingService _billingService;
        private readonly WorkflowService _workflowService;
        private readonly PriceService _prices;

        public VisitController(ClinicDataContext context, VisitService visitService, BillingService billingService, WorkflowService workflowService, PriceService prices)
        {
            _prices = prices;
            _context = context;
            _visitService = visitService;
            _billingService = billingService;
            _workflowService = workflowService;
        }

        // GET: Visit
        public async Task<IActionResult> Index(string? searchString, long? patientId, long? practitionerId, DateTime? startDate, DateTime? endDate, int? visitTypeId)
        {
            var visits = _context.Visits
                .Include(v => v.Patient)
                .Include(v => v.MainPractitioner)
                .Include(v => v.VisitType)
                .Include(v => v.Appointment)
                .AsQueryable();

            // Apply filters
            if (!string.IsNullOrEmpty(searchString))
            {
                visits = visits.Where(v =>
                    v.Patient.FirstName.Contains(searchString) ||
                    v.Patient.LastName.Contains(searchString) ||
                    v.Description.Contains(searchString));
            }

            if (patientId.HasValue)
            {
                visits = visits.Where(v => v.PatientId == patientId.Value);
            }

            if (practitionerId.HasValue)
            {
                visits = visits.Where(v => v.MainPractitionerId == practitionerId.Value);
            }

            if (startDate.HasValue)
            {
                visits = visits.Where(v => v.VisitDateTime.Date >= startDate.Value.Date);
            }

            if (endDate.HasValue)
            {
                visits = visits.Where(v => v.VisitDateTime.Date <= endDate.Value.Date);
            }

            if (visitTypeId.HasValue)
            {
                visits = visits.Where(v => v.VisitTypeId == visitTypeId.Value);
            }

            var visitViewModels = await visits
                .OrderByDescending(v => v.VisitDateTime)
                .Select(v => new VisitViewModel
                {
                    VisitId = v.VisitId,
                    PatientId = v.PatientId,
                    PatientName = $"{v.Patient.FirstName} {v.Patient.LastName}",
                    PractitionerId = v.MainPractitionerId,
                    PractitionerName = $"{v.MainPractitioner.FirstName} {v.MainPractitioner.LastName}",
                    AppointmentId = v.AppointmentId,
                    VisitTypeName = v.VisitType.TypeName,
                    VisitDateTime = v.VisitDateTime,
                    Description = v.Description,
                    ServicesReceivedSummary = v.ServicesReceivedSummary,
                    HasPrescription = !string.IsNullOrEmpty(v.PrescriptionCode)
                })
                .ToListAsync();

            // After the list is read: PostgreSQL allows one open query per connection.
            foreach (var visit in visitViewModels)
            {
                visit.VisitDuration = await _visitService.CalculateVisitDuration(visit.VisitId);
            }

            // ViewBag for filters
            ViewBag.SearchString = searchString;
            ViewBag.PatientId = patientId;
            ViewBag.PractitionerId = practitionerId;
            ViewBag.StartDate = startDate?.ToString("yyyy-MM-dd");
            ViewBag.EndDate = endDate?.ToString("yyyy-MM-dd");
            ViewBag.VisitTypeId = visitTypeId;

            ViewBag.Patients = await _context.Patients
                .Where(p => !p.IsDeleted)
                .Select(p => new { Value = p.PatientId, Text = $"{p.FirstName} {p.LastName}" })
                .ToListAsync();

            ViewBag.Practitioners = await _context.Employees
                .Where(e => e.IsActive && e.MainPositionId == EmployeePositions.Doctor_2) // Assuming 2 is doctor role
                .Select(e => new { Value = e.EmployeeId, Text = $"{e.FirstName} {e.LastName}" })
                .ToListAsync();

            ViewBag.VisitTypes = await _context.VisitTypes.ToListAsync();

            return View(visitViewModels);
        }

        // GET: Visit/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var visit = await _context.Visits
                .Include(v => v.Patient)
                .Include(v => v.MainPractitioner)
                .Include(v => v.VisitType)
                .Include(v => v.Appointment)
                .Include(v => v.PatientVisitServices)
                    .ThenInclude(pvs => pvs.Service)
                .FirstOrDefaultAsync(m => m.VisitId == id);

            if (visit == null)
            {
                return NotFound();
            }

            var prices = await _prices.Load(visit.PatientId);
            var viewModel = new VisitDetailsViewModel
            {
                VisitId = visit.VisitId,
                PatientId = visit.PatientId,
                PatientName = $"{visit.Patient.FirstName} {visit.Patient.LastName}",
                PractitionerId = visit.MainPractitionerId,
                PractitionerName = $"{visit.MainPractitioner.FirstName} {visit.MainPractitioner.LastName}",
                AppointmentId = visit.AppointmentId,
                VisitTypeName = visit.VisitType.TypeName,
                VisitDateTime = visit.VisitDateTime,
                IsCompleted = visit.VisitStatus == VisitService.Completed,
                Description = visit.Description,
                PrescriptionCode = visit.PrescriptionCode,
                PrescriptionDetails = visit.PrescriptionDetails,
                AdditionalNotes = visit.AdditionalNotes,
                ServicesReceivedSummary = visit.ServicesReceivedSummary,
                VisitDuration = await _visitService.CalculateVisitDuration(visit.VisitId),
                Services = visit.PatientVisitServices.Select(pvs => new VisitServiceViewModel
                {
                    ServiceId = pvs.ServiceId,
                    ServiceName = pvs.Service.Name,
                    Quantity = 1, // Default quantity since not tracked in PatientVisitService
                    UnitPrice = prices.Get(pvs.Service, visit.PatientId, visit.ClinicBranchId),
                    TotalPrice = prices.Get(pvs.Service, visit.PatientId, visit.ClinicBranchId),
                    Notes = pvs.Description
                }).ToList(),
                TotalCost = prices.Total(visit)
            };

            // Check if bill exists for this visit
            var existingBill = await _context.Bills.Include(b => b.BillStatus)
                .FirstOrDefaultAsync(b => b.VisitId == visit.VisitId || (visit.AppointmentId != null && b.AppointmentId == visit.AppointmentId));

            if (existingBill != null)
            {
                viewModel.BillId = existingBill.Id;
                viewModel.BillNumber = existingBill.BillNumber;
                viewModel.BillStatus = existingBill.BillStatus.StatusName;
            }

            // Get workflow actions for this visit
            var workflowActions = await _workflowService.GetVisitWorkflowActions(visit.VisitId);
            ViewBag.WorkflowActions = workflowActions;

            return View(viewModel);
        }

        // GET: Visit/Create
        public async Task<IActionResult> Create(long? appointmentId, long? patientId)
        {
            var model = new VisitCreateViewModel();

            // If creating from appointment
            if (appointmentId.HasValue)
            {
                var appointment = await _context.Appointments
                    .Include(a => a.Patient)
                    .Include(a => a.Employee)
                    .Include(a => a.Service)
                    .FirstOrDefaultAsync(a => a.AppointmentId == appointmentId.Value);

                if (appointment != null && appointment.AppointmentStatusId == Controllers.AppointmentStatus.Completed_2)
                {
                    model.AppointmentId = appointmentId;
                    model.PatientId = appointment.PatientId;
                    model.PractitionerId = appointment.EmployeeId;
                    model.VisitDateTime = appointment.StartTime;
                    model.Description = $"Visit created from appointment {appointmentId}";
                    model.VisitTypeId = (int)VisitTypeEnum.InitialConsultation;

                    // Pre-select the appointment's service
                    if (appointment.ServiceId > 0)
                    {
                        model.SelectedServiceIds = new List<long> { appointment.ServiceId };
                    }
                }
                else
                {
                    TempData["ErrorMessage"] = "Cannot create visit from non-completed appointment.";
                    return RedirectToAction("Details", "Appointment", new { id = appointmentId });
                }
            }
            else if (patientId.HasValue)
            {
                model.PatientId = patientId.Value;
                model.VisitDateTime = DateTime.Now;
                model.VisitTypeId = (int)VisitTypeEnum.FollowUp;
            }
            else
            {
                model.VisitDateTime = DateTime.Now;
                model.VisitTypeId = (int)VisitTypeEnum.InitialConsultation;
            }

            ViewBag.Patients = await _context.Patients
                .Where(p => !p.IsDeleted)
                .Select(p => new { Value = p.PatientId, Text = $"{p.FirstName} {p.LastName}" })
                .ToListAsync();

            ViewBag.Practitioners = await _context.Employees
                .Where(e => e.IsActive && e.MainPositionId == EmployeePositions.Doctor_2) // Assuming 2 is doctor role
                .Select(e => new { Value = e.EmployeeId, Text = $"{e.FirstName} {e.LastName}" })
                .ToListAsync();

            ViewBag.Services = await _context.Services
                .Where(s => s.IsActive)
                .Select(s => new { Value = s.ServiceId, Text = s.Name })
                .ToListAsync();

            ViewBag.VisitTypes = await _context.VisitTypes.ToListAsync();

            return View(model);
        }

        // POST: Visit/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(VisitCreateViewModel model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var currentUserId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

                    Visit visit;

                    // If creating from appointment, use the service method
                    if (model.AppointmentId.HasValue)
                    {
                        visit = await _visitService.CreateVisitFromAppointment(model.AppointmentId.Value, currentUserId);
                    }
                    else
                    {
                        // Create standalone visit
                        visit = new Visit
                        {
                            PatientId = model.PatientId,
                            MainPractitionerId = model.PractitionerId,
                            AppointmentId = null,
                            VisitTypeId = model.VisitTypeId,
                            VisitDateTime = model.VisitDateTime,
                            Description = model.Description ?? "",
                            PrescriptionCode = null,
                            PrescriptionDetails = "",
                            AdditionalNotes = "",
                            ServicesReceivedSummary = "",
                            Diagnosis = "",
                            Treatment = "",
                            VisitStatus = model.VisitDateTime <= DateTime.Now ? "Completed" : "Scheduled",
                            ClinicBranchId = await _context.Employees
                                .Where(e => e.EmployeeId == model.PractitionerId)
                                .Select(e => e.ClinicBranchId)
                                .FirstOrDefaultAsync(),
                            CreatedAt = DateTime.UtcNow,
                            CreatedBy = currentUserId
                        };

                        _context.Visits.Add(visit);
                        await _context.SaveChangesAsync();
                    }

                    // Add selected services
                    if (model.SelectedServiceIds != null && model.SelectedServiceIds.Any())
                    {
                        await _visitService.AddServicesToVisit(visit.VisitId, model.SelectedServiceIds, currentUserId);
                    }

                    TempData["SuccessMessage"] = "ویزیت ثبت شد.";
                    return RedirectToAction(nameof(Details), new { id = visit.VisitId });
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError(string.Empty, ex.Message);
                }
            }

            // Repopulate ViewBag on error
            ViewBag.Patients = await _context.Patients
                .Where(p => !p.IsDeleted)
                .Select(p => new { Value = p.PatientId, Text = $"{p.FirstName} {p.LastName}" })
                .ToListAsync();

            ViewBag.Practitioners = await _context.Employees
                .Where(e => e.IsActive && e.MainPositionId == EmployeePositions.Doctor_2)
                .Select(e => new { Value = e.EmployeeId, Text = $"{e.FirstName} {e.LastName}" })
                .ToListAsync();

            ViewBag.Services = await _context.Services
                .Where(s => s.IsActive)
                .Select(s => new { Value = s.ServiceId, Text = s.Name })
                .ToListAsync();

            ViewBag.VisitTypes = await _context.VisitTypes.ToListAsync();

            return View(model);
        }

        // GET: Visit/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var visit = await _context.Visits
                .Include(v => v.PatientVisitServices)
                .FirstOrDefaultAsync(v => v.VisitId == id);

            if (visit == null)
            {
                return NotFound();
            }

            var model = new VisitEditViewModel
            {
                VisitId = visit.VisitId,
                PatientId = visit.PatientId,
                PractitionerId = visit.MainPractitionerId,
                AppointmentId = visit.AppointmentId,
                VisitTypeId = visit.VisitTypeId,
                VisitDateTime = visit.VisitDateTime,
                Description = visit.Description,
                PrescriptionCode = visit.PrescriptionCode,
                PrescriptionDetails = visit.PrescriptionDetails,
                AdditionalNotes = visit.AdditionalNotes,
                SelectedServiceIds = visit.PatientVisitServices.Select(pvs => pvs.ServiceId).ToList()
            };

            ViewBag.Patients = await _context.Patients
                .Where(p => !p.IsDeleted)
                .Select(p => new { Value = p.PatientId, Text = $"{p.FirstName} {p.LastName}" })
                .ToListAsync();

            ViewBag.Practitioners = await _context.Employees
                .Where(e => e.IsActive && e.MainPositionId == EmployeePositions.Doctor_2)
                .Select(e => new { Value = e.EmployeeId, Text = $"{e.FirstName} {e.LastName}" })
                .ToListAsync();

            ViewBag.Services = await _context.Services
                .Where(s => s.IsActive)
                .Select(s => new { Value = s.ServiceId, Text = s.Name })
                .ToListAsync();

            ViewBag.VisitTypes = await _context.VisitTypes.ToListAsync();

            return View(model);
        }

        // POST: Visit/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, VisitEditViewModel model)
        {
            if (id != model.VisitId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var currentUserId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

                    // Update visit details
                    await _visitService.UpdateVisitDetails(
                        model.VisitId,
                        model.Description,
                        model.PrescriptionCode,
                        model.PrescriptionDetails,
                        model.AdditionalNotes,
                        model.VisitTypeId,
                        currentUserId,
                        model.VisitDateTime);

                    // Update services - remove existing and add new ones
                    var existingServices = await _context.PatientVisitServices
                        .Where(pvs => pvs.VisitId == model.VisitId)
                        .ToListAsync();

                    _context.PatientVisitServices.RemoveRange(existingServices);
                    await _context.SaveChangesAsync();

                    if (model.SelectedServiceIds != null && model.SelectedServiceIds.Any())
                    {
                        await _visitService.AddServicesToVisit(model.VisitId, model.SelectedServiceIds, currentUserId);
                    }

                    TempData["SuccessMessage"] = "ویزیت ذخیره شد.";
                    return RedirectToAction(nameof(Details), new { id = model.VisitId });
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!VisitExists(model.VisitId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
            }

            // Repopulate ViewBag on error
            ViewBag.Patients = await _context.Patients
                .Where(p => !p.IsDeleted)
                .Select(p => new { Value = p.PatientId, Text = $"{p.FirstName} {p.LastName}" })
                .ToListAsync();

            ViewBag.Practitioners = await _context.Employees
                .Where(e => e.IsActive && e.MainPositionId == EmployeePositions.Doctor_2)
                .Select(e => new { Value = e.EmployeeId, Text = $"{e.FirstName} {e.LastName}" })
                .ToListAsync();

            ViewBag.Services = await _context.Services
                .Where(s => s.IsActive)
                .Select(s => new { Value = s.ServiceId, Text = s.Name })
                .ToListAsync();

            ViewBag.VisitTypes = await _context.VisitTypes.ToListAsync();

            return View(model);
        }

        // POST: Visit/Complete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Complete(long id)
        {
            var visit = await _context.Visits.FirstOrDefaultAsync(v => v.VisitId == id);
            if (visit == null)
            {
                return NotFound();
            }
            if (visit.VisitStatus != VisitService.Completed)
            {
                visit.VisitStatus = VisitService.Completed;
                // A patient who came earlier than planned was here today, and not in the future.
                if (visit.VisitDateTime > DateTime.Now)
                {
                    visit.VisitDateTime = DateTime.Now;
                }
                (visit.UpdatedAt, visit.UpdatedBy) = (DateTime.UtcNow, long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!));
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "ویزیت تکمیل شد. حالا می‌توانید صورتحساب صادر کنید.";
            }
            return RedirectToAction(nameof(Details), new { id });
        }

        // POST: Visit/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var visit = await _context.Visits
                .Include(v => v.PatientVisitServices)
                .FirstOrDefaultAsync(v => v.VisitId == id);

            if (visit != null && await _context.Bills.AnyAsync(b => b.VisitId == id))
            {
                TempData["ErrorMessage"] = "این ویزیت صورتحساب دارد و حذف نمی‌شود.";
                return RedirectToAction(nameof(Details), new { id });
            }

            if (visit != null)
            {
                // Remove associated services first
                _context.PatientVisitServices.RemoveRange(visit.PatientVisitServices);

                // Remove the visit
                _context.Visits.Remove(visit);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "ویزیت حذف شد.";
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: Visit/PatientHistory/5
        public async Task<IActionResult> PatientHistory(long? patientId)
        {
            if (patientId == null)
            {
                return NotFound();
            }

            var patient = await _context.Patients.FindAsync(patientId);
            if (patient == null)
            {
                return NotFound();
            }

            var visits = await _context.Visits
                .Where(v => v.PatientId == patientId)
                .Include(v => v.MainPractitioner)
                .Include(v => v.VisitType)
                .Include(v => v.PatientVisitServices)
                    .ThenInclude(pvs => pvs.Service)
                .OrderByDescending(v => v.VisitDateTime)
                .ToListAsync();

            var statistics = await _visitService.GetPatientVisitStatistics(patientId.Value);

            var prices = await _prices.Load(patientId.Value);
            var viewModel = new PatientVisitHistoryViewModel
            {
                PatientId = patient.PatientId,
                PatientName = $"{patient.FirstName} {patient.LastName}",
                TotalVisits = statistics.TotalVisits,
                TotalSpent = statistics.TotalSpent,
                LastVisitDate = statistics.LastVisitDate,
                AverageVisitDuration = statistics.AverageVisitDuration,
                Visits = visits.Select(v => new VisitHistoryItemViewModel
                {
                    VisitId = v.VisitId,
                    VisitDateTime = v.VisitDateTime,
                    PractitionerName = $"{v.MainPractitioner.FirstName} {v.MainPractitioner.LastName}",
                    VisitTypeName = v.VisitType.TypeName,
                    Description = v.Description,
                    ServicesCount = v.PatientVisitServices.Count,
                    TotalCost = prices.Total(v),
                    HasPrescription = !string.IsNullOrEmpty(v.PrescriptionCode)
                }).ToList()
            };

            return View(viewModel);
        }

        // POST: Visit/CreateFromAppointment
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateFromAppointment(long appointmentId)
        {
            try
            {
                var currentUserId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
                var visit = await _visitService.CreateVisitFromAppointment(appointmentId, currentUserId);

                TempData["SuccessMessage"] = $"Visit {visit.VisitId} created from appointment successfully.";
                return RedirectToAction(nameof(Details), new { id = visit.VisitId });
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction("Details", "Appointment", new { id = appointmentId });
            }
        }

        // POST: Visit/GenerateBill
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GenerateBill(long visitId)
        {
            try
            {
                var currentUserId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
                var result = await _workflowService.GenerateBillFromVisit(visitId, currentUserId);

                if (result.IsSuccess)
                {
                    TempData["SuccessMessage"] = result.Message;
                    return RedirectToAction("Details", "Bill", new { id = result.Data!.BillId });
                }
                else
                {
                    TempData["ErrorMessage"] = result.ErrorMessage;
                    return RedirectToAction(nameof(Details), new { id = visitId });
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction(nameof(Details), new { id = visitId });
            }
        }

        private bool VisitExists(long id)
        {
            return _context.Visits.Any(e => e.VisitId == id);
        }
    }
}