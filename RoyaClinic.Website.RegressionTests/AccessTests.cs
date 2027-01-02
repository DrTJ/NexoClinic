using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace RoyaClinic.Website.RegressionTests;

public sealed class AccessTests : IDisposable
{
    private readonly ClinicApp _app = new();
    public void Dispose() => _app.Dispose();

    [Fact]
    public void Only_known_pages_are_public()
    {
        var open = _app.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .Where(e => e.Metadata.GetMetadata<IAllowAnonymous>() != null)
            .Select(e => e.Metadata.GetMetadata<ControllerActionDescriptor>())
            .Where(a => a != null)
            .Select(a => a!.ControllerName == "Account" ? "Account" : $"{a.ControllerName}.{a.ActionName}")
            .Distinct().Order();

        Assert.Equal(new[] { "Account", "Auth.Login", "ClinicSignup.Index", "Home.Error", "Home.Index", "Home.Privacy", "OnlinePayment.Return", "PatientSignup.Index", "PatientSignup.Start" }, open);
    }

    /// <summary>Anybody can sign up as a patient, so this list matters as much as the public one.</summary>
    [Fact]
    public async Task Only_known_pages_are_open_to_patients()
    {
        var policies = _app.Services.GetRequiredService<IAuthorizationPolicyProvider>();
        using var scope = _app.Services.CreateScope();
        var authorization = scope.ServiceProvider.GetRequiredService<IAuthorizationService>();
        var patient = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, "1"), new Claim(ClaimTypes.Role, "Patient") }, "test"));
        var open = new SortedSet<string>();
        foreach (var endpoint in _app.Services.GetRequiredService<EndpointDataSource>().Endpoints)
        {
            if (endpoint.Metadata.GetMetadata<ControllerActionDescriptor>() is not { } action || endpoint.Metadata.GetMetadata<IAllowAnonymous>() != null)
                continue;
            var policy = await AuthorizationPolicy.CombineAsync(policies, endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>()) ?? await policies.GetFallbackPolicyAsync();
            if (policy == null || (await authorization.AuthorizeAsync(patient, null, policy)).Succeeded)
                open.Add(action.ControllerName == "MyHealth" ? "MyHealth" : $"{action.ControllerName}.{action.ActionName}");
        }

        Assert.Equal(new[] { "Auth.ValidateToken", "MyHealth", "Password.Index" }, open);
    }

    [Theory]
    [InlineData("/Appointment")]
    [InlineData("/Appointment/Export")]
    [InlineData("/Waitlist")]
    [InlineData("/BankAccount")]
    [InlineData("/Clinic")]
    [InlineData("/Room")]
    [InlineData("/Insurance")]
    [InlineData("/Patient")]
    public async Task Pages_send_visitors_to_login(string url)
    {
        var response = await _app.Browser().GetAsync(url);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Account/Login", response.Headers.Location!.ToString());
    }

    [Theory]
    [InlineData("/Home/Dashboard")]
    [InlineData("/Appointment")]
    [InlineData("/Room")]
    public async Task A_user_without_a_role_is_refused(string url)
    {
        var browser = await _app.SignedIn("norole");
        var response = await browser.GetAsync(url);
        Assert.Contains("/Account/AccessDenied", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task Bank_accounts_are_for_administrators()
    {
        var nurse = await _app.SignedIn("nurse", "Nurse");
        Assert.Contains("AccessDenied", (await nurse.GetAsync("/BankAccount")).Headers.Location?.ToString());
        var admin = await _app.SignedIn("admin", "Admin");
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/BankAccount")).StatusCode);
    }

    [Fact]
    public async Task Registration_creates_the_first_admin_then_closes()
    {
        Dictionary<string, string> Form(string name) => new()
        {
            ["UserName"] = name, ["Email"] = $"{name}@example.test", ["FirstName"] = "A", ["LastName"] = "B",
            ["PhoneNumber"] = "09120000000", ["Password"] = ClinicApp.Password, ["ConfirmPassword"] = ClinicApp.Password
        };
        // Load both forms while registration is open, so the second post carries a valid token.
        var late = _app.Browser();
        var first = _app.Browser();
        var lateForm = Form("late");
        var html = await late.GetStringAsync("/Account/Register");
        lateForm["__RequestVerificationToken"] = System.Text.RegularExpressions.Regex
            .Match(html, "__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;

        await ClinicApp.Post(first, "/Account/Register", "/Account/Register", Form("owner"));
        Assert.Equal(HttpStatusCode.OK, (await first.GetAsync("/BankAccount")).StatusCode);

        var refused = await late.PostAsync("/Account/Register", new FormUrlEncodedContent(lateForm));
        Assert.Contains("/Account/Login", refused.Headers.Location?.ToString());
        Assert.Contains("/Account/Login", (await late.GetAsync("/Account/Register")).Headers.Location?.ToString());
        Assert.Equal(1, await _app.Db(db => Task.FromResult(db.Users.Count())));
    }

    [Fact]
    public async Task Repeated_wrong_passwords_lock_the_account()
    {
        await _app.AddUser("locked", "Nurse");
        var browser = _app.Browser();
        for (var i = 0; i < 5; i++) await ClinicApp.SignIn(browser, "locked", "wrong");
        var response = await ClinicApp.SignIn(browser, "locked", ClinicApp.Password);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode); // form shown again, not signed in
    }

    [Fact]
    public async Task Api_accepts_staff_tokens()
    {
        await _app.SeedClinic();
        var api = await _app.ApiClient("doctor", "Doctor");
        var result = await api.GetFromJsonAsync<JsonElement>("/api/v1/Patients");
        Assert.True(result.GetProperty("success").GetBoolean());
    }

    [Fact]
    public async Task Api_refuses_cookies_missing_roles_and_forged_tokens()
    {
        var cookie = await _app.SignedIn("admin", "Admin");
        Assert.Equal(HttpStatusCode.Unauthorized, (await cookie.GetAsync("/api/v1/Patients")).StatusCode);

        var noRole = await _app.ApiClient("norole");
        Assert.Equal(HttpStatusCode.Forbidden, (await noRole.GetAsync("/api/v1/Patients")).StatusCode);

        var forged = _app.Browser();
        forged.DefaultRequestHeaders.Authorization = new("Bearer", "eyJhbGciOiJub25lIn0.e30.");
        Assert.Equal(HttpStatusCode.Unauthorized, (await forged.GetAsync("/api/v1/Patients")).StatusCode);
    }

    [Fact]
    public async Task Styles_load_on_the_login_page_and_api_docs_are_hidden()
    {
        var browser = _app.Browser();
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/Account/Login")).StatusCode);
        Assert.Contains("/Account/Login", (await browser.GetAsync("/swagger/v1/swagger.json")).Headers.Location?.ToString());
        Assert.All(
            _app.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
                .Where(e => e.RoutePattern.RawText!.EndsWith(".css")),
            e => Assert.NotNull(e.Metadata.GetMetadata<IAllowAnonymous>()));
    }
}
