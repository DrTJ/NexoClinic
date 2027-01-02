using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.RegressionTests;

public sealed class PatientAccountTests : IDisposable
{
    private const string Code = "0012345679", Phone = "09121234567";
    private readonly ClinicApp _app = new();
    public void Dispose() => _app.Dispose();

    /// <summary>The same person in clinics 1 and 2, and another patient in clinic 1.</summary>
    private async Task Start(bool sms = true)
    {
        await _app.SeedClinic();
        await _app.EnsureClinic(2);
        await _app.AddUserIn(null, "owner", "SuperAdmin", "Admin");
        _app.Companies.Answer = _ => "{\"return\":{\"status\":200,\"message\":\"ok\"},\"entries\":[{\"messageid\":1}]}";
        await _app.Db(async db =>
        {
            if (sms)
                db.GatewaySettings.Add(new GatewaySetting { Kind = GatewayKind.Sms, Provider = "Kavenegar", Secret = _app.Protect("key"), Sender = "1000", IsActive = true, UpdatedAt = DateTime.UtcNow });
            db.VisitTypes.Add(new VisitType { VisitTypeId = 1, TypeName = "Checkup" });
            db.DocumentTypes.Add(new DocumentType { DocumentTypeId = 1, TypeName = "Scan" });
            db.ClinicBranches.Add(new ClinicBranch { ClinicBranchId = 20, ClinicId = 2, BranchTitle = "Other" });
            var doctor = TestData.Employee(20);
            doctor.ClinicId = 2;
            db.Employees.Add(doctor);
            var person = new Person { IdentityType = IdentityType.NationalCode, IdentityNumber = Code, FirstName = "Sara", LastName = "Ahmadi", Phone = Phone, CreatedAt = DateTime.UtcNow };
            var first = await db.Patients.SingleAsync();
            (first.Person, first.NationalCode, first.Phone, first.CheckedPhone) = (person, Code, "+98 912 123 4567", "+98 912 123 4567");
            var second = TestData.Patient(2);
            (second.ClinicId, second.Person, second.NationalCode, second.Phone, second.CheckedPhone) = (2, person, Code, Phone, Phone);
            var stranger = TestData.Patient(3);
            (stranger.Phone, stranger.CheckedPhone) = (Phone, Phone);
            db.Patients.AddRange(second, stranger);
            db.Visits.AddRange(Visit(1, 1, 1, 7, "FirstDiagnosis"), Visit(2, 2, 2, 20, "SecondDiagnosis"), Visit(3, 3, 1, 7, "StrangerDiagnosis"));
            db.PatientMedications.Add(new PatientMedication { PatientMedicationId = 1, PatientId = 2, ClinicId = 2, MedicationName = "Naproxen", IsActive = true, CreatedAt = DateTime.UtcNow });
            db.PatientAllergies.Add(new PatientAllergy { PatientAllergyId = 1, PatientId = 1, AllergenName = "Penicillin", Severity = "High", IsActive = true, CreatedAt = DateTime.UtcNow });
            db.PatientDocuments.AddRange(File(1, 1, "open.pdf", false), File(2, 1, "secret.pdf", true), File(3, 3, "stranger.pdf", false));
            db.Appointments.Add(new Appointment { AppointmentId = 1, PatientId = 1, EmployeeId = 1, ServiceId = 1, RoomId = 1, ClinicBranchId = 7, AppointmentStatusId = 3, StartTime = DateTime.Now.AddDays(2), EndTime = DateTime.Now.AddDays(2) });
            return await db.SaveChangesAsync();
        });
    }

    private static Visit Visit(long id, long patient, int clinic, int branch, string diagnosis) => new()
    {
        VisitId = id, PatientId = patient, ClinicId = clinic, ClinicBranchId = branch, MainPractitionerId = clinic == 1 ? 1 : 20, VisitTypeId = 1, VisitDateTime = DateTime.Now.AddDays(-id),
        VisitStatus = "Completed", Description = "", PrescriptionDetails = "", AdditionalNotes = "InternalNote", ServicesReceivedSummary = "", Diagnosis = diagnosis, Treatment = ""
    };

