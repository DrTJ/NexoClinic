using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.RegressionTests;

public sealed class BookingTests : IDisposable
{
    private readonly ClinicApp _app = new();
    public void Dispose() => _app.Dispose();

    private static Dictionary<string, string> Form(string start) => new()
    {
        ["PatientId"] = "1", ["EmployeeId"] = "1", ["ServiceId"] = "1", ["RoomId"] = "1",
        ["AppointmentStatusId"] = "3", ["StartTime"] = start
    };

    private Task<List<Appointment>> Appointments() =>
        _app.Db(db => db.Appointments.OrderBy(a => a.StartTime).ToListAsync());

    private async Task<HttpClient> Receptionist()
    {
        await _app.SeedClinic();
        return await _app.SignedIn("reception", "Receptionist");
    }

    [Fact]
    public async Task Booking_saves_everything_on_the_form()
    {
        var browser = await Receptionist();
        var response = await ClinicApp.Post(browser, "/Appointment/Create", "/Appointment/Create", Form("2030-01-05T10:00:00"));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        var saved = Assert.Single(await Appointments());
        Assert.Equal(new DateTime(2030, 1, 5, 10, 0, 0), saved.StartTime);
        Assert.Equal(new DateTime(2030, 1, 5, 10, 45, 0), saved.EndTime);
        Assert.Equal((1L, 3, 7), (saved.RoomId, saved.AppointmentStatusId, saved.ClinicBranchId));
        Assert.True(saved.CreatedBy > 0);
    }

    [Fact]
    public async Task Double_booking_and_missing_date_are_refused()
    {
        var browser = await Receptionist();
        await ClinicApp.Post(browser, "/Appointment/Create", "/Appointment/Create", Form("2030-01-05T10:00:00"));
        var clash = await ClinicApp.Post(browser, "/Appointment/Create", "/Appointment/Create", Form("2030-01-05T10:30:00"));
        var empty = await ClinicApp.Post(browser, "/Appointment/Create", "/Appointment/Create", Form(""));
        Assert.Equal(HttpStatusCode.OK, clash.StatusCode);
        Assert.Equal(HttpStatusCode.OK, empty.StatusCode);
        Assert.Single(await Appointments());
    }

    [Fact]
    public async Task Editing_keeps_the_rest_of_the_record_and_status_buttons_work()
    {
        var browser = await Receptionist();
        await ClinicApp.Post(browser, "/Appointment/Create", "/Appointment/Create", Form("2030-01-05T10:00:00"));
        var before = (await Appointments()).Single();
        var id = before.AppointmentId;

        var form = Form("2030-01-05T12:00:00");
        form["AppointmentId"] = id.ToString();
        var edit = await ClinicApp.Post(browser, $"/Appointment/Edit/{id}", $"/Appointment/Edit/{id}", form);
        Assert.Equal(HttpStatusCode.Redirect, edit.StatusCode);
        var after = (await Appointments()).Single();
        Assert.Equal(12, after.StartTime.Hour);
        Assert.Equal((before.CreatedAt, before.CreatedBy), (after.CreatedAt, after.CreatedBy));

        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync($"/Appointment/Details/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync($"/Appointment/Delete/{id}")).StatusCode);
        await ClinicApp.Post(browser, "/Appointment/Create", $"/Appointment/Complete/{id}", new());
        Assert.Equal(2, (await Appointments()).Single().AppointmentStatusId);
        await ClinicApp.Post(browser, "/Appointment/Create", $"/Appointment/Cancel/{id}", new());
        Assert.Equal(4, (await Appointments()).Single().AppointmentStatusId);
    }

    [Fact]
    public async Task Recurring_bookings_have_times_and_need_an_end()
    {
        var browser = await Receptionist();
        var form = Form("09:00");
        form["StartDate"] = "2030-01-07";
        form["RecurrencePattern"] = "Weekly";
        form["Interval"] = "1";
        await ClinicApp.Post(browser, "/Appointment/CreateRecurring", "/Appointment/CreateRecurring", form);
        Assert.Empty(await Appointments());

        form["Occurrences"] = "3";
        var response = await ClinicApp.Post(browser, "/Appointment/CreateRecurring", "/Appointment/CreateRecurring", form);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var saved = await Appointments();
        Assert.Equal(4, saved.Count); // the first booking plus three repeats
        Assert.All(saved, a => Assert.Equal(45, (a.EndTime - a.StartTime).TotalMinutes));
    }

    [Fact]
    public async Task Api_booking_works_and_refuses_clashes()
    {
        await _app.SeedClinic();
        var api = await _app.ApiClient("reception", "Receptionist");
        var body = new { PatientId = 1, ServiceId = 1, EmployeeId = 1, RoomId = 1, StartTime = "2030-01-05T10:00:00", Notes = "n" };
        Assert.Equal(HttpStatusCode.Created, (await api.PostAsJsonAsync("/api/v1/Appointments", body)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await api.PostAsJsonAsync("/api/v1/Appointments", body)).StatusCode);
    }
}
