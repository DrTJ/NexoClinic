using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.RegressionTests;

public sealed class CurrencyTests : IDisposable
{
    private readonly ClinicApp _app = new();
    public void Dispose() => _app.Dispose();

    private Task<Bill> Bill() => _app.Db(db => db.Bills.Include(b => b.BillPayments).SingleAsync());

    /// <summary>A clinic with one service and one unpaid bill of 1,234,567 Toman.</summary>
    private async Task<HttpClient> SuperAdmin()
    {
        await _app.SeedClinic();
        await _app.Db(async db =>
        {
            (await db.Services.SingleAsync()).Price = 1_500_000;
            db.Bills.Add(TestData.Bill(1, 1_234_567));
            return await db.SaveChangesAsync();
        });
        return await _app.SignedIn("owner", "SuperAdmin");
    }

    private async Task<Dictionary<string, string>> Form(string old, string @new, string start = "") => new()
    {
        ["Title"] = "NewMoney", ["OldAmount"] = old, ["NewAmount"] = @new, ["DecimalPlaces"] = "2", ["StartDate"] = start,
        ["FromCurrencyId"] = (await _app.Db(db => db.Currencies.Where(c => c.StartsAt <= DateTime.UtcNow)
            .OrderByDescending(c => c.StartsAt).Select(c => c.CurrencyId).FirstOrDefaultAsync())).ToString()
    };

    private async Task<HttpResponseMessage> RemoveZeros(HttpClient browser) =>
        await ClinicApp.Post(browser, "/Currency", "/Currency/Apply", await Form("10000", "1"));

