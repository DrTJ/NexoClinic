using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.Services.Gateways
{
    /// <summary>A company's account, with the key readable.</summary>
    public sealed record GatewayAccount(string Key, string? Sender, bool TestMode);

    public interface IGateway
    {
        GatewayKind Kind { get; }

        /// <summary>The name in the database. Never change it.</summary>
        string Provider { get; }

        string Title { get; }

        /// <summary>What the company calls its key.</summary>
        string KeyLabel { get; }
    }

    /// <summary>To add a payment company, implement this and register it in Program.cs.</summary>
    public interface IPaymentGateway : IGateway
    {
        /// <summary>The name of the company's number in the address the payer returns to.</summary>
        string ReferenceParameter { get; }

        Task<PaymentStart> Start(GatewayAccount account, OnlinePayment payment, string returnUrl);

        /// <summary>
        /// Asks the company whether this payment was made. The address the payer returns with can
        /// be typed by anybody, so it is never proof.
        /// </summary>
        Task<PaymentCheck> Verify(GatewayAccount account, OnlinePayment payment);
    }

    public sealed record PaymentStart(string Reference, string PayUrl);

    public sealed record PaymentCheck(bool Paid, string? Receipt = null, string? Error = null);

    /// <summary>To add an SMS company, implement this and register it in Program.cs.</summary>
    public interface ISmsGateway : IGateway
    {
        Task Send(GatewayAccount account, string phone, string message);
    }

    /// <summary>The company refused the request or did not answer. The message is safe to show.</summary>
    public class GatewayException : Exception
    {
        public GatewayException(string message, Exception? inner = null) : base(message, inner)
        {
        }
    }
}