    private static PatientDocument File(long id, long patient, string name, bool confidential) => new()
    {
        PatientDocumentId = id, PatientId = patient, DocumentTypeId = 1, FileName = name, OriginalFileName = name, FilePath = name, MimeType = "application/pdf", IsConfidential = confidential, UploadedAt = DateTime.UtcNow
    };

    private static Task<HttpResponseMessage> SignUp(HttpClient browser, string name = "sara", string code = Code, string phone = Phone) =>
        ClinicApp.Post(browser, "/PatientSignup", "/PatientSignup", new()
        {
            ["FirstName"] = "Sara", ["LastName"] = "Ahmadi", ["IdentityType"] = "NationalCode", ["IdentityNumber"] = code, ["Mobile"] = phone, ["Address"] = "Street 1",
            ["Email"] = $"{name}@example.test", ["Password"] = ClinicApp.Password
        });

    private string SentCode() => Regex.Match(WebUtility.UrlDecode(_app.Companies.Requests.Last().Body), "[0-9]{6}$|(?<=: )[0-9]{6}").Value;

    private static Task<HttpResponseMessage> Confirm(HttpClient browser, string code) =>
        ClinicApp.Post(browser, "/MyHealth/ConfirmPhone", "/MyHealth/ConfirmPhone", new() { ["code"] = code });

    private async Task<HttpClient> Patient(string name = "sara", string code = Code, string phone = Phone)
    {
        var browser = _app.Browser();
        Assert.Contains("/MyHealth/ConfirmPhone", (await SignUp(browser, name, code, phone)).Headers.Location?.ToString());
        Assert.Equal("/MyHealth", (await Confirm(browser, SentCode())).Headers.Location?.ToString());
        return browser;
    }

    [Fact]
    public async Task A_patient_sees_their_records_from_every_clinic_after_confirming_the_phone()
    {
        await Start();
        var browser = _app.Browser();
        await SignUp(browser, phone: "۰۹۱۲۱۲۳۴۵۶۷");
        Assert.DoesNotContain("Diagnosis", await browser.GetStringAsync("/MyHealth/History"));
        Assert.Equal(HttpStatusCode.NotFound, (await browser.GetAsync("/MyHealth/Visit/1")).StatusCode);

        await Confirm(browser, SentCode());
        var history = await browser.GetStringAsync("/MyHealth/History");
        foreach (var text in new[] { "FirstDiagnosis", "SecondDiagnosis", "Naproxen", "Penicillin", "open.pdf", "Clinic 1", "Clinic 2" })
            Assert.Contains(text, history);
        foreach (var text in new[] { "StrangerDiagnosis", "secret.pdf", "stranger.pdf", "InternalNote" })
            Assert.DoesNotContain(text, history);
        var second = await browser.GetStringAsync("/MyHealth/History?clinicId=2&kind=Visit");
        Assert.Contains("SecondDiagnosis", second);
        Assert.DoesNotContain("FirstDiagnosis", second);
        Assert.DoesNotContain("InternalNote", await browser.GetStringAsync("/MyHealth/Visit/2"));
        Assert.Equal(HttpStatusCode.NotFound, (await browser.GetAsync("/MyHealth/Visit/3")).StatusCode);
        Assert.Contains("Massage", await browser.GetStringAsync("/MyHealth"));

        // Files: their own, but not a confidential one or a stranger's.
        foreach (var name in new[] { "open.pdf", "secret.pdf", "stranger.pdf" })
            _app.StoreFile(name, "content of " + name);
        Assert.Equal("content of open.pdf", await browser.GetStringAsync("/MyHealth/File/1"));
        Assert.Equal(HttpStatusCode.NotFound, (await browser.GetAsync("/MyHealth/File/2")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await browser.GetAsync("/MyHealth/File/3")).StatusCode);
    }

