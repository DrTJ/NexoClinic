using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Services;

namespace RoyaClinic.Website.RegressionTests;

public sealed class SharedPatientTests : IDisposable
{
    private readonly ClinicApp _app = new();
    public void Dispose() => _app.Dispose();

    /// <summary>A national code with the right last digit.</summary>
    private static string Code(int seed)
    {
        var digits = seed.ToString("D9");
        return Enumerable.Range(0, 10).Select(i => digits + i).Single(c => PatientRegistry.IsValid(IdentityType.NationalCode, c));
    }

    private static Dictionary<string, string> Form(string code, string first = "Sara", string address = "Old street") => new()
    {
        ["PatientCode"] = "A-1", ["NationalCode"] = code, ["identityType"] = "NationalCode", ["FirstName"] = first, ["LastName"] = "Ahmadi",
        ["Email"] = "sara@example.test", ["Phone"] = "0912", ["DateOfBirth"] = "1990-01-01", ["DateOfBirthShamsi"] = "1368/10/11",
        ["Address"] = address, ["Notes"] = "PRIVATE-NOTE", ["MedicalHistory"] = "PRIVATE-HISTORY", ["EmergencyContact"] = "PRIVATE-CONTACT",
        ["EmergencyPhone"] = "0913", ["FirstVisitDate"] = "2026-01-01T10:00"
    };

    private static Task<HttpResponseMessage> Create(HttpClient browser, Dictionary<string, string> form) =>
        ClinicApp.Post(browser, "/Patient/Create", "/Patient/Create", form);

    private static async Task<string> Lookup(HttpClient browser, string code, string type = "NationalCode")
    {
        var response = await ClinicApp.Post(browser, "/Patient/Create", "/Patient/Lookup", new() { ["NationalCode"] = code, ["identityType"] = type });
        return WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
    }

    private async Task<(HttpClient A, HttpClient B)> Clinics()
    {
        await _app.SeedClinic();
        return (await _app.SignedInTo(1, "anna", "Receptionist"), await _app.SignedInTo(2, "ben", "Receptionist"));
    }

    private Task<Patient> PatientIn(int clinic, string first = "Sara") =>
        _app.Db(db => db.Patients.Include(p => p.Person).SingleAsync(p => p.ClinicId == clinic && p.FirstName == first));

    [Fact]
    public async Task The_second_clinic_gets_the_basics_and_nothing_else()
    {
        var (a, b) = await Clinics();
        var code = Code(1234567);
        Assert.Equal(HttpStatusCode.Redirect, (await Create(a, Form(code))).StatusCode);

        // Hidden until the complete number is given.
        Assert.DoesNotContain("Sara", await b.GetStringAsync("/Patient"));
        Assert.DoesNotContain("Old street", await b.GetStringAsync("/Search/Results?query=Sara"));
        Assert.DoesNotContain("Sara", await Lookup(b, code[..9]));

        var page = await Lookup(b, code);
        Assert.Contains("Sara", page);
        Assert.Contains("Ahmadi", page);
        Assert.Contains("Old street", page);
        Assert.DoesNotContain("PRIVATE", page);
        Assert.DoesNotContain("0001-01-01", page);
        Assert.DoesNotContain("A-1", page);
        Assert.DoesNotContain("Clinic 1", page);

        var form = Form(code);
        (form["reviewed"], form["Notes"], form["MedicalHistory"]) = ("true", "B note", "B history");
        Assert.Equal(HttpStatusCode.Redirect, (await Create(b, form)).StatusCode);

        var (inA, inB) = (await PatientIn(1), await PatientIn(2));
        Assert.NotEqual(inA.PatientId, inB.PatientId);
        Assert.Equal(inA.PersonId, inB.PersonId);
        Assert.Equal(("PRIVATE-NOTE", "PRIVATE-HISTORY"), (inA.Notes, inA.MedicalHistory));
        Assert.Equal(("B note", "B history"), (inB.Notes, inB.MedicalHistory));
        Assert.Equal(1, await _app.Db(db => db.People.CountAsync()));
    }

    [Fact]
    public async Task A_known_patient_is_shown_before_anything_is_overwritten()
    {
        var (a, b) = await Clinics();
        var code = Code(22);
        await Create(a, Form(code));

        // Claiming to have seen the information is not enough.
        var typed = Form(code, first: "Wrong", address: "Wrong street");
        typed["reviewed"] = "true";
        var page = await (await Create(b, typed)).Content.ReadAsStringAsync();
        Assert.Contains("Sara", page);
        Assert.DoesNotContain("Wrong street", page);
        Assert.Equal("Sara", (await PatientIn(1)).FirstName);
        Assert.Equal(0, await _app.Db(db => db.Patients.CountAsync(p => p.ClinicId == 2)));
    }

