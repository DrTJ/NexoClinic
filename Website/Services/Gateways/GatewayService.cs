using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Helpers;

namespace RoyaClinic.Website.Services.Gateways
{
    /// <summary>
    /// The payment and SMS companies of the platform: their accounts, and which one is in use.
    /// </summary>
    public class GatewayService
    {
        private readonly ClinicDataContext _context;
        private readonly IDataProtector _protector;
        private readonly ILogger<GatewayService> _logger;

        public GatewayService(ClinicDataContext context, IDataProtectionProvider protection,
            IEnumerable<IGateway> gateways, ILogger<GatewayService> logger)
        {
            _context = context;
            _protector = protection.CreateProtector("Gateways.v1");
            _logger = logger;
            Gateways = gateways.ToList();
        }

        public IReadOnlyList<IGateway> Gateways { get; }

        public IGateway? Find(string? provider) => Gateways.FirstOrDefault(g => g.Provider == provider);

        public Task<GatewaySetting?> Setting(IGateway gateway) => _context.GatewaySettings
            .FirstOrDefaultAsync(s => s.Kind == gateway.Kind && s.Provider == gateway.Provider);

        /// <summary>The company in use, or null when this feature is off.</summary>
        public async Task<GatewaySetting?> Active(GatewayKind kind)
        {
            var setting = await _context.GatewaySettings.AsNoTracking().FirstOrDefaultAsync(s => s.Kind == kind && s.IsActive);
            return setting != null && Find(setting.Provider) != null ? setting : null;
        }

        public async Task Save(IGateway gateway, string? key, string? sender, bool testMode, int userId)
        {
            var setting = await Setting(gateway);
            if (setting == null)
            {
                setting = new GatewaySetting { Kind = gateway.Kind, Provider = gateway.Provider, Secret = "" };
                _context.GatewaySettings.Add(setting);
            }
            if (!string.IsNullOrWhiteSpace(key))
            {
                setting.Secret = _protector.Protect(key.Trim());
            }
            setting.Sender = string.IsNullOrWhiteSpace(sender) ? null : PersianDateHelper.ConvertPersianToEnglishNumbers(sender.Trim());
            setting.TestMode = testMode;
            // Test payments cost nothing, so a clinic must never be able to use them.
            setting.IsActive = setting.IsActive && !testMode;
            setting.UpdatedAt = DateTime.UtcNow;
            setting.UpdatedBy = userId;
            await _context.SaveChangesAsync();
        }

        /// <summary>Puts one company in use, or with null switches the feature off.</summary>
        public async Task Choose(GatewayKind kind, IGateway? gateway, int userId)
        {
            foreach (var setting in await _context.GatewaySettings.Where(s => s.Kind == kind).ToListAsync())
            {
                var active = setting.Provider == gateway?.Provider;
                if (setting.IsActive != active)
                {
                    setting.IsActive = active;
                    setting.UpdatedAt = DateTime.UtcNow;
                    setting.UpdatedBy = userId;
                }
            }
            await _context.SaveChangesAsync();
        }

        public async Task<string> BankTransferInstructions() => (await _context.PlatformSettings.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Name == PlatformSetting.BankTransferInstructions))?.Value ?? "";

        public async Task SaveBankTransferInstructions(string? text)
        {
            var setting = await _context.PlatformSettings.FindAsync(PlatformSetting.BankTransferInstructions);
            if (setting == null)
            {
                setting = new PlatformSetting { Name = PlatformSetting.BankTransferInstructions };
                _context.PlatformSettings.Add(setting);
            }
            setting.Value = text?.Trim() ?? "";
            await _context.SaveChangesAsync();
        }

        public async Task SendSms(string phone, string message)
        {
            var setting = await Active(GatewayKind.Sms) ?? throw new GatewayException("ارسال پیامک خاموش است");
            await SendSms(setting, phone, message);
        }

