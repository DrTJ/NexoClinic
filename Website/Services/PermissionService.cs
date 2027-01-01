using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using RoyaClinic.DAL.Models;
using System.Security.Claims;
using System.Threading.Tasks;
using RoyaClinic.Website.Authorization;

namespace RoyaClinic.Website.Services
{
    public class PermissionService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly UserManager<AspNetUser> _userManager;

        public PermissionService(IHttpContextAccessor httpContextAccessor, UserManager<AspNetUser> userManager)
        {
            _httpContextAccessor = httpContextAccessor;
            _userManager = userManager;
        }

        /// <summary>
        /// Gets the current user's ID
        /// </summary>
        public int? GetCurrentUserId()
        {
            var userIdString = _httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userIdString) || !int.TryParse(userIdString, out var userId))
                return null;
            return userId;
        }

        /// <summary>
        /// Checks if the current user has a specific role
        /// </summary>
        public async Task<bool> HasRoleAsync(string roleName)
        {
            var user = await GetCurrentUserAsync();
            if (user == null) return false;

            return await _userManager.IsInRoleAsync(user, roleName);
        }

        /// <summary>
        /// Checks if the current user has admin role
        /// </summary>
        public async Task<bool> IsAdminAsync()
        {
            return await HasRoleAsync(AuthorizationConstants.AdminRole);
        }

        /// <summary>
        /// Checks if the current user has doctor role
        /// </summary>
        public async Task<bool> IsDoctorAsync()
        {
            return await HasRoleAsync(AuthorizationConstants.DoctorRole);
        }

        /// <summary>
        /// Checks if the current user has receptionist role
        /// </summary>
        public async Task<bool> IsReceptionistAsync()
        {
            return await HasRoleAsync(AuthorizationConstants.ReceptionistRole);
        }

        /// <summary>
        /// Checks if the current user has nurse role
        /// </summary>
        public async Task<bool> IsNurseAsync()
        {
            return await HasRoleAsync(AuthorizationConstants.NurseRole);
        }

        /// <summary>
        /// Checks if the current user is medical staff (Doctor, Nurse, Admin)
        /// </summary>
        public async Task<bool> IsMedicalStaffAsync()
        {
            var user = await GetCurrentUserAsync();
            if (user == null) return false;

            return await _userManager.IsInRoleAsync(user, AuthorizationConstants.DoctorRole) ||
                   await _userManager.IsInRoleAsync(user, AuthorizationConstants.NurseRole) ||
                   await _userManager.IsInRoleAsync(user, AuthorizationConstants.AdminRole);
        }

        /// <summary>
        /// Checks if the current user is clinic staff (all roles except patient)
        /// </summary>
        public async Task<bool> IsClinicStaffAsync()
        {
            var user = await GetCurrentUserAsync();
            if (user == null) return false;

            return await _userManager.IsInRoleAsync(user, AuthorizationConstants.AdminRole) ||
                   await _userManager.IsInRoleAsync(user, AuthorizationConstants.DoctorRole) ||
                   await _userManager.IsInRoleAsync(user, AuthorizationConstants.ReceptionistRole) ||
                   await _userManager.IsInRoleAsync(user, AuthorizationConstants.NurseRole);
        }

        /// <summary>
        /// Checks if the current user has a specific claim
        /// </summary>
        public bool HasClaim(string claimType, string claimValue)
        {
            return _httpContextAccessor.HttpContext?.User?.HasClaim(claimType, claimValue) ?? false;
        }

        /// <summary>
        /// Checks if the current user has a specific permission claim
        /// </summary>
        public bool HasPermission(string permission)
        {
            return HasClaim("Permission", permission);
        }

        /// <summary>
        /// Checks if the current user can access patient management
        /// </summary>
        public bool CanManagePatients()
        {
            return HasPermission(AuthorizationConstants.PatientManagementClaim);
        }

        /// <summary>
        /// Checks if the current user can access appointment management
        /// </summary>
        public bool CanManageAppointments()
        {
            return HasPermission(AuthorizationConstants.AppointmentManagementClaim);
        }

        /// <summary>
        /// Checks if the current user can access visit management
        /// </summary>
        public bool CanManageVisits()
        {
            return HasPermission(AuthorizationConstants.VisitManagementClaim);
        }

        /// <summary>
        /// Checks if the current user can access billing management
        /// </summary>
        public bool CanManageBilling()
        {
            return HasPermission(AuthorizationConstants.BillingManagementClaim);
        }

        /// <summary>
        /// Checks if the current user can view reports
        /// </summary>
        public bool CanViewReports()
        {
            return HasPermission(AuthorizationConstants.ReportViewingClaim);
        }

        /// <summary>
        /// Checks if the current user can manage users
        /// </summary>
        public bool CanManageUsers()
        {
            return HasPermission(AuthorizationConstants.UserManagementClaim);
        }

        /// <summary>
        /// Checks if the current user can perform system administration
        /// </summary>
        public bool CanAdministerSystem()
        {
            return HasPermission(AuthorizationConstants.SystemAdministrationClaim);
        }

        /// <summary>
        /// Gets the current user
        /// </summary>
        private async Task<AspNetUser?> GetCurrentUserAsync()
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue) return null;

            return await _userManager.FindByIdAsync(userId.Value.ToString());
        }

        /// <summary>
        /// Gets accessible data filter for the current user
        /// Returns a filter expression that can be applied to queries
        /// </summary>
        public async Task<string> GetDataAccessFilterAsync()
        {
            if (await IsAdminAsync())
            {
                return "All"; // No filter needed
            }
            else if (await IsDoctorAsync())
            {
                var userId = GetCurrentUserId();
                return $"DoctorId:{userId}"; // Only their own appointments/visits
            }
            else if (await IsReceptionistAsync())
            {
                return "Receptionist"; // Can see all but not modify sensitive data
            }

            return "None"; // No access
        }
    }
}
