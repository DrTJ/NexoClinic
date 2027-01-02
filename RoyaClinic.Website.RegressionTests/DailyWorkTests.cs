using System.Net;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Services;

namespace RoyaClinic.Website.RegressionTests;

/// <summary>Reports, medical history, employees, departments and the header.</summary>
public sealed class DailyWorkTests : IDisposable
{
    private readonly ClinicApp _app = new();
    public void Dispose() => _app.Dispose();

    private static readonly DateTime Day = new(2026, 11, 10, 10, 0, 0);
    private const string Range = "startDate=2026-11-01&endDate=2026-11-20";

    /// <summary>Three appointments, two visits, a paid, a part-paid, a cancelled and an old bill, and another clinic's records.</summary>
    private async Task Records()
    {
        await _app.SeedClinic();
        await _app.EnsureClinic(2);
        await _app.Db(async db =>
        {
            db.BillStatuses.Add(new BillStatus { BillStatusId = 5, StatusName = "Cancelled" });
            db.VisitTypes.Add(new VisitType { VisitTypeId = 1, TypeName = "Visit" });
            db.Services.Add(new Service { ServiceId = 2, DepartmentId = 1, Name = "Dry needling", Description = "", Category = "", Duration = 30, Price = 300, IsActive = true });
            Appointment At(long id, int hour, int status) => new()
            {
                AppointmentId = id, PatientId = 1, EmployeeId = 1, ServiceId = 1, RoomId = 1, ClinicBranchId = 7, StartTime = Day.Date.AddHours(hour),
                EndTime = Day.Date.AddHours(hour + 1), AppointmentStatusId = status
            };
            db.Appointments.AddRange(At(1, 9, 2), At(2, 11, 2), At(3, 13, 5), At(4, 15, 3));
            Visit Seen(long id, long? appointment, params long[] services) => new()
            {
                VisitId = id, PatientId = 1, MainPractitionerId = 1, VisitTypeId = 1, AppointmentId = appointment, VisitDateTime = Day, ClinicBranchId = 7, VisitStatus = "Completed",
                Description = "", PrescriptionDetails = "", AdditionalNotes = "", ServicesReceivedSummary = "", Diagnosis = "Back pain", Treatment = "",
                PatientVisitServices = services.Select(s => new PatientVisitService { ServiceId = s, EmployeeId = 1, Description = "", ClinicId = 1 }).ToList()
            };
            db.Visits.AddRange(Seen(1, 1, 1), Seen(2, null, 1, 2));
            Bill Of(long id, decimal total, int status, DateTime at, params decimal[] paid)
            {
                var bill = TestData.Bill(id, total);
                (bill.BillStatusId, bill.CreatedAt, bill.ClinicBranchId) = (status, at.ToUniversalTime(), 7);
                for (var i = 0; i < paid.Length; i++)
                    bill.BillPayments.Add(new BillPayment { PaymentId = i + 1, TotalPaid = paid[i], PaidAt = at.ToUniversalTime(), PaymentMethodId = 1, ReferenceNumber = "", ClinicId = 1 });
                return bill;
            }
            var byService = Of(1, 1000, 4, Day, 1000);
            byService.ServiceId = 1;
            byService.AppointmentId = 2;
            var byVisit = Of(2, 4000, 3, Day, 1500, -500);
            byVisit.VisitId = 2;
            db.Bills.AddRange(byService, byVisit, Of(3, 7000, 5, Day), Of(4, 9000, 1, Day.AddMonths(-6)));
            var foreign = Of(5, 88000, 1, Day);
            db.Patients.Add(Foreign());
            (foreign.ClinicId, foreign.PatientId, foreign.ClinicBranchId) = (2, 9, 0);
            db.Bills.Add(foreign);
            return await db.SaveChangesAsync();
        });
    }

    private static Patient Foreign()
    {
        var patient = TestData.Patient(9);
        (patient.ClinicId, patient.LastName) = (2, "Foreign");
        return patient;
    }

    private async Task<ReportTable> Report(string name, ReportFilter filter)
    {
        using var scope = _app.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<ClinicScope>().UseClinic(1);
        return (await scope.ServiceProvider.GetRequiredService<ReportService>().Create(name, filter))!;
    }

    private static ReportFilter November(string? groupBy = null) => new() { StartDate = new(2026, 11, 1), EndDate = new(2026, 11, 20), GroupBy = groupBy };

    private static string Row(ReportTable report, int row = 0) => string.Join("|", report.Rows[row].Select(v => v is decimal d ? d.ToString("0.##") : v?.ToString() ?? "-"));

