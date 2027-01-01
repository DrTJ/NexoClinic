using System.ComponentModel.DataAnnotations;
using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.Models
{
    public class BillCreateViewModel
    {
        // Basic bill information
        [Required(ErrorMessage = "انتخاب بیمار الزامی است")]
        [Display(Name = "بیمار")]
        public long PatientId { get; set; }

        [Display(Name = "خدمت")]
        public long? ServiceId { get; set; }

        [Required(ErrorMessage = "مبلغ کل الزامی است")]
        [Range(0.01, double.MaxValue, ErrorMessage = "مبلغ باید بزرگتر از صفر باشد")]
        [Display(Name = "مبلغ کل (تومان)")]
        public decimal TotalCost { get; set; }

        [Display(Name = "پوشش بیمه")]
        public decimal InsuranceCoverageAmount { get; set; }

        [Display(Name = "مبلغ قابل پرداخت بیمار")]
        public decimal PatientPayAmount { get; set; }

        [Display(Name = "تاریخ سررسید")]
        [DataType(DataType.Date)]
        public DateTime? DueDate { get; set; }

        [Display(Name = "روش پرداخت")]
        public int? PaymentMethodId { get; set; }

        [Display(Name = "یادداشت‌ها")]
        [StringLength(500, ErrorMessage = "یادداشت‌ها نمی‌تواند بیش از 500 کاراکتر باشد")]
        public string? Notes { get; set; }

        // Workflow-related fields
        public string? WorkflowSource { get; set; } // "Appointment", "Visit", "Manual"
        public long? AppointmentId { get; set; }
        public long? VisitId { get; set; }

        // Display-only fields for UI
        public string? PatientName { get; set; }
        public string? PatientPhone { get; set; }
        public string? ServiceName { get; set; }
        public decimal? ServicePrice { get; set; }
        public string? AppointmentDate { get; set; }
        public string? VisitDate { get; set; }

        // Dropdown data
        public IEnumerable<Patient>? Patients { get; set; }
        public IEnumerable<Service>? Services { get; set; }
        public IEnumerable<PaymentMethod>? PaymentMethods { get; set; }

        // Computed properties
        public bool IsFromAppointment => !string.IsNullOrEmpty(WorkflowSource) && WorkflowSource == "Appointment";
        public bool IsFromVisit => !string.IsNullOrEmpty(WorkflowSource) && WorkflowSource == "Visit";
        public bool IsManual => string.IsNullOrEmpty(WorkflowSource) || WorkflowSource == "Manual";

        public decimal CalculatedPatientPayAmount => TotalCost - InsuranceCoverageAmount;

        public void CalculatePatientPayAmount()
        {
            PatientPayAmount = CalculatedPatientPayAmount;
        }

        public void PopulateFromAppointment(Appointment appointment)
        {
            AppointmentId = appointment.AppointmentId;
            PatientId = appointment.PatientId;
            PatientName = $"{appointment.Patient?.FirstName} {appointment.Patient?.LastName}".Trim();
            PatientPhone = appointment.Patient?.Phone;
            ServiceId = appointment.ServiceId;
            ServiceName = appointment.Service?.Name;
            ServicePrice = appointment.Service?.Price;
            AppointmentDate = appointment.StartTime.ToString("yyyy/MM/dd HH:mm");
            WorkflowSource = "Appointment";

            // Calculate costs
            TotalCost = appointment.Service?.Price ?? 0;
            // Insurance calculation will be done in the service layer
        }

        public void PopulateFromVisit(Visit visit)
        {
            VisitId = visit.VisitId;
            PatientId = visit.PatientId;
            PatientName = $"{visit.Patient?.FirstName} {visit.Patient?.LastName}".Trim();
            PatientPhone = visit.Patient?.Phone;
            VisitDate = visit.VisitDateTime.ToString("yyyy/MM/dd HH:mm");
            WorkflowSource = "Visit";

            // Calculate total cost from all services in the visit
            // This will be calculated in the service layer
        }

        public Bill ToBill(long createdBy)
        {
            var bill = new Bill
            {
                PatientId = PatientId,
                ServiceId = ServiceId,
                TotalCost = TotalCost,
                InsuranceCoverageAmount = InsuranceCoverageAmount,
                PatientPayAmount = PatientPayAmount,
                BillStatusId = 1, // Pending
                DueDate = DueDate ?? DateTime.UtcNow.AddDays(30),
                PaymentMethodId = PaymentMethodId,
                Notes = Notes ?? string.Empty,
                WorkflowSource = WorkflowSource ?? "Manual",
                AppointmentId = AppointmentId,
                VisitId = VisitId,
                IsPaid = false,
                CreatedBy = createdBy,
                CreatedAt = DateTime.UtcNow
            };

            return bill;
        }
    }
}