        public async Task SendSms(GatewaySetting setting, string phone, string message)
        {
            var number = PatientRegistry.Normalize(phone);
            if (number.StartsWith("+98")) number = "0" + number[3..];
            else if (number.StartsWith("0098")) number = "0" + number[4..];
            if (number.Length != 11 || !number.StartsWith("09") || !number.All(char.IsAsciiDigit))
            {
                throw new GatewayException("شماره موبایل درست نیست");
            }
            await ((ISmsGateway)Find(setting.Provider)!).Send(Account(setting), number, message);
        }

        /// <summary>Starts a payment and returns the address where the payer pays.</summary>
        public async Task<string> StartPayment(GatewaySetting setting, decimal toman, string description, int userId, Func<long, string> returnUrl,
            Action<OnlinePayment>? attach = null)
        {
            if (toman <= 0 || toman != decimal.Truncate(toman))
            {
                throw new ArgumentOutOfRangeException(nameof(toman));
            }
            var payment = new OnlinePayment
            {
                Amount = toman, Description = description, Provider = setting.Provider, TestMode = setting.TestMode,
                Status = OnlinePaymentStatus.Started, CreatedAt = DateTime.UtcNow, CreatedBy = userId
            };
            _context.OnlinePayments.Add(payment);
            attach?.Invoke(payment);
            await _context.SaveChangesAsync();
            try
            {
                var start = await ((IPaymentGateway)Find(setting.Provider)!).Start(Account(setting), payment, returnUrl(payment.OnlinePaymentId));
                payment.Reference = start.Reference;
                await _context.SaveChangesAsync();
                return start.PayUrl;
            }
            catch (GatewayException ex)
            {
                payment.Status = OnlinePaymentStatus.NotPaid;
                payment.Error = Short(ex.Message);
                await _context.SaveChangesAsync();
                throw;
            }
        }

        /// <summary>
        /// Asks the company about a payment and records the answer once. It can be repeated until
        /// the payment is confirmed, for example after a lost connection.
        /// </summary>
        public async Task<OnlinePayment> CheckPayment(OnlinePayment payment)
        {
            if (payment.Status == OnlinePaymentStatus.Paid || payment.Reference == null || Find(payment.Provider) is not IPaymentGateway gateway)
            {
                return payment;
            }
            // The company may have been switched off while the payer was paying.
            var setting = await Setting(gateway) ?? throw new GatewayException("تنظیمات این درگاه پیدا نشد");
            if (setting.TestMode != payment.TestMode)
            {
                throw new GatewayException("این پرداخت در حالت دیگری (آزمایشی یا واقعی) شروع شده است");
            }
            var check = await gateway.Verify(Account(setting), payment);
            payment.Status = check.Paid ? OnlinePaymentStatus.Paid : OnlinePaymentStatus.NotPaid;
            payment.Receipt = check.Receipt;
            payment.Error = Short(check.Error);
            payment.PaidAt = check.Paid ? DateTime.UtcNow : null;
            // Saved together with the payment, so a clinic never pays without getting its period.
            var bought = check.Paid
                ? await _context.ClinicSubscriptions.IgnoreQueryFilters()
                    .FirstOrDefaultAsync(s => s.OnlinePaymentId == payment.OnlinePaymentId && s.Status == SubscriptionStatus.Pending)
                : null;
            if (bought != null)
            {
                await SubscriptionService.Activate(_context, bought, DateTime.UtcNow);
            }
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                // The same answer arrived twice, for example after a page reload. The first one counts.
                _logger.LogInformation("Payment {Id} was already recorded", payment.OnlinePaymentId);
                _context.ChangeTracker.Clear();
                payment = await _context.OnlinePayments.SingleAsync(p => p.OnlinePaymentId == payment.OnlinePaymentId);
            }
            return payment;
        }

        private GatewayAccount Account(GatewaySetting setting)
        {
            try
            {
                return new GatewayAccount(setting.Secret == "" ? "" : _protector.Unprotect(setting.Secret), setting.Sender, setting.TestMode);
            }
            catch (CryptographicException)
            {
                // The encryption keys belong to another server.
                throw new GatewayException("کلید ذخیره‌شده روی این سرور خوانده نمی‌شود. آن را دوباره وارد کنید");
            }
        }

        private static string? Short(string? text) => text?.Length > 300 ? text[..300] : text;
    }
}
