using System.ComponentModel.DataAnnotations;
using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.Models
{
    public class BillPaymentViewModel
    {
        // Payment information
        [Required(ErrorMessage = "مبلغ پرداخت الزامی است")]
        [Range(0.01, double.MaxValue, ErrorMessage = "مبلغ پرداخت باید بزرگتر از صفر باشد")]
        [Display(Name = "مبلغ پرداخت (تومان)")]
        public decimal PaymentAmount { get; set; }

        [Display(Name = "روش پرداخت")]
        public int? PaymentMethodId { get; set; }

        [Display(Name = "حساب بانکی")]
        public int? BankAccountId { get; set; }

        [Display(Name = "یادداشت‌ها")]
        [StringLength(500, ErrorMessage = "یادداشت‌ها نمی‌تواند بیش از 500 کاراکتر باشد")]
        public string? Notes { get; set; }

        // Bill information (read-only)
        public long BillId { get; set; }
        public string BillNumber { get; set; } = string.Empty;
        public string PatientName { get; set; } = string.Empty;
        public decimal BillTotal { get; set; }
        public decimal OutstandingBalance { get; set; }
        public bool IsBillPaid { get; set; }

        // Dropdown data
        public IEnumerable<PaymentMethod>? PaymentMethods { get; set; }
        public IEnumerable<BankAccount>? BankAccounts { get; set; }

        // Computed properties
        public bool IsPartialPayment => PaymentAmount < OutstandingBalance;
        public bool IsFullPayment => PaymentAmount >= OutstandingBalance;
        public decimal RemainingAfterPayment => Math.Max(0, OutstandingBalance - PaymentAmount);
        public bool IsOverPayment => PaymentAmount > OutstandingBalance;

        public string PaymentTypeDescription => IsFullPayment ? "پرداخت کامل" : "پرداخت جزئی";

        public string PaymentAmountFormatted => PaymentAmount.ToString("N0") + " تومان";

        public string OutstandingBalanceFormatted => OutstandingBalance.ToString("N0") + " تومان";

        public static BillPaymentViewModel FromBill(Bill bill, decimal outstandingBalance)
        {
            return new BillPaymentViewModel
            {
                BillId = bill.Id,
                BillNumber = bill.BillNumber ?? string.Empty,
                PatientName = $"{bill.Patient?.FirstName} {bill.Patient?.LastName}".Trim(),
                BillTotal = bill.TotalCost,
                OutstandingBalance = outstandingBalance,
                IsBillPaid = bill.IsPaid
            };
        }

        public BillPayment ToBillPayment(long createdBy)
        {
            return new BillPayment
            {
                BillId = BillId,
                PaymentId = 0, // Will be set by the service
                TotalPaid = PaymentAmount,
                PaidAt = DateTime.UtcNow,
                BankAccountId = BankAccountId,
                CreatedBy = createdBy,
                CreatedAt = DateTime.UtcNow
            };
        }
    }

    public class BillPaymentHistoryViewModel
    {
        public long BillId { get; set; }
        public string BillNumber { get; set; } = string.Empty;
        public string PatientName { get; set; } = string.Empty;
        public decimal BillTotal { get; set; }
        public decimal TotalPaid { get; set; }
        public decimal OutstandingBalance { get; set; }
        public bool IsPaid { get; set; }
        public List<BillPaymentDetailViewModel> Payments { get; set; } = new();

        public static BillPaymentHistoryViewModel FromBill(Bill bill, IEnumerable<BillPayment> payments, decimal outstandingBalance)
        {
            return new BillPaymentHistoryViewModel
            {
                BillId = bill.Id,
                BillNumber = bill.BillNumber ?? string.Empty,
                PatientName = $"{bill.Patient?.FirstName} {bill.Patient?.LastName}".Trim(),
                BillTotal = bill.TotalCost,
                TotalPaid = payments.Sum(p => p.TotalPaid),
                OutstandingBalance = outstandingBalance,
                IsPaid = bill.IsPaid,
                Payments = payments.Select(BillPaymentDetailViewModel.FromBillPayment).ToList()
            };
        }
    }

    public class BillPaymentDetailViewModel
    {
        public long BillId { get; set; }
        public int PaymentId { get; set; }
        public decimal TotalPaid { get; set; }
        public DateTime PaidAt { get; set; }
        public string PaymentMethodName { get; set; } = string.Empty;
        public string BankAccountTitle { get; set; } = string.Empty;
        public string PaidBy { get; set; } = string.Empty; // User who recorded the payment
        public DateTime CreatedAt { get; set; }

        // Computed properties
        public bool IsRefund => TotalPaid < 0;
        public string PaymentType => IsRefund ? "بازپرداخت" : "پرداخت";
        public string AmountFormatted => Math.Abs(TotalPaid).ToString("N0") + " تومان";
        public string StatusBadgeClass => IsRefund ? "badge-warning" : "badge-success";
        public string StatusIcon => IsRefund ? "fas fa-undo" : "fas fa-check-circle";

        public static BillPaymentDetailViewModel FromBillPayment(BillPayment payment)
        {
            return new BillPaymentDetailViewModel
            {
                BillId = payment.BillId,
                PaymentId = payment.PaymentId,
                TotalPaid = payment.TotalPaid,
                PaidAt = payment.PaidAt,
                PaymentMethodName = payment.PaymentMethod?.MethodName ?? string.Empty,
                BankAccountTitle = payment.BankAccount?.BankAccountTitle ?? string.Empty,
                // PaidBy = payment.CreatedBy.ToString(), // Would need user lookup
                CreatedAt = payment.CreatedAt
            };
        }
    }

    public class PaymentReceiptViewModel
    {
        public long BillId { get; set; }
        public int PaymentId { get; set; }
        public string BillNumber { get; set; } = string.Empty;
        public string PatientName { get; set; } = string.Empty;
        public string PatientPhone { get; set; } = string.Empty;
        public decimal PaymentAmount { get; set; }
        public DateTime PaidAt { get; set; }
        public string PaymentMethodName { get; set; } = string.Empty;
        public string BankAccountTitle { get; set; } = string.Empty;
        public string Notes { get; set; } = string.Empty;
        public string ClinicName { get; set; } = "کلینیک رویا"; // Could be configurable
        public string ReceiptNumber { get; set; } = string.Empty;

        public string PaymentAmountWords => NumberToWords.Convert(PaymentAmount);
        public string PaidAtFormatted => PaidAt.ToString("yyyy/MM/dd HH:mm");

        public static PaymentReceiptViewModel FromBillPayment(BillPayment payment)
        {
            return new PaymentReceiptViewModel
            {
                BillId = payment.BillId,
                PaymentId = payment.PaymentId,
                BillNumber = payment.Bill?.BillNumber ?? string.Empty,
                PatientName = $"{payment.Bill?.Patient?.FirstName} {payment.Bill?.Patient?.LastName}".Trim(),
                PatientPhone = payment.Bill?.Patient?.Phone ?? string.Empty,
                PaymentAmount = payment.TotalPaid,
                PaidAt = payment.PaidAt,
                PaymentMethodName = payment.PaymentMethod?.MethodName ?? string.Empty,
                BankAccountTitle = payment.BankAccount?.BankAccountTitle ?? string.Empty,
                ReceiptNumber = $"{payment.BillId}-{payment.PaymentId}"
            };
        }
    }

    // Simple number to words converter for receipts
    public static class NumberToWords
    {
        private static readonly string[] Ones = { "", "یک", "دو", "سه", "چهار", "پنج", "شش", "هفت", "هشت", "نه" };
        private static readonly string[] Teens = { "ده", "یازده", "دوازده", "سیزده", "چهارده", "پانزده", "شانزده", "هفده", "هجده", "نوزده" };
        private static readonly string[] Tens = { "", "", "بیست", "سی", "چهل", "پنجاه", "شصت", "هفتاد", "هشتاد", "نود" };
        private static readonly string[] Thousands = { "", "هزار", "میلیون", "میلیارد" };

        public static string Convert(decimal number)
        {
            if (number == 0) return "صفر تومان";

            var integerPart = (long)number;
            var decimalPart = (int)((number - integerPart) * 100);

            var result = ConvertInteger(integerPart) + " تومان";

            if (decimalPart > 0)
            {
                result += " و " + ConvertInteger(decimalPart) + " ریال";
            }

            return result;
        }

        private static string ConvertInteger(long number)
        {
            if (number == 0) return "";

            var result = "";
            var groupIndex = 0;

            while (number > 0)
            {
                var group = (int)(number % 1000);
                if (group > 0)
                {
                    var groupText = ConvertHundreds(group);
                    if (groupIndex > 0)
                    {
                        groupText += " " + Thousands[groupIndex];
                    }
                    result = groupText + (result.Length > 0 ? " و " : "") + result;
                }
                number /= 1000;
                groupIndex++;
            }

            return result.Trim();
        }

        private static string ConvertHundreds(int number)
        {
            var result = "";

            var hundreds = number / 100;
            var remainder = number % 100;

            if (hundreds > 0)
            {
                result += Ones[hundreds] + " صد";
                if (remainder > 0) result += " و ";
            }

            if (remainder > 0)
            {
                if (remainder < 10)
                {
                    result += Ones[remainder];
                }
                else if (remainder < 20)
                {
                    result += Teens[remainder - 10];
                }
                else
                {
                    var tens = remainder / 10;
                    var ones = remainder % 10;
                    result += Tens[tens];
                    if (ones > 0)
                    {
                        result += " و " + Ones[ones];
                    }
                }
            }

            return result.Trim();
        }
    }
}
