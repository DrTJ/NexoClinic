using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Services;

namespace RoyaClinic.Website.RegressionTests;

public sealed class SubscriptionTests : IDisposable
{
    private readonly ClinicApp _app = new();
    public void Dispose() => _app.Dispose();

    private static Plan Small => new() { Name = "Small", Price = 1000, Days = 30, MaxServices = 2, StorageMb = 1, IsActive = true };

    private async Task<(HttpClient Owner, int Plan)> Platform()
    {
        var owner = await _app.SignedInTo(null, "owner", "SuperAdmin");
        var plan = await _app.Db(async db =>
        {
            var p = Small;
            db.Plans.Add(p);
            await db.SaveChangesAsync();
            return p.PlanId;
        });
        return (owner, plan);
    }

    private static Dictionary<string, string> Form(string email = "mina@example.test") => new()
    {
        ["ClinicTitle"] = "Mahtab", ["ClinicPhone"] = "021", ["Address"] = "Azadi 40", ["FirstName"] = "Mina", ["LastName"] = "Karimi",
        ["Mobile"] = "0912", ["Email"] = email, ["Password"] = ClinicApp.Password, ["ConfirmPassword"] = ClinicApp.Password
    };

    private async Task<(HttpClient Browser, int Clinic)> SignUp(string email = "mina@example.test")
    {
        var browser = _app.Browser();
        var response = await ClinicApp.Post(browser, "/ClinicSignup", "/ClinicSignup", Form(email));
        Assert.Equal((HttpStatusCode.Redirect, "/Subscription"), (response.StatusCode, response.Headers.Location?.ToString()));
        return (browser, await _app.Db(db => db.Users.Where(u => u.Email == email).Select(u => u.ClinicId!.Value).SingleAsync()));
    }

    private static async Task<bool> Blocked(HttpClient browser, string url = "/Patient")
    {
        var response = await browser.GetAsync(url);
        return response.StatusCode == HttpStatusCode.Redirect && response.Headers.Location!.ToString() == "/Subscription";
    }

    private static Task<HttpResponseMessage> Owner(HttpClient owner, string action, Dictionary<string, string> fields) =>
        ClinicApp.Post(owner, "/ClinicSubscription", "/ClinicSubscription/" + action, fields);

    private Task<List<ClinicSubscription>> Subscriptions(int clinic) =>
        _app.Db(db => db.ClinicSubscriptions.Where(s => s.ClinicId == clinic).OrderBy(s => s.ClinicSubscriptionId).ToListAsync());

    private Task Expire(int clinic) => _app.Db(async db =>
    {
        foreach (var s in await db.ClinicSubscriptions.Where(s => s.ClinicId == clinic).ToListAsync())
            (s.StartsAt, s.EndsAt) = (DateTime.UtcNow.AddDays(-9), DateTime.UtcNow.AddMinutes(-1));
        return await db.SaveChangesAsync();
    });

    [Fact]
    public async Task A_new_clinic_is_blocked_until_the_super_admin_gives_a_trial()
    {
        var (owner, plan) = await Platform();
        var (mina, clinic) = await SignUp();
        Assert.True(await Blocked(mina));
        Assert.Contains("Small", await mina.GetStringAsync("/Subscription"));

        await Owner(owner, "Trial", new() { ["clinicId"] = $"{clinic}", ["planId"] = $"{plan}", ["days"] = "9" });
        Assert.False(await Blocked(mina));
        var trial = Assert.Single(await Subscriptions(clinic));
        Assert.Equal(9, Math.Round((trial.EndsAt!.Value - trial.StartsAt!.Value).TotalDays));

        await Expire(clinic);
        Assert.False(await Blocked(mina));
        Assert.Contains("تمدید اشتراک", await mina.GetStringAsync("/Patient"));
    }

