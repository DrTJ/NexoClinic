using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Authorization;
using RoyaClinic.Website.Models;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Services.Gateways;

namespace RoyaClinic.Website.Controllers
{
    /// <summary>Lets the super admin set up and choose the payment and SMS companies.</summary>
    [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
    public class GatewayController : Controller
    {
        /// <summary>In Toman. Small, because a payment outside the test mode is real.</summary>
        public const decimal TestAmount = 2000;

        private readonly ClinicDataContext _context;
        private readonly GatewayService _gateways;
        private readonly ClinicScope _scope;
        private readonly AuditService _auditService;

        public GatewayController(ClinicDataContext context, GatewayService gateways, AuditService auditService, ClinicScope scope)
        {
            _scope = scope;
            _context = context;
            _gateways = gateways;
            _auditService = auditService;
        }

        // GET: Gateway
        public async Task<IActionResult> Index()
        {
            var settings = await _context.GatewaySettings.AsNoTracking().ToListAsync();
            List<GatewayRow> Rows(GatewayKind kind) => _gateways.Gateways.Where(g => g.Kind == kind)
                .Select(g => new GatewayRow(g, settings.FirstOrDefault(s => s.Kind == kind && s.Provider == g.Provider))).ToList();
            return View(new GatewayPageViewModel
            {
                Payment = Rows(GatewayKind.Payment),
                Sms = Rows(GatewayKind.Sms),
                Payments = await _context.OnlinePayments.AsNoTracking().OrderByDescending(p => p.OnlinePaymentId).Take(20).ToListAsync(),
                BankTransferInstructions = await _gateways.BankTransferInstructions()
            });
        }

        // GET: Gateway/Edit/Zarinpal
        public async Task<IActionResult> Edit(string id)
        {
            var gateway = _gateways.Find(id);
            if (gateway == null)
            {
                return NotFound();
            }
            var setting = await _gateways.Setting(gateway);
            return Form(gateway, setting, new GatewayFormViewModel
            {
                Provider = gateway.Provider, Sender = setting?.Sender, TestMode = setting?.TestMode ?? false
            });
        }

        private IActionResult Form(IGateway gateway, GatewaySetting? setting, GatewayFormViewModel model)
        {
            ViewBag.Gateway = gateway;
            ViewBag.HasKey = !string.IsNullOrEmpty(setting?.Secret);
            model.Key = null;
            ModelState.SetModelValue(nameof(model.Key), null, null);
            return View("Form", model);
        }

        // POST: Gateway/Save
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Save(GatewayFormViewModel model)
        {
            var gateway = _gateways.Find(model.Provider);
            if (gateway == null)
            {
                return NotFound();
            }
            var setting = await _gateways.Setting(gateway);
            var testMode = model.TestMode && gateway.Kind == GatewayKind.Payment;
            if (string.IsNullOrWhiteSpace(model.Key) && string.IsNullOrEmpty(setting?.Secret))
            {
                ModelState.AddModelError(nameof(model.Key), "این مقدار را وارد کنید");
            }
            if (!ModelState.IsValid)
            {
                return Form(gateway, setting, model);
            }
            var wasActive = setting?.IsActive ?? false;
            await _gateways.Save(gateway, model.Key, model.Sender, testMode, UserId);
            await Log(gateway.Kind, $"{gateway.Provider}: saved{(string.IsNullOrWhiteSpace(model.Key) ? "" : " with a new key")}, test mode {(testMode ? "on" : "off")}");

            TempData["SuccessMessage"] = wasActive && testMode
                ? $"{gateway.Title} ذخیره شد و چون آزمایشی است، خاموش شد"
                : $"{gateway.Title} ذخیره شد";
            return RedirectToAction(nameof(Index));
        }

        // POST: Gateway/Choose - an empty provider switches the feature off
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Choose(GatewayKind kind, string? provider)
        {
            IGateway? gateway = null;
            if (!string.IsNullOrEmpty(provider))
            {
                gateway = _gateways.Find(provider);
                if (gateway == null || gateway.Kind != kind)
                {
                    return NotFound();
                }
                var setting = await _gateways.Setting(gateway);
                if (string.IsNullOrEmpty(setting?.Secret) || setting.TestMode)
                {
                    TempData["ErrorMessage"] = setting?.TestMode == true
                        ? "درگاه آزمایشی را نمی‌توان فعال کرد. ابتدا حالت آزمایشی را خاموش کنید"
                        : "ابتدا تنظیمات این شرکت را وارد کنید";
                    return RedirectToAction(nameof(Index));
                }
            }
            await _gateways.Choose(kind, gateway, UserId);
            await Log(kind, gateway == null ? "switched off" : $"{gateway.Provider}: now in use");

            TempData["SuccessMessage"] = gateway != null ? $"{gateway.Title} فعال شد"
                : kind == GatewayKind.Payment ? "پرداخت آنلاین خاموش شد" : "ارسال پیامک خاموش شد";
            return RedirectToAction(nameof(Index));
        }

        // POST: Gateway/BankTransfer
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BankTransfer(string? instructions)
        {
            if (instructions?.Length > 2000)
            {
                TempData["ErrorMessage"] = "متن خیلی طولانی است";
                return RedirectToAction(nameof(Index));
            }
            var old = await _gateways.BankTransferInstructions();
            await _gateways.SaveBankTransferInstructions(instructions);
            await _auditService.LogEntityChange("PlatformSetting", PlatformSetting.BankTransferInstructions, "Update", old, instructions, "PlatformSettings");
            TempData["SuccessMessage"] = "راهنمای واریز بانکی ذخیره شد";
            return RedirectToAction(nameof(Index));
        }

        // POST: Gateway/TestSms
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TestSms(string provider, string phone)
        {
            if (_gateways.Find(provider) is not ISmsGateway gateway || await _gateways.Setting(gateway) is not { } setting)
            {
                return NotFound();
            }
            try
            {
                await _gateways.SendSms(setting, phone ?? "", "پیامک آزمایشی سامانه کلینیک");
                TempData["SuccessMessage"] = $"{gateway.Title} پیامک را پذیرفت. رسیدن آن را روی گوشی بررسی کنید";
            }
            catch (GatewayException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction(nameof(Index));
        }

        // POST: Gateway/TestPayment
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TestPayment(string provider)
        {
            if (_gateways.Find(provider) is not IPaymentGateway gateway || await _gateways.Setting(gateway) is not { } setting)
            {
                return NotFound();
            }
            try
            {
                return Redirect(await _gateways.StartPayment(setting, TestAmount, "پرداخت آزمایشی درگاه", UserId,
                    id => Url.Action("Return", "OnlinePayment", new { id }, Request.Scheme)!));
            }
            catch (GatewayException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: Gateway/CheckPayment/5 - for a payer who paid but never came back
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CheckPayment(long id)
        {
            _scope.UseAllClinics();
            var payment = await _context.OnlinePayments.FindAsync(id);
            if (payment == null)
            {
                return NotFound();
            }
            try
            {
                payment = await _gateways.CheckPayment(payment);
                TempData[payment.Status == OnlinePaymentStatus.Paid ? "SuccessMessage" : "ErrorMessage"] =
                    payment.Status == OnlinePaymentStatus.Paid ? "پرداخت تأیید شد" : $"پرداخت تأیید نشد. {payment.Error}";
            }
            catch (GatewayException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction(nameof(Index));
        }

        private Task Log(GatewayKind kind, string change) =>
            _auditService.LogEntityChange("Gateway", kind.ToString(), "Update", null, change, "GatewaySettings");

        private int UserId => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
    }
}
