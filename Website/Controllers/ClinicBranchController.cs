using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Authorization;

namespace RoyaClinic.Website.Controllers
{
    [Authorize(Policy = AuthorizationConstants.ClinicStaffPolicy)]
    public class ClinicBranchController : Controller
    {
        private readonly ClinicBranchService _clinicBranchService;

        private readonly MoneyService _money;

        public ClinicBranchController(ClinicBranchService clinicBranchService, MoneyService money)
        {
            _money = money;
            _clinicBranchService = clinicBranchService;
        }

        /// <summary>
        /// Switches the current clinic branch for the user
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> SwitchBranch(int branchId)
        {
            if (!await _clinicBranchService.UserHasAccessToBranch(branchId))
            {
                TempData["ErrorMessage"] = "You don't have access to this clinic branch.";
                return Redirect(Request.Headers["Referer"].ToString() ?? Url.Action("Dashboard", "Home"));
            }

            if (await _clinicBranchService.SetCurrentClinicBranchId(branchId))
            {
                var branch = await _clinicBranchService.GetCurrentClinicBranch();
                TempData["SuccessMessage"] = $"Switched to clinic branch: {branch?.BranchTitle}";
            }
            else
            {
                TempData["ErrorMessage"] = "Failed to switch clinic branch.";
            }

            return Redirect(Request.Headers["Referer"].ToString() ?? Url.Action("Dashboard", "Home"));
        }

        /// <summary>
        /// Clears the current clinic branch selection
        /// </summary>
        [HttpGet]
        public IActionResult ClearBranch()
        {
            _clinicBranchService.ClearClinicBranchSelection();
            TempData["SuccessMessage"] = "Clinic branch selection cleared.";
            return Redirect(Request.Headers["Referer"].ToString() ?? Url.Action("Dashboard", "Home"));
        }

        /// <summary>
        /// Shows clinic branch management page (admin only)
        /// </summary>
        [Authorize(Policy = AuthorizationConstants.AdminOnlyPolicy)]
        public async Task<IActionResult> Index()
        {
            var branches = await _clinicBranchService.GetUserAccessibleClinicBranches();
            var currentBranch = await _clinicBranchService.GetCurrentClinicBranch();

            ViewBag.CurrentBranch = currentBranch;
            return View(branches);
        }

        /// <summary>
        /// Gets clinic branch statistics (API endpoint)
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetStatistics(int branchId)
        {
            if (!await _clinicBranchService.UserHasAccessToBranch(branchId))
            {
                return Unauthorized("Access denied to this clinic branch");
            }

            var statistics = await _clinicBranchService.GetClinicBranchStatistics(branchId);
            return Json(new
            {
                statistics.ClinicBranchId,
                statistics.AppointmentsCount,
                statistics.VisitsCount,
                statistics.BillsCount,
                MonthlyRevenueText = _money.Format(statistics.MonthlyRevenue)
            });
        }
    }
}