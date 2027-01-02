using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Services.Databases;
using RoyaClinic.Website.Authorization;
using RoyaClinic.Website.Models;
using System.Linq;
using System.Threading.Tasks;
using System.Security.Claims;

namespace RoyaClinic.Website.Controllers
{
    [Authorize(Policy = AuthorizationConstants.SuperAdminOrAdminPolicy)]
    public class RoleManagementController : Controller
    {
        private readonly UserManager<AspNetUser> _userManager;
        private readonly RoleManager<AspNetRole> _roleManager;
        private readonly ClinicDataContext _context;
        private readonly ClinicScope _scope;

        public RoleManagementController(
            UserManager<AspNetUser> userManager,
            RoleManager<AspNetRole> roleManager,
            ClinicDataContext context, ClinicScope scope)
        {
            _scope = scope;
            _userManager = userManager;
            _roleManager = roleManager;
            _context = context;
        }

        // GET: RoleManagement
        public async Task<IActionResult> Index()
        {
            var isSuperAdmin = User.IsInRole(AuthorizationConstants.SuperAdminRole);
            var users = await _userManager.Users
                .Where(u => isSuperAdmin || (u.ClinicId != null && u.ClinicId == _scope.ClinicId)).ToListAsync();

            // Get employee data by email
            var emails = users.Where(u => !string.IsNullOrEmpty(u.Email)).Select(u => u.Email!).ToList();
            var employees = await _context.Employees
                .Where(e => emails.Contains(e.Email))
                .ToDictionaryAsync(e => e.Email, e => $"{e.FirstName} {e.LastName}");

            var userRoleViewModels = new List<UserRoleViewModel>();

            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);
                var employeeName = !string.IsNullOrEmpty(user.Email) && employees.TryGetValue(user.Email, out var name) ? name : "N/A";

                userRoleViewModels.Add(new UserRoleViewModel
                {
                    UserId = user.Id,
                    UserName = user.UserName ?? "",
                    Email = user.Email ?? "",
                    EmployeeName = employeeName,
                    CurrentRoles = roles.ToList(),
                    AvailableRoles = new List<string>
                    {
                        AuthorizationConstants.AdminRole,
                        AuthorizationConstants.DoctorRole,
                        AuthorizationConstants.ReceptionistRole,
                        AuthorizationConstants.NurseRole
                    }
                });
            }

