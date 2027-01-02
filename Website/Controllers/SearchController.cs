using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Authorization;
using System.Text.Json;

namespace RoyaClinic.Website.Controllers
{
    [Authorize(Policy = AuthorizationConstants.ClinicStaffPolicy)]
    public class SearchController : Controller
    {
        private readonly SearchService _searchService;

        public SearchController(SearchService searchService)
        {
            _searchService = searchService;
        }

        // GET: Search
        public IActionResult Index()
        {
            return View();
        }

        // POST: Search/GlobalSearch
        [HttpPost]
        [RoyaClinic.Website.Filters.ReadsOnly]
        public async Task<IActionResult> GlobalSearch(string query, string? entityTypes = null)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                return Json(new { success = false, message = "لطفاً عبارت جستجو را وارد کنید." });
            }

            try
            {
                var entityTypesList = string.IsNullOrEmpty(entityTypes)
                    ? null
                    : entityTypes.Split(',').ToList();

                var results = await _searchService.GlobalSearch(query, entityTypesList, 50);

                return Json(new
                {
                    success = true,
                    query = results.Query,
                    results = results.Results,
                    totalResults = results.TotalResults
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"خطا در جستجو: {ex.Message}" });
            }
        }

        // GET: Search/Results
        public async Task<IActionResult> Results(string query, string? entityTypes = null)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                return RedirectToAction("Index");
            }

            var entityTypesList = string.IsNullOrEmpty(entityTypes)
                ? null
                : entityTypes.Split(',').ToList();

            var results = await _searchService.GlobalSearch(query, entityTypesList, 100);

            return View(results);
        }

        // POST: Search/AdvancedFilter
        [HttpPost]
        [RoyaClinic.Website.Filters.ReadsOnly]
        public async Task<IActionResult> AdvancedFilter(
            string entityType,
            string filters,
            string? sortBy = null,
            string sortDirection = "asc",
            int page = 1,
            int pageSize = 20)
        {
            try
            {
                var filtersDict = JsonSerializer.Deserialize<Dictionary<string, object>>(filters);
                var results = await _searchService.AdvancedFilter(
                    entityType, filtersDict, sortBy, sortDirection, page, pageSize);

                return Json(new
                {
                    success = true,
                    entityType = results.EntityType,
                    items = results.Items,
                    totalCount = results.TotalCount,
                    page = results.Page,
                    pageSize = results.PageSize,
                    totalPages = results.TotalPages
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"خطا در فیلتر پیشرفته: {ex.Message}" });
            }
        }

        // POST: Search/SaveFilter
        [HttpPost]
        public async Task<IActionResult> SaveFilter(string filterName, string entityType, string filters)
        {
            try
            {
                var userId = long.Parse(User.FindFirst("UserId")?.Value ?? "0");
                if (userId == 0)
                {
                    return Json(new { success = false, message = "کاربر شناسایی نشد." });
                }

                var filtersDict = JsonSerializer.Deserialize<Dictionary<string, object>>(filters);
                var filterId = await _searchService.SaveFilter(filterName, entityType, filtersDict, userId);

                return Json(new { success = true, filterId });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"خطا در ذخیره فیلتر: {ex.Message}" });
            }
        }

        // GET: Search/LoadSavedFilters
        public async Task<IActionResult> LoadSavedFilters(string? entityType = null)
        {
            try
            {
                var userId = long.Parse(User.FindFirst("UserId")?.Value ?? "0");
                if (userId == 0)
                {
                    return Json(new { success = false, message = "کاربر شناسایی نشد." });
                }

                var filters = await _searchService.LoadSavedFilters(userId, entityType);

                return Json(new { success = true, filters });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"خطا در بارگذاری فیلترها: {ex.Message}" });
            }
        }

        // POST: Search/DeleteSavedFilter
        [HttpPost]
        public async Task<IActionResult> DeleteSavedFilter(int filterId)
        {
            try
            {
                var userId = long.Parse(User.FindFirst("UserId")?.Value ?? "0");
                if (userId == 0)
                {
                    return Json(new { success = false, message = "کاربر شناسایی نشد." });
                }

                await _searchService.DeleteSavedFilter(filterId, userId);

                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"خطا در حذف فیلتر: {ex.Message}" });
            }
        }

        // GET: Search/GetSavedFilter
        public async Task<IActionResult> GetSavedFilter(int filterId)
        {
            try
            {
                var userId = long.Parse(User.FindFirst("UserId")?.Value ?? "0");
                if (userId == 0)
                {
                    return Json(new { success = false, message = "کاربر شناسایی نشد." });
                }

                var filter = await _searchService.GetSavedFilter(filterId, userId);
                if (filter == null)
                {
                    return Json(new { success = false, message = "فیلتر یافت نشد." });
                }

                return Json(new { success = true, filter });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"خطا در دریافت فیلتر: {ex.Message}" });
            }
        }
    }
}
