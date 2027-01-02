using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.DataProtection;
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
    private bool _dropped;

    // Every test starts the application, and each one would hold a file watcher. Linux allows 128 of them.
    static ClinicApp() => Environment.SetEnvironmentVariable("DOTNET_USE_POLLING_FILE_WATCHER", "1");

    /// <summary>More settings. Fill them before the first use of the app.</summary>
    public Dictionary<string, string> Settings { get; } = new();

    /// <summary>Answers for the payment and SMS companies. No test calls the real ones.</summary>
    public FakeCompanies Companies { get; } = new();
    private readonly string _databaseName = Guid.NewGuid().ToString();
    private readonly string _files = Path.Combine(Path.GetTempPath(), "clinic-tests-" + Guid.NewGuid());

    /// <summary>
    /// Set CLINIC_TEST_POSTGRES to a server connection string, without a database, to run every
    /// test on PostgreSQL. Each test creates and drops its own database.
    /// </summary>
    public static readonly string? Postgres = Environment.GetEnvironmentVariable("CLINIC_TEST_POSTGRES");

    public static string PostgresDatabase(string name) => $"{Postgres};Database=clinic_test_{name};Pooling=false";

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);
        if (Postgres != null)
        {
            using var scope = host.Services.CreateScope();
            scope.ServiceProvider.GetRequiredService<ClinicDataContext>().Database.EnsureCreated();
        }
        return host;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && Postgres != null && !_dropped)
        {
            _dropped = true;
            using var scope = Services.CreateScope();
            scope.ServiceProvider.GetRequiredService<ClinicDataContext>().Database.EnsureDeleted();
        }
        base.Dispose(disposing);
        if (disposing && Directory.Exists(_files))
            Directory.Delete(_files, recursive: true);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Production");
        builder.UseSetting("ConnectionStrings:DefaultConnection", "Server=unused.invalid");
        builder.UseSetting("Jwt:Key", "regression-test-key-that-is-never-used-elsewhere");
        builder.UseSetting("FileStorage:LocalPath", _files);
        builder.UseSetting("Database:SettingsPath", Path.Combine(_files, "database"));
        foreach (var (key, value) in Settings)
            builder.UseSetting(key, value);
        if (Postgres != null)
        {
            builder.UseSetting("Database:Provider", "PostgreSql");
            builder.UseSetting("ConnectionStrings:DefaultConnection", PostgresDatabase(_databaseName));
        }
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IHostedService>();
            services.AddHttpClient<RoyaClinic.Website.Services.Gateways.GatewayClient>().ConfigurePrimaryHttpMessageHandler(() => Companies);
            if (Postgres != null)
                return;
            services.RemoveAll<DbContextOptions<ClinicDataContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<ClinicDataContext>>();
            services.AddDbContext<ClinicDataContext>((sp, o) => o.UseInMemoryDatabase(_databaseName)
                .AddInterceptors(sp.GetRequiredService<RoyaClinic.DAL.AuditLogInterceptor>()));
        });
    }

    /// <summary>A company's key as the application stores it.</summary>
    public string Protect(string key) => Services.GetRequiredService<IDataProtectionProvider>().CreateProtector("Gateways.v1").Protect(key);

    public void StoreFile(string name, string content)
    {
        Directory.CreateDirectory(_files);
        File.WriteAllText(Path.Combine(_files, name), content);
    }

    public HttpClient Browser() => CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false,
        BaseAddress = new Uri("https://localhost")
    });

    public async Task<T> Db<T>(Func<ClinicDataContext, Task<T>> work)
    {
        using var scope = Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<ClinicScope>().UseAllClinics();
        var db = scope.ServiceProvider.GetRequiredService<ClinicDataContext>();
        db.SavingChanges += (_, _) =>
        {
            foreach (var entry in db.ChangeTracker.Entries<IClinicOwned>().Where(e => e.State == EntityState.Added && e.Entity.ClinicId == 0))
                entry.Entity.ClinicId = 1;
        };
        var result = await work(db);
        if (Postgres != null)
            await ResetCounters(db);
        return result;
    }

    public Task<int> AddUser(string name, params string[] roles) => AddUserIn(1, name, roles);

    public async Task<int> AddUserIn(int? clinicId, string name, params string[] roles)
    {
        if (clinicId.HasValue)
            await EnsureClinic(clinicId.Value);
        using var scope = Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AspNetUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<AspNetRole>>();
        // The user name differs from the email on purpose: sign-in is by email.
        var user = new AspNetUser { UserName = name, Email = $"{name}@example.test", ClinicId = clinicId, EmailConfirmed = true };
        Assert.True((await users.CreateAsync(user, Password)).Succeeded);
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new AspNetRole { Name = role });
            Assert.True((await users.AddToRoleAsync(user, role)).Succeeded);
        }
        return user.Id;
    }

    public Task<int> EnsureClinic(int id) => Db(async db =>
    {
        if (!await db.Clinics.AnyAsync(c => c.ClinicId == id))
        {
            db.Clinics.Add(new Clinic { ClinicId = id, ClinicTitle = $"Clinic {id}" });
            db.ClinicSubscriptions.Add(TestData.Unlimited(id));
        }
        return await db.SaveChangesAsync();
    });

    public Task<HttpClient> SignedIn(string name, params string[] roles) => SignedInTo(1, name, roles);

    public async Task<HttpClient> SignedInTo(int? clinicId, string name, params string[] roles)
    {
        await AddUserIn(clinicId, name, roles);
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

    public Task<HttpClient> ApiClient(string name, params string[] roles) => ApiClientIn(1, name, roles);

    public async Task<HttpClient> ApiClientIn(int? clinicId, string name, params string[] roles)
    {
        await AddUserIn(clinicId, name, roles);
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
        if (!await db.Clinics.AnyAsync(c => c.ClinicId == 1))
        {
            db.Clinics.Add(new Clinic { ClinicId = 1, ClinicTitle = "Clinic 1" });
            db.ClinicSubscriptions.Add(TestData.Unlimited(1));
        }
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
        db.PaymentMethods.Add(new PaymentMethod { PaymentMethodId = 1, MethodName = "Cash", IsActive = true });
        db.PaymentMethods.Add(new PaymentMethod { PaymentMethodId = 2, MethodName = "Card", IsActive = true });
        return await db.SaveChangesAsync();
    });

    /// <summary>PostgreSQL does not count rows that were added with a fixed number.</summary>
    private static async Task ResetCounters(ClinicDataContext db)
    {
        foreach (var entity in db.Model.GetEntityTypes().Where(e => e.GetTableName() != null && e.GetViewName() == null))
        {
            var key = entity.FindPrimaryKey()?.Properties;
            if (key is not [{ ValueGenerated: Microsoft.EntityFrameworkCore.Metadata.ValueGenerated.OnAdd } id] || id.ClrType == typeof(string))
                continue;
            var table = $"dbo.\"{entity.GetTableName()}\"";
            await db.Database.ExecuteSqlRawAsync(
                $"SELECT setval(pg_get_serial_sequence('{table}', '{id.GetColumnName()}'), COALESCE(MAX(\"{id.GetColumnName()}\"), 1), MAX(\"{id.GetColumnName()}\") IS NOT NULL) FROM {table}");
        }
    }
}