    [Fact]
    public async Task Changing_the_money_changes_what_is_shown_but_not_what_is_stored()
    {
        var browser = await SuperAdmin();
        Assert.Contains("1,500,000", await browser.GetStringAsync("/Service/Details/1"));

        var review = await ClinicApp.Post(browser, "/Currency", "/Currency/Review", await Form("10000", "1"));
        Assert.Contains("150 NewMoney", WebUtility.HtmlDecode(await review.Content.ReadAsStringAsync()));
        Assert.Contains("1,500,000", await browser.GetStringAsync("/Service/Details/1")); // nothing applied yet

        Assert.Equal(HttpStatusCode.Redirect, (await RemoveZeros(browser)).StatusCode);
        Assert.Contains("150 NewMoney", await browser.GetStringAsync("/Service/Details/1"));
        Assert.Contains("123.46 NewMoney", await browser.GetStringAsync("/Bill/Details/1"));
        Assert.Equal(1_234_567, (await Bill()).TotalCost);
        foreach (var page in new[] { "/Home/Dashboard", "/Bill", "/Currency", "/Service", "/Employee/Details/1", "/Search/Results?query=Patient", "/Bill/Create" })
            Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync(page)).StatusCode);

        await ClinicApp.Post(browser, "/Currency", "/Currency/Undo", new());
        Assert.Contains("1,500,000", await browser.GetStringAsync("/Service/Details/1"));
        await ClinicApp.Post(browser, "/Currency", "/Currency/Undo", new());
        Assert.Equal(1, await _app.Db(db => db.Currencies.CountAsync())); // Toman always stays
    }

    [Fact]
    public async Task A_second_change_builds_on_the_first()
    {
        var browser = await SuperAdmin();
        await RemoveZeros(browser);
        await ClinicApp.Post(browser, "/Currency", "/Currency/Apply", await Form("1", "10"));
        Assert.Equal(1000, await _app.Db(db => db.Currencies.OrderByDescending(c => c.StartsAt).Select(c => c.ValueInToman).FirstAsync()));
        Assert.Contains("1,500 NewMoney", await browser.GetStringAsync("/Service/Details/1"));
    }

    [Fact]
    public async Task Prices_and_payments_are_entered_in_the_new_money()
    {
        var browser = await SuperAdmin();
        await RemoveZeros(browser);

        Dictionary<string, string> Service(string price) => new()
        {
            ["ServiceId"] = "1", ["DepartmentId"] = "1", ["Name"] = "Massage", ["Description"] = "d", ["Category"] = "c",
            ["Duration"] = "45", ["IsActive"] = "true", ["Price"] = price
        };
        var edit = await ClinicApp.Post(browser, "/Service/Edit/1", "/Service/Edit/1", Service("200.5"));
        Assert.Equal(HttpStatusCode.Redirect, edit.StatusCode);
        Assert.Equal(2_005_000, await _app.Db(db => db.Services.Select(s => s.Price).SingleAsync()));

        // The balance shows as 123.46. Paying that settles the bill to the last Toman.
        await ClinicApp.Post(browser, "/BillPayment/Create?billId=1", "/BillPayment/Create?billId=1", new() { ["paymentAmount"] = "123.46" });
        var bill = await Bill();
        Assert.True(bill.IsPaid);
        Assert.Equal(1_234_567, bill.BillPayments.Single().TotalPaid);
    }

    [Fact]
    public async Task Saving_a_form_without_touching_the_amount_keeps_it_exactly()
    {
        var browser = await SuperAdmin();
        await RemoveZeros(browser);
        await ClinicApp.Post(browser, "/Bill/Edit/1", "/Bill/Edit/1", new()
        {
            ["Id"] = "1", ["TotalCost"] = "123.46", ["InsuranceCoverageAmount"] = "0", ["Notes"] = "only the note"
        });
        Assert.Equal((1_234_567m, "only the note"), ((await Bill()).TotalCost, (await Bill()).Notes));
    }

    [Fact]
    public async Task A_form_opened_before_the_change_is_read_in_the_old_money()
    {
        var browser = await SuperAdmin();
        await _app.Db(async db =>
        {
            db.Currencies.Add(new Currency { Title = "Toman", ValueInToman = 1, StartsAt = new DateTime(2000, 1, 1) });
            return await db.SaveChangesAsync();
        });
        var toman = await _app.Db(db => db.Currencies.Select(c => c.CurrencyId).SingleAsync());
        await RemoveZeros(browser);
        await ClinicApp.Post(browser, "/BillPayment/Create?billId=1", "/BillPayment/Create?billId=1",
            new() { ["paymentAmount"] = "200000", ["currencyId"] = toman.ToString() });
        Assert.Equal(200_000, (await Bill()).BillPayments.Single().TotalPaid);
    }

    [Fact]
    public async Task A_change_can_be_planned_ahead_and_only_one_at_a_time()
    {
        var browser = await SuperAdmin();
        var nextYear = DateTime.Today.AddYears(1).ToString("yyyy-MM-dd");
        await ClinicApp.Post(browser, "/Currency", "/Currency/Apply", await Form("10000", "1", nextYear));
        Assert.Contains("1,500,000", await browser.GetStringAsync("/Service/Details/1"));
        Assert.Equal(HttpStatusCode.OK, (await RemoveZeros(browser)).StatusCode); // refused
        Assert.Equal(2, await _app.Db(db => db.Currencies.CountAsync()));
    }

    [Theory]
    [InlineData("0", "1")]
    [InlineData("-5", "1")]
    [InlineData("1", "0")]
    public async Task Impossible_rates_are_refused(string old, string @new)
    {
        var browser = await SuperAdmin();
        await ClinicApp.Post(browser, "/Currency", "/Currency/Apply", await Form(old, @new));
        Assert.Equal(0, await _app.Db(db => db.Currencies.CountAsync()));
    }

    [Fact]
    public async Task The_api_uses_the_same_money()
    {
        var browser = await SuperAdmin();
        await RemoveZeros(browser);
        var api = await _app.ApiClient("reception", "Receptionist");
        Assert.Equal("NewMoney", (await api.GetFromJsonAsync<JsonElement>("/api/v1/Currency")).GetProperty("data").GetProperty("title").GetString());
        var bill = (await api.GetFromJsonAsync<JsonElement>("/api/v1/Bills")).GetProperty("data")[0];
        Assert.Equal(123.46m, bill.GetProperty("totalCost").GetDecimal());
        await api.PostAsJsonAsync("/api/v1/Bills/1/payments", new { Amount = 123.46, PaymentMethodId = 1 });
        Assert.True((await Bill()).IsPaid);
    }

    [Fact]
    public async Task Only_the_super_admin_can_change_money_or_make_super_admins()
    {
        await _app.SeedClinic();
        await _app.AddUser("owner", "SuperAdmin");
        var admin = await _app.SignedIn("admin", "Admin");
        Assert.Contains("AccessDenied", (await admin.GetAsync("/Currency")).Headers.Location?.ToString());

        var id = await _app.Db(db => db.Users.Where(u => u.UserName == "admin").Select(u => u.Id).SingleAsync());
        var promote = await ClinicApp.Post(admin, $"/RoleManagement/Edit/{id}", $"/RoleManagement/Edit/{id}",
            new() { ["UserId"] = id.ToString(), ["UserName"] = "admin", ["Email"] = "admin@example.test", ["SelectedRoles"] = "SuperAdmin" });
        Assert.Contains("AccessDenied", promote.Headers.Location?.ToString());
        Assert.Equal(1, await _app.Db(db => db.UserRoles.CountAsync(r => db.Roles.Any(x => x.Id == r.RoleId && x.Name == "SuperAdmin"))));
    }
}
