using System.ComponentModel.DataAnnotations;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Services.Gateways;

namespace RoyaClinic.Website.Models
{
    public record GatewayRow(IGateway Gateway, GatewaySetting? Setting);

    public class GatewayPageViewModel
    {
        public List<GatewayRow> Payment { get; set; } = new();
        public List<GatewayRow> Sms { get; set; } = new();
        public List<OnlinePayment> Payments { get; set; } = new();
        public string BankTransferInstructions { get; set; } = "";
    }

    public class GatewayFormViewModel
    {
        public string Provider { get; set; } = "";

        /// <summary>Empty keeps the saved key.</summary>
        [StringLength(300)]
        public string? Key { get; set; }

        [StringLength(30)]
        public string? Sender { get; set; }

        public bool TestMode { get; set; }
    }
}
