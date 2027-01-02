using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RoyaClinic.DAL.Models;

public enum IdentityType
{
    NationalCode = 1,
    Passport = 2
}

/// <summary>
/// A patient's one registration on the platform. Each clinic has its own Patient record, with its
/// own history, that points here. Only basic information belongs in this table: everything in it
/// is shown to any clinic that is given the identity number.
/// </summary>
[Table("People", Schema = "dbo")]
public partial class Person
{
    [Key]
    public long PersonId { get; set; }

    public IdentityType IdentityType { get; set; }

    [StringLength(20)]
    public string IdentityNumber { get; set; } = null!;

    [StringLength(50)]
    public string FirstName { get; set; } = null!;

    [StringLength(50)]
    public string LastName { get; set; } = null!;

    [StringLength(50)]
    public string? FatherName { get; set; }

    public DateOnly DateOfBirth { get; set; }

    [StringLength(10)]
    public string DateOfBirthShamsi { get; set; } = "";

    public int? GenderId { get; set; }

    [StringLength(100)]
    public string Email { get; set; } = "";

    [StringLength(20)]
    public string Phone { get; set; } = "";

    [StringLength(250)]
    public string? Address { get; set; }

    [StringLength(250)]
    public string? Address2 { get; set; }

    public int? CityId { get; set; }

    public int? StateId { get; set; }

    [StringLength(15)]
    public string? PostalCode { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}

/// <summary>Who looked up which identity number, and when. Used to stop guessing.</summary>
[Table("PersonLookups", Schema = "dbo")]
public partial class PersonLookup
{
    [Key]
    public long PersonLookupId { get; set; }

    public int ClinicId { get; set; }

    public int UserId { get; set; }

    [StringLength(20)]
    public string IdentityNumber { get; set; } = null!;

    public bool Found { get; set; }

    public DateTime LookedUpAt { get; set; }
}