    [Fact]
    public async Task A_corrected_address_reaches_every_clinic_and_is_logged()
    {
        var (a, b) = await Clinics();
        var code = Code(333);
        await Create(a, Form(code));
        await Lookup(b, code);
        var form = Form(code);
        form["reviewed"] = "true";
        await Create(b, form);

        var inB = await PatientIn(2);
        form = Form(code, address: "New street");
        (form["PatientId"], form["Notes"]) = (inB.PatientId.ToString(), "B only");
        Assert.Equal(HttpStatusCode.Redirect, (await ClinicApp.Post(b, $"/Patient/Edit/{inB.PatientId}", $"/Patient/Edit/{inB.PatientId}", form)).StatusCode);

        var inA = await PatientIn(1);
        Assert.Equal(("New street", "PRIVATE-NOTE", 1), (inA.Address, inA.Notes, inA.ClinicId));
        Assert.Equal("New street", inA.Person!.Address);
        var logs = await _app.Db(db => db.AuditLogs.Where(l => l.EntityType == "Patient" && l.Action == "Update").ToListAsync());
        var log = Assert.Single(logs, l => l.ClinicId == 1 && l.EntityId == inA.PatientId.ToString());
        Assert.Equal("ben", log.UserName);
        Assert.Contains("New street", log.NewValues);
        // Clinic 2's own log must not show that clinic 1 has this patient.
        Assert.DoesNotContain(logs, l => l.ClinicId == 2 && l.EntityId == inA.PatientId.ToString());
    }

    [Fact]
    public async Task Numbers_cannot_be_guessed()
    {
        var (a, b) = await Clinics();
        var code = Code(4444);
        await Create(a, Form(code));
        await _app.Db(async db =>
        {
            var ben = await db.Users.Where(u => u.UserName == "ben").Select(u => u.Id).SingleAsync();
            for (var i = 0; i < PatientRegistry.LookupsPerUserPerHour - 1; i++)
                db.PersonLookups.Add(new PersonLookup { ClinicId = 2, UserId = ben, IdentityNumber = Code(i + 100), LookedUpAt = DateTime.UtcNow });
            return await db.SaveChangesAsync();
        });
        Assert.DoesNotContain("Sara", await Lookup(b, Code(999)));
        Assert.DoesNotContain("Sara", await Lookup(b, code));
        // The create form is not a way around the limit.
        Assert.DoesNotContain("Old street", await (await Create(b, Form(code, "X", "Y"))).Content.ReadAsStringAsync());
        Assert.Equal(0, await _app.Db(db => db.Patients.CountAsync(p => p.ClinicId == 2)));
        Assert.Equal(30, await _app.Db(db => db.PersonLookups.CountAsync()));
    }

    [Fact]
    public async Task Numbers_are_checked_and_used_once_per_clinic()
    {
        var (a, _) = await Clinics();
        Assert.Equal(HttpStatusCode.OK, (await Create(a, Form("1234567890"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Create(a, Form("1111111111"))).StatusCode);
        var code = Code(55);
        Assert.Equal(HttpStatusCode.Redirect, (await Create(a, Form(code))).StatusCode);
        // Persian digits are the same number.
        var persian = string.Concat(code.Select(c => (char)('\u06F0' + (c - '0'))));
        Assert.Equal(HttpStatusCode.OK, (await Create(a, Form(persian))).StatusCode);
        Assert.Equal(1, await _app.Db(db => db.Patients.CountAsync(p => p.FirstName == "Sara")));
    }

    [Fact]
    public async Task Patients_without_a_national_code_use_a_passport_or_stay_in_one_clinic()
    {
        var (a, b) = await Clinics();
        Assert.Equal(HttpStatusCode.Redirect, (await Create(a, Form("", "Baby"))).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await Create(a, Form("", "Twin"))).StatusCode);
        Assert.Null((await PatientIn(1, "Baby")).PersonId);

        var foreigner = Form("ab 123456", "John");
        foreigner["identityType"] = "Passport";
        Assert.Equal(HttpStatusCode.Redirect, (await Create(a, foreigner)).StatusCode);
        Assert.Contains("John", await Lookup(b, "AB123456", "Passport"));
        Assert.DoesNotContain("John", await Lookup(b, "AB123456"));
    }

    [Fact]
    public async Task An_old_patient_with_a_bad_number_can_still_be_edited()
    {
        var (a, _) = await Clinics();
        var form = Form("1", "Patient", "Somewhere");
        form["PatientId"] = "1";
        Assert.Equal(HttpStatusCode.Redirect, (await ClinicApp.Post(a, "/Patient/Edit/1", "/Patient/Edit/1", form)).StatusCode);
        var saved = await _app.Db(db => db.Patients.SingleAsync(p => p.PatientId == 1));
        Assert.Equal(("Somewhere", null), (saved.Address, saved.PersonId));
    }

    [Fact]
    public async Task The_api_follows_the_same_rules()
    {
        await _app.SeedClinic();
        var a = await _app.ApiClientIn(1, "apia", "Receptionist");
        var b = await _app.ApiClientIn(2, "apib", "Receptionist");
        var code = Code(6666);
        object Patient(bool reviewed = false) => new
        {
            FirstName = "Sara", LastName = "Ahmadi", PhoneNumber = "09120000000", DateOfBirth = "1990-01-01", NationalCode = code, Reviewed = reviewed
        };
        Assert.Equal(HttpStatusCode.Created, (await a.PostAsJsonAsync("/api/v1/Patients", Patient())).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await b.PostAsJsonAsync("/api/v1/Patients", Patient())).StatusCode);
        var found = await b.PostAsJsonAsync("/api/v1/Patients/lookup", new { IdentityNumber = code });
        Assert.Contains("Sara", await found.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.Created, (await b.PostAsJsonAsync("/api/v1/Patients", Patient(true))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await b.PostAsJsonAsync("/api/v1/Patients/lookup", new { IdentityNumber = code })).StatusCode);
    }
}
