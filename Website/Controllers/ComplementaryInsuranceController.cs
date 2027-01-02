using Microsoft.AspNetCore.Authorization;
using RoyaClinic.Website.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using System.Globalization;
using System.Text;

namespace RoyaClinic.Website.Controllers
{
    [Authorize(Policy = AuthorizationConstants.ClinicStaffPolicy)]
    public class ComplementaryInsuranceController : Controller
    {
        private readonly ClinicDataContext _context;
        private readonly IWebHostEnvironment _env;

        public ComplementaryInsuranceController(ClinicDataContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // GET: ComplementaryInsurance
        public async Task<IActionResult> Index()
        {
            var complementaryInsurances = await _context.ComplementaryInsurances
                .Where(ci => !ci.IsDeleted)
                .OrderBy(ci => ci.InsuranceName)
                .ToListAsync();
            return View(complementaryInsurances);
        }

        // GET: ComplementaryInsurance/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var complementaryInsurance = await _context.ComplementaryInsurances
                .FirstOrDefaultAsync(m => m.ComplementaryInsuranceId == id && !m.IsDeleted);
            
            if (complementaryInsurance == null)
            {
                return NotFound();
            }

            return View(complementaryInsurance);
        }

        // GET: ComplementaryInsurance/Create
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public IActionResult Create()
        {
            return View();
        }

        // POST: ComplementaryInsurance/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public async Task<IActionResult> Create([Bind("InsuranceName,InsuranceCode,ContactPhone,ContactEmail,Address,Website,IsActive,Notes,CreatedBy")] ComplementaryInsurance complementaryInsurance)
        {
            if (ModelState.IsValid)
            {
                complementaryInsurance.CreatedAt = DateTime.UtcNow;
                complementaryInsurance.IsDeleted = false;
                _context.Add(complementaryInsurance);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "بیمه تکمیلی با موفقیت ایجاد شد.";
                return RedirectToAction(nameof(Index));
            }
            return View(complementaryInsurance);
        }

        // GET: ComplementaryInsurance/Edit/5
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var complementaryInsurance = await _context.ComplementaryInsurances
                .FirstOrDefaultAsync(m => m.ComplementaryInsuranceId == id && !m.IsDeleted);
            
            if (complementaryInsurance == null)
            {
                return NotFound();
            }

            return View(complementaryInsurance);
        }

