using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Services;

namespace RoyaClinic.Website.RegressionTests;

/// <summary>Clinic 1 tries to reach clinic 2, whose records all carry the word HIDDEN and number 200.</summary>
public sealed class ClinicSeparationTests : IDisposable
{
    private const string Hidden = "HIDDEN";
    private readonly ClinicApp _app = new();
    public void Dispose() => _app.Dispose();

    private async Task Seed()
    {
        await _app.SeedClinic();
        await _app.EnsureClinic(2);
        await _app.Db(async db =>
        {
            const int c = 2;
            var now = DateTime.UtcNow;
            db.ClinicBranches.Add(new ClinicBranch { ClinicBranchId = 200, ClinicId = c, BranchTitle = Hidden });
            db.Departments.Add(new Department { DepartmentId = 200, ClinicId = c, ClinicBranchId = 200, DepartmentTitle = Hidden });
            db.Positions.Add(new Position { Id = 200, ClinicId = c, PositionTitle = Hidden });
            db.BankAccounts.Add(new BankAccount { Id = 200, ClinicId = c, BankAccountTitle = Hidden });
            db.Rooms.Add(new Room { RoomId = 200, ClinicId = c, DepartmentId = 200, RoomTypeId = 1, RoomCode = Hidden, RoomTitle = Hidden, Address = "", IsActive = true });
            db.Services.Add(new Service { ServiceId = 200, ClinicId = c, DepartmentId = 200, Name = Hidden, Description = "", Category = "", Duration = 45, Price = 100, IsActive = true });
            var doctor = TestData.Employee(200);
            (doctor.ClinicId, doctor.ClinicBranchId, doctor.FirstName, doctor.LastName, doctor.Email, doctor.LicenseNumber) = (c, 200, Hidden, Hidden, "doctor@hidden.test", "H1");
            db.Employees.Add(doctor);
            var patient = TestData.Patient(200);
            (patient.ClinicId, patient.FirstName, patient.LastName, patient.Phone) = (c, Hidden, Hidden, "555200");
            db.Patients.Add(patient);
            db.Appointments.Add(new Appointment
            {
                AppointmentId = 200, ClinicId = c, PatientId = 200, EmployeeId = 200, ServiceId = 200, RoomId = 200, AppointmentStatusId = 3,
                ClinicBranchId = 200, StartTime = now.AddDays(1), EndTime = now.AddDays(1).AddHours(1)
            });
            var bill = TestData.Bill(200, 500);
            (bill.ClinicId, bill.PatientId, bill.ClinicBranchId, bill.Notes) = (c, 200, 200, Hidden);
            db.Bills.Add(bill);
            db.DocumentTypes.Add(new DocumentType { DocumentTypeId = 1, TypeName = "Scan" });
            db.PatientDocuments.Add(new PatientDocument
            {
                PatientDocumentId = 200, ClinicId = c, PatientId = 200, DocumentTypeId = 1, FileName = Hidden, OriginalFileName = Hidden,
                FilePath = Hidden, MimeType = "text/plain", CreatedAt = now, UploadedAt = now
            });
            db.AuditLogs.Add(new AuditLog { Id = 200, ClinicId = c, EntityType = Hidden, EntityId = "200", Action = "Create", Timestamp = now, NewValues = Hidden });
            return await db.SaveChangesAsync();
        });
    }

    [Fact]
    public async Task No_page_shows_another_clinic()
    {
        await Seed();
        // Even the owner only sees the clinic they work in.
        var browser = await _app.SignedIn("owner", "SuperAdmin");

        var lists = new[]
        {
            "/Patient", "/Appointment", "/Bill", "/BillPayment", "/Visit", "/Room", "/Service", "/Employee", "/Department", "/Position",
            "/BankAccount", "/Waitlist", "/AuditLog", "/ServicePrice", "/ClinicBranch", "/Home/Dashboard", "/Notification/Logs",
            "/Appointment/Create", "/Bill/Create", "/Visit/Create", "/Room/Create", "/Service/Create", "/Employee/Create",
            "/Department/Create", "/ServicePrice/Create", "/Search/Results?query=555200", "/Search/GlobalSearch?query=555200", "/Patient/Export",
            "/PatientDocument?patientId=200"
        };
        foreach (var url in lists)
        {
            var response = await browser.GetAsync(url);
            var text = await response.Content.ReadAsStringAsync();
            Assert.False(text.Contains(Hidden), url);
            Assert.True(response.StatusCode is HttpStatusCode.OK or HttpStatusCode.NotFound or HttpStatusCode.Redirect, $"{url}: {response.StatusCode}");
        }

        foreach (var url in new[]
        {
            "/Patient/Edit/200", "/Patient/Details/200", "/Patient/MedicalHistory/200", "/Appointment/Details/200", "/Appointment/Edit/200",
            "/Bill/Details/200", "/Bill/Edit/200", "/Room/Details/200", "/Room/Edit/200", "/Service/Details/200", "/Service/Edit/200",
            "/Employee/Details/200", "/Employee/Edit/200", "/Department/Details/200", "/Department/Edit/200", "/Position/Details/200",
            "/BankAccount/Details/200", "/PatientDocument/Download/200", "/PatientDocument/Details/200", "/AuditLog/Details/200"
        })
        {
            var response = await browser.GetAsync(url);
            Assert.True(response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Redirect, $"{url}: {response.StatusCode}");
        }
    }

