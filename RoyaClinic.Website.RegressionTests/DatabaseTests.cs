using System.Net;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Services.Databases;

namespace RoyaClinic.Website.RegressionTests;

/// <summary>Needs a real server: see ClinicApp.Postgres.</summary>
public sealed class PostgresFactAttribute : FactAttribute
{
    public PostgresFactAttribute()
    {
        if (ClinicApp.Postgres == null)
            Skip = "Set CLINIC_TEST_POSTGRES to run";
    }
}

public sealed class DatabaseTests : IDisposable
{
    private readonly ClinicApp _app = new();
    private readonly string _second = Guid.NewGuid().ToString();

    public void Dispose()
    {
        _app.Dispose();
        if (ClinicApp.Postgres != null)
        {
            using var db = Second();
            db.Database.EnsureDeleted();
        }
    }

    private ClinicDataContext Second() => new(new DbContextOptionsBuilder<ClinicDataContext>()
        .UseNpgsql(ClinicApp.PostgresDatabase(_second)).Options);

    private DatabaseConnectionStore Store => _app.Services.GetRequiredService<DatabaseConnectionStore>();

    private static Dictionary<string, string> Form(string database, string password = "test", string host = "127.0.0.1") => new()
    {
        ["Name"] = "Second", ["Provider"] = "PostgreSql", ["Host"] = host, ["Database"] = database,
        ["Username"] = "clinic", ["Password"] = password, ["Encrypt"] = "false"
    };

    private async Task<(HttpClient Browser, string Id)> SavedConnection()
    {
        await _app.SeedClinic();
        var browser = await _app.SignedIn("owner", "SuperAdmin");
        await ClinicApp.Post(browser, "/Database/Create", "/Database/Save", Form($"clinic_test_{_second}"));
        return (browser, Store.All.Single(c => !c.IsFromConfiguration).Id);
    }

    private static Task<HttpResponseMessage> Prepare(HttpClient browser, string id, bool everything, string password = ClinicApp.Password) =>
        ClinicApp.Post(browser, "/Database/Create", $"/Database/Prepare/{id}", new() { ["copyEverything"] = everything.ToString(), ["password"] = password });

    private static Task<HttpResponseMessage> Activate(HttpClient browser, string id, string password = ClinicApp.Password) =>
        ClinicApp.Post(browser, "/Database/Create", $"/Database/Activate/{id}", new() { ["password"] = password });

