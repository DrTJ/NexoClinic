using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.RegressionTests;

/// <summary>Runs the real application, in Production mode, on an in-memory database.</summary>
public sealed class ClinicApp : WebApplicationFactory<Program>
{
    public const string Password = "Test-Pass1!";
    private readonly string _databaseName = Guid.NewGuid().ToString();
    private readonly string _files = Path.Combine(Path.GetTempPath(), "clinic-tests-" + Guid.NewGuid());

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Production");
        builder.UseSetting("ConnectionStrings:DefaultConnection", "Server=unused.invalid");
        builder.UseSetting("Jwt:Key", "regression-test-key-that-is-never-used-elsewhere");
        builder.UseSetting("FileStorage:LocalPath", _files);
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IHostedService>();
            services.RemoveAll<DbContextOptions<ClinicDataContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<ClinicDataContext>>();
            services.AddDbContext<ClinicDataContext>(o => o.UseInMemoryDatabase(_databaseName));
        });
    }

    public HttpClient Browser() => CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false,
        BaseAddress = new Uri("https://localhost")
    });

    public async Task<T> Db<T>(Func<ClinicDataContext, Task<T>> work)
    {
        using var scope = Services.CreateScope();
        return await work(scope.ServiceProvider.GetRequiredService<ClinicDataContext>());
    }

    public async Task<int> AddUser(string name, params string[] roles)
    {
        using var scope = Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AspNetUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<AspNetRole>>();
        // The user name differs from the email on purpose: sign-in is by email.
        var user = new AspNetUser { UserName = name, Email = $"{name}@example.test", EmailConfirmed = true };
        Assert.True((await users.CreateAsync(user, Password)).Succeeded);
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new AspNetRole { Name = role });
            Assert.True((await users.AddToRoleAsync(user, role)).Succeeded);
        }
        return user.Id;
    }

    public async Task<HttpClient> SignedIn(string name, params string[] roles)
    {
        await AddUser(name, roles);
        var browser = Browser();
        var response = await SignIn(browser, name, Password);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return browser;
    }

    public static Task<HttpResponseMessage> SignIn(HttpClient browser, string name, string password) =>
        Post(browser, "/Account/Login", "/Account/Login", new()
        {
            ["Email"] = $"{name}@example.test",
            ["Password"] = password
        });

    /// <summary>Loads a page for its anti-forgery token, then posts the form.</summary>
    public static async Task<HttpResponseMessage> Post(
        HttpClient browser, string formPage, string action, Dictionary<string, string> fields)
    {
        var page = await browser.GetAsync(formPage);
        var html = await page.Content.ReadAsStringAsync();
        Assert.True(page.StatusCode == HttpStatusCode.OK, $"{formPage}: {page.StatusCode} {page.Headers.Location}");
        fields["__RequestVerificationToken"] =
            Regex.Match(html, "__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
        return await browser.PostAsync(action, new FormUrlEncodedContent(fields));
    }

    public async Task<HttpClient> ApiClient(string name, params string[] roles)
    {
        await AddUser(name, roles);
        var client = Browser();
        var login = await client.PostAsJsonAsync("/api/v1/Auth/login",
            new { Email = $"{name}@example.test", Password });
        login.EnsureSuccessStatusCode();
        var token = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    /// <summary>One patient, doctor, 45 minute service, room in branch 7, and the statuses.</summary>
    public Task<int> SeedClinic() => Db(async db =>
    {
        db.Clinics.Add(new Clinic { ClinicId = 1, ClinicTitle = "Clinic" });
        db.ClinicBranches.Add(new ClinicBranch { ClinicBranchId = 7, ClinicId = 1, BranchTitle = "Main" });
        db.Departments.Add(new Department { DepartmentId = 1, ClinicBranchId = 7, DepartmentTitle = "Therapy" });
        db.RoomTypes.Add(new RoomType { RoomTypeId = 1, RoomTypeTitle = "Standard" });
        db.Rooms.Add(new Room { RoomId = 1, DepartmentId = 1, RoomTypeId = 1, RoomCode = "1", RoomTitle = "Room 1", Address = "", IsActive = true });
        db.Services.Add(new Service { ServiceId = 1, DepartmentId = 1, Name = "Massage", Description = "", Category = "", Duration = 45, Price = 100, IsActive = true });
        db.Employees.Add(TestData.Employee(1));
        db.Patients.Add(TestData.Patient(1));
        foreach (var (id, title) in new[] { (6, "Confirmed"), (2, "Completed"), (3, "Scheduled"), (4, "Cancelled"), (5, "No-Show") })
            db.AppointmentStatuses.Add(new AppointmentStatus { AppointmentStatusId = id, AppointmentStatusTitle = title, AppointmentStatusTitle_En = title });
        foreach (var (id, title) in new[] { (1, "Pending"), (3, "Partial"), (4, "Paid"), (6, "Refunded"), (7, "Overdue") })
            db.BillStatuses.Add(new BillStatus { BillStatusId = id, StatusName = title });
        return await db.SaveChangesAsync();
    });
}
