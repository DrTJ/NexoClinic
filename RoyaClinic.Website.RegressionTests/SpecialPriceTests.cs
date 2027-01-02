using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.RegressionTests;

public sealed class SpecialPriceTests : IDisposable
{
    private readonly ClinicApp _app = new();
    public void Dispose() => _app.Dispose();

    /// <summary>Patient 1 and 2; branch 7 belongs to clinic 1 and branch 8 to clinic 2. The standard price is 100.</summary>
    private async Task<HttpClient> SuperAdmin()
    {
        await _app.SeedClinic();
        await _app.Db(async db =>
        {
            db.Patients.Add(TestData.Patient(2));
            db.Clinics.Add(new Clinic { ClinicId = 2, ClinicTitle = "Other" });
            db.ClinicBranches.Add(new ClinicBranch { ClinicBranchId = 8, ClinicId = 2, BranchTitle = "Other" });
            return await db.SaveChangesAsync();
        });
        return await _app.SignedIn("owner", "SuperAdmin");
    }

    private static Task<HttpResponseMessage> Save(HttpClient browser, string price, int? clinic = null, long? patient = null, int? id = null) =>
        ClinicApp.Post(browser, "/ServicePrice/Create", "/ServicePrice/Save", new()
        {
            ["Id"] = id?.ToString() ?? "", ["ServiceId"] = "1", ["ClinicId"] = clinic?.ToString() ?? "",
            ["PatientId"] = patient?.ToString() ?? "", ["Price"] = price, ["IsActive"] = "true"
        });

