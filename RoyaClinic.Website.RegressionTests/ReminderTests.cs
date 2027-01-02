using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using MimeKit;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Services;

namespace RoyaClinic.Website.RegressionTests;

/// <summary>What patients receive, and when.</summary>
public sealed class ReminderTests : IDisposable
{
    private readonly ClinicApp _app = new();
    private readonly FakeMailServer _mail = new();
    private static readonly DateTime Noon = DateTime.Today.AddDays(1).AddHours(12);

    public void Dispose()
    {
        _app.Dispose();
        _mail.Dispose();
    }

    private async Task Start(bool email = true)
    {
        if (email)
        {
            _app.Settings["Email:SmtpHost"] = "127.0.0.1";
            _app.Settings["Email:SmtpPort"] = _mail.Port.ToString();
            _app.Settings["Email:EnableSsl"] = "false";
            _app.Settings["Email:FromEmail"] = "clinic@example.test";
        }
        await _app.SeedClinic();
        await _app.Db(async db =>
        {
            foreach (var (name, type, body) in new[]
            {
                ("AppointmentReminder24h", "Email", "{{PatientName}} {{AppointmentDate}} {{AppointmentTime}} {{DoctorName}}\nPhone {{ClinicPhone}}\nAddress {{ClinicAddress}}"),
                ("AppointmentReminderSMS24h", "SMS", "sms {{PatientName}}"), ("VisitReminder", "Email", "visit {{VisitTime}}"), ("PaymentReminder", "Email", "pay {{Amount}}")
            })
                db.NotificationTemplates.Add(new NotificationTemplate { TemplateName = name, NotificationType = type, Subject = "S {{ClinicName}}", Body = body, Language = "fa", IsActive = true });
            (await db.ClinicBranches.SingleAsync()).Address = "Azadi 40";
            (await db.Patients.SingleAsync()).FirstName = "<b>Ali";
            return await db.SaveChangesAsync();
        });
    }

    private Task<int> Book(long id, DateTime start, int status = 3, double bookedHoursAgo = 48, Action<Appointment>? change = null) => _app.Db(async db =>
    {
        var a = new Appointment
        {
            AppointmentId = id, PatientId = 1, EmployeeId = 1, ServiceId = 1, RoomId = 1, ClinicBranchId = 7, StartTime = start, EndTime = start.AddMinutes(45),
            AppointmentStatusId = status, CreatedAt = DateTime.UtcNow.AddHours(-bookedHoursAgo)
        };
        change?.Invoke(a);
        db.Appointments.Add(a);
        return await db.SaveChangesAsync();
    });

    private Task Run(DateTime? now = null) =>
        new ReminderBackgroundService(NullLogger<ReminderBackgroundService>.Instance, _app.Services).RunAll(now ?? Noon);

    private Task<List<long?>> Reminded() => _app.Db(db => db.NotificationLogs.Where(n => n.Status == "Sent").OrderBy(n => n.AppointmentId).Select(n => n.AppointmentId).ToListAsync());

