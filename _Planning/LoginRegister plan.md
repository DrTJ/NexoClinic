# Modern Bootstrap 5 RTL Login & Register (Employees)

## Scope

- Pure Bootstrap 5 RTL, remove AdminLTE from auth pages.
- Dedicated `Views/Shared/_AuthLayout.cshtml` (centered card, gradient background, no navbar/footer).
- Redesign `Views/Account/Login.cshtml` and `Register.cshtml` to be clean, accessible, RTL-friendly.
- Extend `RegisterViewModel` with `FirstName`, `LastName` (required, max 50).
- Update `AccountController.Register` to store names as claims (defer `Employee` creation to HR onboarding).
- Add minimal auth styles to `wwwroot/css/site.css`.

## Files to Change / Add

- Add: `Website/Views/Shared/_AuthLayout.cshtml` (uses Bootstrap RTL, includes `@RenderBody()` and validation scripts section; no navbar/footer).
- Update: `Website/Views/Account/Login.cshtml` to:
  - Use `Layout = "~/Views/Shared/_AuthLayout.cshtml"`.
  - Replace AdminLTE markup with Bootstrap card form (labels per `UI_PATTERNS.md`).
  - Include `asp-validation-summary`, `asp-validation-for`, `asp-for`.
  - Include hidden `ReturnUrl` if present.
- Update: `Website/Views/Account/Register.cshtml` to:
  - Use `_AuthLayout`.
  - Add labeled fields for Email, Username, Password, Confirm, Phone, FirstName, LastName.
- Update: `Website/Models/RegisterViewModel.cs` to add:
  - `FirstName` and `LastName` with `[Required]`, `[StringLength(50)]`, `[Display(Name = "...")]`.
- Update: `Website/Controllers/AccountController.cs` to add claims after user creation:
  - `using System.Security.Claims;`
  - After successful `_userManager.CreateAsync(user, model.Password)`, call:
    ```
    await _userManager.AddClaimsAsync(user, new[]
    {
        new Claim(ClaimTypes.GivenName, model.FirstName),
        new Claim(ClaimTypes.Surname, model.LastName)
    });
    ```

- Update: `Website/wwwroot/css/site.css` with small auth helpers (e.g., `.auth-bg`, `.auth-card`).

## Notes

- Keep Persian labels/placeholders and `dir="rtl"` on `_AuthLayout` root `<html>`.
- Follow `UI_PATTERNS.md`: explicit `<label>` for each field; avoid heavy input groups.
- Keep unobtrusive validation scripts via `_ValidationScriptsPartial`.
- No DB changes; no `Employee` entity creation.