            return View(userRoleViewModels);
        }

        // GET: RoleManagement/Details/5
        public async Task<IActionResult> Details(string id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var user = await FindUser(id);
            if (user == null)
            {
                return NotFound();
            }

            var currentRoles = await _userManager.GetRolesAsync(user);
            var employee = await _context.Employees
                .FirstOrDefaultAsync(e => e.Email == user.Email);

            var userClaims = await _userManager.GetClaimsAsync(user);
            var userTokens = await _context.UserTokens
                .Where(t => t.UserId == user.Id)
                .ToListAsync();
            var userLogins = await _context.UserLogins
                .Where(l => l.UserId == user.Id)
                .ToListAsync();

            var model = new UserDetailsViewModel
            {
                UserId = user.Id,
                UserName = user.UserName ?? "",
                Email = user.Email ?? "",
                PhoneNumber = user.PhoneNumber ?? "",
                EmployeeName = employee != null ? $"{employee.FirstName} {employee.LastName}" : "N/A",
                CurrentRoles = currentRoles.ToList(),
                CreatedDate = null, // This would need to be stored separately if needed
                LastLogin = null, // This would need additional tracking if needed
                IsLockedOut = await _userManager.IsLockedOutAsync(user),
                UserClaims = userClaims.Select(c => new UserClaimViewModel
                {
                    Id = 0, // Claims don't have IDs in Identity, we'll handle this differently
                    ClaimType = c.Type,
                    ClaimValue = c.Value
                }).ToList(),
                UserTokens = userTokens.Select(t => new UserTokenViewModel
                {
                    LoginProvider = t.LoginProvider,
                    Name = t.Name,
                    Value = t.Value
                }).ToList(),
                UserLogins = userLogins.Select(l => new UserLoginViewModel
                {
                    LoginProvider = l.LoginProvider,
                    ProviderKey = l.ProviderKey,
                    ProviderDisplayName = l.ProviderDisplayName ?? l.LoginProvider
                }).ToList()
            };

            return View(model);
        }

        // GET: RoleManagement/EditUser/5
        public async Task<IActionResult> EditUser(string id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var user = await FindUser(id);
            if (user == null)
            {
                return NotFound();
            }

            var currentRoles = await _userManager.GetRolesAsync(user);
            var employee = await _context.Employees
                .FirstOrDefaultAsync(e => e.Email == user.Email);

            var model = new UserEditViewModel
            {
                UserId = user.Id.ToString(),
                UserName = user.UserName ?? "",
                Email = user.Email ?? "",
                PhoneNumber = user.PhoneNumber ?? "",
                EmployeeName = employee != null ? $"{employee.FirstName} {employee.LastName}" : "N/A",
                SelectedRoles = currentRoles.ToList(),
                ClinicId = user.ClinicId
            };

            ViewBag.AvailableRoles = GetAssignableRoles();
            await LoadClinics();

            return View(model);
        }

        // POST: RoleManagement/EditUser/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditUser(string id, UserEditViewModel model)
        {
            if (id != model.UserId)
            {
                return NotFound();
            }

            var user = await FindUser(id);
            if (user == null)
            {
                return NotFound();
            }

            if (!await MayManage(user, model.SelectedRoles))
            {
                return Forbid();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    // Update user information
                    user.UserName = model.UserName;
                    user.Email = model.Email;
                    user.PhoneNumber = model.PhoneNumber;
                    if (User.IsInRole(AuthorizationConstants.SuperAdminRole))
                    {
                        user.ClinicId = model.ClinicId;
                    }

                    var result = await _userManager.UpdateAsync(user);
                    if (!result.Succeeded)
                    {
                        ModelState.AddModelError("", "Error updating user information.");
                        return View(model);
                    }

                    // Update roles
                    var currentRoles = await _userManager.GetRolesAsync(user);
                    var removeResult = await _userManager.RemoveFromRolesAsync(user, currentRoles);
                    if (!removeResult.Succeeded)
                    {
                        ModelState.AddModelError("", "Error removing current roles.");
                        return View(model);
                    }

                    if (model.SelectedRoles != null && model.SelectedRoles.Any())
                    {
                        var addResult = await _userManager.AddToRolesAsync(user, model.SelectedRoles);
                        if (!addResult.Succeeded)
                        {
                            ModelState.AddModelError("", "Error adding selected roles.");
                            return View(model);
                        }
                    }

                    TempData["SuccessMessage"] = "User updated successfully.";
                    return RedirectToAction(nameof(Details), new { id });
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"Error updating user: {ex.Message}");
                }
            }

            ViewBag.AvailableRoles = GetAssignableRoles();
            await LoadClinics();

            return View(model);
        }

        // GET: RoleManagement/ResetPassword/5
        public async Task<IActionResult> ResetPassword(string id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var user = await FindUser(id);
            if (user == null)
            {
                return NotFound();
            }

            var model = new ResetPasswordViewModel
            {
                UserId = user.Id,
                Email = user.Email ?? ""
            };

            return View(model);
        }

        // POST: RoleManagement/ResetPassword/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(int id, ResetPasswordViewModel model)
        {
            if (id != model.UserId)
            {
                return NotFound();
            }

            var user = await FindUser(id.ToString());
            if (user == null)
            {
                return NotFound();
            }

            if (!await MayManage(user))
            {
                return Forbid();
            }

            if (ModelState.IsValid)
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                var result = await _userManager.ResetPasswordAsync(user, token, model.NewPassword);

                if (result.Succeeded)
                {
                    TempData["SuccessMessage"] = "Password reset successfully.";
                    return RedirectToAction(nameof(Details), new { id });
                }
                else
                {
                    foreach (var error in result.Errors)
                    {
                        ModelState.AddModelError("", error.Description);
                    }
                }
            }

            return View(model);
        }

        // POST: RoleManagement/ToggleLockout/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleLockout(string id)
        {
            var user = await FindUser(id);
            if (user == null)
            {
                return NotFound();
            }

            if (!await MayManage(user))
            {
                return Forbid();
            }

            if (await _userManager.IsLockedOutAsync(user))
            {
                // Unlock user
                var result = await _userManager.SetLockoutEndDateAsync(user, null);
                if (result.Succeeded)
                {
                    TempData["SuccessMessage"] = "User unlocked successfully.";
                }
                else
                {
                    TempData["ErrorMessage"] = "Error unlocking user.";
                }
            }
            else
            {
                // Lock user
                var result = await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.Now.AddYears(100));
                if (result.Succeeded)
                {
                    TempData["SuccessMessage"] = "User locked successfully.";
                }
                else
                {
                    TempData["ErrorMessage"] = "Error locking user.";
                }
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        // GET: RoleManagement/ManageClaims/5
        public async Task<IActionResult> ManageClaims(string id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var user = await FindUser(id);
            if (user == null)
            {
                return NotFound();
            }

            ViewBag.UserId = id;
            ViewBag.UserName = user.UserName ?? user.Email;

            // Get existing claims
            var claims = await _userManager.GetClaimsAsync(user);
            return View(claims);
        }

        // POST: RoleManagement/AddClaim
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddClaim(string userId, string claimType, string claimValue)
        {
            var user = await FindUser(userId);
            if (user == null)
            {
                return NotFound();
            }

            if (!await MayManage(user))
            {
                return Forbid();
            }

            if (DatabaseSignIn.IsReserved(claimType?.Trim() ?? ""))
            {
                // Roles and clinics given as a claim would bypass the checks on those pages.
                TempData["ErrorMessage"] = "This claim is set by the system.";
            }
            else if (!string.IsNullOrWhiteSpace(claimType) && !string.IsNullOrWhiteSpace(claimValue))
            {
                var result = await _userManager.AddClaimAsync(user, new System.Security.Claims.Claim(claimType, claimValue));
                if (result.Succeeded)
                {
                    TempData["SuccessMessage"] = "Claim added successfully.";
                }
                else
                {
                    TempData["ErrorMessage"] = "Error adding claim.";
                }
            }

            return RedirectToAction(nameof(ManageClaims), new { id = userId });
        }

        // POST: RoleManagement/RemoveClaim
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveClaim(string userId, string claimType, string claimValue)
        {
            var user = await FindUser(userId);
            if (user == null)
            {
                return NotFound();
            }

            if (!await MayManage(user))
            {
                return Forbid();
            }

            var result = await _userManager.RemoveClaimAsync(user, new System.Security.Claims.Claim(claimType, claimValue));
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Claim removed successfully.";
            }
            else
            {
                TempData["ErrorMessage"] = "Error removing claim.";
            }

            return RedirectToAction(nameof(ManageClaims), new { id = userId });
        }

        // POST: RoleManagement/RemoveToken
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveToken(string userId, string loginProvider, string name)
        {
            var user = await FindUser(userId);
            if (user == null)
            {
                return NotFound();
            }
            if (!await MayManage(user))
            {
                return Forbid();
            }

            var token = await _context.UserTokens
                .FirstOrDefaultAsync(t => t.UserId == user.Id && t.LoginProvider == loginProvider && t.Name == name);

            if (token != null)
            {
                _context.UserTokens.Remove(token);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Token removed successfully.";
            }
            else
            {
                TempData["ErrorMessage"] = "Token not found.";
            }

            return RedirectToAction(nameof(Details), new { id = userId });
        }

        // POST: RoleManagement/RemoveLogin
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveLogin(string userId, string loginProvider, string providerKey)
        {
            var user = await FindUser(userId);
            if (user == null)
            {
                return NotFound();
            }

            if (!await MayManage(user))
            {
                return Forbid();
            }

            var result = await _userManager.RemoveLoginAsync(user, loginProvider, providerKey);
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "External login removed successfully.";
            }
            else
            {
                TempData["ErrorMessage"] = "Error removing external login.";
            }

            return RedirectToAction(nameof(Details), new { id = userId });
        }

        // GET: RoleManagement/Edit/5
        public async Task<IActionResult> Edit(string id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var user = await FindUser(id);
            if (user == null)
            {
                return NotFound();
            }

            var currentRoles = await _userManager.GetRolesAsync(user);
            var employee = await _context.Employees
                .FirstOrDefaultAsync(e => e.Email == user.Email);

            var model = new UserRoleEditViewModel
            {
                UserId = user.Id.ToString(),
                UserName = user.UserName ?? "",
                Email = user.Email ?? "",
                EmployeeName = employee != null ? $"{employee.FirstName} {employee.LastName}" : "N/A",
                CurrentRoles = currentRoles.ToList(),
                SelectedRoles = currentRoles.ToList()
            };

            // Add all available roles
            ViewBag.AvailableRoles = GetAssignableRoles();

            return View(model);
        }

        // POST: RoleManagement/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, UserRoleEditViewModel model)
        {
            if (id != model.UserId)
            {
                return NotFound();
            }

            var user = await FindUser(id);
            if (user == null)
            {
                return NotFound();
            }

            if (!await MayManage(user, model.SelectedRoles))
            {
                return Forbid();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    // Get current roles
                    var currentRoles = await _userManager.GetRolesAsync(user);

                    // Remove current roles
                    var removeResult = await _userManager.RemoveFromRolesAsync(user, currentRoles);
                    if (!removeResult.Succeeded)
                    {
                        ModelState.AddModelError("", "Error removing current roles.");
                        return View(model);
                    }

                    // Add selected roles
                    if (model.SelectedRoles != null && model.SelectedRoles.Any())
                    {
                        var addResult = await _userManager.AddToRolesAsync(user, model.SelectedRoles);
                        if (!addResult.Succeeded)
                        {
                            ModelState.AddModelError("", "Error adding selected roles.");
                            return View(model);
                        }
                    }

                    TempData["SuccessMessage"] = "User roles updated successfully.";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"Error updating roles: {ex.Message}");
                }
            }

            // Repopulate ViewBag on error
            ViewBag.AvailableRoles = GetAssignableRoles();

            return View(model);
        }

        // GET: RoleManagement/Create
        public IActionResult Create()
        {
            var model = new UserRoleCreateViewModel();

            ViewBag.AvailableRoles = GetAssignableRoles();

            return View(model);
        }

        // POST: RoleManagement/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(UserRoleCreateViewModel model)
        {
            if (!await MayManage(null, model.SelectedRoles))
            {
                return Forbid();
            }

            if (_scope.ClinicId == null && !(model.SelectedRoles?.Contains(AuthorizationConstants.SuperAdminRole) ?? false))
            {
                ModelState.AddModelError("", "ابتدا یک کلینیک انتخاب کنید");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    // Check if user already exists
                    var existingUser = await _userManager.FindByEmailAsync(model.Email);
                    if (existingUser != null)
                    {
                        ModelState.AddModelError("Email", "A user with this email already exists.");
                        return View(model);
                    }

                    // Create new user
                    var user = new AspNetUser
                    {
                        UserName = model.UserName,
                        Email = model.Email,
                        ClinicId = _scope.ClinicId,
                        EmailConfirmed = true // Auto-confirm for admin-created users
                    };

                    var result = await _userManager.CreateAsync(user, model.Password);
                    if (result.Succeeded)
                    {
                        // Add selected roles
                        if (model.SelectedRoles != null && model.SelectedRoles.Any())
                        {
                            await _userManager.AddToRolesAsync(user, model.SelectedRoles);
                        }

                        TempData["SuccessMessage"] = "User created successfully.";
                        return RedirectToAction(nameof(Index));
                    }
                    else
                    {
                        foreach (var error in result.Errors)
                        {
                            ModelState.AddModelError("", error.Description);
                        }
                    }
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"Error creating user: {ex.Message}");
                }
            }

            ViewBag.AvailableRoles = GetAssignableRoles();

            return View(model);
        }

        // POST: RoleManagement/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            var user = await FindUser(id);
            if (user == null)
            {
                return NotFound();
            }

            if (!await MayManage(user))
            {
                return Forbid();
            }

            // Prevent deletion of the current admin user
            if (user.Id.ToString() == User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value)
            {
                TempData["ErrorMessage"] = "You cannot delete your own account.";
                return RedirectToAction(nameof(Index));
            }

            var result = await _userManager.DeleteAsync(user);
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "User deleted successfully.";
            }
            else
            {
                TempData["ErrorMessage"] = "Error deleting user.";
            }

            return RedirectToAction(nameof(Index));
        }

        /// <summary>An administrator only reaches the accounts of their own clinic.</summary>
        private async Task<AspNetUser?> FindUser(string? id)
        {
            var user = id == null ? null : await _userManager.FindByIdAsync(id);
            return user != null && (User.IsInRole(AuthorizationConstants.SuperAdminRole)
                || (user.ClinicId != null && user.ClinicId == _scope.ClinicId)) ? user : null;
        }

        private async Task LoadClinics()
        {
            if (User.IsInRole(AuthorizationConstants.SuperAdminRole))
            {
                ViewBag.Clinics = await _context.Clinics.IgnoreQueryFilters().Where(c => !c.IsDeleted)
                    .OrderBy(c => c.ClinicTitle).ToListAsync();
            }
        }

        private string[] GetAssignableRoles()
        {
            var roles = new List<string>
            {
                AuthorizationConstants.AdminRole,
                AuthorizationConstants.DoctorRole,
                AuthorizationConstants.ReceptionistRole,
                AuthorizationConstants.NurseRole
            };
            if (User.IsInRole(AuthorizationConstants.SuperAdminRole))
            {
                roles.Insert(0, AuthorizationConstants.SuperAdminRole);
            }
            return roles.ToArray();
        }

        /// <summary>
        /// Only a super admin may change another super admin or hand out that role.
        /// </summary>
        private async Task<bool> MayManage(AspNetUser? user, IEnumerable<string>? newRoles = null) =>
            User.IsInRole(AuthorizationConstants.SuperAdminRole)
            || !((newRoles?.Contains(AuthorizationConstants.SuperAdminRole, StringComparer.OrdinalIgnoreCase) ?? false)
                || (user != null && await _userManager.IsInRoleAsync(user, AuthorizationConstants.SuperAdminRole)));

        private bool UserExists(int id)
        {
            return _userManager.Users.Any(u => u.Id == id);
        }
    }
}