    private static string Text(string raw)
    {
        using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(raw));
        return MimeMessage.Load(stream).HtmlBody!;
    }

    [Fact]
    public async Task Each_coming_appointment_is_reminded_once_by_a_real_email()
    {
        await Start();
        await Book(1, Noon.AddHours(20));
        await Book(2, Noon.AddHours(30));          // too early
        await Book(3, Noon.AddHours(2), status: 4); // cancelled
        await Book(4, Noon.AddHours(-1));          // over
        await Book(5, Noon.AddHours(5), bookedHoursAgo: 1); // booked just now
        await Book(6, Noon.AddHours(3), status: 6);
        await Run(Noon.Date.AddHours(3));          // nobody is woken up
        Assert.Empty(_mail.Emails);
        await Run();
        await Run();
        Assert.Equal(new long?[] { 1, 6 }, await Reminded());
        Assert.Equal(2, _mail.Emails.Count);

        var email = _mail.Emails.Single(e => Text(e).Contains(Noon.AddHours(20).ToString("HH:mm")));
        Assert.Contains("p1@example.test", email);
        Assert.Contains("S Clinic 1", email);
        // The name is text and not HTML. Without a clinic phone, its line is left out.
        Assert.Contains("&lt;b&gt;Ali", Text(email));
        Assert.Contains("Address Azadi 40", Text(email));
        Assert.DoesNotContain("Phone", Text(email));
    }

    [Fact]
    public async Task A_message_that_was_not_sent_is_never_called_sent()
    {
        await Start();
        await Book(1, Noon.AddHours(20));
        _mail.Refuse = true;
        for (var i = 0; i < 5; i++) await Run();
        var logs = await _app.Db(db => db.NotificationLogs.ToListAsync());
        Assert.Equal(3, logs.Count); // and it does not go on for ever
        Assert.All(logs, l => Assert.Equal(("Failed", (DateTime?)null), (l.Status, l.SentAt)));
        Assert.All(logs, l => Assert.Contains("550", l.ErrorMessage));
        Assert.False(await _app.Db(db => db.Appointments.Select(a => a.ReminderSent).SingleAsync()));

        // An administrator sends it again.
        _mail.Refuse = false;
        var admin = await _app.SignedIn("admin", "Admin");
        Assert.Contains("550", await admin.GetStringAsync($"/Notification/LogDetails/{logs[0].LogId}"));
        await ClinicApp.Post(admin, "/Notification/Logs", $"/Notification/ResendNotification/{logs[0].LogId}", new());
        Assert.Single(_mail.Emails);
    }

    [Fact]
    public async Task Without_email_and_sms_nothing_is_sent_and_nothing_is_recorded()
    {
        await Start(email: false);
        await Book(1, Noon.AddHours(20));
        await Run();
        Assert.Equal(0, await _app.Db(db => db.NotificationLogs.CountAsync()));
        var admin = await _app.SignedIn("admin", "Admin");
        Assert.Contains("هیچ پیامی فرستاده نمی‌شود", WebUtility.HtmlDecode(await admin.GetStringAsync("/Notification")));
    }

    [Fact]
    public async Task Sms_comes_first_and_email_takes_over_when_it_fails()
    {
        await Start();
        await _app.Db(async db =>
        {
            (await db.Patients.SingleAsync()).Phone = "09120000000";
            return await db.SaveChangesAsync();
        });
        var owner = await _app.SignedIn("owner", "SuperAdmin");
        await ClinicApp.Post(owner, "/Gateway/Edit/Kavenegar", "/Gateway/Save", new() { ["Provider"] = "Kavenegar", ["Key"] = "k", ["Sender"] = "1000", ["TestMode"] = "false" });
        await ClinicApp.Post(owner, "/Gateway", "/Gateway/Choose", new() { ["kind"] = "Sms", ["provider"] = "Kavenegar" });
        _app.Companies.Answer = _ => """{"return":{"status":200,"message":"ok"},"entries":[]}""";
        await Book(1, Noon.AddHours(20));
        await Run();
        Assert.Empty(_mail.Emails);
        Assert.Contains("sms", _app.Companies.Requests.Last().Body);

        _app.Companies.Answer = _ => null;
        await Book(2, Noon.AddHours(10));
        await Run();
        Assert.Single(_mail.Emails);
        Assert.Equal(new long?[] { 1, 2 }, await Reminded());
    }

    [Fact]
    public async Task The_clinic_decides_and_a_blocked_clinic_sends_nothing()
    {
        await Start();
        await Book(1, Noon.AddHours(40));
        var admin = await _app.SignedIn("admin", "Admin");
        Task Save(string hours, string payments) => ClinicApp.Post(admin, "/Notification", "/Notification/SaveSettings", new() { ["reminderHours"] = hours, ["remindPayments"] = payments, ["phone"] = "021" });
        await Save("", "false");
        await Run();
        Assert.Empty(_mail.Emails);
        await Save("500", "false"); // refused
        Assert.Null(await _app.Db(db => db.Clinics.Select(c => c.ReminderHours).SingleAsync()));
        await Save("48", "false");
        await _app.Db(async db =>
        {
            (await db.ClinicSubscriptions.SingleAsync()).EndsAt = DateTime.UtcNow.AddMinutes(-1);
            return await db.SaveChangesAsync();
        });
        await Run();
        Assert.Empty(_mail.Emails);
        await _app.Db(async db =>
        {
            (await db.ClinicSubscriptions.SingleAsync()).EndsAt = DateTime.UtcNow.AddDays(9);
            return await db.SaveChangesAsync();
        });
        await Run();
        Assert.Contains("Phone 021", Text(Assert.Single(_mail.Emails)));
    }

    [Fact]
    public async Task Payment_reminders_are_off_at_first_and_rare_after_that()
    {
        await Start();
        await _app.Db(async db =>
        {
            Bill Old(long id, decimal amount, int daysLate, int status = 1)
            {
                var bill = TestData.Bill(id, amount);
                (bill.DueDate, bill.BillStatusId, bill.ClinicBranchId) = (DateTime.UtcNow.AddDays(-daysLate), status, 7);
                return bill;
            }
            var part = Old(1, 1000, 20, 3);
            part.BillPayments.Add(new BillPayment { PaymentId = 1, TotalPaid = 400, ReferenceNumber = "", ClinicId = 1 });
            db.Bills.AddRange(part, Old(2, 50, 10), Old(3, 70, 400), Old(4, 90, 30, 4), Old(5, 90, 30, 6));
            return await db.SaveChangesAsync();
        });
        await Run();
        Assert.Empty(_mail.Emails);
        await _app.Db(async db =>
        {
            (await db.Clinics.SingleAsync()).RemindPayments = true;
            return await db.SaveChangesAsync();
        });
        for (var week = 0; week < 5; week++)
        {
            await Run();
            await Run();
            await _app.Db(async db =>
            {
                foreach (var log in await db.NotificationLogs.ToListAsync()) log.CreatedAt = log.CreatedAt.AddDays(-8);
                return await db.SaveChangesAsync();
            });
        }
        Assert.Equal(3, _mail.Emails.Count);
        Assert.Contains("pay 600", Text(_mail.Emails[0])); // what is still owed, not the whole bill
    }

    [Fact]
    public async Task Old_waiting_messages_are_closed_and_recent_ones_are_sent()
    {
        await Start();
        await _app.Db(async db =>
        {
            NotificationLog Log(string status, double hoursAgo, DateTime? planned = null) => new()
            {
                PatientId = 1, NotificationType = "Email", Subject = "s", Message = "m", Recipient = "p1@example.test", Status = status, CreatedAt = DateTime.UtcNow.AddHours(-hoursAgo), ScheduledAt = planned
            };
            db.NotificationLogs.AddRange(Log("Pending", 900), Log("Pending", 1), Log("Pending", 0), Log("Scheduled", 90, DateTime.UtcNow.AddMinutes(-5)), Log("Scheduled", 90, DateTime.UtcNow.AddDays(1)));
            return await db.SaveChangesAsync();
        });
        await Run();
        Assert.Equal(2, _mail.Emails.Count);
        Assert.Equal(new[] { "Failed", "Sent", "Pending", "Sent", "Scheduled" }, await _app.Db(db => db.NotificationLogs.OrderBy(n => n.LogId).Select(n => n.Status).ToArrayAsync()));
    }

    [Fact]
    public async Task The_super_admin_edits_messages_and_tests_email()
    {
        await Start();
        var owner = await _app.SignedIn("owner", "SuperAdmin");
        var id = await _app.Db(db => db.NotificationTemplates.Where(t => t.TemplateName == "VisitReminder").Select(t => t.TemplateId).SingleAsync());
        var url = $"/Notification/EditTemplate/{id}";
        Assert.Contains("{{VisitTime}}", WebUtility.HtmlDecode(await owner.GetStringAsync(url)));
        await ClinicApp.Post(owner, url, url, new() { ["Subject"] = "New", ["Body"] = "Text", ["IsActive"] = "false", ["TemplateName"] = "X", ["NotificationType"] = "X" });
        var saved = await _app.Db(db => db.NotificationTemplates.SingleAsync(t => t.TemplateId == id));
        Assert.Equal(("VisitReminder", "Email", "New", "Text", false), (saved.TemplateName, saved.NotificationType, saved.Subject, saved.Body, saved.IsActive));
        await ClinicApp.Post(owner, "/Notification", "/Notification/TestEmail", new());
        Assert.Contains("owner@example.test", Assert.Single(_mail.Emails));
        var admin = await _app.SignedIn("admin", "Admin");
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/Notification/Templates")).StatusCode);
        Assert.Contains("AccessDenied", (await admin.GetAsync(url)).Headers.Location?.ToString());
    }
}
