using System.Net;
using RoyaClinic.DAL.Models;
using Xunit;

namespace RoyaClinic.Website.RegressionTests;

public class HomePageTests : IDisposable
{
    private readonly ClinicApp _app = new();

    public void Dispose() => _app.Dispose();

    private static Plan Plan(string name, decimal price, bool active = true) => new()
    {
        Name = name, Price = price, Days = 30, MaxServices = 5, StorageMb = 1024, IsActive = active, CreatedAt = DateTime.UtcNow
    };

    private Task<int> Add(Plan plan) => _app.Db(async db =>
    {
        db.Plans.Add(plan);
        await db.SaveChangesAsync();
        return plan.PlanId;
    });

    [Fact]
    public async Task Visitors_see_the_plans_that_are_for_sale()
    {
        var withoutPlans = await _app.Browser().GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, withoutPlans.StatusCode);
        Assert.False(withoutPlans.Headers.Contains("Set-Cookie"));

        await Add(Plan("SmallPlan", 1234000));
        await Add(Plan("OldPlan", 99, active: false));
        var page = await _app.Browser().GetStringAsync("/");
        Assert.Contains("SmallPlan", page);
        Assert.Contains("1,234,000", page);
        Assert.DoesNotContain("OldPlan", page);
    }

    [Fact]
    public async Task People_who_are_signed_in_go_on_to_their_own_pages()
    {
        // The dashboard sends a clinic without a subscription on to the page where it can pay.
        Assert.Equal("/Home/Dashboard", (await (await _app.SignedIn("nurse", "Nurse")).GetAsync("/")).Headers.Location?.ToString());
        Assert.Equal("/MyHealth", (await (await _app.SignedInTo(null, "sara", "Patient")).GetAsync("/")).Headers.Location?.ToString());
    }

    [Fact]
    public async Task The_phone_number_from_the_home_page_is_filled_in()
    {
        await _app.AddUser("owner", "SuperAdmin");
        var response = await _app.Browser().PostAsync("/PatientSignup/Start", new FormUrlEncodedContent(new Dictionary<string, string> { ["mobile"] = "09121234567" }));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("value=\"09121234567\"", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task The_chosen_plan_is_marked_when_the_clinic_comes_to_pay()
    {
        await _app.AddUser("owner", "SuperAdmin");
        var plan = await Add(Plan("SmallPlan", 100));
        var browser = _app.Browser();
        Assert.Contains($"value=\"{plan}\"", await browser.GetStringAsync($"/ClinicSignup?planId={plan}"));

        var response = await ClinicApp.Post(browser, "/ClinicSignup", "/ClinicSignup", new()
        {
            ["PlanId"] = plan.ToString(), ["ClinicTitle"] = "Mahtab", ["ClinicPhone"] = "021", ["Address"] = "Azadi 40", ["FirstName"] = "Mina", ["LastName"] = "Karimi",
            ["Mobile"] = "0912", ["Email"] = "mina@example.test", ["Password"] = ClinicApp.Password, ["ConfirmPassword"] = ClinicApp.Password
        });
        Assert.Equal($"/Subscription#plan-{plan}", response.Headers.Location?.ToString());
        Assert.Contains($"id=\"plan-{plan}\"", await browser.GetStringAsync("/Subscription"));
    }
}
