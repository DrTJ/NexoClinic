using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.Helpers
{
    /// <summary>How money, dates and bill statuses are written on the billing pages.</summary>
    public static class BillingDisplay
    {
        public const string Currency = "ریال";

        public static string Money(decimal amount) => $"{amount:N0} {Currency}";

        public static string Date(DateTime? date) =>
            date.HasValue ? PersianDateHelper.GregorianToPersian(date.Value) : "—";

        public static string Status(BillStatus? status) => status?.StatusName switch
        {
            "Pending" => "در انتظار پرداخت",
            "Sent" => "ارسال شده",
            "Partial" => "پرداخت جزئی",
            "Paid" => "پرداخت شده",
            "Cancelled" => "لغو شده",
            "Refunded" => "بازپرداخت شده",
            "Overdue" => "سررسید گذشته",
            null => "نامشخص",
            var other => other
        };

        public static string StatusBadge(int statusId) => statusId switch
        {
            BillingStatus.Paid => "badge-success",
            BillingStatus.Partial => "badge-info",
            BillingStatus.Overdue => "badge-danger",
            BillingStatus.Pending => "badge-warning",
            _ => "badge-secondary"
        };

        public static string Method(PaymentMethod? method) => method?.MethodName switch
        {
            "Cash" => "نقدی",
            "Card" => "کارت بانکی",
            "BankTransfer" => "انتقال بانکی",
            "Insurance" => "بیمه",
            "Check" => "چک",
            "Online" => "آنلاین",
            null => "—",
            var other => other
        };
    }

    /// <summary>IDs in the BillStatuses table.</summary>
    public static class BillingStatus
    {
        public const int Pending = 1;
        public const int Sent = 2;
        public const int Partial = 3;
        public const int Paid = 4;
        public const int Cancelled = 5;
        public const int Refunded = 6;
        public const int Overdue = 7;
    }
}
