using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.Services.Gateways
{
    public class KavenegarGateway : ISmsGateway
    {
        private readonly GatewayClient _client;

        public KavenegarGateway(GatewayClient client) => _client = client;

        public GatewayKind Kind => GatewayKind.Sms;
        public string Provider => "Kavenegar";
        public string Title => "کاوه‌نگار";
        public string KeyLabel => "کلید API";

        public async Task Send(GatewayAccount account, string phone, string message)
        {
            var body = new Dictionary<string, string> { ["receptor"] = phone, ["message"] = message };
            if (!string.IsNullOrEmpty(account.Sender))
            {
                body["sender"] = account.Sender;
            }
            var answer = await _client.PostForm($"https://api.kavenegar.com/v1/{Uri.EscapeDataString(account.Key)}/sms/send.json", body);
            if (answer.Text("return", "status") != "200")
            {
                throw new GatewayException($"کاوه‌نگار پیامک را نپذیرفت. {answer.Text("return", "message")}");
            }
        }
    }

    public class SmsIrGateway : ISmsGateway
    {
        private readonly GatewayClient _client;

        public SmsIrGateway(GatewayClient client) => _client = client;

        public GatewayKind Kind => GatewayKind.Sms;
        public string Provider => "SmsIr";
        public string Title => "SMS.ir";
        public string KeyLabel => "کلید API";

        public async Task Send(GatewayAccount account, string phone, string message)
        {
            if (!long.TryParse(account.Sender, out var line))
            {
                throw new GatewayException("برای SMS.ir شماره خط فرستنده لازم است");
            }
            var answer = await _client.PostJson("https://api.sms.ir/v1/send/bulk",
                new { lineNumber = line, messageText = message, mobiles = new[] { phone } }, ("X-API-KEY", account.Key));
            if (answer.Text("status") != "1")
            {
                throw new GatewayException($"SMS.ir پیامک را نپذیرفت. {answer.Text("message")}");
            }
        }
    }
}
