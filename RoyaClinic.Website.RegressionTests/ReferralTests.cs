using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.RegressionTests;

/// <summary>Sending a patient with documents from clinic 1 to clinic 2. Clinic 3 must never notice.</summary>
public sealed class ReferralTests : IDisposable
{
    private const string Code = "0012345679";
    private readonly ClinicApp _app = new();
    private readonly FakeMailServer _mail = new();

    public ReferralTests()
    {
        _app.Settings["Email:SmtpHost"] = "127.0.0.1";
        _app.Settings["Email:SmtpPort"] = _mail.Port.ToString();
        _app.Settings["Email:EnableSsl"] = "false";
        _app.Settings["Email:FromEmail"] = "clinic@example.test";
    }

    public void Dispose()
    {
        _app.Dispose();
        _mail.Dispose();
    }

    /// <summary>Patient 1 of clinic 1 has an open, a confidential and a deleted document, an allergy and a medicine.</summary>
    private async Task Start()
    {
        await _app.SeedClinic();
        await _app.EnsureClinic(2);
        await _app.EnsureClinic(3);
        await _app.Db(async db =>
        {
            db.ClinicBranches.Add(new ClinicBranch { ClinicBranchId = 20, ClinicId = 2, BranchTitle = "Main", Ciity = "Shiraz", Address = "Zand 5" });
            db.Employees.Add(TestData.Employee(20).With(e => (e.ClinicId, e.ClinicBranchId, e.FirstName, e.LastName, e.Specialization) = (2, 20, "Hossein", "Rezaei", "Radiology")));
            db.DocumentTypes.Add(new DocumentType { DocumentTypeId = 1, TypeName = "Scan", IsActive = true });
            var patient = await db.Patients.SingleAsync();
            patient.Person = new Person { IdentityType = IdentityType.NationalCode, IdentityNumber = Code, FirstName = "Sara", LastName = "Ahmadi", Phone = "0912", CreatedAt = DateTime.UtcNow };
            (patient.FirstName, patient.LastName, patient.NationalCode) = ("Sara", "Ahmadi", Code);
            db.Patients.Add(TestData.Patient(3));
            db.PatientAllergies.Add(new PatientAllergy { PatientAllergyId = 1, PatientId = 1, AllergenName = "Penicillin", Severity = "High", IsActive = true, CreatedAt = DateTime.UtcNow });
            db.PatientMedications.Add(new PatientMedication { PatientMedicationId = 1, PatientId = 1, MedicationName = "Naproxen", IsActive = true, CreatedAt = DateTime.UtcNow });
            db.PatientDocuments.AddRange(File(1, 1, "knee.pdf"), File(2, 1, "secret.pdf", confidential: true), File(3, 3, "stranger.pdf"), File(4, 1, "gone.pdf", deleted: true));
            return await db.SaveChangesAsync();
        });
        foreach (var name in new[] { "knee.pdf", "secret.pdf", "stranger.pdf", "gone.pdf" })
            _app.StoreFile(name, "content of " + name);
    }

    private static PatientDocument File(long id, long patient, string name, bool confidential = false, bool deleted = false) => new()
    {
        PatientDocumentId = id, PatientId = patient, DocumentTypeId = 1, FileName = name, OriginalFileName = name, FilePath = name, FileSize = 600_000, MimeType = "application/pdf",
        IsConfidential = confidential, IsDeleted = deleted, UploadedAt = DateTime.UtcNow
    };