    [Fact]
    public async Task Knowing_the_national_code_opens_nothing_and_blocks_nobody()
    {
        await Start();
        var thief = await Patient("thief", phone: "09350000000");
        Assert.DoesNotContain("Diagnosis", await thief.GetStringAsync("/MyHealth/History"));
        Assert.Equal(HttpStatusCode.NotFound, (await thief.GetAsync("/MyHealth/Visit/1")).StatusCode);
        // Changing to the real number takes the confirmation away.
        await ClinicApp.Post(thief, "/MyHealth/Profile", "/MyHealth/Profile", new()
        {
            ["FirstName"] = "A", ["LastName"] = "B", ["IdentityType"] = "NationalCode", ["IdentityNumber"] = Code, ["Mobile"] = Phone, ["Address"] = "x"
        });
        Assert.DoesNotContain("Diagnosis", await thief.GetStringAsync("/MyHealth/History"));
        await _app.Db(async db => { db.PhoneCodes.RemoveRange(db.PhoneCodes); return await db.SaveChangesAsync(); });
        Assert.Contains("FirstDiagnosis", await (await Patient()).GetStringAsync("/MyHealth/History"));
    }

    [Fact]
    public async Task Each_clinic_says_once_that_the_number_is_the_patients_own()
    {
        await Start();
        await _app.Db(async db => { foreach (var p in db.Patients.Where(p => p.PersonId != null)) p.CheckedPhone = null; return await db.SaveChangesAsync(); });
        var browser = await Patient();
        Assert.DoesNotContain("Diagnosis", await browser.GetStringAsync("/MyHealth/History"));

        // Saving the form without touching the number says nothing about it.
        var admin = await _app.SignedIn("admin", "Admin");
        Assert.Equal(HttpStatusCode.Redirect, (await ClinicApp.Post(admin, "/Patient/Edit/1", "/Patient/Edit/1", Form(1, "+98 912 123 4567"))).StatusCode);
        Assert.DoesNotContain("Diagnosis", await browser.GetStringAsync("/MyHealth/History"));
        await ClinicApp.Post(admin, "/Patient/Details/1", "/Patient/ConfirmPhone/1", new() { ["phone"] = "+98 912 123 4567" });
        var history = await browser.GetStringAsync("/MyHealth/History");
        Assert.Contains("FirstDiagnosis", history);
        Assert.DoesNotContain("SecondDiagnosis", history);

        // A new patient's form explains what the number is for.
        var form = Form(0, "09351112233");
        (form["NationalCode"], form["PatientCode"]) = ("0084575948", "P9");
        Assert.Equal(HttpStatusCode.Redirect, (await ClinicApp.Post(admin, "/Patient/Create", "/Patient/Create", form)).StatusCode);
        Assert.Equal("09351112233", await _app.Db(db => db.Patients.Where(p => p.NationalCode == "0084575948").Select(p => p.CheckedPhone).SingleAsync()));
    }

    private static Dictionary<string, string> Form(long id, string phone) => new()
    {
        ["PatientId"] = $"{id}", ["PatientCode"] = $"P{id}", ["NationalCode"] = Code, ["FirstName"] = "Sara", ["LastName"] = "Ahmadi", ["Email"] = "s@example.test", ["Phone"] = phone,
        ["DateOfBirth"] = "1990-01-01", ["DateOfBirthShamsi"] = "1368/10/11", ["Notes"] = "x", ["EmergencyContact"] = "x", ["EmergencyPhone"] = "1", ["FirstVisitDate"] = "2020-01-01"
    };

