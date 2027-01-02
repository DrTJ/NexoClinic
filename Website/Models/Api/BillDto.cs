using System.ComponentModel.DataAnnotations;

namespace RoyaClinic.Website.Models.Api
{
    public class BillDto
    {
        /// <summary>The currency of the amounts.</summary>
        public string Currency { get; set; } = string.Empty;

        public long BillId { get; set; }
        public string BillNumber { get; set; } = string.Empty;
        public long? PatientId { get; set; }
        public string? PatientName { get; set; }
        public long? VisitId { get; set; }
        public long? AppointmentId { get; set; }
        public long ServiceId { get; set; }
        public string ServiceName { get; set; } = string.Empty;
        public decimal TotalCost { get; set; }
        public decimal? InsuranceCoverageAmount { get; set; }
        public decimal? PatientPayAmount { get; set; }
        public string StatusName { get; set; } = string.Empty;
        public DateTime? DueDate { get; set; }
        public DateTime CreatedAt { get; set; }
        public long? PaymentMethodId { get; set; }
        public string? PaymentMethodName { get; set; }
        public List<BillPaymentDto> Payments { get; set; } = new List<BillPaymentDto>();
    }

    public class BillPaymentDto
    {
        public long BillId { get; set; }
        public int PaymentId { get; set; }
        public decimal TotalPaid { get; set; }
        public DateTime PaymentDate { get; set; }
        public string PaymentMethodName { get; set; } = string.Empty;
        public string ReferenceNumber { get; set; }
        public string? Notes { get; set; }
    }

    public class CreateBillDto
    {
        /// <summary>From GET /api/v1/Currency. Protects a request prepared before a currency change.</summary>
        public int? CurrencyId { get; set; }

        [Required]
        public long ServiceId { get; set; }

        public long PatientId { get; set; }

        public long? VisitId { get; set; }

        public long? AppointmentId { get; set; }

        [Required]
        [Range(0.01, double.MaxValue)]
        public decimal TotalCost { get; set; }

        public decimal PatientPayAmount { get; set; }

        public decimal? InsuranceCoverageAmount { get; set; }

        public DateTime? DueDate { get; set; }

        public string? Notes { get; set; }
    }

    public class UpdateBillDto
    {
        /// <summary>From GET /api/v1/Currency. Protects a request prepared before a currency change.</summary>
        public int? CurrencyId { get; set; }

        [Range(0.01, double.MaxValue)]
        public decimal? TotalCost { get; set; }

        public decimal? InsuranceCoverageAmount { get; set; }

        public decimal? PatientPayAmount { get; set; }

        public DateTime? DueDate { get; set; }

        public int? PaymentMethodId { get; set; }

        public string? Notes { get; set; }
    }

    public class RecordPaymentDto
    {
        /// <summary>From GET /api/v1/Currency. Protects a request prepared before a currency change.</summary>
        public int? CurrencyId { get; set; }

        [Required]
        [Range(0.01, double.MaxValue)]
        public decimal Amount { get; set; }

        [Required]
        public int? PaymentMethodId { get; set; }

        public string? ReferenceNumber { get; set; }

        public string? Notes { get; set; }
    }
}
