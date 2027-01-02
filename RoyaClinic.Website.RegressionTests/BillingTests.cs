using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Services;

namespace RoyaClinic.Website.RegressionTests;

public sealed class BillingTests : IDisposable
{
    private readonly ClinicApp _app = new();
    public void Dispose() => _app.Dispose();

    private async Task<T> Billing<T>(Func<BillingService, Task<T>> work)
    {
        using var scope = _app.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<ClinicScope>().UseClinic(1);
        return await work(scope.ServiceProvider.GetRequiredService<BillingService>());
    }

    private Task<Bill> Bill() => _app.Db(db => db.Bills.Include(b => b.BillPayments).SingleAsync());

    private async Task BillFor(decimal amount)
    {
        await _app.SeedClinic();
        await _app.Db(async db => { db.Bills.Add(TestData.Bill(1, amount)); return await db.SaveChangesAsync(); });
    }

    [Fact]
    public async Task A_payment_is_refunded_once_and_the_bill_stops_being_paid()
    {
        await BillFor(100);
        var payment = await Billing(b => b.RecordPayment(1, 100, 2, null, 5));
        Assert.True((await Bill()).IsPaid);

        await Billing(b => b.RefundPayment(1, payment!.PaymentId, "mistake", 5));
        var bill = await Bill();
        Assert.False(bill.IsPaid);
        Assert.Equal(0, bill.BillPayments.Sum(p => p.TotalPaid));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => Billing(b => b.RefundPayment(1, payment!.PaymentId, "again", 5)));
        Assert.Equal(2, (await Bill()).BillPayments.Count);
    }

    [Fact]
    public async Task Each_part_payment_can_be_refunded_separately()
    {
        await BillFor(100);
        await Billing(b => b.RecordPayment(1, 40, null, null, 5));
        await Billing(b => b.RecordPayment(1, 60, null, null, 5));
        await Billing(b => b.RefundPayment(1, 1, null, 5));
        Assert.Equal((3, false), ((await Bill()).BillStatusId, (await Bill()).IsPaid));
        await Billing(b => b.RefundPayment(1, 2, null, 5));
        Assert.Equal(6, (await Bill()).BillStatusId);
        await Assert.ThrowsAsync<InvalidOperationException>(() => Billing(b => b.RefundPayment(1, 3, null, 5)));
    }

    [Fact]
    public async Task Refunds_recorded_by_the_old_code_still_count()
    {
        await BillFor(100);
        await Billing(b => b.RecordPayment(1, 100, null, null, 5));
        await _app.Db(async db =>
        {
            db.BillPayments.Add(new BillPayment { BillId = 1, PaymentId = 2, TotalPaid = -100, PaidAt = DateTime.UtcNow, ReferenceNumber = "" });
            return await db.SaveChangesAsync();
        });
        await Assert.ThrowsAsync<InvalidOperationException>(() => Billing(b => b.RefundPayment(1, 1, null, 5)));
    }

    [Fact]
    public async Task The_refund_form_refunds_once_and_records_the_user()
    {
        await BillFor(100);
        await Billing(b => b.RecordPayment(1, 100, null, null, 5));
        var browser = await _app.SignedIn("reception", "Receptionist");
        for (var i = 0; i < 2; i++)
            await ClinicApp.Post(browser, "/Appointment/Create", "/BillPayment/Refund?paymentId=1&sequenceId=1", new() { ["refundReason"] = "r" });
        var refund = Assert.Single((await Bill()).BillPayments, p => p.TotalPaid < 0);
        Assert.Equal(await _app.Db(db => db.Users.Select(u => (long)u.Id).SingleAsync()), refund.CreatedBy);
    }

    [Fact]
    public async Task Api_payments_update_the_bill_and_cannot_overpay()
    {
        await BillFor(100);
        var api = await _app.ApiClient("reception", "Receptionist");
        Assert.Equal(HttpStatusCode.OK, (await api.PostAsJsonAsync("/api/v1/Bills/1/payments", new { Amount = 100, PaymentMethodId = 1 })).StatusCode);
        Assert.True((await Bill()).IsPaid);
        Assert.Equal(HttpStatusCode.BadRequest, (await api.PostAsJsonAsync("/api/v1/Bills/1/payments", new { Amount = 1, PaymentMethodId = 1 })).StatusCode);

        var nurse = await _app.ApiClient("nurse", "Nurse");
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.PostAsJsonAsync("/api/v1/Bills/1/payments", new { Amount = 1, PaymentMethodId = 1 })).StatusCode);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/Home/Dashboard")]
    [InlineData("/Appointment")]
    [InlineData("/Appointment/Calendar")]
    [InlineData("/Patient")]
    [InlineData("/Patient/Details/1")]
    [InlineData("/Visit")]
    [InlineData("/Waitlist")]
    [InlineData("/Search")]
    [InlineData("/Report")]
    [InlineData("/PatientDocument?patientId=1")]
    [InlineData("/PatientDocument/Upload?patientId=1")]
    public async Task Main_screens_open_for_staff(string url)
    {
        await _app.SeedClinic();
        var admin = await _app.SignedIn("admin", "Admin");
        var response = await admin.GetAsync(url);
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{url}: {(int)response.StatusCode} {response.Headers.Location}");
    }
}
