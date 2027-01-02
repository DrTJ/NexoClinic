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
    public class InsuranceController : Controller
    {
        private readonly ClinicDataContext _context;
        private readonly IWebHostEnvironment _env;

        public InsuranceController(ClinicDataContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // GET: Insurance
        public async Task<IActionResult> Index()
        {
            var insurances = await _context.Insurances
                .Include(i => i.InsuranceType)
                .Where(i => !i.IsDeleted)
                .OrderBy(i => i.InsuranceName)
                .ToListAsync();
            return View(insurances);
        }

        // GET: Insurance/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var insurance = await _context.Insurances
                .Include(i => i.InsuranceType)
                .Include(i => i.Patients)
                .FirstOrDefaultAsync(m => m.InsuranceId == id && !m.IsDeleted);
            
            if (insurance == null)
            {
                return NotFound();
            }

            return View(insurance);
        }

        // GET: Insurance/Create
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public async Task<IActionResult> Create()
        {
            var insuranceTypes = await _context.InsuranceTypes.OrderBy(it => it.InsuranceTypeTitle).ToListAsync();
            ViewBag.InsuranceTypes = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(insuranceTypes, "InsuranceTypeId", "InsuranceTypeTitle");
            return View();
        }

        // POST: Insurance/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public async Task<IActionResult> Create([Bind("InsuranceName,InsuranceCode,ContactPhone,ContactEmail,Address,Website,InsuranceTypeId,IsActive,Notes,CreatedBy")] Insurance insurance)
        {
            if (ModelState.IsValid)
            {
                insurance.CreatedAt = DateTime.UtcNow;
                insurance.IsDeleted = false;
                _context.Add(insurance);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "بیمه پایه با موفقیت ایجاد شد.";
                return RedirectToAction(nameof(Index));
            }
            var insuranceTypes = await _context.InsuranceTypes.OrderBy(it => it.InsuranceTypeTitle).ToListAsync();
            ViewBag.InsuranceTypes = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(insuranceTypes, "InsuranceTypeId", "InsuranceTypeTitle");
            return View(insurance);
        }

        // GET: Insurance/Edit/5
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var insurance = await _context.Insurances
                .FirstOrDefaultAsync(m => m.InsuranceId == id && !m.IsDeleted);
            
            if (insurance == null)
            {
                return NotFound();
            }

            var insuranceTypes = await _context.InsuranceTypes.OrderBy(it => it.InsuranceTypeTitle).ToListAsync();
            ViewBag.InsuranceTypes = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(insuranceTypes, "InsuranceTypeId", "InsuranceTypeTitle");
            return View(insurance);
        }

        // POST: Insurance/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public async Task<IActionResult> Edit(long id, [Bind("InsuranceId,InsuranceName,InsuranceCode,ContactPhone,ContactEmail,Address,Website,InsuranceTypeId,IsActive,Notes,UpdatedBy")] Insurance insurance)
        {
            if (id != insurance.InsuranceId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var existing = await _context.Insurances.FindAsync(id);
                    if (existing == null || existing.IsDeleted)
                    {
                        return NotFound();
                    }

                    existing.InsuranceName = insurance.InsuranceName;
                    existing.InsuranceCode = insurance.InsuranceCode;
                    existing.ContactPhone = insurance.ContactPhone;
                    existing.ContactEmail = insurance.ContactEmail;
                    existing.Address = insurance.Address;
                    existing.Website = insurance.Website;
                    existing.InsuranceTypeId = insurance.InsuranceTypeId;
                    existing.IsActive = insurance.IsActive;
                    existing.Notes = insurance.Notes;
                    existing.UpdatedAt = DateTime.UtcNow;
                    existing.UpdatedBy = insurance.UpdatedBy;

                    _context.Update(existing);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "بیمه پایه با موفقیت ویرایش شد.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!InsuranceExists(insurance.InsuranceId))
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
            var insuranceTypes = await _context.InsuranceTypes.OrderBy(it => it.InsuranceTypeTitle).ToListAsync();
            ViewBag.InsuranceTypes = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(insuranceTypes, "InsuranceTypeId", "InsuranceTypeTitle");
            return View(insurance);
        }

        // POST: Insurance/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public async Task<IActionResult> Delete(long id)
        {
            try
            {
                var insurance = await _context.Insurances.FindAsync(id);
                if (insurance != null && !insurance.IsDeleted)
                {
                    insurance.IsDeleted = true;
                    insurance.DeletedAt = DateTime.UtcNow;
                    _context.Update(insurance);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = $"بیمه پایه '{insurance.InsuranceName}' با موفقیت حذف شد.";
                }
                else
                {
                    TempData["ErrorMessage"] = "بیمه پایه یافت نشد.";
                }
            }
            catch (Exception)
            {
                TempData["ErrorMessage"] = "خطایی در حذف بیمه پایه رخ داد.";
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: Insurance/ImportCSV
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public IActionResult ImportCSV()
        {
            return View();
        }

        // POST: Insurance/ImportCSV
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
                    var csvPath = Path.Combine(_env.ContentRootPath, "..", "DAL", "Scripts", "Insurances.csv");
                    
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

                TempData["SuccessMessage"] = "داده‌های بیمه‌های پایه با موفقیت وارد شدند.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"خطا در وارد کردن داده‌ها: {ex.Message}";
                return View();
            }
        }

        // GET: Insurance/ImportFromFile
        // این متد فایل CSV پیش‌فرض را از پوشه Scripts می‌خواند و وارد می‌کند
        [HttpGet]
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public async Task<IActionResult> ImportFromFile(long createdBy = 1)
        {
            try
            {
                var csvPath = Path.Combine(_env.ContentRootPath, "..", "DAL", "Scripts", "Insurances.csv");

                if (!System.IO.File.Exists(csvPath))
                {
                    return Json(new { success = false, message = "فایل CSV یافت نشد." });
                }

                using (var reader = new StreamReader(csvPath, Encoding.UTF8))
                {
                    await ImportFromStream(reader, createdBy);
                }

                return Json(new { success = true, message = "داده‌های بیمه‌های پایه با موفقیت وارد شدند." });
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
                    var existing = await _context.Insurances
                        .FirstOrDefaultAsync(i => i.InsuranceName == insuranceName && !i.IsDeleted);

                    if (existing != null)
                    {
                        skippedCount++;
                        continue;
                    }

                    var insurance = new Insurance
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
                        IsDeleted = false,
                        InsuranceTypeId = int.Parse(GetValue(values, headers, "InsuranceTypeId")),
                    };

                    _context.Insurances.Add(insurance);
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
            return (index >= 0 && index < values.Count)
                ? values[index]
                : string.Empty;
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

        private bool InsuranceExists(long id)
        {
            return _context.Insurances.Any(e => e.InsuranceId == id && !e.IsDeleted);
        }
    }
}