    [Fact]
    public async Task The_api_hides_another_clinic()
    {
        await Seed();
        var api = await _app.ApiClient("api", "SuperAdmin");
        foreach (var url in new[] { "/api/v1/Patients", "/api/v1/Appointments", "/api/v1/Bills" })
        {
            var all = await api.GetAsync(url);
            Assert.Equal(HttpStatusCode.OK, all.StatusCode);
            Assert.DoesNotContain(Hidden, await all.Content.ReadAsStringAsync());
            Assert.Equal(HttpStatusCode.NotFound, (await api.GetAsync(url + "/200")).StatusCode);
        }
        Assert.Equal(HttpStatusCode.NotFound, (await api.DeleteAsync("/api/v1/Patients/200")).StatusCode);
        Assert.False(await _app.Db(db => db.Patients.Where(p => p.PatientId == 200).Select(p => p.IsDeleted).SingleAsync()));
    }

    private async Task Refused(Action<ClinicDataContext> change)
    {
        using var scope = _app.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<ClinicScope>().UseClinic(1);
        var db = scope.ServiceProvider.GetRequiredService<ClinicDataContext>();
        change(db);
        await Assert.ThrowsAsync<ClinicBoundaryException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task No_write_crosses_into_another_clinic()
    {
        await Seed();
        // A form that sends another clinic's number, with or without a false owner.
        await Refused(db => db.Update(new BankAccount { Id = 200, BankAccountTitle = "stolen" }));
        await Refused(db => db.Update(new BankAccount { Id = 200, ClinicId = 1, BankAccountTitle = "stolen" }));
        await Refused(db => db.Remove(new BankAccount { Id = 200, ClinicId = 1, BankAccountTitle = "" }));
        // A new record for, or pointing to, another clinic.
        await Refused(db => db.Add(new BankAccount { ClinicId = 2, BankAccountTitle = "planted" }));
        await Refused(db => db.Add(new Appointment { PatientId = 200, EmployeeId = 1, ServiceId = 1, RoomId = 1, AppointmentStatusId = 3, ClinicBranchId = 7 }));
        await Refused(db => db.Add(new Appointment { PatientId = 1, EmployeeId = 1, ServiceId = 1, RoomId = 1, AppointmentStatusId = 3, ClinicBranchId = 200 }));
        await Refused(db => db.Add(new ServicePrice { ServiceId = 200, ClinicId = 1, Price = 1 }));
        await Refused(db => db.Add(new ServicePrice { ServiceId = 1, PatientId = 200, Price = 1 }));
        // Bulk changes follow the same filter.
        Assert.Equal(1, await _app.Db(db => db.BankAccounts.CountAsync()));
        Assert.Equal(Hidden, await _app.Db(db => db.BankAccounts.Select(b => b.BankAccountTitle).SingleAsync()));
    }

    [Fact]
    public async Task Forms_cannot_use_another_clinic()
    {
        await Seed();
        var browser = await _app.SignedIn("boss", "Admin");
        var edit = await ClinicApp.Post(browser, "/BankAccount/Create", "/BankAccount/Edit/200", new() { ["Id"] = "200", ["BankAccountTitle"] = "stolen" });
        Assert.Equal(HttpStatusCode.NotFound, edit.StatusCode);
        await ClinicApp.Post(browser, "/Appointment/Create", "/Appointment/Create", new()
        {
            ["PatientId"] = "200", ["EmployeeId"] = "1", ["ServiceId"] = "1", ["RoomId"] = "1", ["AppointmentStatusId"] = "3", ["StartTime"] = "2030-01-05T10:00:00"
        });
        Assert.Equal(1, await _app.Db(db => db.Appointments.CountAsync()));
        Assert.Equal(Hidden, await _app.Db(db => db.BankAccounts.Select(b => b.BankAccountTitle).SingleAsync()));

        var create = await ClinicApp.Post(browser, "/BankAccount/Create", "/BankAccount/Create", new() { ["BankAccountTitle"] = "Mine", ["ClinicId"] = "2" });
        Assert.Equal(HttpStatusCode.Redirect, create.StatusCode);
        Assert.Equal(1, await _app.Db(db => db.BankAccounts.Where(b => b.BankAccountTitle == "Mine").Select(b => b.ClinicId).SingleAsync()));
    }

    [Fact]
    public async Task An_account_without_a_clinic_sees_nothing()
    {
        await Seed();
        var browser = await _app.SignedInTo(null, "lost", "Admin");
        foreach (var url in new[] { "/Patient", "/BankAccount", "/AuditLog", "/RoleManagement", "/Clinic" })
        {
            var text = await (await browser.GetAsync(url)).Content.ReadAsStringAsync();
            Assert.DoesNotContain(Hidden, text);
            Assert.DoesNotContain("p1@example.test", text);
            Assert.DoesNotContain("lost@example.test", text);
            Assert.DoesNotContain("Clinic 2", text);
        }
    }

    [Fact]
    public async Task An_administrator_only_manages_accounts_of_their_clinic()
    {
        await Seed();
        var other = await _app.AddUserIn(2, "stranger", "Doctor");
        var mine = await _app.AddUser("colleague", "Doctor");
        var browser = await _app.SignedIn("boss", "Admin");

        var list = await browser.GetStringAsync("/RoleManagement");
        Assert.Contains("colleague@example.test", list);
        Assert.DoesNotContain("stranger@example.test", list);
        foreach (var page in new[] { "Details", "Edit", "EditUser", "ResetPassword", "ManageClaims" })
            Assert.Equal(HttpStatusCode.NotFound, (await browser.GetAsync($"/RoleManagement/{page}/{other}")).StatusCode);
        foreach (var action in new[] { "Delete", "ToggleLockout" })
            Assert.Equal(HttpStatusCode.NotFound, (await ClinicApp.Post(browser, "/RoleManagement/Create", $"/RoleManagement/{action}/{other}", new())).StatusCode);

        // A claim must not hand out a role or another clinic.
        foreach (var (type, value) in new[] { (System.Security.Claims.ClaimTypes.Role, "SuperAdmin"), (ClinicScope.ClaimType, "2") })
            await ClinicApp.Post(browser, "/RoleManagement/Create", "/RoleManagement/AddClaim", new() { ["userId"] = mine.ToString(), ["claimType"] = type, ["claimValue"] = value });
        Assert.Equal(0, await _app.Db(db => db.UserClaims.CountAsync()));

        await ClinicApp.Post(browser, "/RoleManagement/Create", "/RoleManagement/Create", new()
        {
            ["UserName"] = "newbie", ["Email"] = "newbie@example.test", ["Password"] = ClinicApp.Password, ["ConfirmPassword"] = ClinicApp.Password, ["SelectedRoles"] = "Nurse"
        });
        Assert.Equal(1, await _app.Db(db => db.Users.Where(u => u.UserName == "newbie").Select(u => u.ClinicId).SingleAsync()));
    }

    [Fact]
    public async Task Moving_an_account_ends_its_sign_in_at_once()
    {
        await Seed();
        var browser = await _app.SignedIn("mover", "Receptionist");
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/Patient")).StatusCode);
        await _app.Db(async db =>
        {
            (await db.Users.SingleAsync(u => u.UserName == "mover")).ClinicId = 2;
            return await db.SaveChangesAsync();
        });
        Assert.Equal(HttpStatusCode.Redirect, (await browser.GetAsync("/Patient")).StatusCode);
    }

    [Fact]
    public async Task Only_the_super_admin_adds_and_chooses_clinics()
    {
        await Seed();
        var admin = await _app.SignedIn("boss", "Admin");
        Assert.DoesNotContain("Clinic 2", await admin.GetStringAsync("/Clinic"));
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("/Clinic/Edit/2")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await ClinicApp.Post(admin, "/Clinic/Edit/1", "/Clinic/Edit/2", new() { ["ClinicId"] = "2", ["ClinicTitle"] = "stolen" })).StatusCode);
        Assert.Contains("AccessDenied", (await ClinicApp.Post(admin, "/Clinic/Edit/1", "/Clinic/Choose/2", new())).Headers.Location!.ToString());
        Assert.Contains("AccessDenied", (await admin.GetAsync("/Clinic/Create")).Headers.Location!.ToString());
        await ClinicApp.Post(admin, "/Clinic/Edit/1", "/Clinic/Edit/1", new() { ["ClinicId"] = "1", ["ClinicTitle"] = "Renamed" });
        Assert.Equal("Renamed", await _app.Db(db => db.Clinics.Where(c => c.ClinicId == 1).Select(c => c.ClinicTitle).SingleAsync()));

