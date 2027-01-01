using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Keyless]
public partial class vw_PatientContact
{
    public long PatientId { get; set; }

    [StringLength(50)]
    public string FirstName { get; set; } = null!;

    [StringLength(50)]
    public string LastName { get; set; } = null!;

    [StringLength(101)]
    public string FullName { get; set; } = null!;

    [StringLength(100)]
    public string Email { get; set; } = null!;

    [StringLength(20)]
    public string Phone { get; set; } = null!;

    [StringLength(100)]
    public string EmergencyContact { get; set; } = null!;

    [StringLength(20)]
    public string EmergencyPhone { get; set; } = null!;

    [StringLength(250)]
    public string? Address { get; set; }

    [StringLength(100)]
    public string? CityName { get; set; }

    [StringLength(100)]
    public string? StateName { get; set; }

    public DateOnly DateOfBirth { get; set; }

    public int? Age { get; set; }

    [StringLength(50)]
    public string? GenderName { get; set; }

    [StringLength(200)]
    public string? InsuranceName { get; set; }

    [StringLength(200)]
    public string? ComplementaryInsuranceName { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime RegistrationDate { get; set; }
}
