using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Authorization;

namespace RoyaClinic.Website.Controllers
{
    [Authorize(Policy = AuthorizationConstants.AdminOnlyPolicy)]
    public class ImportController : Controller
    {
        private readonly ImportService _importService;

        public ImportController(ImportService importService)
        {
            _importService = importService;
        }

        // GET: Import
        public IActionResult Index()
        {
            return View();
        }

        // POST: Import/PreviewPatients
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PreviewPatients(IFormFile csvFile)
        {
            if (csvFile == null || csvFile.Length == 0)
            {
                TempData["ErrorMessage"] = "Please select a CSV file to upload.";
                return RedirectToAction(nameof(Index));
            }

            if (!csvFile.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            {
                TempData["ErrorMessage"] = "Please upload a valid CSV file.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                using var stream = csvFile.OpenReadStream();
                var result = await _importService.ImportPatientsFromCsv(stream, validateOnly: true);

                ViewBag.ImportType = "Patients";
                ViewBag.FileName = csvFile.FileName;
                return View("Preview", result);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error processing file: {ex.Message}";
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: Import/ImportPatients
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ImportPatients(IFormFile csvFile)
        {
            if (csvFile == null || csvFile.Length == 0)
            {
                TempData["ErrorMessage"] = "Please select a CSV file to upload.";
                return RedirectToAction(nameof(Index));
            }

            if (!csvFile.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            {
                TempData["ErrorMessage"] = "Please upload a valid CSV file.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                using var stream = csvFile.OpenReadStream();
                var result = await _importService.ImportPatientsFromCsv(stream, validateOnly: false);

                if (result.Errors.Any())
                {
                    TempData["WarningMessage"] = $"Import completed with {result.Errors.Count} errors. {result.SuccessfulImports} records imported successfully.";
                    ViewBag.ImportType = "Patients";
                    ViewBag.FileName = csvFile.FileName;
                    return View("Preview", result);
                }
                else
                {
                    TempData["SuccessMessage"] = $"Successfully imported {result.SuccessfulImports} patient records.";
                    return RedirectToAction(nameof(Index));
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error importing patients: {ex.Message}";
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: Import/PreviewAppointments
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PreviewAppointments(IFormFile csvFile)
        {
            if (csvFile == null || csvFile.Length == 0)
            {
                TempData["ErrorMessage"] = "Please select a CSV file to upload.";
                return RedirectToAction(nameof(Index));
            }

            if (!csvFile.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            {
                TempData["ErrorMessage"] = "Please upload a valid CSV file.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                using var stream = csvFile.OpenReadStream();
                var result = await _importService.ImportAppointmentsFromCsv(stream, validateOnly: true);

                ViewBag.ImportType = "Appointments";
                ViewBag.FileName = csvFile.FileName;
                return View("Preview", result);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error processing file: {ex.Message}";
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: Import/ImportAppointments
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ImportAppointments(IFormFile csvFile)
        {
            if (csvFile == null || csvFile.Length == 0)
            {
                TempData["ErrorMessage"] = "Please select a CSV file to upload.";
                return RedirectToAction(nameof(Index));
            }

            if (!csvFile.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            {
                TempData["ErrorMessage"] = "Please upload a valid CSV file.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                using var stream = csvFile.OpenReadStream();
                var result = await _importService.ImportAppointmentsFromCsv(stream, validateOnly: false);

                if (result.Errors.Any())
                {
                    TempData["WarningMessage"] = $"Import completed with {result.Errors.Count} errors. {result.SuccessfulImports} records imported successfully.";
                    ViewBag.ImportType = "Appointments";
                    ViewBag.FileName = csvFile.FileName;
                    return View("Preview", result);
                }
                else
                {
                    TempData["SuccessMessage"] = $"Successfully imported {result.SuccessfulImports} appointment records.";
                    return RedirectToAction(nameof(Index));
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error importing appointments: {ex.Message}";
                return RedirectToAction(nameof(Index));
            }
        }

        // GET: Import/DownloadTemplate?type=patients
        public IActionResult DownloadTemplate(string type)
        {
            string csvContent;
            string fileName;

            switch (type.ToLower())
            {
                case "patients":
                    csvContent = "FirstName,LastName,PhoneNumber,Email,DateOfBirth,Gender,Address,City\n" +
                                "John,Doe,1234567890,john@example.com,1990-01-01,Male,123 Main St,Springfield\n" +
                                "Jane,Smith,0987654321,jane@example.com,1985-05-15,Female,456 Oak Ave,Riverside";
                    fileName = "patients_import_template.csv";
                    break;

                case "appointments":
                    csvContent = "PatientPhone,ServiceName,StartTime,PractitionerName,RoomName,Notes\n" +
                                "1234567890,General Consultation,2024-01-15 10:00,Dr. Smith,Room 101,Initial consultation\n" +
                                "0987654321,Dental Cleaning,2024-01-16 14:30,Dr. Johnson,Room 203,Regular cleaning";
                    fileName = "appointments_import_template.csv";
                    break;

                default:
                    TempData["ErrorMessage"] = "Invalid template type.";
                    return RedirectToAction(nameof(Index));
            }

            var bytes = System.Text.Encoding.UTF8.GetBytes(csvContent);
            return File(bytes, "text/csv", fileName);
        }
    }
}