    [Fact]
    public async Task Financial_report_adds_up()
    {
        await Records();
        // 10 November 2026 is 19 Aban 1405. Paid 1000 + 1500, returned 500, and 3000 is still owed.
        foreach (var (group, period) in new[] { ("Monthly", "آبان 1405"), ("Daily", "1405/08/19"), ("Weekly", "هفته 1405/08/16") })
        {
            var report = await Report("Financial", November(group));
            Assert.Equal($"{period}|2|5000|0|5000|2500|500|3000", Row(report));
            Assert.Single(report.Rows);
        }
    }

    [Fact]
    public async Task Appointment_employee_service_and_patient_reports_add_up()
    {
        await Records();
        foreach (var (group, name) in new[] { ("Employee", "Doctor Test"), ("Service", "Massage"), ("Daily", "1405/08/19") })
            Assert.Equal($"{name}|4|2|0|1|1|0.67", Row(await Report("AppointmentAnalytics", November(group))));

        Assert.Equal("Doctor Test|Therapy|4|2|1|0.67|2|1|5000", Row(await Report("EmployeeProductivity", November())));

        var services = await Report("ServicePerformance", November());
        Assert.Equal("Massage|100|4|2|0.67|2|1000", Row(services));
        Assert.Equal("Dry needling|300|0|0|-|1|0", Row(services, 1));
        Assert.EndsWith("|4000", Row(services, 2)); // a visit with two services cannot be divided

        var patients = await Report("PatientStatistics", new() { StartDate = new(2026, 11, 1), EndDate = new(2026, 11, 20) });
        var row = patients.Rows.Single();
        Assert.Equal(("Patient Test", 2, 4, 1, 5000m, 3000m), (row[0], row[3], row[4], row[5], row[7], row[8]));
        Assert.Equal(14000m, (await Report("PatientStatistics", new())).Rows.Single()[7]); // all time
    }

    [Theory]
    [InlineData("Financial")]
    [InlineData("AppointmentAnalytics")]
    [InlineData("EmployeeProductivity")]
    [InlineData("ServicePerformance")]
    [InlineData("PatientStatistics")]
    public async Task Each_report_opens_and_exports_for_this_clinic_only(string name)
    {
        await Records();
        var nurse = await _app.SignedIn("nurse", "Nurse");
        foreach (var query in new[] { "", "?" + Range, "?startDate=2026-11-20&endDate=2026-11-01" })
            Assert.Equal(HttpStatusCode.OK, (await nurse.GetAsync($"/Report/{name}{query}")).StatusCode);
        var page = await nurse.GetStringAsync($"/Report/{name}?{Range}");
        Assert.Contains("Clinic 1", page);
        Assert.DoesNotContain("88,000", page);
        Assert.DoesNotContain("Foreign", page);

        var file = await nurse.GetAsync($"/Report/{name}?{Range}&format=excel");
        using var book = new XLWorkbook(await file.Content.ReadAsStreamAsync());
        var cells = book.Worksheets.Single().CellsUsed().ToList();
        Assert.Contains("Clinic 1", cells[0].GetString());
        Assert.Contains(cells, c => c.DataType == XLDataType.Number);
        Assert.DoesNotContain(cells, c => c.DataType == XLDataType.Number && c.GetDouble() == 88000);
        // Another clinic, which has nothing in these tables, gets an empty page and not an error.
        var other = await _app.SignedInTo(3, "other", "Nurse");
        Assert.Equal(HttpStatusCode.OK, (await other.GetAsync($"/Report/{name}")).StatusCode);
    }

