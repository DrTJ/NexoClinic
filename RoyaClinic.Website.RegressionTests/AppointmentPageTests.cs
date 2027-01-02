using System.Net;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.RegressionTests;

/// <summary>Moving appointments, the calendar, and from a planned visit to its bill.</summary>
public sealed class AppointmentPageTests : IDisposable
{
    private readonly ClinicApp _app = new();
    public void Dispose() => _app.Dispose();

    private static readonly DateTime Day = DateTime.Today.AddDays(10);

    private async Task<HttpClient> Start()
    {
        await _app.SeedClinic();
        await _app.Db(async db =>
        {
            db.Rooms.Add(new Room { RoomId = 2, DepartmentId = 1, RoomTypeId = 1, RoomCode = "2", RoomTitle = "Room 2", Address = "", IsActive = true });
            db.Employees.Add(TestData.Employee(2).With(e => (e.LicenseNumber, e.Email, e.LastName) = ("2", "2", "Second")));
            db.VisitTypes.Add(new VisitType { VisitTypeId = 1, TypeName = "Visit" });
            Appointment At(long id, long employee, long room, int hour, int status = 3) => new()
            {
                AppointmentId = id, PatientId = 1, EmployeeId = employee, ServiceId = 1, RoomId = room, ClinicBranchId = 7, StartTime = Day.AddHours(hour), EndTime = Day.AddHours(hour).AddMinutes(45),
                AppointmentStatusId = status, ReminderSent = true
            };
            db.Appointments.AddRange(At(1, 1, 1, 9), At(2, 2, 2, 11), At(3, 1, 1, 14), At(4, 1, 1, 16, 4), At(5, 1, 1, 17, 2));
            return await db.SaveChangesAsync();
        });
        return await _app.SignedIn("nurse", "Nurse");
    }

    private Task<Appointment> Get(long id) => _app.Db(db => db.Appointments.SingleAsync(a => a.AppointmentId == id));

    private static Task<HttpResponseMessage> Move(HttpClient browser, long id, DateTime to, long room) => ClinicApp.Post(browser, $"/Appointment/Reschedule/{id}", $"/Appointment/Reschedule/{id}", new()
    {
        ["date"] = to.ToString("yyyy-MM-dd"), ["time"] = to.ToString("HH:mm"), ["roomId"] = room.ToString()
    });

    [Fact]
    public async Task The_list_shows_each_appointment_with_its_doctor()
    {
        var nurse = await Start();
        Assert.Contains("Second", await nurse.GetStringAsync("/Appointment"));
        var cancelled = await nurse.GetStringAsync("/Appointment?statusFilter=Cancelled");
        Assert.Contains("/Appointment/Details/4", cancelled);
        Assert.DoesNotContain("/Appointment/Details/1\"", cancelled);
    }