    [Fact]
    public async Task A_clinic_that_changes_the_shared_phone_does_not_open_the_records_of_others()
    {
        await Start();
        var other = await _app.SignedInTo(2, "reception", "Admin");
        var saved = await ClinicApp.Post(other, "/Patient/Edit/2", "/Patient/Edit/2", Form(2, "09359999999"));
        Assert.Equal(HttpStatusCode.Redirect, saved.StatusCode);
        var phones = await _app.Db(db => db.Patients.Where(p => p.PatientId < 3).OrderBy(p => p.PatientId).Select(p => p.Phone + "|" + p.CheckedPhone).ToListAsync());
        Assert.Equal(new[] { "09359999999|+98 912 123 4567", "09359999999|09359999999" }, phones);

        var holder = await Patient("holder", phone: "09359999999");
        var history = await holder.GetStringAsync("/MyHealth/History");
        Assert.Contains("SecondDiagnosis", history);
        Assert.DoesNotContain("FirstDiagnosis", history);

        // Clinic 1 is told, and decides for itself.
        var admin = await _app.SignedIn("admin", "Admin");
        Assert.Contains("ConfirmPhone", await admin.GetStringAsync("/Patient/Details/1"));
        await ClinicApp.Post(admin, "/Patient/Details/1", "/Patient/ConfirmPhone/1", new() { ["phone"] = "09120000000" });
        Assert.DoesNotContain("FirstDiagnosis", await holder.GetStringAsync("/MyHealth/History"));
        await ClinicApp.Post(admin, "/Patient/Details/1", "/Patient/ConfirmPhone/1", new() { ["phone"] = "09359999999" });
        Assert.Contains("FirstDiagnosis", await holder.GetStringAsync("/MyHealth/History"));
        Assert.DoesNotContain("ConfirmPhone", await admin.GetStringAsync("/Patient/Details/1"));
    }

    [Fact]
    public async Task Codes_are_limited()
    {
        await Start();
        var browser = _app.Browser();
        await SignUp(browser);
        var code = SentCode();
        var wrong = code == "111111" ? "222222" : "111111";
        for (var i = 0; i < 5; i++)
            await Confirm(browser, wrong);
        await Confirm(browser, code); // too late
        Assert.False(await _app.Db(db => db.Users.Where(u => u.Email == "sara@example.test").Select(u => u.PhoneNumberConfirmed).SingleAsync()));

        // Not again within a minute, and five a day for one phone, whoever asks.
        var sent = _app.Companies.Requests.Count;
        await ClinicApp.Post(browser, "/MyHealth/ConfirmPhone", "/MyHealth/SendCode", new());
        Assert.Equal(sent, _app.Companies.Requests.Count);
        await _app.Db(async db =>
        {
            (await db.PhoneCodes.SingleAsync()).SentAt = DateTime.UtcNow.AddHours(-2);
            for (var i = 0; i < 3; i++)
                db.PhoneCodes.Add(new PhoneCode { UserId = (await db.PatientAccounts.SingleAsync()).UserId, Phone = Phone, SentAt = DateTime.UtcNow.AddHours(-3) });
            return await db.SaveChangesAsync();
        });
        await SignUp(_app.Browser(), "second");
        Assert.Equal(sent + 1, _app.Companies.Requests.Count);
        await _app.Db(async db => { foreach (var c in db.PhoneCodes) c.SentAt = DateTime.UtcNow.AddHours(-2); return await db.SaveChangesAsync(); });
        await SignUp(_app.Browser(), "third");
        Assert.Equal(sent + 1, _app.Companies.Requests.Count);
    }

    [Fact]
    public async Task Without_sms_the_account_works_and_the_records_stay_closed()
    {
        await Start(sms: false);
        var browser = _app.Browser();
        Assert.Equal(HttpStatusCode.Redirect, (await SignUp(browser)).StatusCode);
        foreach (var page in new[] { "/MyHealth", "/MyHealth/History", "/MyHealth/ConfirmPhone", "/MyHealth/Profile", "/Password" })
        {
            var response = await browser.GetAsync(page);
            Assert.True(response.StatusCode == HttpStatusCode.OK, page);
            var html = await response.Content.ReadAsStringAsync();
            Assert.DoesNotContain("Diagnosis", html);
            Assert.DoesNotContain("/Appointment", html); // not the clinic's menu
        }
        await Confirm2(browser);
        Assert.Equal("/MyHealth", (await browser.GetAsync("/")).Headers.Location?.ToString());
    }