    [Fact]
    public async Task Medical_history_can_be_written_corrected_and_removed()
    {
        await Records();
        var nurse = await _app.SignedIn("nurse", "Nurse");
        async Task<HttpResponseMessage> Send(string url, params (string, string)[] fields) =>
            await ClinicApp.Post(nurse, url, url, fields.ToDictionary(f => f.Item1, f => f.Item2));

        var bad = await Send("/Patient/CreateAllergy/1", ("AllergenName", ""), ("Severity", "Deadly"));
        Assert.Equal(HttpStatusCode.OK, bad.StatusCode);
        var text = WebUtility.HtmlDecode(await bad.Content.ReadAsStringAsync());
        Assert.Contains("این قسمت را پر کنید", text);
        Assert.Contains("یکی از گزینه‌ها را انتخاب کنید", text);
        Assert.Equal(0, await _app.Db(db => db.PatientAllergies.CountAsync()));

        Assert.Equal("/Patient/Allergies/1", (await Send("/Patient/CreateAllergy/1", ("AllergenName", "Penicillin"), ("AllergenType", "Drug"), ("Severity", "Severe"),
            ("DiagnosisDate", "2020-05-01"), ("PatientId", "9"), ("IsActive", "false"), ("CreatedBy", "77"))).Headers.Location?.ToString());
        var allergy = await _app.Db(db => db.PatientAllergies.SingleAsync());
        Assert.Equal((1L, 1, true, "Penicillin"), (allergy.PatientId, allergy.ClinicId, allergy.IsActive, allergy.AllergenName));
        Assert.NotEqual(77, allergy.CreatedBy);

        await Send("/Patient/CreateMedication/1", ("MedicationName", "Ibuprofen"), ("Dosage", "400 mg"), ("StartDate", "2026-01-02"), ("EndDate", "2026-01-01"));
        Assert.Equal(0, await _app.Db(db => db.PatientMedications.CountAsync()));
        await Send("/Patient/CreateMedication/1", ("MedicationName", "Ibuprofen"), ("Dosage", "400 mg"), ("StartDate", "2026-01-01"));
        await Send("/Patient/CreateFamilyHistory/1", ("Relationship", "Aunt"), ("Condition", "Diabetes"), ("DiagnosisAge", "50"), ("IsDeceased", "false"), ("DeceasedAge", "60"));
        Assert.Null((await _app.Db(db => db.PatientFamilyHistories.SingleAsync())).DeceasedAge);

        await Send($"/Patient/EditAllergy/{allergy.PatientAllergyId}", ("AllergenName", "Amoxicillin"), ("Severity", "Mild"), ("PatientId", "9"));
        var edited = await _app.Db(db => db.PatientAllergies.SingleAsync());
        Assert.Equal((1L, "Amoxicillin", allergy.CreatedAt, allergy.CreatedBy), (edited.PatientId, edited.AllergenName, edited.CreatedAt, edited.CreatedBy));

        var history = WebUtility.HtmlDecode(await nurse.GetStringAsync("/Patient/MedicalHistory/1"));
        foreach (var expected in new[] { "Amoxicillin", "Ibuprofen", "Diabetes", "عمه یا خاله", "Back pain", "Massage، Dry needling" })
            Assert.Contains(expected, history);
        foreach (var page in new[] { "Details", "Allergies", "Medications", "FamilyHistory" })
            Assert.Equal(HttpStatusCode.OK, (await nurse.GetAsync($"/Patient/{page}/1")).StatusCode);

        await ClinicApp.Post(nurse, "/Patient/Allergies/1", $"/Patient/DeleteAllergy/{allergy.PatientAllergyId}", new());
        Assert.DoesNotContain("Amoxicillin", await nurse.GetStringAsync("/Patient/MedicalHistory/1"));
        Assert.Equal(1, await _app.Db(db => db.PatientAllergies.CountAsync())); // kept in the database
    }

    [Fact]
    public async Task Medical_history_of_another_clinic_is_out_of_reach()
    {
        await Records();
        var id = await _app.Db(async db =>
        {
            var item = new PatientAllergy { PatientId = 9, ClinicId = 2, AllergenName = "Latex", Severity = "Mild", IsActive = true };
            db.PatientAllergies.Add(item);
            await db.SaveChangesAsync();
            return item.PatientAllergyId;
        });
        var nurse = await _app.SignedIn("nurse", "Nurse");
        foreach (var url in new[] { "/Patient/MedicalHistory/9", "/Patient/CreateAllergy/9", $"/Patient/EditAllergy/{id}" })
            Assert.Equal(HttpStatusCode.NotFound, (await nurse.GetAsync(url)).StatusCode);
        foreach (var url in new[] { "/Patient/CreateAllergy/9", $"/Patient/EditAllergy/{id}", $"/Patient/DeleteAllergy/{id}" })
            Assert.Equal(HttpStatusCode.NotFound, (await ClinicApp.Post(nurse, "/Patient/CreateAllergy/1", url, new() { ["AllergenName"] = "x", ["Severity"] = "Mild" })).StatusCode);
        Assert.Equal(("Latex", true), await _app.Db(db => db.PatientAllergies.Select(a => new ValueTuple<string, bool>(a.AllergenName, a.IsActive)).SingleAsync()));
    }

    private static Dictionary<string, string> Employee(string name, string license) => new()
    {
        ["FirstName"] = name, ["LastName"] = "Ahmadi", ["Email"] = $"{license}@example.test", ["Phone"] = "1", ["Specialization"] = "s", ["LicenseNumber"] = license,
        ["Experience"] = "3", ["ConsultationFee"] = "50", ["Education"] = "e", ["Availability"] = "a", ["IsActive"] = "true"
    };

