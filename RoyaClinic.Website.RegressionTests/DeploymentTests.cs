using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Services.Databases;

namespace RoyaClinic.Website.RegressionTests;

/// <summary>What the scripts in Scripts/ rely on.</summary>
public sealed class DeploymentTests : IDisposable
{
    private readonly ClinicApp _app = new();
    public void Dispose() => _app.Dispose();

    [Fact]
    public async Task The_health_check_needs_no_sign_in()
    {
        var response = await _app.Browser().GetAsync("/health");
        Assert.Equal((HttpStatusCode.OK, "ok"), (response.StatusCode, await response.Content.ReadAsStringAsync()));
    }

    [Fact]
    public async Task The_starting_lists_have_the_numbers_the_code_relies_on()
    {
        await _app.Db(async db => { await StartingLists.AddTo(db); return 0; });
        await _app.Db(async db =>
        {
            foreach (var (id, title) in new[] { (Website.Controllers.AppointmentStatus.Scheduled_3, "Scheduled"), (Website.Controllers.AppointmentStatus.Confirmed_6, "Confirmed"), (Website.Controllers.AppointmentStatus.Completed_2, "Completed"), (Website.Controllers.AppointmentStatus.NoShow_5, "NoShow") })
                Assert.Equal(title, (await db.AppointmentStatuses.SingleAsync(s => s.AppointmentStatusId == id)).AppointmentStatusTitle_En);
            Assert.Equal("Cancelled", (await db.AppointmentStatuses.SingleAsync(s => s.AppointmentStatusId == 4)).AppointmentStatusTitle_En);
            Assert.Equal("Pending", (await db.BillStatuses.SingleAsync(s => s.BillStatusId == 1)).StatusName);
            Assert.Equal("Paid", (await db.BillStatuses.SingleAsync(s => s.BillStatusId == 4)).StatusName);
            Assert.Equal("بیمه تکمیلی", (await db.InsuranceTypes.SingleAsync(t => t.InsuranceTypeId == 2)).InsuranceTypeTitle);
            Assert.Equal((31, 31), (await db.States.CountAsync(), await db.Cities.CountAsync()));
            return 0;
        });
    }

    [PostgresFact]
    public async Task An_empty_database_is_prepared_once_and_an_unfit_one_is_refused()
    {
        var connection = new DatabaseConnection("new", "New", DatabaseProvider.PostgreSql, ClinicApp.PostgresDatabase(Guid.NewGuid().ToString("N")));
        using var scope = _app.Services.CreateScope();
        var setup = scope.ServiceProvider.GetRequiredService<DatabaseSetupService>();
        var options = new DbContextOptionsBuilder<ClinicDataContext>();
        connection.Configure(options);
        await using var db = new ClinicDataContext(options.Options);
        try
        {
            Assert.Equal(DatabaseState.Empty, (await setup.Check(connection)).State);
            await setup.CreateNew(connection);
            Assert.Equal(DatabaseState.NoSuperAdmin, (await setup.Check(connection)).State);
            await Assert.ThrowsAnyAsync<Exception>(() => setup.CreateNew(connection));
            Assert.Equal(31, await db.States.CountAsync());
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE dbo.\"GatewaySettings\" DROP COLUMN \"Sender\"");
            Assert.Equal(DatabaseState.Incomplete, (await setup.Check(connection)).State);
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}