        var owner = await _app.SignedIn("owner", "SuperAdmin");
        Assert.DoesNotContain(Hidden, await owner.GetStringAsync("/Patient"));
        await ClinicApp.Post(owner, "/Clinic", "/Clinic/Choose/2", new());
        var patients = await owner.GetStringAsync("/Patient");
        Assert.Contains(Hidden, patients);
        Assert.DoesNotContain("p1@example.test", patients);
    }

    [Fact]
    public async Task The_owner_of_an_empty_system_starts_with_a_new_clinic()
    {
        var owner = await _app.SignedInTo(null, "owner", "SuperAdmin");
        var created = await ClinicApp.Post(owner, "/Clinic/Create", "/Clinic/Create", new() { ["ClinicTitle"] = "First" });
        Assert.Equal(HttpStatusCode.Redirect, created.StatusCode);
        Assert.Equal(1, await _app.Db(db => db.ClinicBranches.CountAsync(b => b.Clinic.ClinicTitle == "First")));
        Assert.Contains("First", await owner.GetStringAsync("/Patient"));
    }

    [Fact]
    public async Task Lists_shared_by_all_clinics_are_changed_by_the_super_admin_only()
    {
        await Seed();
        var admin = await _app.SignedIn("boss", "Admin");
        foreach (var list in new[] { "City", "State", "Gender", "RoomType", "InsuranceType", "Insurance", "ComplementaryInsurance", "AppointmentStatus" })
        {
            Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"/{list}")).StatusCode);
            Assert.Contains("AccessDenied", (await admin.GetAsync($"/{list}/Create")).Headers.Location!.ToString());
        }
    }

    [Fact]
    public async Task Editing_keeps_the_creation_date()
    {
        await Seed();
        var created = new DateTime(2020, 1, 2);
        await _app.Db(async db =>
        {
            (await db.Positions.SingleAsync()).ClinicId = 1;
            (await db.Positions.SingleAsync()).CreatedAt = created;
            return await db.SaveChangesAsync();
        });
        var admin = await _app.SignedIn("boss", "Admin");
        var response = await ClinicApp.Post(admin, "/Position/Create", "/Position/Edit/200", new() { ["Id"] = "200", ["PositionTitle"] = "New title", ["ClinicId"] = "1" });
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(("New title", created), await _app.Db(async db => { var p = await db.Positions.SingleAsync(); return (p.PositionTitle, p.CreatedAt); }));
    }

    /// <summary>A new table must be given to clinics, or be listed here as shared on purpose.</summary>
    [Fact]
    public async Task Every_table_belongs_to_a_clinic_or_is_shared_on_purpose()
    {
        var shared = new[]
        {
            typeof(Person), typeof(City), typeof(State), typeof(Gender), typeof(Insurance), typeof(InsuranceType), typeof(ComplementaryInsurance),
            typeof(RoomType), typeof(VisitType), typeof(DocumentType), typeof(PaymentMethod), typeof(BillStatus), typeof(AppointmentStatus),
            typeof(NoShowReason), typeof(CommonCancellationReason), typeof(Currency), typeof(NotificationTemplate), typeof(AspNetUser), typeof(AspNetRole),
            typeof(GatewaySetting), typeof(PlatformSetting), typeof(OnlinePayment), typeof(Plan), typeof(SchemaVersion),
            // Patients do not belong to a clinic.
            typeof(PatientAccount), typeof(PhoneCode)
        };
        var open = await _app.Db(db => Task.FromResult(db.Model.GetEntityTypes()
            .Where(e => e.GetQueryFilter() == null && e.GetViewName() == null && !shared.Contains(e.ClrType) && e.ClrType.Namespace != "Microsoft.AspNetCore.Identity"
                // Only links rooms to services. Both ends are checked when it is saved.
                && e.Name != "RoomService")
            .Select(e => e.Name).ToList()));
        Assert.Empty(open);
    }
}
