using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Table("Patients", Schema = "dbo")]
[Index("CityId", Name = "IX_Patients_CityId")]
[Index("Email", Name = "IX_Patients_Email")]
[Index("LastName", Name = "IX_Patients_LastName")]
[Index("StateId", Name = "IX_Patients_StateId")]
[Index("Email", Name = "UQ__Patients__A9D1053495521970", IsUnique = true)]
public partial class Patient
{
    [Key]
    public long PatientId { get; set; }

    [StringLength(50)]
    public string PatientCode { get; set; } = null!;

    [StringLength(50)]
    public string FirstName { get; set; } = null!;

    [StringLength(50)]
    public string LastName { get; set; } = null!;

    [StringLength(20)]
    public string NationalCode { get; set; } = null!;

    [StringLength(100)]
    public string Email { get; set; } = null!;

    [StringLength(20)]
    public string Phone { get; set; } = null!;

    public DateOnly DateOfBirth { get; set; }

    [StringLength(10)]
    public string DateOfBirthShamsi { get; set; } = null!;

    [StringLength(250)]
    public string? Address { get; set; }

    [StringLength(250)]
    public string? Address2 { get; set; }

    public int? CityId { get; set; }

    public int? StateId { get; set; }

    [StringLength(15)]
    public string? PostalCode { get; set; }

    [StringLength(500)]
    public string Notes { get; set; } = null!;

    [StringLength(500)]
    public string? MedicalHistory { get; set; }

    [StringLength(100)]
    public string EmergencyContact { get; set; } = null!;

    [StringLength(20)]
    public string EmergencyPhone { get; set; } = null!;

    [StringLength(50)]
    public string? FatherName { get; set; }

    [StringLength(50)]
    public string? InsuranceNumber { get; set; }

    public int? GenderId { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime FirstVisitDate { get; set; }

    public long? InsuranceId { get; set; }

    public int? ComplementaryInsuranceId { get; set; }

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

    [InverseProperty("Patient")]
    public virtual ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();

    [InverseProperty("Patient")]
    public virtual ICollection<Bill> Bills { get; set; } = new List<Bill>();

    [ForeignKey("CityId")]
    [InverseProperty("Patients")]
    public virtual City? City { get; set; }

    [ForeignKey("ComplementaryInsuranceId")]
    [InverseProperty("Patients")]
    public virtual ComplementaryInsurance? ComplementaryInsurance { get; set; }

    [ForeignKey("GenderId")]
    [InverseProperty("Patients")]
    public virtual Gender? Gender { get; set; }

    [ForeignKey("InsuranceId")]
    [InverseProperty("Patients")]
    public virtual Insurance? Insurance { get; set; }

    [InverseProperty("Patient")]
    public virtual ICollection<NotificationLog> NotificationLogs { get; set; } = new List<NotificationLog>();

    [InverseProperty("Patient")]
    public virtual ICollection<PatientAllergy> PatientAllergies { get; set; } = new List<PatientAllergy>();

    [InverseProperty("Patient")]
    public virtual ICollection<PatientDocument> PatientDocuments { get; set; } = new List<PatientDocument>();

    [InverseProperty("Patient")]
    public virtual ICollection<PatientFamilyHistory> PatientFamilyHistories { get; set; } = new List<PatientFamilyHistory>();

    [InverseProperty("Patient")]
    public virtual ICollection<PatientMedication> PatientMedications { get; set; } = new List<PatientMedication>();

    [InverseProperty("Patient")]
    public virtual PatientNotificationPreference? PatientNotificationPreference { get; set; }

    [ForeignKey("StateId")]
    [InverseProperty("Patients")]
    public virtual State? State { get; set; }

    [InverseProperty("Patient")]
    public virtual ICollection<Visit> Visits { get; set; } = new List<Visit>();

    [InverseProperty("Patient")]
    public virtual ICollection<Waitlist> Waitlists { get; set; } = new List<Waitlist>();
}
