using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Services.Databases;
using System.Security.Claims;

namespace RoyaClinic.Website.Services
{
    public class ClinicBranchService
    {
        private readonly ClinicDataContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly string _branchKey;
        private readonly ClinicScope _scope;
        private (int Id, bool Valid)? _checked;

        public ClinicBranchService(ClinicDataContext context, IHttpContextAccessor httpContextAccessor, DatabaseConnectionStore databases, ClinicScope scope)
        {
            _scope = scope;
            // Branch numbers differ between databases, so each remembers its own selection.
            _branchKey = $"CurrentClinicBranchId_{databases.Stamp}";
            _context = context;
            _httpContextAccessor = httpContextAccessor;
        }

        /// <summary>
        /// Gets the current user's selected clinic branch ID from session/cookies
        /// </summary>
        public int? GetCurrentClinicBranchId()
        {
            // The cookie outlives the sign-in, so it can name a branch of another clinic.
            if (ReadSelection() is not int id)
                return null;
            if (_checked?.Id != id)
                _checked = (id, _context.ClinicBranches.Any(b => b.ClinicBranchId == id && b.ClinicId == _scope.ClinicId && !b.IsDeleted));
            return _checked.Value.Valid ? id : null;
        }

        private int? ReadSelection()
        {
            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext == null)
                return null;

            // Try to get from session first
            var sessionBranchId = httpContext.Session.GetInt32(_branchKey);
            if (sessionBranchId.HasValue)
                return sessionBranchId.Value;

            // Try to get from cookies
            if (httpContext.Request.Cookies.TryGetValue(_branchKey, out var cookieValue))
            {
                if (int.TryParse(cookieValue, out var branchId))
                {
                    // Store in session for faster access
                    httpContext.Session.SetInt32(_branchKey, branchId);
                    return branchId;
                }
            }

            return null;
        }

        /// <summary>
        /// Sets the current clinic branch for the user
        /// </summary>
        public async Task<bool> SetCurrentClinicBranchId(int clinicBranchId)
        {
            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext == null)
                return false;

            // Validate that the clinic branch exists and user has access
            var branch = await _context.ClinicBranches
                .FirstOrDefaultAsync(cb => cb.ClinicBranchId == clinicBranchId && cb.ClinicId == _scope.ClinicId && !cb.IsDeleted);

            if (branch == null)
                return false;

            // Store in session and cookies
            httpContext.Session.SetInt32(_branchKey, clinicBranchId);
            httpContext.Response.Cookies.Append(_branchKey, clinicBranchId.ToString(),
                new CookieOptions
                {
                    Expires = DateTime.Now.AddDays(30),
                    HttpOnly = true,
                    Secure = true,
                    SameSite = SameSiteMode.Strict
                });

