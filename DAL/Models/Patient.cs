using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Table("Patients", Schema = "dbo")]
[Index("Email", Name = "IX_Patients_Email")]
[Index("LastName", Name = "IX_Patients_LastName")]
[Index("Email", Name = "UQ__Patients__A9D1053495521970", IsUnique = true)]
public partial class Patient
{
    [Key]
    public int Id { get; set; }

    [StringLength(50)]
    public string FirstName { get; set; } = null!;

    [StringLength(50)]
    public string LastName { get; set; } = null!;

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

    [Column(TypeName = "datetime")]
    public DateTime CreatedAt { get; set; }

    public long CreatedBy { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? UpdatedAt { get; set; }

    public long? UpdatedBy { get; set; }

    [ForeignKey("CityId")]
    [InverseProperty("Patients")]
    public virtual City? City { get; set; }

    [ForeignKey("StateId")]
    [InverseProperty("Patients")]
    public virtual State? State { get; set; }

    [InverseProperty("Patient")]
    public virtual ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();

    [InverseProperty("Patient")]
    public virtual ICollection<Bill> Bills { get; set; } = new List<Bill>();

    [InverseProperty("Patient")]
    public virtual ICollection<PatientDocument> PatientDocuments { get; set; } = new List<PatientDocument>();
}