        // POST: ComplementaryInsurance/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public async Task<IActionResult> Edit(int id, [Bind("ComplementaryInsuranceId,InsuranceName,InsuranceCode,ContactPhone,ContactEmail,Address,Website,IsActive,Notes,UpdatedBy")] ComplementaryInsurance complementaryInsurance)
        {
            if (id != complementaryInsurance.ComplementaryInsuranceId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var existing = await _context.ComplementaryInsurances.FindAsync(id);
                    if (existing == null || existing.IsDeleted)
                    {
                        return NotFound();
                    }

                    existing.InsuranceName = complementaryInsurance.InsuranceName;
                    existing.InsuranceCode = complementaryInsurance.InsuranceCode;
                    existing.ContactPhone = complementaryInsurance.ContactPhone;
                    existing.ContactEmail = complementaryInsurance.ContactEmail;
                    existing.Address = complementaryInsurance.Address;
                    existing.Website = complementaryInsurance.Website;
                    existing.IsActive = complementaryInsurance.IsActive;
                    existing.Notes = complementaryInsurance.Notes;
                    existing.UpdatedAt = DateTime.UtcNow;
                    existing.UpdatedBy = complementaryInsurance.UpdatedBy;

                    _context.Update(existing);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "بیمه تکمیلی با موفقیت ویرایش شد.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ComplementaryInsuranceExists(complementaryInsurance.ComplementaryInsuranceId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            return View(complementaryInsurance);
        }

        // POST: ComplementaryInsurance/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var complementaryInsurance = await _context.ComplementaryInsurances.FindAsync(id);
                if (complementaryInsurance != null && !complementaryInsurance.IsDeleted)
                {
                    complementaryInsurance.IsDeleted = true;
                    complementaryInsurance.DeletedAt = DateTime.UtcNow;
                    _context.Update(complementaryInsurance);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = $"بیمه تکمیلی '{complementaryInsurance.InsuranceName}' با موفقیت حذف شد.";
                }
                else
                {
                    TempData["ErrorMessage"] = "بیمه تکمیلی یافت نشد.";
                }
            }
            catch (Exception)
            {
                TempData["ErrorMessage"] = "خطایی در حذف بیمه تکمیلی رخ داد.";
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: ComplementaryInsurance/ImportCSV
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public IActionResult ImportCSV()
        {
            return View();
        }

        // POST: ComplementaryInsurance/ImportCSV
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public async Task<IActionResult> ImportCSV(IFormFile? csvFile, long createdBy = 1)
        {
            try
            {
                // Use uploaded file if provided, otherwise use default CSV file
                if (csvFile != null && csvFile.Length > 0)
                {
                    using (var stream = new MemoryStream())
                    {
                        await csvFile.CopyToAsync(stream);
                        stream.Position = 0;
                        using (var reader = new StreamReader(stream, Encoding.UTF8))
                        {
                            await ImportFromStream(reader, createdBy);
                        }
                    }
                }
                else
                {
                    // Use default CSV file
                    var csvPath = Path.Combine(_env.ContentRootPath, "..", "DAL", "Scripts", "ComplementaryInsurances.csv");
                    
                    if (System.IO.File.Exists(csvPath))
                    {
                        using (var reader = new StreamReader(csvPath, Encoding.UTF8))
                        {
                            await ImportFromStream(reader, createdBy);
                        }
                    }
                    else
                    {
                        TempData["ErrorMessage"] = "فایل CSV یافت نشد. لطفاً یک فایل CSV انتخاب کنید.";
                        return View();
                    }
                }

                TempData["SuccessMessage"] = "داده‌های بیمه‌های تکمیلی با موفقیت وارد شدند.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"خطا در وارد کردن داده‌ها: {ex.Message}";
                return View();
            }
        }

        // GET: ComplementaryInsurance/ImportFromFile
        // این متد فایل CSV پیش‌فرض را از پوشه Scripts می‌خواند و وارد می‌کند
        [HttpGet]
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public async Task<IActionResult> ImportFromFile(long createdBy = 1)
        {
            try
            {
                var csvPath = Path.Combine(_env.ContentRootPath, "..", "DAL", "Scripts", "ComplementaryInsurances.csv");

                if (!System.IO.File.Exists(csvPath))
                {
                    return Json(new { success = false, message = "فایل CSV یافت نشد." });
                }

                using (var reader = new StreamReader(csvPath, Encoding.UTF8))
                {
                    await ImportFromStream(reader, createdBy);
                }

                return Json(new { success = true, message = "داده‌های بیمه‌های تکمیلی با موفقیت وارد شدند." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"خطا در وارد کردن داده‌ها: {ex.Message}" });
            }
        }

        private async Task ImportFromStream(StreamReader reader, long createdBy)
        {
            var lines = new List<string>();
            string? line;
            
            // Read all lines
            while ((line = await reader.ReadLineAsync()) != null)
            {
                lines.Add(line);
            }

            if (lines.Count < 2)
            {
                throw new Exception("فایل CSV باید حداقل یک ردیف داده داشته باشد.");
            }

            // Parse header
            var headerLine = lines[0];
            var headers = ParseCSVLine(headerLine);

            var importedCount = 0;
            var skippedCount = 0;

            // Process data rows
            for (int i = 1; i < lines.Count; i++)
            {
                var dataLine = lines[i];
                if (string.IsNullOrWhiteSpace(dataLine))
                    continue;

                var values = ParseCSVLine(dataLine);

                if (values.Count < headers.Count)
                {
                    skippedCount++;
                    continue;
                }

                try
                {
                    var insuranceName = GetValue(values, headers, "InsuranceName");
                    
                    if (string.IsNullOrWhiteSpace(insuranceName))
                    {
                        skippedCount++;
                        continue;
                    }

                    // Check if insurance already exists
                    var existing = await _context.ComplementaryInsurances
                        .FirstOrDefaultAsync(ci => ci.InsuranceName == insuranceName && !ci.IsDeleted);

                    if (existing != null)
                    {
                        skippedCount++;
                        continue;
                    }

                    var insurance = new ComplementaryInsurance
                    {
                        InsuranceName = insuranceName,
                        InsuranceCode = GetValue(values, headers, "InsuranceCode"),
                        ContactPhone = GetValue(values, headers, "ContactPhone"),
                        ContactEmail = GetValue(values, headers, "ContactEmail"),
                        Address = GetValue(values, headers, "Address"),
                        Website = GetValue(values, headers, "Website"),
                        IsActive = ParseBool(GetValue(values, headers, "IsActive"), true),
                        Notes = GetValue(values, headers, "Notes"),
                        CreatedAt = DateTime.UtcNow,
                        CreatedBy = createdBy,
                        IsDeleted = false
                    };

                    _context.ComplementaryInsurances.Add(insurance);
                    importedCount++;
                }
                catch (Exception)
                {
                    skippedCount++;
                }
            }

            await _context.SaveChangesAsync();
        }

        private List<string> ParseCSVLine(string line)
        {
            var values = new List<string>();
            var currentValue = new StringBuilder();
            bool inQuotes = false;

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];

                if (c == '"')
                {
                    if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        currentValue.Append('"');
                        i++; // Skip next quote
                    }
                    else
                    {
                        inQuotes = !inQuotes;
                    }
                }
                else if (c == ',' && !inQuotes)
                {
                    values.Add(currentValue.ToString().Trim());
                    currentValue.Clear();
                }
                else
                {
                    currentValue.Append(c);
                }
            }

            values.Add(currentValue.ToString().Trim());
            return values;
        }

        private string GetValue(List<string> values, List<string> headers, string headerName)
        {
            var index = headers.IndexOf(headerName);
            if (index >= 0 && index < values.Count)
            {
                return values[index];
            }
            return string.Empty;
        }

        private bool ParseBool(string value, bool defaultValue)
        {
            if (string.IsNullOrWhiteSpace(value))
                return defaultValue;

            if (bool.TryParse(value, out bool result))
                return result;

            if (value.Equals("True", StringComparison.OrdinalIgnoreCase) || 
                value.Equals("1") || 
                value.Equals("yes", StringComparison.OrdinalIgnoreCase))
                return true;

            return false;
        }

        private bool ComplementaryInsuranceExists(int id)
        {
            return _context.ComplementaryInsurances.Any(e => e.ComplementaryInsuranceId == id && !e.IsDeleted);
        }
    }
}

