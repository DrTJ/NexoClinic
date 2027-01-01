using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.Models
{
    public class BillViewModel
    {
        public long Id { get; set; }
        public string BillNumber { get; set; } = string.Empty;
        public long PatientId { get; set; }
        public string PatientName { get; set; } = string.Empty;
        public string PatientPhone { get; set; } = string.Empty;
        public long? ServiceId { get; set; }
        public string ServiceName { get; set; } = string.Empty;
        public decimal TotalCost { get; set; }
        public decimal InsuranceCoverageAmount { get; set; }
        public decimal PatientPayAmount { get; set; }
        public decimal OutstandingBalance { get; set; }
        public int BillStatusId { get; set; }
        public string BillStatusName { get; set; } = string.Empty;
        public DateTime? DueDate { get; set; }
        public bool IsPaid { get; set; }
        public int? PaymentMethodId { get; set; }
        public string PaymentMethodName { get; set; } = string.Empty;
        public string WorkflowSource { get; set; } = string.Empty;
        public long? AppointmentId { get; set; }
        public long? VisitId { get; set; }
        public string Notes { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public int PaymentCount { get; set; }
        public decimal TotalPaid { get; set; }

        // Computed properties
        public string StatusBadgeClass => BillStatusId switch
        {
            1 => "badge-warning", // Pending
            2 => "badge-info",    // Sent
            3 => "badge-primary", // Partial
            4 => "badge-success", // Paid
            5 => "badge-danger",  // Cancelled
            6 => "badge-secondary", // Refunded
            7 => "badge-danger",  // Overdue
            _ => "badge-light"
        };

        public string WorkflowIcon => WorkflowSource switch
        {
            "Appointment" => "fas fa-calendar-check",
            "Visit" => "fas fa-user-md",
            "Manual" => "fas fa-edit",
            _ => "fas fa-file-invoice-dollar"
        };

        public string WorkflowDescription => WorkflowSource switch
        {
            "Appointment" => "از نوبت ایجاد شده",
            "Visit" => "از ویزیت ایجاد شده",
            "Manual" => "دستی ایجاد شده",
            _ => "نامشخص"
        };

        public bool IsOverdue => !IsPaid && DueDate.HasValue && DueDate.Value < DateTime.UtcNow;
        public int DaysOverdue => IsOverdue ? (int)(DateTime.UtcNow - DueDate!.Value).TotalDays : 0;

        public static BillViewModel FromBill(Bill bill, decimal outstandingBalance = 0)
        {
            return new BillViewModel
            {
                Id = bill.Id,
                BillNumber = bill.BillNumber ?? string.Empty,
                PatientId = bill.PatientId,
                PatientName = $"{bill.Patient?.FirstName} {bill.Patient?.LastName}".Trim(),
                PatientPhone = bill.Patient?.Phone ?? string.Empty,
                ServiceId = bill.ServiceId,
                ServiceName = bill.Service?.Name ?? string.Empty,
                TotalCost = bill.TotalCost,
                InsuranceCoverageAmount = bill.InsuranceCoverageAmount,
                PatientPayAmount = bill.PatientPayAmount,
                OutstandingBalance = outstandingBalance,
                BillStatusId = bill.BillStatusId,
                BillStatusName = bill.BillStatus?.StatusName ?? string.Empty,
                DueDate = bill.DueDate,
                IsPaid = bill.IsPaid,
                PaymentMethodId = bill.PaymentMethodId,
                PaymentMethodName = bill.PaymentMethod?.MethodName ?? string.Empty,
                WorkflowSource = bill.WorkflowSource ?? string.Empty,
                AppointmentId = bill.AppointmentId,
                VisitId = bill.VisitId,
                Notes = bill.Notes,
                CreatedAt = bill.CreatedAt,
                PaymentCount = bill.BillPayments?.Count ?? 0,
                TotalPaid = bill.BillPayments?.Sum(bp => bp.TotalPaid) ?? 0
            };
        }
    }
}
