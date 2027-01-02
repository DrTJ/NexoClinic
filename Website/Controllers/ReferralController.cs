using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Authorization;
using RoyaClinic.Website.Models;
using RoyaClinic.Website.Services;

namespace RoyaClinic.Website.Controllers
{
    /// <summary>Sending a patient with documents to another clinic, and the inbox where they arrive.</summary>
    [Authorize(Policy = AuthorizationConstants.ClinicStaffPolicy)]
    public class ReferralController : Controller
    {
        private readonly ClinicDataContext _context;
        private readonly ClinicScope _scope;
        private readonly ReferralService _referrals;
        private readonly FileStorageService _files;

        public ReferralController(ClinicDataContext context, ClinicScope scope, ReferralService referrals, FileStorageService files)
        {
            _context = context;
            _scope = scope;
            _referrals = referrals;
            _files = files;
        }

        // GET: Referral
        public async Task<IActionResult> Index(bool sent = false) => View(new ReferralListViewModel
        {
            Sent = sent, Rows = await _referrals.List(sent),
            AcceptsReferrals = await _context.Clinics.Where(c => c.ClinicId == _scope.ClinicId).Select(c => (bool?)c.AcceptsReferrals).FirstOrDefaultAsync()
        });

        // POST: Referral/Settings
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = AuthorizationConstants.AdminOnlyPolicy)]
        public async Task<IActionResult> Settings(bool accepts)
        {
            if (await _context.Clinics.FirstOrDefaultAsync(c => c.ClinicId == _scope.ClinicId) is not { } clinic)
            {
                return NotFound();
            }
            clinic.AcceptsReferrals = accepts;
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = accepts ? "کلینیک شما در فهرست کلینیک‌ها دیده می‌شود" : "کلینیک شما دیگر در فهرست کلینیک‌ها نیست";
            return RedirectToAction(nameof(Index));
        }

        // GET: Referral/Send/5 - first the clinic, then the documents
        public async Task<IActionResult> Send(long id, int? to, string? q)
        {
            if (await FindPatient(id) is not { } patient)
            {
                return NotFound();
            }
            return to is int clinicId && await _referrals.FindClinic(clinicId) is { } clinic
                ? View(new SendReferralViewModel { Patient = patient, Clinic = clinic, Text = await _referrals.Summary(id), Attachments = await Choices(id) })
                : View(new SendReferralViewModel { Patient = patient, Search = q, Clinics = await _referrals.FindClinics(q) });
        }

        // POST: Referral/Send/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Send(long id, int to, long? employeeId, string? text, bool patientAgreed, long[] documents, List<IFormFile> files, int? documentTypeId)
        {
            var (sent, problem) = await _referrals.Send(id, to, employeeId, text, patientAgreed, new(documents, files, documentTypeId));
            if (problem != null)
            {
                TempData["ErrorMessage"] = problem;
                return await FindPatient(id) is { } patient && await _referrals.FindClinic(to) is { } clinic
                    ? View(new SendReferralViewModel { Patient = patient, Clinic = clinic, EmployeeId = employeeId, Text = text ?? "", Attachments = await Choices(id, documents, documentTypeId) })
                    : RedirectToAction(nameof(Index));
            }
            await _referrals.Tell(sent, Link(sent));
            TempData["SuccessMessage"] = "ارجاع فرستاده شد";
            return RedirectToAction(nameof(Details), new { id = sent });
        }

        // GET: Referral/Details/5
        public async Task<IActionResult> Details(long id) => _scope.ClinicId == null || await _referrals.Open(id) is not { } view ? NotFound() : View(new ReferralPageViewModel
        {
            View = view,
            Attachments = view.MyPatientId is long patient && view.Referral.Status == ReferralStatus.Accepted ? await Choices(patient) : null
        });

        // POST: Referral/Accept/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Accept(long id) => await Done(id, await _referrals.Accept(id), "بیمار و مدارک به کلینیک شما اضافه شد");

        // POST: Referral/Decline/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Decline(long id, string? reason) => await Done(id, await _referrals.Decline(id, reason), "پاسخ شما فرستاده شد");

        // POST: Referral/Withdraw/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Withdraw(long id) => await Done(id, await _referrals.Withdraw(id), "ارجاع پس گرفته شد. آن کلینیک دیگر آن را نمی‌بیند", tell: false);

        // POST: Referral/Write/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Write(long id, string? text, long[] documents, List<IFormFile> files, int? documentTypeId) =>
            await Done(id, await _referrals.Write(id, text, new(documents, files, documentTypeId)), "پیام فرستاده شد");

        // POST: Referral/AddFiles/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddFiles(long id) => await Done(id, await _referrals.AddFiles(id), "مدارک به پرونده بیمار اضافه شد", tell: false);

        // GET: Referral/File/5
        public async Task<IActionResult> File(long id)
        {
            var (document, refused) = _scope.ClinicId == null ? default : await _referrals.OpenFile(id);
            return refused ? Forbid()
                : document == null || _files.GetFileInfo(document.FileName) is not { Exists: true } stored ? NotFound()
                : PhysicalFile(stored.FullName, document.MimeType, document.OriginalFileName);
        }

        private async Task<IActionResult> Done(long id, string? problem, string message, bool tell = true)
        {
            TempData[problem == null ? "SuccessMessage" : "ErrorMessage"] = problem ?? message;
            if (problem == null && tell)
            {
                await _referrals.Tell(id, Link(id));
            }
            return RedirectToAction(nameof(Details), new { id });
        }

        private string Link(long id) => Url.Action(nameof(Details), "Referral", new { id }, Request.Scheme)!;

        private Task<Patient?> FindPatient(long id) => _context.Patients.AsNoTracking().FirstOrDefaultAsync(p => p.PatientId == id && !p.IsDeleted);

        private async Task<AttachmentsViewModel> Choices(long patientId, long[]? chosen = null, int? documentTypeId = null) => new()
        {
            Documents = await _context.PatientDocuments.AsNoTracking().Include(d => d.DocumentType).Where(d => d.PatientId == patientId && !d.IsDeleted).OrderByDescending(d => d.UploadedAt).ToListAsync(),
            Types = await _context.DocumentTypes.AsNoTracking().Where(t => t.IsActive).OrderBy(t => t.TypeName).ToListAsync(),
            Chosen = chosen ?? Array.Empty<long>(), DocumentTypeId = documentTypeId
        };
    }
}
