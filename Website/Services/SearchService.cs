using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace RoyaClinic.Website.Services
{
    public class SearchService
    {
        private readonly ClinicDataContext _context;

        private readonly MoneyService _money;

        public SearchService(ClinicDataContext context, MoneyService money)
        {
            _money = money;
            _context = context;
        }

        /// <summary>
        /// Performs a global search across multiple entities
        /// </summary>
        /// <param name="query">The search query</param>
        /// <param name="entityTypes">Optional list of entity types to search in</param>
        /// <param name="limit">Maximum results per entity type</param>
        /// <returns>Search results grouped by entity type</returns>
        public async Task<GlobalSearchResult> GlobalSearch(string query, List<string>? entityTypes = null, int limit = 50)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                return new GlobalSearchResult { Query = query, Results = new Dictionary<string, List<SearchResultItem>>() };
            }

            var results = new Dictionary<string, List<SearchResultItem>>();
            var searchTerm = query.ToLower().Trim();

            // Define searchable entities if not specified
            var entitiesToSearch = entityTypes ?? new List<string>
            {
                "Patient", "Appointment", "Visit", "Bill", "Service", "Employee"
            };

            // Search Patients
            if (entitiesToSearch.Contains("Patient"))
            {
                var patients = await SearchPatients(searchTerm, limit);
                if (patients.Any())
                    results["Patient"] = patients;
            }

            // Search Appointments
            if (entitiesToSearch.Contains("Appointment"))
            {
                var appointments = await SearchAppointments(searchTerm, limit);
                if (appointments.Any())
                    results["Appointment"] = appointments;
            }

            // Search Visits
            if (entitiesToSearch.Contains("Visit"))
            {
                var visits = await SearchVisits(searchTerm, limit);
                if (visits.Any())
                    results["Visit"] = visits;
            }

            // Search Bills
            if (entitiesToSearch.Contains("Bill"))
            {
                var bills = await SearchBills(searchTerm, limit);
                if (bills.Any())
                    results["Bill"] = bills;
            }

            // Search Services
            if (entitiesToSearch.Contains("Service"))
            {
                var services = await SearchServices(searchTerm, limit);
                if (services.Any())
                    results["Service"] = services;
            }

            // Search Employees
            if (entitiesToSearch.Contains("Employee"))
            {
                var employees = await SearchEmployees(searchTerm, limit);
                if (employees.Any())
                    results["Employee"] = employees;
            }

            return new GlobalSearchResult
            {
                Query = query,
                Results = results,
                TotalResults = results.Sum(r => r.Value.Count)
            };
        }

        /// <summary>
        /// Performs advanced filtering on a specific entity type
        /// </summary>
        /// <param name="entityType">The entity type to filter</param>
        /// <param name="filters">Dictionary of field-value filter pairs</param>
        /// <param name="sortBy">Field to sort by</param>
        /// <param name="sortDirection">Sort direction (asc/desc)</param>
        /// <param name="page">Page number (1-based)</param>
        /// <param name="pageSize">Number of items per page</param>
        /// <returns>Filtered and paginated results</returns>
        public async Task<AdvancedFilterResult> AdvancedFilter(
            string entityType,
            Dictionary<string, object> filters,
            string? sortBy = null,
            string sortDirection = "asc",
            int page = 1,
            int pageSize = 20)
        {
            switch (entityType.ToLower())
            {
                case "patient":
                    return await FilterPatients(filters, sortBy, sortDirection, page, pageSize);
                case "appointment":
                    return await FilterAppointments(filters, sortBy, sortDirection, page, pageSize);
                case "visit":
                    return await FilterVisits(filters, sortBy, sortDirection, page, pageSize);
                case "bill":
                    return await FilterBills(filters, sortBy, sortDirection, page, pageSize);
                default:
                    throw new ArgumentException($"Unsupported entity type: {entityType}");
            }
        }

        /// <summary>
        /// Saves a filter configuration for later use
        /// </summary>
        /// <param name="filterName">Name of the saved filter</param>
        /// <param name="entityType">Entity type the filter applies to</param>
        /// <param name="filters">Filter configuration</param>
        /// <param name="userId">User who created the filter</param>
        /// <returns>The saved filter ID</returns>
        public async Task<int> SaveFilter(string filterName, string entityType, Dictionary<string, object> filters, long userId)
        {
            var savedFilter = new SavedSearchFilter
            {
                FilterName = filterName,
                EntityType = entityType,
                FilterCriteria = System.Text.Json.JsonSerializer.Serialize(filters),
                CreatedBy = userId,
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };

            _context.SavedSearchFilters.Add(savedFilter);
            await _context.SaveChangesAsync();

            return savedFilter.SavedSearchFilterId;
        }

        /// <summary>
        /// Loads saved filters for a user
        /// </summary>
        /// <param name="userId">User ID</param>
        /// <param name="entityType">Optional entity type filter</param>
        /// <returns>List of saved filters</returns>
        public async Task<List<SavedFilterInfo>> LoadSavedFilters(long userId, string? entityType = null)
        {
            var query = _context.SavedSearchFilters
                .Where(f => f.CreatedBy == userId && f.IsActive);

            if (!string.IsNullOrEmpty(entityType))
            {
                query = query.Where(f => f.EntityType == entityType);
            }

            var filters = await query
                .OrderByDescending(f => f.CreatedAt)
                .Select(f => new SavedFilterInfo
                {
                    Id = f.SavedSearchFilterId,
                    FilterName = f.FilterName,
                    EntityType = f.EntityType,
                    CreatedAt = f.CreatedAt,
                    FilterCount = f.FilterCriteria.Length // Rough indicator of complexity
                })
                .ToListAsync();

            return filters;
        }

        /// <summary>
        /// Deletes a saved filter
        /// </summary>
        /// <param name="filterId">Filter ID to delete</param>
        /// <param name="userId">User ID (for security)</param>
        public async Task DeleteSavedFilter(int filterId, long userId)
        {
            var filter = await _context.SavedSearchFilters
                .FirstOrDefaultAsync(f => f.SavedSearchFilterId == filterId && f.CreatedBy == userId);

            if (filter != null)
            {
                filter.IsActive = false;
                await _context.SaveChangesAsync();
            }
        }

        /// <summary>
        /// Gets a saved filter by ID
        /// </summary>
        /// <param name="filterId">Filter ID</param>
        /// <param name="userId">User ID (for security)</param>
        /// <returns>Saved filter details</returns>
        public async Task<SavedFilterDetails?> GetSavedFilter(int filterId, long userId)
        {
            var filter = await _context.SavedSearchFilters
                .FirstOrDefaultAsync(f => f.SavedSearchFilterId == filterId && f.CreatedBy == userId && f.IsActive);

            if (filter == null)
                return null;

            return new SavedFilterDetails
            {
                Id = filter.SavedSearchFilterId,
                FilterName = filter.FilterName,
                EntityType = filter.EntityType,
                Filters = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(filter.FilterCriteria)!,
                CreatedAt = filter.CreatedAt
            };
        }

        // Private search methods for each entity type
        private async Task<List<SearchResultItem>> SearchPatients(string searchTerm, int limit)
        {
            var patients = await _context.Patients
                .Where(p => !p.IsDeleted && (
                    p.FirstName.Contains(searchTerm) ||
                    p.LastName.Contains(searchTerm) ||
                    p.PatientCode.Contains(searchTerm) ||
                    p.NationalCode.Contains(searchTerm) ||
                    p.Email.Contains(searchTerm) ||
                    p.Phone.Contains(searchTerm)))
                .Take(limit)
                .Select(p => new SearchResultItem
                {
                    Id = p.PatientId,
                    Title = $"{p.FirstName} {p.LastName}",
                    Subtitle = $"کد بیمار: {p.PatientCode}",
                    Description = $"کد ملی: {p.NationalCode} | تلفن: {p.Phone}",
                    Url = $"/Patient/Details/{p.PatientId}",
                    EntityType = "Patient",
                    RelevanceScore = CalculateRelevance(searchTerm, $"{p.FirstName} {p.LastName} {p.PatientCode}")
                })
                .ToListAsync();

            return patients.OrderByDescending(p => p.RelevanceScore).ToList();
        }

        private async Task<List<SearchResultItem>> SearchAppointments(string searchTerm, int limit)
        {
            var appointments = await _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Service)
                .Where(a => a.Patient != null && (
                    a.Patient.FirstName.Contains(searchTerm) ||
                    a.Patient.LastName.Contains(searchTerm) ||
                    a.Service.Name.Contains(searchTerm) ||
                    a.AppointmentStatus.AppointmentStatusTitle.Contains(searchTerm) || 
                    a.AppointmentStatus.AppointmentStatusTitle_En.Contains(searchTerm)))
                .Take(limit)
                .Select(a => new SearchResultItem
                {
                    Id = a.AppointmentId,
                    Title = $"قرار {a.Service.Name} - {a.Patient.FirstName} {a.Patient.LastName}",
                    Subtitle = $"تاریخ: {a.StartTime:yyyy-MM-dd} | ساعت: {a.StartTime:HH:mm}",
                    Description = $"وضعیت: {a.AppointmentStatus.AppointmentStatusTitle}",
                    Url = $"/Appointment/Details/{a.AppointmentId}",
                    EntityType = "Appointment",
                    RelevanceScore = 1
                })
                .ToListAsync();

            return appointments;
        }

        private async Task<List<SearchResultItem>> SearchVisits(string searchTerm, int limit)
        {
            var visits = await _context.Visits
                .Include(v => v.Patient)
                // .Include(v => v.Service)
                .Where(v => v.Patient != null && (
                    v.Patient.FirstName.Contains(searchTerm) ||
                    v.Patient.LastName.Contains(searchTerm) ||
                    // v.Service.Name.Contains(searchTerm) ||
                    v.AdditionalNotes.Contains(searchTerm)))
                .Take(limit)
                .OrderByDescending(v => v.VisitDateTime)
                .Select(v => new SearchResultItem
                {
                    Id = v.VisitId,
                    Title = $"ویزیت {v.Diagnosis} - {v.Patient.FirstName} {v.Patient.LastName}",
                    Subtitle = $"تاریخ: {v.VisitDateTime:yyyy-MM-dd}",
                    Description = $"یادداشت‌ها: {(v.AdditionalNotes.Length > 100 ? v.AdditionalNotes.Substring(0, 100) + "..." : v.AdditionalNotes)}",
                    Url = $"/Visit/Details/{v.VisitId}",
                    EntityType = "Visit",
                    RelevanceScore = 1
                })
                .ToListAsync();

            return visits;
        }

        private async Task<List<SearchResultItem>> SearchBills(string searchTerm, int limit)
        {
            var bills = await _context.Bills
                .Include(b => b.Patient)
                .Include(b => b.BillStatus)
                .Where(b => b.Patient != null && (
                    b.Patient.FirstName.Contains(searchTerm) ||
                    b.Patient.LastName.Contains(searchTerm) ||
                    b.BillNumber.Contains(searchTerm)))
                .Take(limit)
                .OrderByDescending(b => b.CreatedAt)
                .ToListAsync();

            return bills
                .Select(b => new SearchResultItem
                {
                    Id = b.Id,
                    Title = $"صورتحساب {b.BillNumber} - {b.Patient.FirstName} {b.Patient.LastName}",
                    Subtitle = $"مبلغ: {_money.Format(b.TotalCost)}",
                    Description = $"وضعیت: {b.BillStatus?.StatusName ?? "نامشخص"} | تاریخ: {b.CreatedAt:yyyy-MM-dd}",
                    Url = $"/Bill/Details/{b.Id}",
                    EntityType = "Bill",
                    RelevanceScore = 1
                })
                .ToList();
        }

        private async Task<List<SearchResultItem>> SearchServices(string searchTerm, int limit)
        {
            var services = await _context.Services
                .Where(s => s.IsActive && !s.IsDeleted && (
                    s.Name.Contains(searchTerm) ||
                    s.Description.Contains(searchTerm)))
                .Take(limit)
                .Select(s => new SearchResultItem
                {
                    Id = s.ServiceId,
                    Title = s.Name,
                    Subtitle = $"دسته: {s.Category}",
                    Description = s.Description,
                    Url = $"/Service/Details/{s.ServiceId}",
                    EntityType = "Service",
                    RelevanceScore = 1
                })
                .ToListAsync();

            return services;
        }

        private async Task<List<SearchResultItem>> SearchEmployees(string searchTerm, int limit)
        {
            var employees = await _context.Employees
                .Where(e => e.IsActive && !e.IsDeleted && (
                    e.FirstName.Contains(searchTerm) ||
                    e.LastName.Contains(searchTerm) ||
                    e.Email.Contains(searchTerm) ||
                    e.Phone.Contains(searchTerm)))
                .Take(limit)
                .Select(e => new SearchResultItem
                {
                    Id = e.EmployeeId,
                    Title = $"{e.FirstName} {e.LastName}",
                    Subtitle = "سمت: " + EmployeePositions.GetName(e.MainPositionId, "نامشخص"),
                    Description = $"ایمیل: {e.Email} | تلفن: {e.Phone}",
                    Url = $"/Employee/Details/{e.EmployeeId}",
                    EntityType = "Employee",
                    RelevanceScore = 1
                })
                .ToListAsync();

            return employees;
        }

        // Advanced filtering methods
        private async Task<AdvancedFilterResult> FilterPatients(
            Dictionary<string, object> filters, string? sortBy, string sortDirection, int page, int pageSize)
        {
            var query = _context.Patients.Where(p => !p.IsDeleted);

            // Apply filters
            foreach (var filter in filters)
            {
                switch (filter.Key.ToLower())
                {
                    case "firstname":
                        query = query.Where(p => p.FirstName.Contains(filter.Value.ToString()));
                        break;
                    case "lastname":
                        query = query.Where(p => p.LastName.Contains(filter.Value.ToString()));
                        break;
                    case "nationalcode":
                        query = query.Where(p => p.NationalCode.Contains(filter.Value.ToString()));
                        break;
                    case "phone":
                        query = query.Where(p => p.Phone.Contains(filter.Value.ToString()));
                        break;
                    case "genderid":
                        query = query.Where(p => p.GenderId == Convert.ToInt32(filter.Value));
                        break;
                    case "insuranceid":
                        query = query.Where(p => p.InsuranceId == Convert.ToInt32(filter.Value));
                        break;
                    case "cityid":
                        query = query.Where(p => p.CityId == Convert.ToInt32(filter.Value));
                        break;
                    case "stateid":
                        query = query.Where(p => p.StateId == Convert.ToInt32(filter.Value));
                        break;
                    case "dateofbirthfrom":
                        query = query.Where(p => p.DateOfBirth >= Convert.ToDateTime(filter.Value).ToDateOnly());
                        break;
                    case "dateofbirthto":
                        query = query.Where(p => p.DateOfBirth <= Convert.ToDateTime(filter.Value).ToDateOnly());
                        break;
                    case "firstvisitdatefrom":
                        query = query.Where(p => p.FirstVisitDate >= Convert.ToDateTime(filter.Value));
                        break;
                    case "firstvisitdateto":
                        query = query.Where(p => p.FirstVisitDate <= Convert.ToDateTime(filter.Value));
                        break;
                }
            }

            // Apply sorting
            if (!string.IsNullOrEmpty(sortBy))
            {
                query = sortDirection.ToLower() == "desc" ?
                    query.OrderByDescending(CreateOrderExpression(sortBy)) :
                    query.OrderBy(CreateOrderExpression(sortBy));
            }
            else
            {
                query = query.OrderByDescending(p => p.CreatedAt);
            }

            // Get total count
            var totalCount = await query.CountAsync();

            // Apply pagination
            var items = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Include(p => p.Gender)
                .Include(p => p.Insurance)
                .Include(p => p.City)
                .ToListAsync();

            return new AdvancedFilterResult
            {
                EntityType = "Patient",
                Items = items,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize,
                TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
            };
        }

        private async Task<AdvancedFilterResult> FilterAppointments(
            Dictionary<string, object> filters, string? sortBy, string sortDirection, int page, int pageSize)
        {
            var query = _context.Appointments.Include(a => a.Patient).Include(a => a.Service).Include(a => a.Employee).AsQueryable();

            // Apply filters
            foreach (var filter in filters)
            {
                switch (filter.Key.ToLower())
                {
                    case "patientid":
                        query = query.Where(a => a.PatientId == Convert.ToInt32(filter.Value));
                        break;
                    case "serviceid":
                        query = query.Where(a => a.ServiceId == Convert.ToInt32(filter.Value));
                        break;
                    case "employeeid":
                        query = query.Where(a => a.EmployeeId == Convert.ToInt32(filter.Value));
                        break;
                    case "status":
                        query = query.Where(a => a.AppointmentStatus.AppointmentStatusTitle.Contains(filter.Value.ToString()));
                        break;
                    case "appointmentdatefrom":
                        query = query.Where(a => a.StartTime >= Convert.ToDateTime(filter.Value));
                        break;
                    case "appointmentdateto":
                        query = query.Where(a => a.StartTime <= Convert.ToDateTime(filter.Value));
                        break;
                }
            }

            // Apply sorting
            if (!string.IsNullOrEmpty(sortBy))
            {
                query = sortDirection.ToLower() == "desc" ?
                    query.OrderByDescending(CreateAppointmentOrderExpression(sortBy)) :
                    query.OrderBy(CreateAppointmentOrderExpression(sortBy));
            }
            else
            {
                query = query.OrderByDescending(a => a.StartTime).ThenByDescending(a => a.StartTime);
            }

            var totalCount = await query.CountAsync();
            var items = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new AdvancedFilterResult
            {
                EntityType = "Appointment",
                Items = items,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize,
                TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
            };
        }

        private async Task<AdvancedFilterResult> FilterVisits(
            Dictionary<string, object> filters, string? sortBy, string sortDirection, int page, int pageSize)
        {
            var query = _context.Visits.Include(v => v.Patient).Include(v => v.MainPractitioner).AsQueryable();

            // Apply filters similar to appointments
            foreach (var filter in filters)
            {
                switch (filter.Key.ToLower())
                {
                    case "patientid":
                        query = query.Where(v => v.PatientId == Convert.ToInt32(filter.Value));
                        break;
                    case "practitionerid":
                        query = query.Where(v => v.MainPractitionerId == Convert.ToInt32(filter.Value));
                        break;
                    case "visitdatefrom":
                        query = query.Where(v => v.VisitDateTime >= Convert.ToDateTime(filter.Value));
                        break;
                    case "visitdateto":
                        query = query.Where(v => v.VisitDateTime <= Convert.ToDateTime(filter.Value));
                        break;
                }
            }

            // Apply sorting
            if (!string.IsNullOrEmpty(sortBy))
            {
                query = sortDirection.ToLower() == "desc" ?
                    query.OrderByDescending(CreateVisitOrderExpression(sortBy)) :
                    query.OrderBy(CreateVisitOrderExpression(sortBy));
            }
            else
            {
                query = query.OrderByDescending(v => v.VisitDateTime);
            }

            var totalCount = await query.CountAsync();
            var items = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new AdvancedFilterResult
            {
                EntityType = "Visit",
                Items = items,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize,
                TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
            };
        }

        private async Task<AdvancedFilterResult> FilterBills(
            Dictionary<string, object> filters, string? sortBy, string sortDirection, int page, int pageSize)
        {
            var query = _context.Bills.Include(b => b.Patient).Include(b => b.BillStatus).AsQueryable();

            // Apply filters
            foreach (var filter in filters)
            {
                switch (filter.Key.ToLower())
                {
                    case "patientid":
                        query = query.Where(b => b.PatientId == Convert.ToInt32(filter.Value));
                        break;
                    case "billstatusid":
                        query = query.Where(b => b.BillStatusId == Convert.ToInt32(filter.Value));
                        break;
                    case "totalcostmin":
                        query = query.Where(b => b.TotalCost >= Convert.ToDecimal(filter.Value));
                        break;
                    case "totalcostmax":
                        query = query.Where(b => b.TotalCost <= Convert.ToDecimal(filter.Value));
                        break;
                    case "createdatfrom":
                        query = query.Where(b => b.CreatedAt >= Convert.ToDateTime(filter.Value));
                        break;
                    case "createdatto":
                        query = query.Where(b => b.CreatedAt <= Convert.ToDateTime(filter.Value));
                        break;
                }
            }

            // Apply sorting
            if (!string.IsNullOrEmpty(sortBy))
            {
                query = sortDirection.ToLower() == "desc" ?
                    query.OrderByDescending(CreateBillOrderExpression(sortBy)) :
                    query.OrderBy(CreateBillOrderExpression(sortBy));
            }
            else
            {
                query = query.OrderByDescending(b => b.CreatedAt);
            }

            var totalCount = await query.CountAsync();
            var items = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new AdvancedFilterResult
            {
                EntityType = "Bill",
                Items = items,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize,
                TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
            };
        }

        // Helper methods
        private static int CalculateRelevance(string searchTerm, string content)
        {
            var score = 0;
            var terms = searchTerm.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var lowerContent = content.ToLower();

            foreach (var term in terms)
            {
                if (lowerContent.Contains(term))
                {
                    score += lowerContent.StartsWith(term) ? 10 : 5;
                }
            }

            return score;
        }

        private System.Linq.Expressions.Expression<Func<Patient, object>> CreateOrderExpression(string sortBy)
        {
            return sortBy.ToLower() switch
            {
                "firstname" => p => p.FirstName,
                "lastname" => p => p.LastName,
                "patientcode" => p => p.PatientCode,
                "createdat" => p => p.CreatedAt,
                "firstvisitdate" => p => p.FirstVisitDate,
                _ => p => p.CreatedAt
            };
        }

        private System.Linq.Expressions.Expression<Func<Appointment, object>> CreateAppointmentOrderExpression(string sortBy)
        {
            return sortBy.ToLower() switch
            {
                "appointmentdate" => a => a.StartTime.Date,
                "appointmenttime" => a => a.StartTime.TimeOfDay,
                "status" => a => a.AppointmentStatusId,
                "createdat" => a => a.CreatedAt,
                _ => a => a.StartTime
            };
        }

        private System.Linq.Expressions.Expression<Func<Visit, object>> CreateVisitOrderExpression(string sortBy)
        {
            return sortBy.ToLower() switch
            {
                "visitdate" => v => v.VisitDateTime,
                "createdat" => v => v.CreatedAt,
                _ => v => v.VisitDateTime
            };
        }

        private System.Linq.Expressions.Expression<Func<Bill, object>> CreateBillOrderExpression(string sortBy)
        {
            return sortBy.ToLower() switch
            {
                "totalcost" => b => b.TotalCost,
                "createdat" => b => b.CreatedAt,
                "duedate" => b => b.DueDate,
                _ => b => b.CreatedAt
            };
        }
    }

    // Data transfer objects for the service
    public class GlobalSearchResult
    {
        public string Query { get; set; } = null!;
        public Dictionary<string, List<SearchResultItem>> Results { get; set; } = null!;
        public int TotalResults { get; set; }
    }

    public class SearchResultItem
    {
        public long Id { get; set; }
        public string Title { get; set; } = null!;
        public string? Subtitle { get; set; }
        public string? Description { get; set; }
        public string Url { get; set; } = null!;
        public string EntityType { get; set; } = null!;
        public int RelevanceScore { get; set; }
    }

    public class AdvancedFilterResult
    {
        public string EntityType { get; set; } = null!;
        public object Items { get; set; } = null!;
        public int TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalPages { get; set; }
    }

    public class SavedFilterInfo
    {
        public int Id { get; set; }
        public string FilterName { get; set; } = null!;
        public string EntityType { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
        public int FilterCount { get; set; }
    }

    public class SavedFilterDetails
    {
        public int Id { get; set; }
        public string FilterName { get; set; } = null!;
        public string EntityType { get; set; } = null!;
        public Dictionary<string, object> Filters { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
    }
}
