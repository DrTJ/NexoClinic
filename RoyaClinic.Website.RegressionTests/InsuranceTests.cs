using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.RegressionTests;

public sealed class InsuranceTests : IDisposable
{
    private readonly ClinicApp _app = new();
    public void Dispose() => _app.Dispose();

    /// <summary>Patient 1 has basic insurance 1 and supplementary insurance 5. Service 1 costs 1000, and service 2 costs 333.</summary>
    private async Task<HttpClient> Start()
    {
        await _app.SeedClinic();
        await _app.Db(async db =>
        {
            db.InsuranceTypes.AddRange(new InsuranceType { InsuranceTypeId = 1, InsuranceTypeTitle = "Basic" }, new InsuranceType { InsuranceTypeId = 2, InsuranceTypeTitle = "Supplementary" });
            db.Insurances.Add(new Insurance { InsuranceId = 1, InsuranceName = "Tamin", InsuranceTypeId = 1, IsActive = true });
            db.ComplementaryInsurances.Add(new ComplementaryInsurance { ComplementaryInsuranceId = 5, InsuranceName = "Dana", IsActive = true });
            db.VisitTypes.Add(new VisitType { VisitTypeId = 1, TypeName = "Visit" });
            (await db.Services.SingleAsync()).Price = 1000;
            db.Services.Add(new Service { ServiceId = 2, DepartmentId = 1, Name = "Needling", Description = "", Category = "", Duration = 30, Price = 333, IsActive = true });
            var patient = await db.Patients.SingleAsync();
            (patient.InsuranceId, patient.ComplementaryInsuranceId) = (1, 5);
            return await db.SaveChangesAsync();
        });
        return await _app.SignedIn("admin", "Admin");
    }

    private static Task<HttpResponseMessage> Save(HttpClient browser, string basic, string supplementary) =>
        ClinicApp.Post(browser, "/InsuranceRule", "/InsuranceRule/Save", new() { ["basic[1]"] = basic, ["supplementary[5]"] = supplementary });

    private static Task<HttpResponseMessage> Except(HttpClient browser, string insurer, string service, string percent) =>
        ClinicApp.Post(browser, "/InsuranceRule", "/InsuranceRule/SaveException", new() { ["insurer"] = insurer, ["serviceId"] = service, ["percent"] = percent });