    private async Task<decimal> BillFor(HttpClient browser, long patient, int branch)
    {
        var id = await _app.Db(async db =>
        {
            var a = new Appointment
            {
                PatientId = patient, EmployeeId = 1, ServiceId = 1, RoomId = 1, AppointmentStatusId = 2, ClinicBranchId = branch,
                StartTime = new DateTime(2030, 1, 1), EndTime = new DateTime(2030, 1, 1)
            };
            db.Appointments.Add(a);
            await db.SaveChangesAsync();
            return a.AppointmentId;
        });
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync($"/Bill/Create?appointmentId={id}")).StatusCode);
        await ClinicApp.Post(browser, "/Bill/Create", "/Bill/CreateFromSource", new() { ["appointmentId"] = id.ToString() });
        return await _app.Db(db => db.Bills.Where(b => b.AppointmentId == id).Select(b => b.TotalCost).SingleAsync());
    }

    [Fact]
    public async Task The_most_specific_active_price_is_billed()
    {
        var browser = await SuperAdmin();
        Assert.Equal(100, await BillFor(browser, 1, 7));
        await Save(browser, "90", clinic: 1);
        Assert.Equal((90m, 100m), (await BillFor(browser, 1, 7), await BillFor(browser, 1, 8)));
        await Save(browser, "70", patient: 1);
        Assert.Equal((70m, 70m, 90m), (await BillFor(browser, 1, 7), await BillFor(browser, 1, 8), await BillFor(browser, 2, 7)));
        await Save(browser, "50", clinic: 1, patient: 1);
        Assert.Equal((50m, 70m), (await BillFor(browser, 1, 7), await BillFor(browser, 1, 8)));

        var specific = await _app.Db(db => db.ServicePrices.Where(p => p.Price == 50).Select(p => p.ServicePriceId).SingleAsync());
        await ClinicApp.Post(browser, "/ServicePrice/Create", $"/ServicePrice/Toggle/{specific}", new());
        Assert.Equal(70, await BillFor(browser, 1, 7));
        Assert.Equal(100, await _app.Db(db => db.Bills.OrderBy(b => b.Id).Select(b => b.TotalCost).FirstAsync())); // old bills stay
    }

    [Fact]
    public async Task A_price_needs_a_target_and_each_target_has_one_price()
    {
        var browser = await SuperAdmin();
        Assert.Equal(HttpStatusCode.OK, (await Save(browser, "90")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Save(browser, "-1", patient: 1)).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await Save(browser, "90", patient: 1)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Save(browser, "80", patient: 1)).StatusCode);
        var id = await _app.Db(db => db.ServicePrices.Select(p => p.ServicePriceId).SingleAsync());
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync($"/ServicePrice/Edit/{id}")).StatusCode);
        await Save(browser, "80", patient: 1, id: id);
        Assert.Equal(80, await _app.Db(db => db.ServicePrices.Select(p => p.Price).SingleAsync()));
        Assert.Contains("80", await browser.GetStringAsync("/ServicePrice?patientId=1"));
        await ClinicApp.Post(browser, "/ServicePrice/Create", $"/ServicePrice/Delete/{id}", new());
        Assert.Equal(0, await _app.Db(db => db.ServicePrices.CountAsync()));
    }

    [Fact]
    public async Task A_free_service_leaves_nothing_to_pay()
    {
        var browser = await SuperAdmin();
        await Save(browser, "0", patient: 1);
        Assert.Equal(0, await BillFor(browser, 1, 7));
        Assert.True(await _app.Db(db => db.Bills.Select(b => b.IsPaid).SingleAsync()));
    }

    [Fact]
    public async Task Visits_manual_bills_and_the_api_use_the_special_price()
    {
        var browser = await SuperAdmin();
        await Save(browser, "70", patient: 1);
        await _app.Db(async db =>
        {
            db.VisitTypes.Add(new VisitType { VisitTypeId = 1, TypeName = "Visit" });
            db.Appointments.Add(new Appointment
            {
                AppointmentId = 1, PatientId = 1, EmployeeId = 1, ServiceId = 1, RoomId = 1, AppointmentStatusId = 2, ClinicBranchId = 7,
                StartTime = DateTime.Today, EndTime = DateTime.Today
            });
            await db.SaveChangesAsync();
            foreach (var id in new[] { 1L, 2L })
            {
                db.Visits.Add(new Visit
                {
                    VisitId = id, PatientId = 1, MainPractitionerId = 1, VisitTypeId = 1, ClinicBranchId = 7, VisitDateTime = DateTime.Today,
                    AppointmentId = id == 1 ? 1 : null, Description = "", PrescriptionDetails = "", AdditionalNotes = "", ServicesReceivedSummary = "", VisitStatus = "Completed", Diagnosis = "", Treatment = ""
                });
                db.PatientVisitServices.Add(new PatientVisitService { VisitId = id, ServiceId = 1, EmployeeId = 1, Description = "" });
            }
            return await db.SaveChangesAsync();
        });

        foreach (var page in new[] { "/Visit", "/Visit/Details/1", "/Visit/PatientHistory?patientId=1", "/Home/Dashboard", "/Bill/Create?visitId=1" })
        {
            var response = await browser.GetAsync(page);
            Assert.True(response.StatusCode == HttpStatusCode.OK, $"{page}: {response.StatusCode} {response.Headers.Location}");
        }
        Assert.Contains("140", await browser.GetStringAsync("/Visit/PatientHistory?patientId=1"));
        Assert.Equal("70", (await browser.GetFromJsonAsync<JsonElement>("/Bill/ServicePrice?serviceId=1&patientId=1")).GetProperty("price").GetString());
        Assert.Equal("100", (await browser.GetFromJsonAsync<JsonElement>("/Bill/ServicePrice?serviceId=1&patientId=2")).GetProperty("price").GetString());
        await ClinicApp.Post(browser, "/Bill/Create", "/Bill/CreateFromSource", new() { ["visitId"] = "1" });
        Assert.Equal(70, await _app.Db(db => db.Bills.Select(b => b.TotalCost).SingleAsync()));

        var api = await _app.ApiClient("reception", "Receptionist");
        foreach (var url in new[] { "/api/v1/Appointments", "/api/v1/Visits" })
        {
            var item = (await api.GetFromJsonAsync<JsonElement>(url)).GetProperty("data")[0];
            var price = url.EndsWith("Visits") ? item.GetProperty("services")[0].GetProperty("servicePrice") : item.GetProperty("servicePrice");
            Assert.Equal(70, price.GetDecimal());
        }
    }

    [Fact]
    public async Task A_completed_appointment_becomes_a_visit_that_can_be_billed()
    {
        var browser = await SuperAdmin();
        await Save(browser, "90", clinic: 1);
        await _app.Db(async db =>
        {
            db.VisitTypes.Add(new VisitType { VisitTypeId = 1, TypeName = "Initial", IsActive = true });
            db.Appointments.Add(new Appointment
            {
                AppointmentId = 1, PatientId = 1, EmployeeId = 1, ServiceId = 1, RoomId = 1, AppointmentStatusId = 2, ClinicBranchId = 7,
                StartTime = DateTime.Today, EndTime = DateTime.Today
            });
            return await db.SaveChangesAsync();
        });
        await ClinicApp.Post(browser, "/Bill/Create", "/Appointment/CreateVisit/1", new());
        var visit = await _app.Db(db => db.Visits.SingleAsync());
        await ClinicApp.Post(browser, "/Bill/Create", "/Bill/CreateFromSource", new() { ["visitId"] = visit.VisitId.ToString() });
        Assert.Equal(90, await _app.Db(db => db.Bills.Select(b => b.TotalCost).SingleAsync()));

        // A visit without an appointment
        var create = await ClinicApp.Post(browser, "/Visit/Create", "/Visit/Create", new()
        {
            ["PatientId"] = "1", ["PractitionerId"] = "1", ["VisitTypeId"] = "1", ["VisitDateTime"] = "2026-01-05T10:00:00",
            ["Description"] = "walk-in", ["SelectedServiceIds"] = "1"
        });
        Assert.True(create.StatusCode == HttpStatusCode.Redirect, string.Join("; ", System.Text.RegularExpressions.Regex.Matches(
            WebUtility.HtmlDecode(await create.Content.ReadAsStringAsync()), "(?:validation-error[^>]*|<li)>([^<]+)").Select(m => m.Groups[1].Value)));
        Assert.Equal(2, await _app.Db(db => db.Visits.CountAsync(v => v.VisitStatus == "Completed" && v.ClinicBranchId == 7)));
    }

    [Fact]
    public async Task More_than_one_bank_account_position_and_department_can_be_added()
    {
        var browser = await SuperAdmin();
        for (var i = 1; i <= 2; i++)
        {
            await ClinicApp.Post(browser, "/BankAccount/Create", "/BankAccount/Create", new() { ["BankAccountTitle"] = $"Account {i}" });
            await ClinicApp.Post(browser, "/Position/Create", "/Position/Create", new() { ["PositionTitle"] = $"Position {i}", ["ClinicId"] = "1" });
            await ClinicApp.Post(browser, "/Department/Create", "/Department/Create", new() { ["DepartmentTitle"] = $"Department {i}", ["ClinicBranchId"] = "7" });
        }
        Assert.Equal((2, 2, 3), await _app.Db(async db =>
            (await db.BankAccounts.CountAsync(), await db.Positions.CountAsync(), await db.Departments.CountAsync())));
    }

    [Fact]
    public async Task Only_the_super_admin_sets_special_prices()
    {
        var admin = await _app.SignedIn("admin", "Admin");
        Assert.Contains("AccessDenied", (await admin.GetAsync("/ServicePrice")).Headers.Location?.ToString());
    }
}