    [Fact]
    public async Task Everybody_in_a_blocked_clinic_is_blocked_in_the_api_too()
    {
        var (owner, plan) = await Platform();
        var (_, clinic) = await SignUp();
        var nurse = await _app.SignedInTo(clinic, "nurse", "Nurse");
        var api = await _app.ApiClientIn(clinic, "app", "Receptionist");
        Assert.True(await Blocked(nurse));
        Assert.DoesNotContain("/Subscription/Buy", await nurse.GetStringAsync("/Subscription"));
        Assert.Equal(HttpStatusCode.PaymentRequired, (await api.GetAsync("/api/v1/Patients")).StatusCode);
        await Owner(owner, "Record", new() { ["clinicId"] = $"{clinic}", ["planId"] = $"{plan}", ["note"] = "cash" });
        Assert.False(await Blocked(nurse));
        Assert.Equal(HttpStatusCode.OK, (await api.GetAsync("/api/v1/Patients")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await api.GetAsync("/api/v1/Patients")).StatusCode);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task After_a_subscription_ends_records_can_be_read_and_exported_but_not_changed(bool blockedByOwner)
    {
        var (owner, plan) = await Platform();
        var (mina, clinic) = await SignUp();
        var fields = new Dictionary<string, string> { ["clinicId"] = $"{clinic}", ["planId"] = $"{plan}", ["days"] = "9" };
        await Owner(owner, "Trial", fields);
        await _app.Db(async db =>
        {
            db.Departments.Add(new Department { DepartmentId = 50, ClinicId = clinic, ClinicBranchId = await db.ClinicBranches.Where(b => b.ClinicId == clinic).Select(b => b.ClinicBranchId).SingleAsync(), DepartmentTitle = "D" });
            return await db.SaveChangesAsync();
        });
        var api = await _app.ApiClientIn(clinic, "app", "Admin");
        if (blockedByOwner) await Owner(owner, "Block/" + clinic, new()); else await Expire(clinic);

        foreach (var page in new[] { "/Patient", "/Bill", "/Appointment", "/Service", "/Patient/Export", "/Bill/Export", "/Appointment/Export" })
            Assert.Equal((page, HttpStatusCode.OK), (page, (await mina.GetAsync(page)).StatusCode));
        Assert.Contains("\"success\":true", await (await ClinicApp.Post(mina, "/Service/Create", "/Search/GlobalSearch", new() { ["query"] = "abc" })).Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, (await api.GetAsync("/api/v1/Patients")).StatusCode);

        var service = new Dictionary<string, string> { ["DepartmentId"] = "50", ["Name"] = "new", ["Description"] = "d", ["Category"] = "c", ["Price"] = "10", ["Duration"] = "30", ["IsActive"] = "true" };
        var refused = await ClinicApp.Post(mina, "/Service/Create", "/Service/Create", service);
        Assert.Equal("/Subscription", refused.Headers.Location?.ToString());
        Assert.Equal(HttpStatusCode.PaymentRequired, (await api.PostAsync("/api/v1/Patients", new StringContent("{}", System.Text.Encoding.UTF8, "application/json"))).StatusCode);
        Assert.Equal(0, await _app.Db(db => db.Services.CountAsync()));

        await Owner(owner, "Record", fields);
        await ClinicApp.Post(mina, "/Service/Create", "/Service/Create", service);
        Assert.Equal(1, await _app.Db(db => db.Services.CountAsync()));
    }

    [Fact]
    public async Task A_bank_transfer_waits_for_the_super_admin()
    {
        var (owner, plan) = await Platform();
        var (mina, clinic) = await SignUp();
        Task Send(string note) => ClinicApp.Post(mina, "/Subscription", "/Subscription/Buy", new() { ["planId"] = $"{plan}", ["note"] = note });
        await Send("");
        Assert.Empty(await Subscriptions(clinic));
        await Send("first");
        await Send("second");
        var waiting = Assert.Single(await Subscriptions(clinic), s => s.Status == SubscriptionStatus.Pending);
        Assert.Equal("second", waiting.Note);
        Assert.True(await Blocked(mina));
        Assert.Contains("second", await owner.GetStringAsync("/ClinicSubscription"));

        await Owner(owner, "Decide/" + waiting.ClinicSubscriptionId, new() { ["accept"] = "false" });
        Assert.True(await Blocked(mina));
        await Send("third");
        waiting = Assert.Single(await Subscriptions(clinic), s => s.Status == SubscriptionStatus.Pending);
        await Owner(owner, "Decide/" + waiting.ClinicSubscriptionId, new() { ["accept"] = "true" });
        await Owner(owner, "Decide/" + waiting.ClinicSubscriptionId, new() { ["accept"] = "true" });
        Assert.False(await Blocked(mina));
        Assert.Single(await Subscriptions(clinic), s => s.Status == SubscriptionStatus.Active);

        // A clinic cannot confirm its own transfer.
        Assert.Contains("AccessDenied", (await mina.GetAsync("/ClinicSubscription")).Headers.Location!.ToString());
        Assert.Contains("AccessDenied", (await mina.GetAsync("/Plan")).Headers.Location!.ToString());
    }

    [Fact]
    public async Task An_online_payment_opens_the_clinic_once_it_is_confirmed()
    {
        var (owner, plan) = await Platform();
        await ClinicApp.Post(owner, "/Gateway/Edit/Zarinpal", "/Gateway/Save", new() { ["Provider"] = "Zarinpal", ["Key"] = "k", ["TestMode"] = "false" });
        await ClinicApp.Post(owner, "/Gateway", "/Gateway/Choose", new() { ["kind"] = "Payment", ["provider"] = "Zarinpal" });
        var (mina, clinic) = await SignUp();
        _app.Companies.Answer = _ => """{"data":{"code":100,"authority":"77"},"errors":[]}""";
        var go = await ClinicApp.Post(mina, "/Subscription", "/Subscription/Buy", new() { ["planId"] = $"{plan}" });
        Assert.EndsWith("/pg/StartPay/77", go.Headers.Location!.ToString());
        Assert.True(await Blocked(mina));
        // The super admin changes the plan while the clinic is paying. It gets what it saw.
        await _app.Db(async db => { (await db.Plans.SingleAsync()).Days = 1; return await db.SaveChangesAsync(); });

        var payment = await _app.Db(db => db.OnlinePayments.SingleAsync());
        var back = $"/OnlinePayment/Return/{payment.OnlinePaymentId}?Authority=77&Status=OK";
        _app.Companies.Answer = _ => """{"data":[],"errors":{"code":-51}}""";
        await _app.Browser().GetAsync(back);
        Assert.True(await Blocked(mina));
        _app.Companies.Answer = _ => """{"data":{"code":100,"ref_id":5},"errors":[]}""";
        await _app.Browser().GetAsync(back);
        await _app.Browser().GetAsync(back);
        Assert.False(await Blocked(mina));
        var bought = Assert.Single(await Subscriptions(clinic));
        Assert.Equal(30, (bought.EndsAt!.Value - bought.StartsAt!.Value).TotalDays);
    }

    [Fact]
    public async Task Paying_again_adds_time_and_paying_during_a_trial_ends_the_trial()
    {
        var (owner, plan) = await Platform();
        var (_, clinic) = await SignUp();
        var fields = new Dictionary<string, string> { ["clinicId"] = $"{clinic}", ["planId"] = $"{plan}", ["days"] = "100" };
        await Owner(owner, "Trial", new(fields));
        await Owner(owner, "Record", new(fields));
        await Owner(owner, "Record", new(fields));
        await Owner(owner, "Trial", new(fields)); // refused: it has paid
        var all = await Subscriptions(clinic);
        Assert.Equal(3, all.Count);
        Assert.True(all[0].EndsAt <= DateTime.UtcNow);
        Assert.Equal(all[1].EndsAt, all[2].StartsAt);
        Assert.Equal(60, Math.Round((all[2].EndsAt!.Value - DateTime.UtcNow).TotalDays));
    }

    [Fact]
    public async Task A_plan_limits_services_and_files()
    {
        var (owner, plan) = await Platform();
        var (mina, clinic) = await SignUp();
        await Owner(owner, "Trial", new() { ["clinicId"] = $"{clinic}", ["planId"] = $"{plan}", ["days"] = "9" });
        await _app.Db(async db =>
        {
            db.Departments.Add(new Department { DepartmentId = 50, ClinicId = clinic, ClinicBranchId = await db.ClinicBranches.Where(b => b.ClinicId == clinic).Select(b => b.ClinicBranchId).SingleAsync(), DepartmentTitle = "D" });
            return await db.SaveChangesAsync();
        });
        Task<HttpResponseMessage> Add(string name, bool active) => ClinicApp.Post(mina, "/Service/Create", "/Service/Create", new()
        {
            ["DepartmentId"] = "50", ["Name"] = name, ["Description"] = "d", ["Category"] = "c", ["Price"] = "10", ["Duration"] = "30", ["IsActive"] = active ? "true" : "false"
        });
        Assert.Equal(HttpStatusCode.Redirect, (await Add("one", true)).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await Add("two", true)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Add("three", true)).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await Add("hidden", false)).StatusCode);
        var hidden = await _app.Db(db => db.Services.Where(s => s.Name == "hidden").Select(s => s.ServiceId).SingleAsync());
        await ClinicApp.Post(mina, $"/Service/Edit/{hidden}", $"/Service/Edit/{hidden}", new()
        {
            ["ServiceId"] = $"{hidden}", ["DepartmentId"] = "50", ["Name"] = "hidden", ["Description"] = "d", ["Category"] = "c", ["Price"] = "10", ["Duration"] = "30", ["IsActive"] = "true"
        });
        Assert.Equal(2, await _app.Db(db => db.Services.CountAsync(s => s.IsActive)));

