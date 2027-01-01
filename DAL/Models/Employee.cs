using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Table("Employees", Schema = "dbo")]
[Index("Email", Name = "IX_Doctors_Email")]
[Index("IsActive", Name = "IX_Doctors_IsActive")]
[Index("LicenseNumber", Name = "IX_Doctors_LicenseNumber")]
[Index("Specialization", Name = "IX_Doctors_Specialization")]
[Index("Email", Name = "IX_Employees_Email")]
[Index("IsActive", Name = "IX_Employees_IsActive")]
[Index("LicenseNumber", Name = "IX_Employees_LicenseNumber")]
[Index("Specialization", Name = "IX_Employees_Specialization")]
[Index("Email", Name = "UQ__Doctors__A9D105342432C5A1", IsUnique = true)]
[Index("LicenseNumber", Name = "UQ__Doctors__E8890166347398C8", IsUnique = true)]
public partial class Employee
{
    [Key]
    public long EmployeeId { get; set; }

    public int ClinicId { get; set; }

    public int ClinicBranchId { get; set; }

    public int? DepartmentId { get; set; }

    [StringLength(50)]
    public string FirstName { get; set; } = null!;

    [StringLength(50)]
    public string LastName { get; set; } = null!;

    [StringLength(100)]
    public string Email { get; set; } = null!;

    [StringLength(20)]
    public string Phone { get; set; } = null!;

    public int? MainPositionId { get; set; }

    [StringLength(100)]
    public string Specialization { get; set; } = null!;

    [StringLength(50)]
    public string LicenseNumber { get; set; } = null!;

    public int Experience { get; set; }

    [StringLength(500)]
    public string Education { get; set; } = null!;

    public string Availability { get; set; } = null!;

    [Column(TypeName = "decimal(10, 2)")]
    public decimal ConsultationFee { get; set; }

    public bool IsActive { get; set; }

    public DateOnly? HireDate { get; set; }

    [StringLength(200)]
    public string? Address { get; set; }

    [StringLength(100)]
    public string? EmergencyContact { get; set; }

    [StringLength(20)]
    public string? EmergencyPhone { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime CreatedAt { get; set; }

    public long CreatedBy { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? UpdatedAt { get; set; }

    public long? UpdatedBy { get; set; }

    public bool IsDeleted { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? DeletedAt { get; set; }

    public long? DeletedBy { get; set; }

    [InverseProperty("Employee")]
    public virtual ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();

    [InverseProperty("CreatedByNavigation")]
    public virtual ICollection<AvailabilityPattern> AvailabilityPatternCreatedByNavigations { get; set; } = new List<AvailabilityPattern>();

    [InverseProperty("UpdatedByNavigation")]
    public virtual ICollection<AvailabilityPattern> AvailabilityPatternUpdatedByNavigations { get; set; } = new List<AvailabilityPattern>();

    [InverseProperty("Employee")]
    public virtual ICollection<EmployeePosition> EmployeePositions { get; set; } = new List<EmployeePosition>();

    [InverseProperty("Employee")]
    public virtual ICollection<PatientVisitService> PatientVisitServices { get; set; } = new List<PatientVisitService>();

    [InverseProperty("Employee")]
    public virtual ICollection<RecurringAvailability> RecurringAvailabilities { get; set; } = new List<RecurringAvailability>();

    [InverseProperty("Employee")]
    public virtual ICollection<SalaryPayment> SalaryPayments { get; set; } = new List<SalaryPayment>();

    [InverseProperty("MainPractitioner")]
    public virtual ICollection<Visit> Visits { get; set; } = new List<Visit>();

    [InverseProperty("Employee")]
    public virtual ICollection<Waitlist> Waitlists { get; set; } = new List<Waitlist>();
}
