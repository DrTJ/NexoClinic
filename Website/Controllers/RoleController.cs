using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Authorization;
using RoyaClinic.Website.Models;
using System.Linq;
using System.Threading.Tasks;

namespace RoyaClinic.Website.Controllers
{
    [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
    public class RoleController : Controller
    {
        private readonly RoleManager<AspNetRole> _roleManager;
        private readonly UserManager<AspNetUser> _userManager;
        private readonly ClinicDataContext _context;

        public RoleController(
            RoleManager<AspNetRole> roleManager,
            UserManager<AspNetUser> userManager,
            ClinicDataContext context)
        {
            _roleManager = roleManager;
            _userManager = userManager;
            _context = context;
        }

        // GET: Role
        public async Task<IActionResult> Index()
        {
            var roles = await _roleManager.Roles.ToListAsync();

            var roleViewModels = new List<RoleViewModel>();

            foreach (var role in roles)
            {
                var userCount = await _userManager.GetUsersInRoleAsync(role.Name!);
                roleViewModels.Add(new RoleViewModel
                {
                    Id = role.Id,
                    Name = role.Name ?? "",
                    NormalizedName = role.NormalizedName ?? "",
                    UserCount = userCount.Count
                });
            }

            return View(roleViewModels);
        }

        // GET: Role/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var role = await _roleManager.FindByIdAsync(id.ToString());
            if (role == null)
            {
                return NotFound();
            }

            var users = await _userManager.GetUsersInRoleAsync(role.Name!);
            var roleClaims = await _roleManager.GetClaimsAsync(role);

            // Get employee data by email
            var emails = users.Where(u => !string.IsNullOrEmpty(u.Email)).Select(u => u.Email!).ToList();
            var employees = await _context.Employees
                .Where(e => emails.Contains(e.Email))
                .ToDictionaryAsync(e => e.Email, e => $"{e.FirstName} {e.LastName}");

            var userViewModels = users.Select(user => new UserRoleViewModel
            {
                UserId = user.Id,
                UserName = user.UserName ?? "",
                Email = user.Email ?? "",
                EmployeeName = !string.IsNullOrEmpty(user.Email) && employees.TryGetValue(user.Email, out var name) ? name : "N/A",
                CurrentRoles = new List<string> { role.Name! },
                AvailableRoles = new List<string>() // Not needed for display
            }).ToList();

            var model = new RoleDetailsViewModel
            {
                Id = role.Id,
                Name = role.Name ?? "",
                NormalizedName = role.NormalizedName ?? "",
                Users = userViewModels,
                RoleClaims = roleClaims.Select(c => new RoleClaimViewModel
                {
                    Id = 0, // Claims don't have IDs in Identity
                    ClaimType = c.Type,
                    ClaimValue = c.Value
                }).ToList()
            };

            return View(model);
        }

        // GET: Role/Create
        public IActionResult Create()
        {
            return View(new RoleCreateViewModel());
        }

        // POST: Role/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(RoleCreateViewModel model)
        {
            if (ModelState.IsValid)
            {
                var role = new AspNetRole
                {
                    Name = model.Name,
                    NormalizedName = model.Name.ToUpper()
                };

                var result = await _roleManager.CreateAsync(role);
                if (result.Succeeded)
                {
                    TempData["SuccessMessage"] = "Role created successfully.";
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

            return View(model);
        }

        // GET: Role/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var role = await _roleManager.FindByIdAsync(id.ToString());
            if (role == null)
            {
                return NotFound();
            }

            var model = new RoleEditViewModel
            {
                Id = role.Id,
                Name = role.Name ?? ""
            };

            return View(model);
        }

        // POST: Role/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, RoleEditViewModel model)
        {
            if (id != model.Id)
            {
                return NotFound();
            }

            var role = await _roleManager.FindByIdAsync(id.ToString());
            if (role == null)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                role.Name = model.Name;
                role.NormalizedName = model.Name.ToUpper();

                var result = await _roleManager.UpdateAsync(role);
                if (result.Succeeded)
                {
                    TempData["SuccessMessage"] = "Role updated successfully.";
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

            return View(model);
        }

        // GET: Role/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var role = await _roleManager.FindByIdAsync(id.ToString());
            if (role == null)
            {
                return NotFound();
            }

            var userCount = (await _userManager.GetUsersInRoleAsync(role.Name!)).Count;

            ViewBag.UserCount = userCount;
            return View(role);
        }

        // POST: Role/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var role = await _roleManager.FindByIdAsync(id.ToString());
            if (role == null)
            {
                return NotFound();
            }

            // Check if role has users
            var usersInRole = await _userManager.GetUsersInRoleAsync(role.Name!);
            if (usersInRole.Any())
            {
                TempData["ErrorMessage"] = $"Cannot delete role '{role.Name}' because it has {usersInRole.Count} user(s) assigned. Please remove all users from this role first.";
                return RedirectToAction(nameof(Index));
            }

            // Prevent deletion of built-in roles
            var builtInRoles = new[] { AuthorizationConstants.SuperAdminRole, AuthorizationConstants.AdminRole };
            if (builtInRoles.Contains(role.Name))
            {
                TempData["ErrorMessage"] = $"Cannot delete built-in role '{role.Name}'.";
                return RedirectToAction(nameof(Index));
            }

            var result = await _roleManager.DeleteAsync(role);
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Role deleted successfully.";
            }
            else
            {
                TempData["ErrorMessage"] = "Error deleting role.";
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: Role/ManageClaims/5
        public async Task<IActionResult> ManageClaims(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var role = await _roleManager.FindByIdAsync(id.ToString());
            if (role == null)
            {
                return NotFound();
            }

            ViewBag.RoleId = id;
            ViewBag.RoleName = role.Name;

            // Get existing claims
            var claims = await _roleManager.GetClaimsAsync(role);
            return View(claims);
        }

        // POST: Role/AddClaim
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddClaim(int roleId, string claimType, string claimValue)
        {
            var role = await _roleManager.FindByIdAsync(roleId.ToString());
            if (role == null)
            {
                return NotFound();
            }

            if (!string.IsNullOrWhiteSpace(claimType) && !string.IsNullOrWhiteSpace(claimValue))
            {
                var result = await _roleManager.AddClaimAsync(role, new System.Security.Claims.Claim(claimType, claimValue));
                if (result.Succeeded)
                {
                    TempData["SuccessMessage"] = "Claim added successfully.";
                }
                else
                {
                    TempData["ErrorMessage"] = "Error adding claim.";
                }
            }

            return RedirectToAction(nameof(ManageClaims), new { id = roleId });
        }

        // POST: Role/RemoveClaim
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveClaim(int roleId, string claimType, string claimValue)
        {
            var role = await _roleManager.FindByIdAsync(roleId.ToString());
            if (role == null)
            {
                return NotFound();
            }

            var result = await _roleManager.RemoveClaimAsync(role, new System.Security.Claims.Claim(claimType, claimValue));
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Claim removed successfully.";
            }
            else
            {
                TempData["ErrorMessage"] = "Error removing claim.";
            }

            return RedirectToAction(nameof(ManageClaims), new { id = roleId });
        }

        // POST: Role/RemoveUserFromRole
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveUserFromRole(int roleId, int userId)
        {
            var role = await _roleManager.FindByIdAsync(roleId.ToString());
            var user = await _userManager.FindByIdAsync(userId.ToString());

            if (role == null || user == null)
            {
                return NotFound();
            }

            var result = await _userManager.RemoveFromRoleAsync(user, role.Name!);
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = $"User removed from role '{role.Name}' successfully.";
            }
            else
            {
                TempData["ErrorMessage"] = "Error removing user from role.";
            }

            return RedirectToAction(nameof(Details), new { id = roleId });
        }
    }
}