    [Fact]
    public async Task Only_the_super_admin_sees_databases()
    {
        var admin = await _app.SignedIn("admin", "Admin");
        Assert.Contains("AccessDenied", (await admin.GetAsync("/Database")).Headers.Location?.ToString());
        var owner = await _app.SignedIn("owner", "SuperAdmin");
        Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync("/Database")).StatusCode);
    }

    [Fact]
    public async Task Passwords_are_encrypted_on_disk_and_never_shown()
    {
        var owner = await _app.SignedIn("owner", "SuperAdmin");
        await ClinicApp.Post(owner, "/Database/Create", "/Database/Save", Form("elsewhere", "hunter2-secret", "no-such-host.invalid"));
        var saved = Store.All.Single(c => !c.IsFromConfiguration);
        Assert.Contains("hunter2-secret", saved.ConnectionString);

        foreach (var page in new[] { "/Database", $"/Database/Edit/{saved.Id}", $"/Database/Details/{saved.Id}" })
            Assert.DoesNotContain("hunter2", await owner.GetStringAsync(page));
        var folder = _app.Services.GetRequiredService<IConfiguration>()["Database:SettingsPath"]!;
        Assert.DoesNotContain("hunter2", await File.ReadAllTextAsync(Path.Combine(folder, "connections.json")));

        // The saved password is not sent to a different server unless it is typed again.
        var moved = Form("elsewhere", "", "attacker.invalid");
        moved["Id"] = saved.Id;
        Assert.Equal(HttpStatusCode.OK, (await ClinicApp.Post(owner, "/Database/Create", "/Database/Save", moved)).StatusCode);
        Assert.Contains("no-such-host", Store.Find(saved.Id)!.ConnectionString);
    }

    [Fact]
    public async Task An_unreachable_database_cannot_be_used()
    {
        var owner = await _app.SignedIn("owner", "SuperAdmin");
        var before = Store.Active.Id;
        await ClinicApp.Post(owner, "/Database/Create", "/Database/Save", Form("x", "x", "no-such-host.invalid"));
        await Activate(owner, Store.All.Single(c => !c.IsFromConfiguration).Id);
        Assert.Equal(before, Store.Active.Id);
    }

    [Fact]
    public void A_lost_choice_stops_the_app_instead_of_using_another_database()
    {
        var folder = Directory.CreateTempSubdirectory().FullName;
        var file = Path.Combine(folder, "connections.json");
        var configured = new DatabaseConnection(DatabaseConnectionStore.ConfigurationId, "c", DatabaseProvider.SqlServer, "Server=a");
        var protection = new EphemeralDataProtectionProvider();
        var store = new DatabaseConnectionStore(file, protection, configured);
        store.Save(new DatabaseConnection("1", "n", DatabaseProvider.PostgreSql, "Host=b"));
        store.Activate("1");

        Assert.Equal("Host=b", new DatabaseConnectionStore(file, protection, configured).Active.ConnectionString);
        Assert.Throws<InvalidOperationException>(() => new DatabaseConnectionStore(file, new EphemeralDataProtectionProvider(), configured));
        File.Delete(file);
        Assert.Equal("Server=a", new DatabaseConnectionStore(file, protection, configured).Active.ConnectionString);
    }

    [Theory]
    [InlineData(DatabaseProvider.SqlServer)]
    [InlineData(DatabaseProvider.PostgreSql)]
    public void The_creation_script_makes_every_table_once(DatabaseProvider provider)
    {
        var options = new DbContextOptionsBuilder<ClinicDataContext>();
        new DatabaseConnection("x", "x", provider, provider == DatabaseProvider.SqlServer ? "Server=x" : "Host=x").Configure(options);
        using var db = new ClinicDataContext(options.Options);
        var tables = System.Text.RegularExpressions.Regex.Matches(db.Database.GenerateCreateScript(), @"CREATE TABLE (\S+)")
            .Select(m => System.Text.RegularExpressions.Regex.Replace(m.Groups[1].Value, @"^dbo\.|^\[dbo\]\.|[\[\]""]", "")).ToList();
        Assert.True(tables.Count > 40);
        Assert.Equal(tables.Distinct().Order(), tables.Order());
    }

    [PostgresFact]
    public async Task Everything_is_copied_and_the_clinic_continues_in_the_new_database()
    {
        var (browser, id) = await SavedConnection();
        var when = new DateTime(2030, 1, 5, 10, 0, 0);
        await _app.Db(async db =>
        {
            var room = await db.Rooms.Include(r => r.Services).SingleAsync();
            room.Services.Add(await db.Services.SingleAsync());
            db.Waitlists.Add(new Waitlist { WaitlistId = 1, PatientId = 1, ServiceId = 1, Status = "Active", AddedAt = when, ExpiresAt = when });
            foreach (var n in new[] { 1L, 2L })
                db.Appointments.Add(new Appointment
                {
                    AppointmentId = n, PatientId = 1, EmployeeId = 1, ServiceId = 1, RoomId = 1, AppointmentStatusId = 3, ClinicBranchId = 7,
                    StartTime = when.AddDays(n), EndTime = when.AddDays(n).AddMinutes(45), RecurrenceParentId = n == 1 ? 2 : null, WaitlistId = n == 2 ? 1 : null
                });
            db.AvailabilityPatterns.Add(new AvailabilityPattern { DayOfWeek = 1, StartTime = new TimeOnly(9, 30), EndTime = new TimeOnly(17, 0), StartDate = new DateOnly(2030, 1, 1), IsActive = true, CreatedBy = 1 });
            db.Bills.Add(TestData.Bill(1, 1234.56m));
            await db.SaveChangesAsync();
            db.BillPayments.Add(new BillPayment { BillId = 1, PaymentId = 1, TotalPaid = 34.56m, PaidAt = when, ReferenceNumber = "r" });
            return await db.SaveChangesAsync();
        });
        var counts = await _app.Db(Counts);

        await Prepare(browser, id, everything: true);
        await using (var copy = Second())
        {
            var copied = await Counts(copy);
            copied["AuditLogs"] = counts["AuditLogs"]; // the source keeps logging
            Assert.Equal(1, copied["SchemaVersions"]); // says how this database was made, so it is not copied
            copied["SchemaVersions"] = counts["SchemaVersions"];
            Assert.Equal(counts, copied);
            var first = await copy.Appointments.SingleAsync(a => a.AppointmentId == 1);
            Assert.Equal((when.AddDays(1), 2L), (first.StartTime, first.RecurrenceParentId));
            Assert.Equal(1, (await copy.Appointments.SingleAsync(a => a.AppointmentId == 2)).WaitlistId);
            Assert.Equal(new TimeOnly(9, 30), (await copy.AvailabilityPatterns.SingleAsync()).StartTime);
            Assert.Equal(1234.56m, (await copy.Bills.SingleAsync()).TotalCost);
            Assert.Equal("Massage", (await copy.Rooms.Include(r => r.Services).SingleAsync()).Services.Single().Name);
        }

        Assert.Contains("/Account/Login", (await Activate(browser, id)).Headers.Location!.ToString());
        Assert.Equal(id, Store.Active.Id);
        Assert.Equal(HttpStatusCode.Redirect, (await ClinicApp.SignIn(browser, "owner", ClinicApp.Password)).StatusCode);

        // New rows continue after the copied ones, and only in the new database.
        var bill = await ClinicApp.Post(browser, "/Bill/Create", "/Bill/Create", new() { ["PatientId"] = "1", ["ServiceId"] = "1", ["TotalCost"] = "50" });
        Assert.Equal(HttpStatusCode.Redirect, bill.StatusCode);
        await using var second = Second();
        Assert.Equal(new long[] { 1, 2 }, await second.Bills.Select(b => b.Id).OrderBy(x => x).ToArrayAsync());
    }

    [PostgresFact]
    public async Task A_fresh_start_copies_lists_and_the_account_but_no_patients()
    {
        var (browser, id) = await SavedConnection();
        await _app.AddUser("nurse", "Nurse");
        await Prepare(browser, id, everything: false);
        await using var copy = Second();
        Assert.Equal((0, 0, 1), (await copy.Patients.CountAsync(), await copy.Bills.CountAsync(), await copy.Users.CountAsync()));
        Assert.True(await copy.AppointmentStatuses.CountAsync() > 3);
        // The clinics that come along keep what they paid for.
        Assert.Equal(await copy.Clinics.CountAsync(), await copy.ClinicSubscriptions.Select(s => s.ClinicId).Distinct().CountAsync());
        await Activate(browser, id);
        Assert.Equal(id, Store.Active.Id);
        Assert.Equal(HttpStatusCode.Redirect, (await ClinicApp.SignIn(browser, "owner", ClinicApp.Password)).StatusCode);
    }

    /// <summary>The code knows the statuses by number, so the lists must agree with it.</summary>
    private static async Task KnownStatuses(ClinicDataContext db)
    {
        Assert.Equal(new[] { "1 InProgress", "2 Completed", "3 Scheduled", "4 Cancelled", "5 NoShow", "6 Confirmed" },
            await db.AppointmentStatuses.AsNoTracking().OrderBy(s => s.AppointmentStatusId).Select(s => s.AppointmentStatusId + " " + s.AppointmentStatusTitle_En).ToArrayAsync());
        Assert.Equal(new[] { "1 Pending", "2 Sent", "3 Partial", "4 Paid", "5 Cancelled", "6 Refunded", "7 Overdue" },
            await db.BillStatuses.AsNoTracking().OrderBy(s => s.BillStatusId).Select(s => s.BillStatusId + " " + s.StatusName).ToArrayAsync());
    }

    [PostgresFact]
    public async Task A_new_database_has_the_numbers_that_the_code_knows()
    {
        var setup = ActivatorUtilities.CreateInstance<DatabaseSetupService>(_app.Services.CreateScope().ServiceProvider);
        await setup.CreateNew(new DatabaseConnection("x", "Second", DatabaseProvider.PostgreSql, ClinicApp.PostgresDatabase(_second)));
        await using var db = Second();
        await KnownStatuses(db);
    }

    [Fact]
    public void Each_new_sql_server_script_has_a_postgresql_upgrade()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!Directory.Exists(Path.Combine(folder!.FullName, "DAL", "Scripts"))) folder = folder.Parent;
        var newest = Directory.GetFiles(Path.Combine(folder.FullName, "DAL", "Scripts", "Implementation"), "*.sql")
            .Select(f => Path.GetFileName(f).Split('_')[0]).Where(n => n.All(char.IsDigit)).Max(int.Parse);
        Assert.Equal(newest, PostgreSqlUpgrades.Latest);
    }

    [PostgresFact]
    public async Task An_older_database_is_upgraded_once_and_its_clinics_stay_open()
    {
        var setup = ActivatorUtilities.CreateInstance<DatabaseSetupService>(_app.Services.CreateScope().ServiceProvider);
        var database = new DatabaseConnection("x", "Second", DatabaseProvider.PostgreSql, ClinicApp.PostgresDatabase(_second));
        await setup.CreateNew(database);
        await using var db = Second();
        // Back to how version 22 looked.
        await db.Database.ExecuteSqlRawAsync("""
            DROP TABLE dbo."ReferralFiles"; DROP TABLE dbo."ReferralEntries"; DROP TABLE dbo."Referrals"; ALTER TABLE dbo."Clinics" DROP COLUMN "AcceptsReferrals";
            DROP TABLE dbo."PatientAccounts"; DROP TABLE dbo."PhoneCodes"; ALTER TABLE dbo."Patients" DROP COLUMN "CheckedPhone"; DROP TABLE dbo."InsuranceRules"; DROP TABLE dbo."ClinicSubscriptions"; DROP TABLE dbo."Plans"; DROP TABLE dbo."SchemaVersions"; ALTER TABLE dbo."Clinics" DROP COLUMN "Phone";
            ALTER TABLE dbo."Clinics" DROP COLUMN "ReminderHours"; ALTER TABLE dbo."Clinics" DROP COLUMN "RemindPayments";
            DELETE FROM dbo."NotificationTemplates" WHERE "TemplateName" <> 'PaymentReminder';
            UPDATE dbo."NotificationTemplates" SET "Subject" = 'کلینیک رویا', "IsActive" = false;
            INSERT INTO dbo."Clinics" ("ClinicTitle", "CreatedAt", "CreatedBy", "IsDeleted") VALUES ('Old', now(), 1, false);
            DELETE FROM dbo."AppointmentStatus" WHERE "AppointmentStatusId" = 6;
            UPDATE dbo."AppointmentStatus" SET "AppointmentStatusTitle_En" = 'Scheduled' WHERE "AppointmentStatusId" = 1;
            UPDATE dbo."AppointmentStatus" SET "AppointmentStatusTitle_En" = 'Confirmed' WHERE "AppointmentStatusId" = 3;
            """);
        Assert.Equal(DatabaseState.Incomplete, (await setup.Check(database)).State);
        Assert.Contains(23, await setup.Upgrade(database));
        Assert.Empty(await setup.Upgrade(database));
        Assert.NotEqual(DatabaseState.Incomplete, (await setup.Check(database)).State);
        Assert.True((await db.ClinicSubscriptions.SingleAsync()).EndsAt > DateTime.UtcNow.AddYears(50));
        await KnownStatuses(db);
        Assert.Equal(3, await db.Plans.CountAsync());
        var clinic = await db.Clinics.AsNoTracking().SingleAsync();
        Assert.Equal(((int?)24, false, true), (clinic.ReminderHours, clinic.RemindPayments, clinic.AcceptsReferrals));
        // Missing messages are added, and one that was edited or switched off stays so.
        Assert.Equal(6, await db.NotificationTemplates.CountAsync());
        var payment = await db.NotificationTemplates.AsNoTracking().SingleAsync(t => t.TemplateName == "PaymentReminder");
        Assert.Equal(("{{{{ClinicName}}}}".Replace("{{{{", "{{").Replace("}}}}", "}}"), false), (payment.Subject, payment.IsActive));
    }

    [PostgresFact]
    public async Task Old_sessions_and_tokens_end_when_the_database_changes()
    {
        var (browser, id) = await SavedConnection();
        var other = await _app.SignedIn("doctor", "Doctor");
        var api = await _app.ApiClient("reception", "Receptionist");
        Assert.Equal(HttpStatusCode.OK, (await other.GetAsync("/Patient")).StatusCode);
        await Prepare(browser, id, everything: true);
        await Activate(browser, id);
        Assert.Contains("/Account/Login", (await other.GetAsync("/Patient")).Headers.Location?.ToString());
        Assert.Equal(HttpStatusCode.Unauthorized, (await api.GetAsync("/api/v1/Patients")).StatusCode);
    }

    [PostgresFact]
    public async Task Nothing_happens_without_the_right_password_or_an_empty_database()
    {
        var (browser, id) = await SavedConnection();
        var before = Store.Active.Id;
        await Prepare(browser, id, everything: true, password: "wrong");
        var page = await browser.GetStringAsync($"/Database/Details/{id}");
        Assert.Contains("copyEverything", page); // still empty

        await Activate(browser, id); // empty, so refused
        Assert.Equal(before, Store.Active.Id);
        await Prepare(browser, id, everything: true);
        await Activate(browser, id, "wrong");
        Assert.Equal(before, Store.Active.Id);

        await Prepare(browser, id, everything: true); // no longer empty, so refused
        await using (var copy = Second())
        {
            Assert.Equal(1, await copy.Patients.CountAsync());
            await copy.Database.ExecuteSqlRawAsync("ALTER TABLE dbo.\"Patients\" DROP COLUMN \"Phone\"");
        }
        Assert.Contains("Patients.Phone", await browser.GetStringAsync($"/Database/Details/{id}"));
        await Activate(browser, id);
        Assert.Equal(before, Store.Active.Id);
    }

    [PostgresFact]
    public async Task A_failed_copy_leaves_the_new_database_empty()
    {
        var (browser, id) = await SavedConnection();
        // A row that breaks a rule in the new database: a bill for a patient that does not exist.
        await _app.Db(async db =>
        {
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE dbo.\"Bills\" DROP CONSTRAINT \"" +
                db.Model.FindEntityType(typeof(Bill))!.GetForeignKeys().Single(f => f.PrincipalEntityType.ClrType == typeof(Patient)).GetConstraintName() + "\"");
            var bill = TestData.Bill(1, 5);
            bill.PatientId = 999;
            db.Bills.Add(bill);
            return await db.SaveChangesAsync();
        });
        await Prepare(browser, id, everything: true);
        Assert.Contains("copyEverything", await browser.GetStringAsync($"/Database/Details/{id}"));
    }

    [PostgresFact]
    public async Task Text_search_ignores_case_like_sql_server()
    {
        await _app.SeedClinic();
        Assert.Equal(1, await _app.Db(db => db.Patients.CountAsync(p => p.FirstName.Contains("PATI") && p.LastName == "test")));
    }

    private static async Task<Dictionary<string, long>> Counts(ClinicDataContext db)
    {
        var result = new Dictionary<string, long>();
        foreach (var table in db.Model.GetEntityTypes().Where(e => e.GetTableName() != null && e.GetViewName() == null).Select(e => e.GetTableName()!))
#pragma warning disable EF1002 // table names come from the model
            result[table] = (await db.Database.SqlQueryRaw<long>($"SELECT COUNT(*) AS \"Value\" FROM dbo.\"{table}\"").ToListAsync()).Single();
#pragma warning restore EF1002
        return result;
    }
}