    [Fact]
    public async Task Employees_and_departments_can_be_added_and_edited_in_any_clinic()
    {
        await _app.SeedClinic();
        var admin = await _app.SignedInTo(2, "admin", "Admin");
        await _app.Db(async db =>
        {
            db.ClinicBranches.Add(new ClinicBranch { ClinicBranchId = 20, ClinicId = 2, BranchTitle = "Second" });
            return await db.SaveChangesAsync();
        });
        async Task<HttpResponseMessage> Save(string url, Dictionary<string, string> fields) => await ClinicApp.Post(admin, url, url, fields);

        await Save("/Department/Create", new() { ["DepartmentTitle"] = "Dental", ["ClinicBranchId"] = "20" });
        Assert.Equal(HttpStatusCode.OK, (await Save("/Department/Create", new() { ["DepartmentTitle"] = "Wrong", ["ClinicBranchId"] = "7" })).StatusCode);
        var department = await _app.Db(db => db.Departments.SingleAsync(d => d.ClinicId == 2));
        Assert.Equal(HttpStatusCode.Redirect, (await Save($"/Department/Edit/{department.DepartmentId}", new() { ["DepartmentTitle"] = "Dentistry", ["ClinicBranchId"] = "20" })).StatusCode);
        var renamed = await _app.Db(db => db.Departments.SingleAsync(d => d.ClinicId == 2));
        Assert.Equal(("Dentistry", department.CreatedAt), (renamed.DepartmentTitle, renamed.CreatedAt));
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("/Department/Edit/1")).StatusCode);

        var form = Employee("Sara", "L1");
        (form["ClinicBranchId"], form["DepartmentId"]) = ("20", $"{department.DepartmentId}");
        Assert.Equal(HttpStatusCode.Redirect, (await Save("/Employee/Create", form)).StatusCode);
        var sara = await _app.Db(db => db.Employees.SingleAsync(e => e.ClinicId == 2));
        Assert.Equal((20, 50m), (sara.ClinicBranchId, sara.ConsultationFee));

        form["FirstName"] = "Sahar";
        Assert.Equal(HttpStatusCode.Redirect, (await Save($"/Employee/Edit/{sara.EmployeeId}", form)).StatusCode);
        var sahar = await _app.Db(db => db.Employees.SingleAsync(e => e.ClinicId == 2));
        Assert.Equal(("Sahar", sara.CreatedAt, sara.CreatedBy, 50m), (sahar.FirstName, sahar.CreatedAt, sahar.CreatedBy, sahar.ConsultationFee));

        // The same license again, and a branch or department of the other clinic, are refused on the form.
        Assert.Equal(HttpStatusCode.OK, (await Save("/Employee/Create", form)).StatusCode);
        var stray = Employee("Stray", "L2");
        (stray["ClinicBranchId"], stray["DepartmentId"]) = ("7", "1");
        Assert.Equal(HttpStatusCode.OK, (await Save("/Employee/Create", stray)).StatusCode);
        Assert.Equal(1, await _app.Db(db => db.Employees.CountAsync(e => e.ClinicId == 2)));
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("/Employee/Edit/1")).StatusCode);
    }

    [Fact]
    public async Task The_header_shows_real_appointments_and_signs_out()
    {
        await _app.SeedClinic();
        var nurse = await _app.SignedIn("nurse", "Nurse");
        var page = WebUtility.HtmlDecode(await nurse.GetStringAsync("/Report"));
        Assert.DoesNotContain("اسمیت", page);
        Assert.Contains("امروز نوبت دیگری نیست", page);
        Assert.Contains("nurse", page);
        var late = DateTime.Today.AddDays(1).AddSeconds(-1);
        await _app.Db(async db =>
        {
            db.Appointments.Add(new Appointment { AppointmentId = 1, PatientId = 1, EmployeeId = 1, ServiceId = 1, RoomId = 1, ClinicBranchId = 7, StartTime = late, EndTime = late, AppointmentStatusId = 3 });
            return await db.SaveChangesAsync();
        });
        Assert.Contains("23:59 Patient Test", WebUtility.HtmlDecode(await nurse.GetStringAsync("/Report")));

        await ClinicApp.Post(nurse, "/Report", "/Account/Logout", new());
        Assert.Contains("/Account/Login", (await nurse.GetAsync("/Report")).Headers.Location?.ToString());
    }

    [Fact]
    public async Task People_change_their_own_password()
    {
        var nurse = await _app.SignedIn("nurse", "Nurse");
        Task<HttpResponseMessage> Change(string now, string next, string again) => ClinicApp.Post(nurse, "/Password", "/Password", new()
        {
            ["CurrentPassword"] = now, ["NewPassword"] = next, ["ConfirmPassword"] = again
        });
        Assert.Equal(HttpStatusCode.OK, (await Change("wrong", "New-Pass2!", "New-Pass2!")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Change(ClinicApp.Password, "weak", "weak")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Change(ClinicApp.Password, "New-Pass2!", "other")).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await Change(ClinicApp.Password, "New-Pass2!", "New-Pass2!")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await nurse.GetAsync("/Report")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await ClinicApp.SignIn(_app.Browser(), "nurse", ClinicApp.Password)).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await ClinicApp.SignIn(_app.Browser(), "nurse", "New-Pass2!")).StatusCode);
        Assert.Contains("/Account/Login", (await _app.Browser().GetAsync("/Password")).Headers.Location?.ToString());
    }
}
