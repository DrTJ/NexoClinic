using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Services;

namespace RoyaClinic.Website.RegressionTests;

public sealed class GatewayTests : IDisposable
{
    private readonly ClinicApp _app = new();
    public void Dispose() => _app.Dispose();

    private static Task<HttpResponseMessage> Save(HttpClient browser, string provider, string key, bool test = false, string sender = "") =>
        ClinicApp.Post(browser, $"/Gateway/Edit/{provider}", "/Gateway/Save", new()
        {
            ["Provider"] = provider, ["Key"] = key, ["Sender"] = sender, ["TestMode"] = test ? "true" : "false"
        });

    private static Task<HttpResponseMessage> Choose(HttpClient browser, string kind, string provider) =>
        ClinicApp.Post(browser, "/Gateway", "/Gateway/Choose", new() { ["kind"] = kind, ["provider"] = provider });

    private Task<List<string>> Active() =>
        _app.Db(db => db.GatewaySettings.Where(s => s.IsActive).OrderBy(s => s.Provider).Select(s => s.Provider).ToListAsync());

    private Task<OnlinePayment> Payment() => _app.Db(db => db.OnlinePayments.SingleAsync());

    [Fact]
    public async Task Only_the_super_admin_opens_the_page()
    {
        var admin = await _app.SignedIn("boss", "Admin");
        Assert.Contains("AccessDenied", (await admin.GetAsync("/Gateway")).Headers.Location!.ToString());
        var owner = await _app.SignedIn("owner", "SuperAdmin");
        Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync("/Gateway")).StatusCode);
    }

    [Fact]
    public async Task One_company_of_each_kind_is_in_use_or_none()
    {
        var owner = await _app.SignedIn("owner", "SuperAdmin");
        await Choose(owner, "Payment", "Zarinpal");
        Assert.Empty(await Active()); // no key yet

        await Save(owner, "Zarinpal", "zarin-key");
        await Save(owner, "Zibal", "zibal-key");
        await Save(owner, "Kavenegar", "kave-key");
        Assert.Empty(await Active()); // saving alone turns nothing on

        await Choose(owner, "Payment", "Zarinpal");
        await Choose(owner, "Sms", "Kavenegar");
        await Choose(owner, "Payment", "Zibal");
        Assert.Equal(new[] { "Kavenegar", "Zibal" }, await Active());

        Assert.Equal(HttpStatusCode.NotFound, (await Choose(owner, "Payment", "Kavenegar")).StatusCode);
        await Choose(owner, "Payment", "");
        Assert.Equal(new[] { "Kavenegar" }, await Active());
    }

    [Fact]
    public async Task A_test_gateway_cannot_be_used_by_clinics()
    {
        var owner = await _app.SignedIn("owner", "SuperAdmin");
        await Save(owner, "Zarinpal", "zarin-key");
        await Choose(owner, "Payment", "Zarinpal");
        await Save(owner, "Zarinpal", "", test: true);
        Assert.Empty(await Active());
        await Choose(owner, "Payment", "Zarinpal");
        Assert.Empty(await Active());
    }

    [Fact]
    public async Task Keys_are_encrypted_and_never_shown()
    {
        var owner = await _app.SignedIn("owner", "SuperAdmin");
        await Save(owner, "Zarinpal", "zarin-secret");
        await Save(owner, "Zarinpal", ""); // keeps the key
        Assert.DoesNotContain("zarin-secret", await owner.GetStringAsync("/Gateway"));
        Assert.DoesNotContain("zarin-secret", await owner.GetStringAsync("/Gateway/Edit/Zarinpal"));
        var saved = await _app.Db(db => db.GatewaySettings.SingleAsync());
        Assert.DoesNotContain("zarin-secret", saved.Secret);
        var logs = await _app.Db(db => db.AuditLogs.Where(l => l.TableName == "GatewaySettings").ToListAsync());
        Assert.NotEmpty(logs);
        Assert.DoesNotContain(logs, l => $"{l.OldValues}{l.NewValues}".Contains(saved.Secret) || $"{l.OldValues}{l.NewValues}".Contains("zarin-secret"));

        _app.Companies.Answer = _ => """{"data":{"code":100,"authority":"A1"},"errors":[]}""";
        await ClinicApp.Post(owner, "/Gateway", "/Gateway/TestPayment", new() { ["provider"] = "Zarinpal" });
        Assert.Contains("zarin-secret", _app.Companies.Requests.Single().Body);
    }

    [Theory]
    [InlineData("Zarinpal", "Authority", "https://payment.zarinpal.com/pg/StartPay/77",
        """{"data":{"code":100,"authority":"77"},"errors":[]}""",
        """{"data":{"code":100,"ref_id":9001},"errors":[]}""",
        """{"data":[],"errors":{"code":-51,"message":"failed"}}""")]
    [InlineData("Zibal", "trackId", "https://gateway.zibal.ir/start/77",
        """{"result":100,"trackId":77,"message":"success"}""",
        """{"result":100,"amount":20000,"refNumber":9001}""",
        """{"result":202,"message":"not paid"}""")]
    public async Task A_payment_counts_only_when_the_company_confirms_it(
        string provider, string parameter, string payUrl, string started, string confirmed, string refused)
    {
        var owner = await _app.SignedIn("owner", "SuperAdmin");
        await Save(owner, provider, "the-key");
        _app.Companies.Answer = _ => started;
        var go = await ClinicApp.Post(owner, "/Gateway", "/Gateway/TestPayment", new() { ["provider"] = provider });
        Assert.Equal(payUrl, go.Headers.Location!.ToString());
        Assert.Contains("20000", _app.Companies.Requests.Single().Body); // 2,000 Toman in rial

        var payment = await Payment();
        var url = $"/OnlinePayment/Return/{payment.OnlinePaymentId}?{parameter}=77&Status=OK&success=1";
        var payer = _app.Browser(); // the sign-in may have ended
        Assert.Equal(HttpStatusCode.NotFound, (await payer.GetAsync(url.Replace("=77", "=78"))).StatusCode);

        // The address says OK, but the company says no.
        _app.Companies.Answer = _ => refused;
        await payer.GetAsync(url);
        Assert.Equal(OnlinePaymentStatus.NotPaid, (await Payment()).Status);

        // No answer changes nothing.
        _app.Companies.Answer = _ => null;
        Assert.Equal(HttpStatusCode.OK, (await payer.GetAsync(url)).StatusCode);
        Assert.Equal(OnlinePaymentStatus.NotPaid, (await Payment()).Status);

        _app.Companies.Answer = _ => confirmed;
        Assert.Contains("9001", await payer.GetStringAsync(url));
        payment = await Payment();
        Assert.Equal((OnlinePaymentStatus.Paid, "9001"), (payment.Status, payment.Receipt));

        // A confirmed payment is final.
        var calls = _app.Companies.Requests.Count;
        _app.Companies.Answer = _ => refused;
        await payer.GetAsync(url);
        Assert.Equal(calls, _app.Companies.Requests.Count);
        Assert.Equal(OnlinePaymentStatus.Paid, (await Payment()).Status);
    }

    [Fact]
    public async Task A_different_amount_is_not_accepted()
    {
        var owner = await _app.SignedIn("owner", "SuperAdmin");
        await Save(owner, "Zibal", "the-key");
        _app.Companies.Answer = url => url.EndsWith("request") ? """{"result":100,"trackId":77}""" : """{"result":100,"amount":1000,"refNumber":1}""";
        await ClinicApp.Post(owner, "/Gateway", "/Gateway/TestPayment", new() { ["provider"] = "Zibal" });
        var payment = await Payment();
        await _app.Browser().GetAsync($"/OnlinePayment/Return/{payment.OnlinePaymentId}?trackId=77");
        Assert.Equal(OnlinePaymentStatus.NotPaid, (await Payment()).Status);
    }

    private async Task<(bool Sent, int Logged)> SendToPatient()
    {
        using var scope = _app.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<ClinicScope>().UseClinic(1);
        var result = await scope.ServiceProvider.GetRequiredService<NotificationService>().SendNotificationAsync(1, "SMS", "s", "سلام");
        return (result.Succeeded, await _app.Db(db => db.NotificationLogs.CountAsync()));
    }

    [Fact]
    public async Task Messages_go_through_the_chosen_company_or_not_at_all()
    {
        await _app.SeedClinic();
        await _app.Db(async db =>
        {
            (await db.Patients.SingleAsync()).Phone = "+98 912 000 0000";
            return await db.SaveChangesAsync();
        });
        var owner = await _app.SignedIn("owner", "SuperAdmin");
        Assert.Equal((false, 0), await SendToPatient()); // off: nothing sent, nothing claimed

        await Save(owner, "Kavenegar", "kave-key", sender: "1000");
        await Save(owner, "SmsIr", "ir-key", sender: "3000");
        await Choose(owner, "Sms", "Kavenegar");
        _app.Companies.Answer = _ => """{"return":{"status":200,"message":"ok"},"entries":[]}""";
        Assert.Equal((true, 1), await SendToPatient());
        var sent = _app.Companies.Requests.Last();
        Assert.Equal("https://api.kavenegar.com/v1/kave-key/sms/send.json", sent.Url);
        Assert.Contains("receptor=09120000000", sent.Body);
        Assert.Contains("sender=1000", sent.Body);

        await Choose(owner, "Sms", "SmsIr");
        _app.Companies.Answer = _ => """{"status":1,"message":"ok","data":{}}""";
        Assert.Equal((true, 2), await SendToPatient());
        sent = _app.Companies.Requests.Last();
        Assert.Equal(("https://api.sms.ir/v1/send/bulk", "ir-key"), (sent.Url, sent.ApiKey));
        Assert.Contains("\"mobiles\":[\"09120000000\"]", sent.Body);

        _app.Companies.Answer = _ => """{"status":10,"message":"bad key"}""";
        Assert.Equal((false, 3), await SendToPatient());
        Assert.Equal("Failed", await _app.Db(db => db.NotificationLogs.OrderBy(l => l.LogId).Select(l => l.Status).LastAsync()));
    }

    [Fact]
    public async Task Bank_transfer_instructions_are_saved()
    {
        var owner = await _app.SignedIn("owner", "SuperAdmin");
        await ClinicApp.Post(owner, "/Gateway", "/Gateway/BankTransfer", new() { ["instructions"] = "IR-12345" });
        Assert.Contains("IR-12345", await owner.GetStringAsync("/Gateway"));
    }
}