    [Fact]
    public async Task An_appointment_moves_to_a_free_time_and_gets_a_new_reminder()
    {
        var nurse = await Start();
        var page = await nurse.GetStringAsync($"/Appointment/Reschedule/1?date={Day:yyyy-MM-dd}&roomId=2");
        Assert.Contains(">08:30</button>", page);      // its own time does not block it
        Assert.Contains(">10:00</button>", page);      // 10:00 to 10:45, before the other patient in room 2
        Assert.DoesNotContain(">10:30</button>", page); // room 2 is taken at 11
        Assert.DoesNotContain(">13:30</button>", page); // the practitioner is busy at 14
        Assert.Contains(">16:00</button>", page);      // cancelled ones are free

        foreach (var (to, room) in new[] { (Day.AddHours(13.5), 1L), (Day.AddHours(11.5), 2L), (DateTime.Today.AddDays(-1).AddHours(9), 1L), (Day.AddHours(10), 99L) })
            Assert.Equal(HttpStatusCode.OK, (await Move(nurse, 1, to, room)).StatusCode);
        Assert.Equal((Day.AddHours(9), true), ((await Get(1)).StartTime, (await Get(1)).ReminderSent));

        Assert.Equal(HttpStatusCode.Redirect, (await Move(nurse, 1, Day.AddHours(10), 2)).StatusCode);
        var moved = await Get(1);
        Assert.Equal((Day.AddHours(10), Day.AddHours(10.75), 2L, 7, false, 3), (moved.StartTime, moved.EndTime, moved.RoomId, moved.ClinicBranchId, moved.ReminderSent, moved.AppointmentStatusId));

        // A cancelled one is planned again, and one that took place stays.
        await Move(nurse, 4, Day.AddHours(19), 1);
        Assert.Equal(3, (await Get(4)).AppointmentStatusId);
        Assert.Equal(HttpStatusCode.OK, (await Move(nurse, 5, Day.AddHours(20), 1)).StatusCode);
        Assert.Equal(Day.AddHours(17), (await Get(5)).StartTime);
        var other = await _app.SignedInTo(2, "other", "Nurse");
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync("/Appointment/Reschedule/1")).StatusCode);
    }

    [Fact]
    public async Task The_calendar_shows_every_day_of_the_week_and_month()
    {
        var nurse = await Start();
        var saturday = Day.AddDays(-(((int)Day.DayOfWeek + 1) % 7));
        await _app.Db(async db =>
        {
            for (var i = 0; i < 7; i++)
                db.Appointments.Add(new Appointment
                {
                    AppointmentId = 100 + i, PatientId = 1, EmployeeId = 2, ServiceId = 1, RoomId = 2, ClinicBranchId = 7, AppointmentStatusId = 3,
                    StartTime = saturday.AddDays(i).AddHours(20), EndTime = saturday.AddDays(i).AddHours(21)
                });
            return await db.SaveChangesAsync();
        });
        foreach (var url in new[] { $"/Appointment/Calendar?date={Day:yyyy-MM-dd}", $"/Appointment/Weekly?date={Day:yyyy-MM-dd}" })
        {
            var week = await nurse.GetStringAsync(url);
            for (var i = 0; i < 7; i++) Assert.Contains($"/Appointment/Details/{100 + i}\"", week);
            Assert.Contains("/Appointment/Details/1\"", week);
            Assert.DoesNotContain("/Appointment/Details/4\"", week); // cancelled
        }
        Assert.DoesNotContain("/Appointment/Details/1\"", await nurse.GetStringAsync($"/Appointment/Calendar?date={Day:yyyy-MM-dd}&employeeId=2"));

        // The last day of a Persian month.
        var persian = new System.Globalization.PersianCalendar();
        var last = persian.AddMonths(Day.AddDays(1 - persian.GetDayOfMonth(Day)), 1).AddDays(-1);
        await _app.Db(async db =>
        {
            db.Appointments.Add(new Appointment { AppointmentId = 200, PatientId = 1, EmployeeId = 2, ServiceId = 1, RoomId = 2, ClinicBranchId = 7, AppointmentStatusId = 3, StartTime = last.AddHours(8), EndTime = last.AddHours(9) });
            return await db.SaveChangesAsync();
        });
        Assert.Contains("/Appointment/Details/200\"", await nurse.GetStringAsync($"/Appointment/Calendar?date={last:yyyy-MM-dd}&view=monthly"));
        var other = await _app.SignedInTo(2, "other", "Nurse");
        Assert.DoesNotContain("/Appointment/Details/", await other.GetStringAsync($"/Appointment/Calendar?date={Day:yyyy-MM-dd}"));
    }

    [Fact]
    public async Task A_planned_visit_is_completed_and_then_billed()
    {
        var nurse = await Start();
        var id = await _app.Db(async db =>
        {
            var visit = new Visit
            {
                PatientId = 1, MainPractitionerId = 1, VisitTypeId = 1, VisitDateTime = Day, ClinicBranchId = 7, VisitStatus = "Scheduled", Description = "d", PrescriptionDetails = "", AdditionalNotes = "",
                ServicesReceivedSummary = "", Diagnosis = "", Treatment = "", PatientVisitServices = { new PatientVisitService { ServiceId = 1, EmployeeId = 1, Description = "", ClinicId = 1 } }
            };
            db.Visits.Add(visit);
            await db.SaveChangesAsync();
            return visit.VisitId;
        });
        var url = $"/Visit/Details/{id}";
        var page = await nurse.GetStringAsync(url);
        Assert.Contains("/Visit/Complete/", page);
        Assert.DoesNotContain("/Visit/GenerateBill", page);
        await ClinicApp.Post(nurse, url, $"/Visit/GenerateBill?visitId={id}", new());
        Assert.Equal(0, await _app.Db(db => db.Bills.CountAsync()));

        await ClinicApp.Post(nurse, url, $"/Visit/Complete/{id}", new());
        var visit = await _app.Db(db => db.Visits.SingleAsync());
        Assert.Equal("Completed", visit.VisitStatus);
        Assert.True(visit.VisitDateTime <= DateTime.Now);
        await ClinicApp.Post(nurse, url, $"/Visit/GenerateBill?visitId={id}", new());
        Assert.Equal(100, await _app.Db(db => db.Bills.Select(b => b.TotalCost).SingleAsync()));
        Assert.Equal(HttpStatusCode.OK, (await nurse.GetAsync(url)).StatusCode);

        // A visit with a bill cannot disappear.
        await ClinicApp.Post(nurse, url, $"/Visit/Delete/{id}", new());
        Assert.Equal(1, await _app.Db(db => db.Visits.CountAsync()));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task One_appointment_gets_one_bill(bool billFirst)
    {
        var nurse = await Start();
        var url = "/Appointment/Details/5";
        Assert.Contains("/Appointment/CreateVisit", await nurse.GetStringAsync(url));
        if (billFirst) await ClinicApp.Post(nurse, url, "/Appointment/GenerateBill/5", new());
        await ClinicApp.Post(nurse, url, "/Appointment/CreateVisit/5", new());
        var visit = await _app.Db(db => db.Visits.Select(v => v.VisitId).SingleAsync());
        await ClinicApp.Post(nurse, url, $"/Visit/GenerateBill?visitId={visit}", new());
        await ClinicApp.Post(nurse, url, "/Appointment/GenerateBill/5", new());
        var bill = await _app.Db(db => db.Bills.Select(b => b.Id).SingleAsync());
        var page = await nurse.GetStringAsync(url);
        Assert.Contains($"/Visit/Details/{visit}\"", page);
        Assert.Contains($"/Bill/Details/{bill}\"", page);
        Assert.DoesNotContain("/Appointment/GenerateBill", page);
    }
}

internal static class Change
{
    public static T With<T>(this T item, Action<T> change)
    {
        change(item);
        return item;
    }
}