    private static async Task Confirm2(HttpClient browser)
    {
        var tried = await ClinicApp.Post(browser, "/MyHealth/Profile", "/MyHealth/ConfirmPhone", new() { ["code"] = "123456" });
        Assert.Equal("/MyHealth/ConfirmPhone", tried.Headers.Location?.ToString());
    }

    [Fact]
    public async Task Patients_and_staff_cannot_open_each_others_pages()
    {
        await Start();
        var patient = await Patient();
        foreach (var page in new[] { "/Patient", "/Patient/Details/1", "/Home/Dashboard", "/Visit", "/PatientDocument/Download/1", "/Search", "/Report", "/RoleManagement", "/Bill" })
            Assert.Contains("AccessDenied", (await patient.GetAsync(page)).Headers.Location?.ToString());
        var admin = await _app.SignedIn("admin", "Admin");
        Assert.Contains("AccessDenied", (await admin.GetAsync("/MyHealth/History")).Headers.Location?.ToString());
        Assert.Contains("/Account/Login", (await _app.Browser().GetAsync("/MyHealth/Visit/1")).Headers.Location?.ToString());
    }

    [Theory]
    [InlineData("IdentityNumber", "0012345678")]
    [InlineData("Mobile", "02188888888")]
    [InlineData("Password", "short")]
    [InlineData("Email", "owner@example.test")]
    public async Task Wrong_sign_ups_create_nothing(string field, string value)
    {
        await Start();
        var fields = new Dictionary<string, string>
        {
            ["FirstName"] = "Sara", ["LastName"] = "Ahmadi", ["IdentityType"] = "NationalCode", ["IdentityNumber"] = Code, ["Mobile"] = Phone, ["Address"] = "Street 1",
            ["Email"] = "sara@example.test", ["Password"] = ClinicApp.Password, [field] = value
        };
        Assert.Equal(HttpStatusCode.OK, (await ClinicApp.Post(_app.Browser(), "/PatientSignup", "/PatientSignup", fields)).StatusCode);
        Assert.Equal(0, await _app.Db(db => db.PatientAccounts.CountAsync()));
        Assert.Equal(0, await _app.Db(db => db.Users.CountAsync(u => u.Email == "sara@example.test")));
        Assert.Empty(_app.Companies.Requests);
    }

    [Fact]
    public async Task The_patient_sees_what_one_clinic_sent_to_another()
    {
        await Start();
        await _app.Db(async db =>
        {
            Referral From(long patient, ReferralStatus status, DateTime? opened, string by) => new()
            {
                FromClinicId = 1, ToClinicId = 2, PatientId = patient, PatientAgreed = true, Status = status, SentAt = DateTime.UtcNow, ChangedAt = DateTime.UtcNow, ToSeenAt = opened,
                Entries =
                {
                    new ReferralEntry { ClinicId = 1, UserName = "Sender", Kind = ReferralEntryKind.Sent, CreatedAt = DateTime.UtcNow },
                    new ReferralEntry { ClinicId = 2, UserName = by, Kind = ReferralEntryKind.Opened, CreatedAt = DateTime.UtcNow }
                }
            };
            db.Referrals.AddRange(From(1, ReferralStatus.Accepted, DateTime.UtcNow, "OpenedMine"), From(1, ReferralStatus.Withdrawn, null, "NeverOpened"), From(3, ReferralStatus.Sent, DateTime.UtcNow, "OpenedStranger"));
            return await db.SaveChangesAsync();
        });
        var page = await (await Patient()).GetStringAsync("/MyHealth");
        Assert.Contains("OpenedMine", page);
        Assert.DoesNotContain("NeverOpened", page);
        Assert.DoesNotContain("OpenedStranger", page);
    }
}