            return true;
        }

        /// <summary>
        /// Gets all clinic branches available to the current user
        /// </summary>
        public async Task<List<ClinicBranch>> GetUserAccessibleClinicBranches()
        {
            return await _context.ClinicBranches
                .Where(cb => !cb.IsDeleted && cb.ClinicId == _scope.ClinicId)
                .Include(cb => cb.Clinic)
                .OrderBy(cb => cb.BranchTitle)
                .ToListAsync();
        }

        /// <summary>
        /// Gets the current clinic branch details
        /// </summary>
        public async Task<ClinicBranch?> GetCurrentClinicBranch()
        {
            var branchId = GetCurrentClinicBranchId();
            if (!branchId.HasValue)
                return null;

            return await _context.ClinicBranches
                .Include(cb => cb.Clinic)
                .FirstOrDefaultAsync(cb => cb.ClinicBranchId == branchId.Value && !cb.IsDeleted);
        }

        /// <summary>
        /// Applies clinic branch filtering to an appointments query
        /// </summary>
        public IQueryable<Appointment> ApplyClinicBranchFilter(IQueryable<Appointment> query, int? clinicBranchId = null)
        {
            var branchId = clinicBranchId ?? GetCurrentClinicBranchId();
            if (branchId.HasValue)
            {
                query = query.Where(a => a.ClinicBranchId == branchId.Value);
            }
            return query;
        }

        /// <summary>
        /// Applies clinic branch filtering to a visits query
        /// </summary>
        public IQueryable<Visit> ApplyClinicBranchFilter(IQueryable<Visit> query, int? clinicBranchId = null)
        {
            var branchId = clinicBranchId ?? GetCurrentClinicBranchId();
            if (branchId.HasValue)
            {
                query = query.Where(v => v.ClinicBranchId == branchId.Value);
            }
            return query;
        }

        /// <summary>
        /// Applies clinic branch filtering to a bills query
        /// </summary>
        public IQueryable<Bill> ApplyClinicBranchFilter(IQueryable<Bill> query, int? clinicBranchId = null)
        {
            var branchId = clinicBranchId ?? GetCurrentClinicBranchId();
            if (branchId.HasValue)
            {
                query = query.Where(b => b.ClinicBranchId == branchId.Value);
            }
            return query;
        }

        /// <summary>
        /// Applies clinic branch filtering to a patients query
        /// Note: Patients might be accessible across branches, so this is optional
        /// </summary>
        public IQueryable<Patient> ApplyClinicBranchFilter(IQueryable<Patient> query, int? clinicBranchId = null, bool filterByBranch = false)
        {
            if (filterByBranch)
            {
                var branchId = clinicBranchId ?? GetCurrentClinicBranchId();
                if (branchId.HasValue)
                {
                    // This would require adding ClinicBranchId to Patient model if we want branch-specific patients
                    // For now, patients are global across branches
                    // query = query.Where(p => p.ClinicBranchId == branchId.Value);
                }
            }
            return query;
        }

        /// <summary>
        /// Sets default clinic branch for new entities
        /// </summary>
        public void SetDefaultClinicBranch(dynamic entity)
        {
            var branchId = GetCurrentClinicBranchId();
            if (branchId.HasValue && entity != null)
            {
                // Use reflection to set ClinicBranchId if the property exists
                var property = entity.GetType().GetProperty("ClinicBranchId");
                if (property != null && property.CanWrite)
                {
                    property.SetValue(entity, branchId.Value);
                }
            }
        }

        /// <summary>
        /// Checks if the current user has access to a specific clinic branch
        /// </summary>
        public async Task<bool> UserHasAccessToBranch(int clinicBranchId)
        {
            var accessibleBranches = await GetUserAccessibleClinicBranches();
            return accessibleBranches.Any(cb => cb.ClinicBranchId == clinicBranchId);
        }

        /// <summary>
        /// Gets clinic branch statistics
        /// </summary>
        public async Task<ClinicBranchStatistics> GetClinicBranchStatistics(int clinicBranchId)
        {
            var today = DateTime.Today;
            var thisMonth = new DateTime(today.Year, today.Month, 1);

            // Count appointments for this branch
            var appointmentsCount = await _context.Appointments
                .Where(a => a.ClinicBranchId == clinicBranchId && a.StartTime >= thisMonth)
                .CountAsync();

            // Count visits for this branch
            var visitsCount = await _context.Visits
                .Where(v => v.ClinicBranchId == clinicBranchId && v.VisitDateTime >= thisMonth)
                .CountAsync();

            // Count bills for this branch
            var billsCount = await _context.Bills
                .Where(b => b.ClinicBranchId == clinicBranchId && b.CreatedAt >= thisMonth)
                .CountAsync();

            // Calculate revenue for this branch
            var revenue = await _context.Bills
                .Where(b => b.ClinicBranchId == clinicBranchId && b.CreatedAt >= thisMonth)
                .SumAsync(b => b.TotalCost);

            return new ClinicBranchStatistics
            {
                ClinicBranchId = clinicBranchId,
                AppointmentsCount = appointmentsCount,
                VisitsCount = visitsCount,
                BillsCount = billsCount,
                MonthlyRevenue = revenue
            };
        }

        /// <summary>
        /// Clears the current clinic branch selection
        /// </summary>
        public void ClearClinicBranchSelection()
        {
            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext != null)
            {
                httpContext.Session.Remove(_branchKey);
                httpContext.Response.Cookies.Delete(_branchKey);
            }
        }
    }

    /// <summary>
    /// Clinic branch statistics
    /// </summary>
    public class ClinicBranchStatistics
    {
        public int ClinicBranchId { get; set; }
        public int AppointmentsCount { get; set; }
        public int VisitsCount { get; set; }
        public int BillsCount { get; set; }
        public decimal MonthlyRevenue { get; set; }
    }
}