    private static async Task<HttpResponseMessage> Post(HttpClient browser, string page, string action, (string Name, string Value)[] fields, params string[] files)
    {
        var token = Regex.Match(await browser.GetStringAsync(page), "__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
        var form = new MultipartFormDataContent { { new StringContent(token), "__RequestVerificationToken" } };
        foreach (var (name, value) in fields)
            form.Add(new StringContent(value), name);
        foreach (var file in files)
            form.Add(new StringContent("content of " + file), "files", file);
        return await browser.PostAsync(action, form);
    }

    private static (string, string)[] Fields(int to = 2, string text = "Please make a CT of the knee", bool agreed = true, params long[] documents) =>
        new[] { ("to", $"{to}"), ("text", text), ("patientAgreed", agreed ? "true" : "false"), ("documentTypeId", "1") }.Concat(documents.Select(d => ("documents", $"{d}"))).ToArray();

    private static async Task<long> Sent(HttpClient browser, (string, string)[] fields, params string[] files)
    {
        var response = await Post(browser, "/Referral/Send/1?to=2", "/Referral/Send/1", fields, files);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return long.Parse(response.Headers.Location!.ToString().Split('/').Last());
    }

    private Task<int> Count() => _app.Db(db => db.Referrals.CountAsync());

    private static Task<HttpResponseMessage> Do(HttpClient browser, string action, long id, params (string, string)[] fields) => Post(browser, "/Password", $"/Referral/{action}/{id}", fields);

    [Fact]
    public async Task A_patient_goes_to_another_clinic_with_documents_and_the_answer_comes_back()
    {
        await Start();
        var doctor = await _app.SignedIn("doctor", "Doctor");
        var radiology = await _app.SignedInTo(2, "radiology", "Receptionist");
        await _app.AddUserIn(2, "manager", "Admin");

        // Clinic 1 finds clinic 2 by its doctor or city, and the form already names what every doctor must know.
        foreach (var (search, found) in new[] { ("Rezaei", true), ("Shiraz Radiology", true), ("Tabriz", false) })
            Assert.Equal(found, (await doctor.GetStringAsync($"/Referral/Send/1?q={search}")).Contains("Clinic 2"));
        var form = await doctor.GetStringAsync("/Referral/Send/1?to=2");
        Assert.Contains("Penicillin", form);
        Assert.Contains("Naproxen", form);
        Assert.DoesNotContain("gone.pdf", form);
        Assert.DoesNotContain("stranger.pdf", form);

        var id = await Sent(doctor, Fields(documents: 1).Append(("employeeId", "20")).ToArray(), "report.pdf");
        Assert.Equal("report.pdf", await _app.Db(db => db.PatientDocuments.Where(d => d.PatientId == 1 && d.PatientDocumentId > 4).Select(d => d.OriginalFileName).SingleAsync()));
        var email = MimeKit.MimeMessage.Load(new MemoryStream(Encoding.UTF8.GetBytes(Assert.Single(_mail.Emails))));
        Assert.Equal("manager@example.test", email.To.ToString());
        Assert.Contains($"/Referral/Details/{id}", email.HtmlBody);
        Assert.DoesNotContain("Ahmadi", email.Subject + email.HtmlBody);

        // It waits in the inbox of clinic 2, which has no other way to this patient.
        Assert.Contains("badge badge-danger", await radiology.GetStringAsync("/Patient"));
        var inbox = await radiology.GetStringAsync("/Referral");
        Assert.Contains("Sara Ahmadi", inbox);
        Assert.Contains("Hossein Rezaei", inbox);
        Assert.Equal(HttpStatusCode.NotFound, (await radiology.GetAsync("/Patient/Details/1")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await radiology.GetAsync("/PatientDocument/Download/1")).StatusCode);

        var page = await radiology.GetStringAsync($"/Referral/Details/{id}");
        foreach (var expected in new[] { Code, "Please make a CT of the knee", "knee.pdf", "report.pdf", "/Referral/Accept/" })
            Assert.Contains(expected, page);
        Assert.DoesNotContain("badge badge-danger", await radiology.GetStringAsync("/Patient"));
        var link = Regex.Matches(page, "/Referral/File/(\\d+)").Select(m => m.Value).First();
        Assert.Equal("content of knee.pdf", await radiology.GetStringAsync(link));
        var seen = await doctor.GetStringAsync($"/Referral/Details/{id}");
        Assert.Contains("radiology", seen);
        Assert.Equal(new[] { ReferralEntryKind.Sent, ReferralEntryKind.Opened, ReferralEntryKind.FileOpened },
            await _app.Db(db => db.ReferralEntries.OrderBy(e => e.ReferralEntryId).Select(e => e.Kind).ToArrayAsync()));

        // Accepting adds the patient, still without any history of clinic 1, and the documents.
        await Do(radiology, "Accept", id);
        var (patient, copies) = await _app.Db(async db => (await db.Patients.SingleAsync(p => p.ClinicId == 2),
            await db.PatientDocuments.Where(d => d.ClinicId == 2).OrderBy(d => d.PatientDocumentId).Select(d => new { d.OriginalFileName, d.Description }).ToListAsync()));
        Assert.Equal(("Sara", Code, (string?)null), (patient.FirstName, patient.NationalCode, patient.CheckedPhone));
        Assert.Equal(new[] { "knee.pdf", "report.pdf" }, copies.Select(c => c.OriginalFileName));
        Assert.Contains("Clinic 1", copies[0].Description);
        var record = await radiology.GetStringAsync($"/Patient/Details/{patient.PatientId}");
        Assert.Contains("knee.pdf", record);
        Assert.DoesNotContain("Penicillin", record);
        Assert.Matches($"<option[^>]*selected[^>]*value=\"{patient.PatientId}\"|<option[^>]*value=\"{patient.PatientId}\"[^>]*selected", await radiology.GetStringAsync($"/Appointment/Create?patientId={patient.PatientId}"));

        // The answer comes back with a document, and clinic 1 adds it to its own record of the patient.
        Assert.Contains("badge badge-danger", await doctor.GetStringAsync("/Patient"));
        await doctor.GetStringAsync($"/Referral/Details/{id}");
        await Do(radiology, "Write", id, ("text", "No fracture"), ("documentTypeId", "1"));
        await Post(radiology, $"/Referral/Details/{id}", $"/Referral/Write/{id}", new[] { ("documentTypeId", "1") }, "ct.pdf");
        Assert.Contains("badge badge-danger", await doctor.GetStringAsync("/Patient"));
        var answer = await doctor.GetStringAsync($"/Referral/Details/{id}");
        Assert.Contains("No fracture", answer);
        Assert.Contains("ct.pdf", answer);
        Assert.Contains("/Referral/AddFiles/", answer);
        await Do(doctor, "AddFiles", id);
        await Do(doctor, "AddFiles", id);
        Assert.Equal(1, await _app.Db(db => db.PatientDocuments.CountAsync(d => d.ClinicId == 1 && d.OriginalFileName == "ct.pdf")));

        // Deleting a document in clinic 1 does not take it away from clinic 2.
        await _app.Db(async db => { (await db.PatientDocuments.SingleAsync(d => d.PatientDocumentId == 1)).IsDeleted = true; return await db.SaveChangesAsync(); });
        Assert.Equal("content of knee.pdf", await radiology.GetStringAsync(link));
    }

    [Fact]
    public async Task Only_the_two_clinics_can_open_it_and_each_only_does_its_own_part()
    {
        await Start();
        var (sender, receiver, other) = (await _app.SignedIn("doctor", "Doctor"), await _app.SignedInTo(2, "radiology", "Admin"), await _app.SignedInTo(3, "other", "Admin"));
        var id = await Sent(sender, Fields(documents: 1));
        var link = Regex.Match(await sender.GetStringAsync($"/Referral/Details/{id}"), "/Referral/File/\\d+").Value;

        foreach (var url in new[] { $"/Referral/Details/{id}", link })
            Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(url)).StatusCode);
        Assert.DoesNotContain("Ahmadi", await other.GetStringAsync("/Referral"));
        foreach (var action in new[] { "Accept", "Decline", "Withdraw", "Write", "AddFiles" })
            await Do(other, action, id, ("text", "x"), ("reason", "x"));
        foreach (var action in new[] { "Accept", "Decline" })
            await Do(sender, action, id, ("reason", "x"));
        await Do(receiver, "Withdraw", id);
        // A receiver that has not accepted has no record to take documents from.
        await Do(receiver, "Write", id, ("text", "x"), ("documents", "1"));
        Assert.Equal((ReferralStatus.Sent, 1), await _app.Db(async db => ((await db.Referrals.SingleAsync()).Status, await db.ReferralEntries.CountAsync())));
        Assert.Equal(0, await _app.Db(db => db.Patients.CountAsync(p => p.ClinicId != 1)));