        using var scope = _app.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<ClinicScope>().UseClinic(clinic);
        var subscriptions = scope.ServiceProvider.GetRequiredService<SubscriptionService>();
        Assert.Null(await subscriptions.RefuseFile(1024 * 1024));
        Assert.NotNull(await subscriptions.RefuseFile(1024 * 1024 + 1));
    }

    [Fact]
    public async Task The_super_admin_edits_plans_and_sold_ones_keep_their_terms()
    {
        var (owner, plan) = await Platform();
        var (_, clinic) = await SignUp();
        await Owner(owner, "Record", new() { ["clinicId"] = $"{clinic}", ["planId"] = $"{plan}" });
        Dictionary<string, string> Plan(string id, string price) => new()
        {
            ["Id"] = id, ["Name"] = "Edited", ["Price"] = price, ["Days"] = "365", ["MaxServices"] = "", ["StorageMb"] = "", ["IsActive"] = "true"
        };
        await ClinicApp.Post(owner, $"/Plan/Edit/{plan}", "/Plan/Save", Plan($"{plan}", "2000"));
        var edited = await _app.Db(db => db.Plans.SingleAsync());
        Assert.Equal(("Edited", 2000m, 365, (int?)null), (edited.Name, edited.Price, edited.Days, edited.MaxServices));
        Assert.Equal(("Small", 30, (int?)2), (await Subscriptions(clinic)).Select(s => (s.PlanName, s.Days, s.MaxServices)).Single());

        Assert.Equal(HttpStatusCode.OK, (await ClinicApp.Post(owner, "/Plan/Create", "/Plan/Save", Plan("", "0"))).StatusCode);
        await ClinicApp.Post(owner, "/Plan/Create", "/Plan/Save", Plan("", "5000"));
        var unused = await _app.Db(db => db.Plans.Where(p => p.Price == 5000).Select(p => p.PlanId).SingleAsync());
        await ClinicApp.Post(owner, "/Plan", $"/Plan/Delete/{unused}", new());
        await ClinicApp.Post(owner, "/Plan", $"/Plan/Delete/{plan}", new()); // in use
        Assert.Equal(plan, await _app.Db(db => db.Plans.Select(p => p.PlanId).SingleAsync()));
    }

    [Fact]
    public async Task Signing_up_is_safe()
    {
        // The first person of a new installation must become the super admin.
        Assert.Equal("/Account/Register", (await _app.Browser().GetAsync("/ClinicSignup")).Headers.Location!.ToString());
        await Platform();
        var (mina, clinic) = await SignUp();
        Assert.Equal(new[] { "Admin" }, await _app.Db(async db => await db.UserRoles.Where(r => db.Users.Any(u => u.Id == r.UserId && u.ClinicId == clinic))
            .Select(r => db.Roles.Single(x => x.Id == r.RoleId).Name).ToArrayAsync()));
        // The same email again leaves no half clinic behind.
        Assert.Equal(HttpStatusCode.OK, (await ClinicApp.Post(_app.Browser(), "/ClinicSignup", "/ClinicSignup", Form())).StatusCode);
        Assert.Equal(1, await _app.Db(db => db.Clinics.CountAsync()));
        for (var i = 0; i < 8; i++)
            await ClinicApp.Post(_app.Browser(), "/ClinicSignup", "/ClinicSignup", Form());
        Assert.Equal(HttpStatusCode.TooManyRequests, (await ClinicApp.Post(_app.Browser(), "/ClinicSignup", "/ClinicSignup", Form("x@example.test"))).StatusCode);
    }
}