    /// <summary>Bills a visit with these services, and returns the total, the insurance share and the patient's share.</summary>
    private async Task<(decimal, decimal, decimal)> Bill(HttpClient browser, params long[] services)
    {
        var id = await _app.Db(async db =>
        {
            var visit = new Visit
            {
                PatientId = 1, MainPractitionerId = 1, VisitTypeId = 1, VisitDateTime = DateTime.Now, ClinicBranchId = 7, VisitStatus = "Completed", Description = "", PrescriptionDetails = "",
                AdditionalNotes = "", ServicesReceivedSummary = "", Diagnosis = "", Treatment = "",
                PatientVisitServices = services.Select(s => new PatientVisitService { ServiceId = s, EmployeeId = 1, Description = "", ClinicId = 1 }).ToList()
            };
            db.Visits.Add(visit);
            await db.SaveChangesAsync();
            return visit.VisitId;
        });
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync($"/Bill/Create?visitId={id}")).StatusCode);
        await ClinicApp.Post(browser, "/Bill/Create", "/Bill/CreateFromSource", new() { ["visitId"] = $"{id}" });
        var bill = await _app.Db(db => db.Bills.SingleAsync(b => b.VisitId == id));
        return (bill.TotalCost, bill.InsuranceCoverageAmount, bill.PatientPayAmount);
    }

    [Fact]
    public async Task The_clinic_decides_what_each_insurance_pays()
    {
        var admin = await Start();
        Assert.Equal((1000m, 0m, 1000m), await Bill(admin, 1)); // nothing is invented
        await Save(admin, "70", "");
        Assert.Equal((1000m, 700m, 300m), await Bill(admin, 1));
        await Save(admin, "70", "50");                          // half of the 300 that is left
        Assert.Equal((1000m, 850m, 150m), await Bill(admin, 1));
        await Save(admin, "", "50");                            // supplementary insurance alone
        Assert.Equal((1000m, 500m, 500m), await Bill(admin, 1));
        await Save(admin, "100", "100");
        Assert.Equal((1000m, 1000m, 0m), await Bill(admin, 1));

        // Services with their own percentage. 333: 233 + 90 percent of 100; 1000: nothing from the basic one, and 90 percent from the other.
        await Save(admin, "70", "90");
        await Except(admin, "b1", "1", "0");
        Assert.Equal((1333m, 1223m, 110m), await Bill(admin, 1, 2));
        await Except(admin, "b1", "1", "10.5");
        await Except(admin, "s5", "1", "0");
        Assert.Equal((1000m, 105m, 895m), await Bill(admin, 1));
        Assert.Equal(2, await _app.Db(db => db.InsuranceRules.CountAsync(r => r.ServiceId != null)));
        var id = await _app.Db(db => db.InsuranceRules.Where(r => r.InsuranceId == 1 && r.ServiceId == 1).Select(r => r.InsuranceRuleId).SingleAsync());
        await ClinicApp.Post(admin, "/InsuranceRule", $"/InsuranceRule/DeleteException/{id}", new());
        Assert.Equal((1000m, 700m, 300m), await Bill(admin, 1));
    }

    [Fact]
    public async Task Appointment_manual_and_api_bills_follow_the_same_rules()
    {
        var admin = await Start();
        await Save(admin, "70", "50");
        await ClinicApp.Post(admin, "/Bill/Create", "/Bill/Create", new() { ["PatientId"] = "1", ["ServiceId"] = "1", ["TotalCost"] = "2000" });
        await ClinicApp.Post(admin, "/Bill/Create", "/Bill/Create", new() { ["PatientId"] = "1", ["ServiceId"] = "", ["TotalCost"] = "100" });
        await _app.Db(async db =>
        {
            db.Appointments.Add(new Appointment { AppointmentId = 1, PatientId = 1, EmployeeId = 1, ServiceId = 1, RoomId = 1, ClinicBranchId = 7, AppointmentStatusId = 2, StartTime = DateTime.Today, EndTime = DateTime.Today });
            return await db.SaveChangesAsync();
        });
        await ClinicApp.Post(admin, "/Bill/Create", "/Bill/CreateFromSource", new() { ["appointmentId"] = "1" });
        var api = await _app.ApiClient("app", "Admin");
        Assert.Equal(HttpStatusCode.Created, (await api.PostAsJsonAsync("/api/v1/Bills", new { PatientId = 1, ServiceId = 1, TotalCost = 400 })).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await api.PostAsJsonAsync("/api/v1/Bills", new { PatientId = 1, ServiceId = 1, TotalCost = 400, InsuranceCoverageAmount = 10 })).StatusCode);
        Assert.Equal(new[] { 1700m, 85m, 850m, 340m, 10m }, await _app.Db(db => db.Bills.OrderBy(b => b.Id).Select(b => b.InsuranceCoverageAmount).ToArrayAsync()));
        Assert.All(await _app.Db(db => db.Bills.ToListAsync()), b => Assert.Equal(b.TotalCost, b.InsuranceCoverageAmount + b.PatientPayAmount));
    }

    [Fact]
    public async Task Wrong_values_other_clinics_and_other_staff_change_nothing()
    {
        var admin = await Start();
        await Save(admin, "70", "");
        await Save(admin, "101", "20");
        await Save(admin, "-1", "20");
        await Save(admin, "abc", "20");
        foreach (var (insurer, service, percent) in new[] { ("", "1", "5"), ("b99", "1", "5"), ("x1", "1", "5"), ("b1", "99", "5"), ("b1", "1", ""), ("b1", "1", "200") })
            Assert.Equal(HttpStatusCode.Redirect, (await Except(admin, insurer, service, percent)).StatusCode);
        Assert.Equal(70, await _app.Db(db => db.InsuranceRules.Select(r => r.Percent).SingleAsync()));

        var other = await _app.SignedInTo(2, "other", "Admin");
        Assert.DoesNotContain("value=\"70\"", await other.GetStringAsync("/InsuranceRule"));
        await Save(other, "10", "");
        Assert.Equal((1000m, 700m, 300m), await Bill(admin, 1));
        var rule = await _app.Db(db => db.InsuranceRules.Where(r => r.ClinicId == 1).Select(r => r.InsuranceRuleId).SingleAsync());
        Assert.Equal(HttpStatusCode.NotFound, (await ClinicApp.Post(other, "/InsuranceRule", $"/InsuranceRule/DeleteException/{rule}", new())).StatusCode);
        var nurse = await _app.SignedIn("nurse", "Nurse");
        Assert.Contains("AccessDenied", (await nurse.GetAsync("/InsuranceRule")).Headers.Location?.ToString());
    }

    [Fact]
    public async Task The_super_admin_opens_the_form_of_an_insurance()
    {
        await Start();
        var html = await (await _app.SignedIn("owner", "SuperAdmin")).GetStringAsync("/Insurance/Edit/1");
        Assert.Matches("<option[^>]*value=\"1\"[^>]*>Basic</option>", html);
    }

    [Fact]
    public async Task The_patient_form_offers_the_supplementary_insurances_it_saves()
    {
        var admin = await Start();
        foreach (var page in new[] { "/Patient/Create", "/Patient/Edit/1" })
        {
            var html = await admin.GetStringAsync(page);
            Assert.Matches("<option[^>]*value=\"5\"[^>]*>Dana</option>", html);
        }
    }
}
