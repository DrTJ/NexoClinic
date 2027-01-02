using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Authorization;
using RoyaClinic.Website.Models;
using RoyaClinic.Website.Services;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace RoyaClinic.Website.Controllers
{
    [Authorize(Policy = AuthorizationConstants.ClinicStaffPolicy)]
    public class PatientDocumentController : Controller
    {
        private readonly ClinicDataContext _context;
        private readonly FileStorageService _fileStorageService;
        private readonly PermissionService _permissionService;

        public PatientDocumentController(
            ClinicDataContext context,
            FileStorageService fileStorageService,
            PermissionService permissionService)
        {
            _context = context;
            _fileStorageService = fileStorageService;
            _permissionService = permissionService;
        }

        // GET: PatientDocument/Index/5
        public async Task<IActionResult> Index(long patientId)
        {
            var patient = await _context.Patients
                .Include(p => p.Gender)
                .FirstOrDefaultAsync(p => p.PatientId == patientId);

            if (patient == null)
            {
                return NotFound();
            }

            var documents = await _context.PatientDocuments
                .Where(d => d.PatientId == patientId && !d.IsDeleted)
                .Include(d => d.DocumentType)
                .OrderByDescending(d => d.UploadedAt)
                .ToListAsync();

            // Documents name the account that uploaded them. Accounts and employees have different numbers.
            var uploaderIds = documents.Select(d => d.UploadedBy).Distinct().ToList();
            var names = (await _context.UserClaims
                .Where(c => uploaderIds.Contains(c.UserId) && (c.ClaimType == ClaimTypes.GivenName || c.ClaimType == ClaimTypes.Surname)).ToListAsync())
                .GroupBy(c => c.UserId).ToDictionary(g => g.Key, g => string.Join(" ", g.OrderBy(c => c.ClaimType == ClaimTypes.Surname).Select(c => c.ClaimValue)));

            var viewModel = new PatientDocumentListViewModel
            {
                PatientId = patientId,
                PatientName = $"{patient.FirstName} {patient.LastName}",
                Documents = documents.Select(d => new PatientDocumentViewModel
                {
                    PatientDocumentId = d.PatientDocumentId,
                    FileName = d.FileName,
                    OriginalFileName = d.OriginalFileName,
                    FileSize = d.FileSize,
                    MimeType = d.MimeType,
                    Description = d.Description,
                    Tags = d.Tags,
                    IsConfidential = d.IsConfidential,
                    DocumentTypeName = d.DocumentType.TypeName,
                    UploadedAt = d.UploadedAt,
                    UploadedByName = names.GetValueOrDefault(d.UploadedBy, "—"),
                    AccessCount = d.AccessCount
                }).ToList()
            };

            ViewBag.DocumentTypes = await _context.DocumentTypes
                .Where(dt => dt.IsActive)
                .OrderBy(dt => dt.TypeName)
                .ToListAsync();

            return View(viewModel);
        }

        // GET: PatientDocument/Upload/5
        public async Task<IActionResult> Upload(long patientId)
        {
            var patient = await _context.Patients.FindAsync(patientId);
            if (patient == null)
            {
                return NotFound();
            }

            ViewBag.PatientName = $"{patient.FirstName} {patient.LastName}";
            ViewBag.DocumentTypes = await _context.DocumentTypes
                .Where(dt => dt.IsActive)
                .OrderBy(dt => dt.TypeName)
                .ToListAsync();

            return View(new PatientDocumentUploadViewModel { PatientId = patientId });
        }

        // POST: PatientDocument/Upload
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upload(PatientDocumentUploadViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.PatientName = (await _context.Patients.FindAsync(model.PatientId))?.FirstName + " " +
                                     (await _context.Patients.FindAsync(model.PatientId))?.LastName;
                ViewBag.DocumentTypes = await _context.DocumentTypes
                    .Where(dt => dt.IsActive)
                    .OrderBy(dt => dt.TypeName)
                    .ToListAsync();
                return View(model);
            }

            try
            {
                var patient = await _context.Patients.FindAsync(model.PatientId);
                if (patient == null)
                {
                    ModelState.AddModelError("", "بیمار یافت نشد.");
                    return View(model);
                }

                if (model.File == null || model.File.Length == 0)
                {
                    ModelState.AddModelError("File", "فایل انتخاب نشده است.");
                    return View(model);
                }

                // Upload file using FileStorageService
                var uploadResult = await _fileStorageService.UploadFileAsync(
                    model.File,
                    model.PatientId,
                    model.DocumentTypeId,
                    model.Description,
                    model.Tags,
                    model.IsConfidential);

                if (!uploadResult.Succeeded)
                {
                    ModelState.AddModelError("", uploadResult.ErrorMessage ?? "خطا در آپلود فایل.");
                    return View(model);
                }

                // Get current user ID
                var userId = _permissionService.GetCurrentUserId() ?? 1; // Default admin user if not found

                // Save document record to database
                var document = new PatientDocument
                {
                    PatientId = model.PatientId,
                    DocumentTypeId = model.DocumentTypeId,
                    FileName = uploadResult.FileName!,
                    OriginalFileName = uploadResult.OriginalFileName!,
                    FilePath = uploadResult.FilePath!,
                    FileSize = uploadResult.FileSize,
                    MimeType = uploadResult.MimeType!,
                    Description = model.Description,
                    Tags = model.Tags,
                    IsConfidential = model.IsConfidential,
                    UploadedBy = userId,
                    UploadedAt = DateTime.UtcNow
                };

                _context.PatientDocuments.Add(document);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "فایل با موفقیت آپلود شد.";
                return RedirectToAction(nameof(Index), new { patientId = model.PatientId });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", $"خطا در آپلود فایل: {ex.Message}");
                ViewBag.PatientName = (await _context.Patients.FindAsync(model.PatientId))?.FirstName + " " +
                                     (await _context.Patients.FindAsync(model.PatientId))?.LastName;
                ViewBag.DocumentTypes = await _context.DocumentTypes
                    .Where(dt => dt.IsActive)
                    .OrderBy(dt => dt.TypeName)
                    .ToListAsync();
                return View(model);
            }
        }

        // GET: PatientDocument/Download/5
        public async Task<IActionResult> Download(long id)
        {
            var document = await _context.PatientDocuments
                .Include(d => d.Patient)
                .FirstOrDefaultAsync(d => d.PatientDocumentId == id && !d.IsDeleted);

            if (document == null)
            {
                return NotFound();
            }

            // Check confidentiality permissions
            if (document.IsConfidential && !_permissionService.IsMedicalStaffAsync().Result)
            {
                return Forbid();
            }

            // Update access count
            document.AccessCount++;
            document.LastAccessedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            // Return file
            var filePath = _fileStorageService.GetFileInfo(document.FileName)?.FullName;
            if (string.IsNullOrEmpty(filePath) || !System.IO.File.Exists(filePath))
            {
                return NotFound();
            }

            var fileBytes = await System.IO.File.ReadAllBytesAsync(filePath);
            return File(fileBytes, document.MimeType, document.OriginalFileName);
        }

        // GET: PatientDocument/Preview/5
        public async Task<IActionResult> Preview(long id)
        {
            var document = await _context.PatientDocuments
                .Include(d => d.Patient)
                .Include(d => d.DocumentType)
                .FirstOrDefaultAsync(d => d.PatientDocumentId == id && !d.IsDeleted);

            if (document == null)
            {
                return NotFound();
            }

            // Check confidentiality permissions
            if (document.IsConfidential && !_permissionService.IsMedicalStaffAsync().Result)
            {
                return Forbid();
            }

            // Only allow preview for certain file types
            var allowedPreviewTypes = new[] { "image/jpeg", "image/png", "image/gif", "application/pdf" };
            if (!allowedPreviewTypes.Contains(document.MimeType.ToLower()))
            {
                TempData["InfoMessage"] = "این نوع فایل قابل پیش‌نمایش نیست.";
                return RedirectToAction(nameof(Index), new { patientId = document.PatientId });
            }

            var viewModel = new PatientDocumentPreviewViewModel
            {
                PatientDocumentId = document.PatientDocumentId,
                OriginalFileName = document.OriginalFileName,
                FileSize = document.FileSize,
                MimeType = document.MimeType,
                Description = document.Description,
                DocumentTypeName = document.DocumentType.TypeName,
                UploadedAt = document.UploadedAt,
                FileUrl = Url.Action(nameof(Download), new { id = document.PatientDocumentId }) ?? ""
            };

            return View(viewModel);
        }

        // POST: PatientDocument/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var document = await _context.PatientDocuments.FindAsync(id);
            if (document == null)
            {
                return NotFound();
            }

            try
            {
                // Get current user ID
                var userId = _permissionService.GetCurrentUserId();
                if (userId.HasValue)
                {
                    // Soft delete the document
                    document.IsDeleted = true;
                    document.DeletedAt = DateTime.UtcNow;
                    document.DeletedBy = userId.Value;

                    await _context.SaveChangesAsync();

                    // Note: Physical file deletion could be done by a background service
                    // to avoid blocking the UI. For now, we keep the file but mark it as deleted.
                }

                TempData["SuccessMessage"] = "فایل با موفقیت حذف شد.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"خطا در حذف فایل: {ex.Message}";
            }

            return RedirectToAction(nameof(Index), new { patientId = document.PatientId });
        }

        // GET: PatientDocument/Details/5
        public async Task<IActionResult> Details(long id)
        {
            var document = await _context.PatientDocuments
                .Include(d => d.Patient)
                .Include(d => d.DocumentType)
                .FirstOrDefaultAsync(d => d.PatientDocumentId == id);

            if (document == null)
            {
                return NotFound();
            }

            // Check confidentiality permissions
            if (document.IsConfidential && !_permissionService.IsMedicalStaffAsync().Result)
            {
                return Forbid();
            }

            // Get employee names
            var uploadedByEmployee = await _context.Employees.FirstOrDefaultAsync(e => e.EmployeeId == document.UploadedBy);
            var deletedByEmployee = document.DeletedBy.HasValue
                ? await _context.Employees.FirstOrDefaultAsync(e => e.EmployeeId == document.DeletedBy.Value)
                : null;

            var viewModel = new PatientDocumentDetailViewModel
            {
                PatientDocumentId = document.PatientDocumentId,
                PatientId = document.PatientId,
                PatientName = $"{document.Patient.FirstName} {document.Patient.LastName}",
                DocumentTypeName = document.DocumentType.TypeName,
                FileName = document.FileName,
                OriginalFileName = document.OriginalFileName,
                FileSize = document.FileSize,
                MimeType = document.MimeType,
                Description = document.Description,
                Tags = document.Tags,
                IsConfidential = document.IsConfidential,
                UploadedAt = document.UploadedAt,
                UploadedByName = uploadedByEmployee != null ?
                    $"{uploadedByEmployee.FirstName} {uploadedByEmployee.LastName}" : "Unknown",
                LastAccessedAt = document.LastAccessedAt,
                AccessCount = document.AccessCount,
                IsDeleted = document.IsDeleted,
                DeletedAt = document.DeletedAt,
                DeletedByName = deletedByEmployee != null ?
                    $"{deletedByEmployee.FirstName} {deletedByEmployee.LastName}" : null
            };

            return View(viewModel);
        }
    }
}