        // Sent to the wrong clinic: after taking it back, nobody there can open it.
        await Do(sender, "Withdraw", id);
        foreach (var url in new[] { $"/Referral/Details/{id}", link })
            Assert.Equal(HttpStatusCode.NotFound, (await receiver.GetAsync(url)).StatusCode);
        Assert.DoesNotContain("Ahmadi", await receiver.GetStringAsync("/Referral"));
        await Do(receiver, "Accept", id);
        Assert.Equal(ReferralStatus.Withdrawn, await _app.Db(db => db.Referrals.Select(r => r.Status).SingleAsync()));
    }

    [Fact]
    public async Task Nothing_is_sent_without_agreement_or_to_a_clinic_that_cannot_receive()
    {
        await Start();
        var reception = await _app.SignedIn("reception", "Receptionist");
        foreach (var fields in new[] { Fields(agreed: false), Fields(text: " "), Fields(text: new string('x', 2001)), Fields(to: 1), Fields(to: 99), Fields(documents: 3), Fields(documents: 4), Fields(documents: 2) })
            Assert.NotEqual("/Referral/Details", string.Join('/', (await Post(reception, "/Referral/Send/1?to=2", "/Referral/Send/1", fields)).Headers.Location?.ToString().Split('/').Take(3) ?? Array.Empty<string>()));
        Assert.Equal(0, await Count());

        // A file that is not allowed stops everything, and leaves nothing behind.
        await Post(reception, "/Referral/Send/1?to=2", "/Referral/Send/1", Fields(), "good.pdf", "bad.exe");
        Assert.Equal((0, 4), (await Count(), await _app.Db(db => db.PatientDocuments.CountAsync())));

        // Clinic 2 switches it off. Clinic 3 is blocked.
        Assert.Contains("Clinic 3", await reception.GetStringAsync("/Referral/Send/1"));
        await Post(await _app.SignedInTo(2, "manager", "Admin"), "/Referral", "/Referral/Settings", Array.Empty<(string, string)>());
        await _app.Db(async db => { (await db.ClinicSubscriptions.SingleAsync(s => s.ClinicId == 3)).EndsAt = DateTime.UtcNow.AddMinutes(-1); return await db.SaveChangesAsync(); });
        var list = await reception.GetStringAsync("/Referral/Send/1");
        Assert.DoesNotContain("Clinic 2", list);
        Assert.DoesNotContain("Clinic 3", list);
        await Post(reception, "/Password", "/Referral/Send/1", Fields());
        await Post(reception, "/Password", "/Referral/Send/1", Fields(to: 3));
        Assert.Equal(0, await Count());

        // Only medical staff sends confidential documents, and opens them in the other clinic.
        await Post(await _app.SignedInTo(2, "boss", "Admin"), "/Referral", "/Referral/Settings", new[] { ("accepts", "true") });
        var id = await Sent(await _app.SignedIn("doctor", "Doctor"), Fields(documents: 2));
        var link = Regex.Match(await reception.GetStringAsync($"/Referral/Details/{id}"), "/Referral/File/\\d+").Value;
        Assert.Contains("AccessDenied", (await (await _app.SignedInTo(2, "desk", "Receptionist")).GetAsync(link)).Headers.Location?.ToString());
        Assert.Equal("content of secret.pdf", await (await _app.SignedInTo(2, "nurse", "Nurse")).GetStringAsync(link));
    }

    [Fact]
    public async Task A_patient_that_the_clinic_already_has_is_not_added_again()
    {
        await Start();
        await _app.Db(async db =>
        {
            var here = TestData.Patient(2);
            (here.ClinicId, here.PersonId, here.NationalCode) = (2, (await db.People.SingleAsync()).PersonId, Code);
            db.Patients.Add(here);
            return await db.SaveChangesAsync();
        });
        var (sender, receiver) = (await _app.SignedIn("doctor", "Doctor"), await _app.SignedInTo(2, "radiology", "Admin"));
        var first = await Sent(sender, Fields(documents: 1));
        await Do(receiver, "Accept", first);
        await Do(receiver, "Accept", first);
        Assert.Equal((1, 1, 2L), await _app.Db(async db => (await db.Patients.CountAsync(p => p.ClinicId == 2), await db.PatientDocuments.CountAsync(d => d.ClinicId == 2),
            (await db.Referrals.SingleAsync()).ReceivedPatientId!.Value)));

        // Without a national code nobody can know, so the patient gets a record of their own.
        var response = await Post(sender, "/Referral/Send/3?to=2", "/Referral/Send/3", Fields());
        await Do(receiver, "Accept", long.Parse(response.Headers.Location!.ToString().Split('/').Last()));
        Assert.Equal(2, await _app.Db(db => db.Patients.CountAsync(p => p.ClinicId == 2)));
    }

    [Fact]
    public async Task The_sender_reads_why_it_was_not_accepted()
    {
        await Start();
        var (sender, receiver) = (await _app.SignedIn("doctor", "Doctor"), await _app.SignedInTo(2, "radiology", "Admin"));
        var id = await Sent(sender, Fields());
        await Do(receiver, "Decline", id, ("reason", " "));
        await Do(receiver, "Decline", id, ("reason", "Our scanner is broken"));
        Assert.Contains("Our scanner is broken", await sender.GetStringAsync($"/Referral/Details/{id}"));
        await Do(receiver, "Accept", id);
        await Do(sender, "Write", id, ("text", "x"));
        Assert.Equal((ReferralStatus.Declined, 0, 2), await _app.Db(async db => ((await db.Referrals.SingleAsync()).Status, await db.Patients.CountAsync(p => p.ClinicId == 2),
            await db.ReferralEntries.CountAsync(e => e.Kind != ReferralEntryKind.Opened))));
    }

    [Fact]
    public async Task Documents_that_do_not_fit_in_the_subscription_wait()
    {
        await Start();
        await _app.Db(async db => { (await db.ClinicSubscriptions.SingleAsync(s => s.ClinicId == 2)).StorageMb = 1; return await db.SaveChangesAsync(); });
        var (sender, receiver) = (await _app.SignedIn("doctor", "Doctor"), await _app.SignedInTo(2, "radiology", "Admin"));
        var id = await Sent(sender, Fields(documents: new long[] { 1, 2 }));
        await Do(receiver, "Accept", id);
        Assert.Equal((1, 0), await _app.Db(async db => (await db.Patients.CountAsync(p => p.ClinicId == 2), await db.PatientDocuments.CountAsync(d => d.ClinicId == 2))));
        Assert.Contains("/Referral/AddFiles/", await receiver.GetStringAsync($"/Referral/Details/{id}"));

        await _app.Db(async db => { (await db.ClinicSubscriptions.SingleAsync(s => s.ClinicId == 2)).StorageMb = 2; return await db.SaveChangesAsync(); });
        await Do(receiver, "AddFiles", id);
        Assert.Equal(new[] { false, true }, await _app.Db(db => db.PatientDocuments.Where(d => d.ClinicId == 2).OrderBy(d => d.PatientDocumentId).Select(d => d.IsConfidential).ToArrayAsync()));

        // A full storage does not matter for a patient without documents.
        await _app.Db(async db => { (await db.ClinicSubscriptions.SingleAsync(s => s.ClinicId == 2)).StorageMb = 1; return await db.SaveChangesAsync(); });
        var response = await Post(sender, "/Referral/Send/3?to=2", "/Referral/Send/3", Fields());
        id = long.Parse(response.Headers.Location!.ToString().Split('/').Last());
        await Do(receiver, "Accept", id);
        Assert.DoesNotContain("tempDataErrorMessage", await receiver.GetStringAsync($"/Referral/Details/{id}"));
    }

    [Fact]
    public async Task Two_people_who_act_at_the_same_moment_do_it_once()
    {
        await Start();
        var (sender, first, second) = (await _app.SignedIn("doctor", "Doctor"), await _app.SignedInTo(2, "radiology", "Admin"), await _app.SignedInTo(2, "desk", "Receptionist"));
        var id = await Sent(sender, Fields(documents: 1));
        var answers = await Task.WhenAll(Do(first, "Accept", id), Do(second, "Accept", id), Do(sender, "Withdraw", id), Do(sender, "Write", id, ("text", "One more thing")));
        Assert.All(answers, a => Assert.Equal(HttpStatusCode.Redirect, a.StatusCode));
        var (status, patients, documents, decisions) = await _app.Db(async db => ((await db.Referrals.SingleAsync()).Status, await db.Patients.CountAsync(p => p.ClinicId == 2),
            await db.PatientDocuments.CountAsync(d => d.ClinicId == 2), await db.ReferralEntries.CountAsync(e => e.Kind == ReferralEntryKind.Accepted || e.Kind == ReferralEntryKind.Withdrawn)));
        Assert.Equal((status == ReferralStatus.Accepted ? 1 : 0, 1), (patients, decisions));
        Assert.Equal(patients, documents);
    }
}
