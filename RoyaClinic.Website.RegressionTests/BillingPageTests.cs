using System.Net;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.RegressionTests;

public sealed class BillingPageTests : IDisposable
{
    private readonly ClinicApp _app = new();
    public void Dispose() => _app.Dispose();

    private Task<Bill> Bill() => _app.Db(db => db.Bills.Include(b => b.BillPayments).SingleAsync());

    private async Task<HttpClient> Receptionist()
    {
        await _app.SeedClinic();
        await _app.Db(async db =>
        {
            db.PaymentMethods.Add(new PaymentMethod { PaymentMethodId = 1, MethodName = "Cash", IsActive = true });
            db.BillStatuses.Add(new BillStatus { BillStatusId = 5, StatusName = "Cancelled" });
            return await db.SaveChangesAsync();
        });
        return await _app.SignedIn("reception", "Receptionist");
    }

    private static async Task Opens(HttpClient browser, string url)
    {
        var response = await browser.GetAsync(url);
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{url}: {(int)response.StatusCode} {response.Headers.Location}");
    }

    private static Task<HttpResponseMessage> CreateBill(HttpClient browser, string total) =>
        ClinicApp.Post(browser, "/Bill/Create", "/Bill/Create", new() { ["PatientId"] = "1", ["ServiceId"] = "1", ["TotalCost"] = total });

    private static Dictionary<string, string> EditForm(string total, string insurance = "0") => new()
    {
        ["Id"] = "1", ["TotalCost"] = total, ["InsuranceCoverageAmount"] = insurance, ["Notes"] = "changed"
    };

    [Fact]
    public async Task A_bill_goes_from_creation_to_payment_to_refund()
    {
        var browser = await Receptionist();
        Assert.Equal(HttpStatusCode.Redirect, (await CreateBill(browser, "500")).StatusCode);
        var bill = await Bill();
        Assert.Equal((500m, 500m, 7), (bill.TotalCost, bill.PatientPayAmount, bill.ClinicBranchId));
        Assert.True(bill.CreatedBy > 0);
        await Opens(browser, "/Bill/Delete/1");

        await ClinicApp.Post(browser, "/BillPayment/Create?billId=1", "/BillPayment/Create?billId=1",
            new() { ["paymentAmount"] = "200", ["paymentMethodId"] = "1", ["referenceNumber"] = "A-1" });
        var payment = Assert.Single((await Bill()).BillPayments);
        Assert.Equal((200m, 1, "A-1"), (payment.TotalPaid, payment.PaymentMethodId, payment.ReferenceNumber));

        foreach (var url in new[]
        {
            "/Bill", "/Bill?statusFilter=3&searchString=BILL", "/Bill/Details/1", "/Bill/Edit/1", "/Bill/PatientSummary?patientId=1",
            "/BillPayment/Create?billId=1", "/BillPayment/History?billId=1", "/BillPayment/Details?paymentId=1&sequenceId=1",
            "/BillPayment/Receipt?paymentId=1&sequenceId=1", "/BillPayment/Refund?paymentId=1&sequenceId=1",
            "/BillPayment/PatientPaymentHistory?patientId=1", "/BillPayment/DailyPaymentsReport"
        }) await Opens(browser, url);

        await ClinicApp.Post(browser, "/BillPayment/Refund?paymentId=1&sequenceId=1", "/BillPayment/Refund?paymentId=1&sequenceId=1",
            new() { ["refundReason"] = "mistake" });
        Assert.Equal(0, (await Bill()).BillPayments.Sum(p => p.TotalPaid));
        var again = await browser.GetAsync("/BillPayment/Refund?paymentId=1&sequenceId=1");
        Assert.Equal(HttpStatusCode.Redirect, again.StatusCode);
    }

    [Fact]
    public async Task Overpaying_and_empty_bills_are_refused()
    {
        var browser = await Receptionist();
        Assert.Equal(HttpStatusCode.OK, (await CreateBill(browser, "0")).StatusCode);
        await CreateBill(browser, "100");
        var response = await ClinicApp.Post(browser, "/BillPayment/Create?billId=1", "/BillPayment/Create?billId=1", new() { ["paymentAmount"] = "101" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty((await Bill()).BillPayments);
    }

    [Fact]
    public async Task Editing_keeps_the_record_and_respects_payments()
    {
        var browser = await Receptionist();
        await CreateBill(browser, "100");
        var before = await Bill();
        await ClinicApp.Post(browser, "/Bill/Edit/1", "/Bill/Edit/1", EditForm("120", "20"));
        var after = await Bill();
        Assert.Equal((120m, 100m, "changed"), (after.TotalCost, after.PatientPayAmount, after.Notes));
        Assert.Equal((before.CreatedAt, before.BillNumber, before.PatientId, 7), (after.CreatedAt, after.BillNumber, after.PatientId, after.ClinicBranchId));

        await ClinicApp.Post(browser, "/BillPayment/Create?billId=1", "/BillPayment/Create?billId=1", new() { ["paymentAmount"] = "100" });
        Assert.True((await Bill()).IsPaid);
        var tooLow = await ClinicApp.Post(browser, "/Bill/Edit/1", "/Bill/Edit/1", EditForm("50"));
        Assert.Equal(HttpStatusCode.OK, tooLow.StatusCode);
        Assert.Equal(120, (await Bill()).TotalCost);
    }

    [Fact]
    public async Task A_cancelled_bill_stays_cancelled_and_cannot_be_paid()
    {
        var browser = await Receptionist();
        await CreateBill(browser, "100");
        var form = EditForm("100");
        form["isCancelled"] = "true";
        await ClinicApp.Post(browser, "/Bill/Edit/1", "/Bill/Edit/1", form);
        await ClinicApp.Post(browser, "/Bill/Create", "/Bill/UpdateStatus/1", new());
        Assert.Equal(5, (await Bill()).BillStatusId);
        await ClinicApp.Post(browser, "/Bill/Create", "/BillPayment/Create?billId=1", new() { ["paymentAmount"] = "100" });
        Assert.Empty((await Bill()).BillPayments);
    }

    [Fact]
    public async Task A_completed_appointment_is_billed_once_at_its_own_price()
    {
        var browser = await Receptionist();
        await ClinicApp.Post(browser, "/Appointment/Create", "/Appointment/Create", new()
        {
            ["PatientId"] = "1", ["EmployeeId"] = "1", ["ServiceId"] = "1", ["RoomId"] = "1",
            ["AppointmentStatusId"] = "2", ["StartTime"] = "2030-01-05T10:00:00"
        });
        for (var i = 0; i < 2; i++)
        {
            await ClinicApp.Post(browser, i == 0 ? "/Bill/Create?appointmentId=1" : "/Bill/Create", "/Bill/CreateFromSource",
                new() { ["appointmentId"] = "1", ["TotalCost"] = "1" });
        }
        Assert.Equal((100m, 7), ((await Bill()).TotalCost, (await Bill()).ClinicBranchId));
        await Opens(browser, "/Bill/Details/1");
    }

    [Fact]
    public async Task Doctors_cannot_open_billing()
    {
        var doctor = await _app.SignedIn("doctor", "Doctor");
        Assert.Contains("AccessDenied", (await doctor.GetAsync("/Bill")).Headers.Location?.ToString());
    }
}
