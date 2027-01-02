using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.Services.Gateways
{
    public class ZarinpalGateway : IPaymentGateway
    {
        private readonly GatewayClient _client;

        public ZarinpalGateway(GatewayClient client) => _client = client;

        public GatewayKind Kind => GatewayKind.Payment;
        public string Provider => "Zarinpal";
        public string Title => "زرین‌پال";
        public string KeyLabel => "کد پذیرنده (merchant id)";
        public string ReferenceParameter => "Authority";

        private static string Host(GatewayAccount account) =>
            account.TestMode ? "https://sandbox.zarinpal.com" : "https://payment.zarinpal.com";

        public async Task<PaymentStart> Start(GatewayAccount account, OnlinePayment payment, string returnUrl)
        {
            var answer = await _client.PostJson($"{Host(account)}/pg/v4/payment/request.json", new
            {
                merchant_id = account.Key, amount = PaymentGateways.Rial(payment), currency = "IRR",
                callback_url = returnUrl, description = payment.Description
            });
            var authority = answer.Text("data", "authority");
            if (answer.Text("data", "code") != "100" || string.IsNullOrEmpty(authority))
            {
                throw new GatewayException($"زرین‌پال درخواست را نپذیرفت. کد {answer.Text("errors", "code") ?? answer.Text("data", "code")}");
            }
            return new PaymentStart(authority, $"{Host(account)}/pg/StartPay/{Uri.EscapeDataString(authority)}");
        }

        public async Task<PaymentCheck> Verify(GatewayAccount account, OnlinePayment payment)
        {
            // Zarinpal itself refuses when this amount differs from the paid one.
            var answer = await _client.PostJson($"{Host(account)}/pg/v4/payment/verify.json", new
            {
                merchant_id = account.Key, amount = PaymentGateways.Rial(payment), authority = payment.Reference
            });
            var code = answer.Text("data", "code");
            // 101 means that this payment was already confirmed before.
            return code is "100" or "101"
                ? new PaymentCheck(true, answer.Text("data", "ref_id"))
                : new PaymentCheck(false, Error: $"کد زرین‌پال: {answer.Text("errors", "code") ?? code}");
        }
    }

    public class ZibalGateway : IPaymentGateway
    {
        private const string Host = "https://gateway.zibal.ir";
        private readonly GatewayClient _client;

        public ZibalGateway(GatewayClient client) => _client = client;

        public GatewayKind Kind => GatewayKind.Payment;
        public string Provider => "Zibal";
        public string Title => "زیبال";
        public string KeyLabel => "کد درگاه (merchant)";
        public string ReferenceParameter => "trackId";

        // Zibal has no separate test address, but a test merchant.
        private static string Merchant(GatewayAccount account) => account.TestMode ? "zibal" : account.Key;

        public async Task<PaymentStart> Start(GatewayAccount account, OnlinePayment payment, string returnUrl)
        {
            var answer = await _client.PostJson($"{Host}/v1/request", new
            {
                merchant = Merchant(account), amount = PaymentGateways.Rial(payment), callbackUrl = returnUrl,
                description = payment.Description, orderId = payment.OnlinePaymentId.ToString()
            });
            var trackId = answer.Text("trackId");
            if (answer.Text("result") != "100" || string.IsNullOrEmpty(trackId))
            {
                throw new GatewayException($"زیبال درخواست را نپذیرفت. کد {answer.Text("result")}");
            }
            return new PaymentStart(trackId, $"{Host}/start/{Uri.EscapeDataString(trackId)}");
        }

        public async Task<PaymentCheck> Verify(GatewayAccount account, OnlinePayment payment)
        {
            if (!long.TryParse(payment.Reference, out var trackId))
            {
                return new PaymentCheck(false);
            }
            var answer = await _client.PostJson($"{Host}/v1/verify", new { merchant = Merchant(account), trackId });
            var result = answer.Text("result");
            // 201 means that this payment was already confirmed before.
            if (result is not ("100" or "201"))
            {
                return new PaymentCheck(false, Error: $"کد زیبال: {result}");
            }
            return answer.Text("amount") == PaymentGateways.Rial(payment).ToString()
                ? new PaymentCheck(true, answer.Text("refNumber") ?? payment.Reference)
                : new PaymentCheck(false, Error: "مبلغ پرداخت‌شده با مبلغ درخواست یکی نیست");
        }
    }

    internal static class PaymentGateways
    {
        /// <summary>The companies count in rial. Ten rial are one Toman.</summary>
        public static long Rial(OnlinePayment payment) => checked((long)(payment.Amount * 10));
    }
}
