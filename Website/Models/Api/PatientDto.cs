using RoyaClinic.DAL.Models;
using System.ComponentModel.DataAnnotations;

namespace RoyaClinic.Website.Models.Api
{
    public class PatientDto
    {
        public long PatientId { get; set; }
        public string PatientCode { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string FullName => $"{FirstName} {LastName}".Trim();
        public string PhoneNumber { get; set; } = string.Empty;
        public string? Email { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public int? Age => DateOfBirth.HasValue ? (int)((DateTime.Now - DateOfBirth.Value).TotalDays / 365.25) : null;
        public string? GenderName { get; set; }
        public string? Address { get; set; }
        public string? CityName { get; set; }
        public string? StateName { get; set; }
        public string? InsuranceTypeName { get; set; }
        public string? ComplementaryInsuranceName { get; set; }
        public DateTime RegistrationDate { get; set; }
        public bool IsDeleted { get; set; }
    }

    public class PatientLookupDto
    {
        public IdentityType IdentityType { get; set; } = IdentityType.NationalCode;

        [Required]
        [StringLength(20)]
        public string IdentityNumber { get; set; } = string.Empty;
    }

    /// <summary>The basic information that clinics share about a patient.</summary>
    public class PersonDto
    {
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string? FatherName { get; set; }
        public DateOnly DateOfBirth { get; set; }
        public int? GenderId { get; set; }
        public string PhoneNumber { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? Address { get; set; }
        public int? CityId { get; set; }

        public static PersonDto From(Person person) => new()
        {
            FirstName = person.FirstName, LastName = person.LastName, FatherName = person.FatherName,
            DateOfBirth = person.DateOfBirth, GenderId = person.GenderId, PhoneNumber = person.Phone,
            Email = person.Email, Address = person.Address, CityId = person.CityId
        };
    }

    public class CreatePatientDto
    {
        public IdentityType IdentityType { get; set; } = IdentityType.NationalCode;

        /// <summary>National code or passport number. Without it, the patient is registered in this clinic only.</summary>
        [StringLength(20)]
        public string? NationalCode { get; set; }

        /// <summary>Set after the answer of the lookup was shown to the user.</summary>
        public bool Reviewed { get; set; }

        [Required]
        [StringLength(100)]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string LastName { get; set; } = string.Empty;

        [Required]
        [Phone]
        public string PhoneNumber { get; set; } = string.Empty;

        [EmailAddress]
        public string? Email { get; set; }

        public DateOnly DateOfBirth { get; set; }

        public int? GenderId { get; set; }

        public string? Address { get; set; }

        public int? CityId { get; set; }

        public long? InsuranceId { get; set; }

        public int? ComplementaryInsuranceId { get; set; }
    }

    public class UpdatePatientDto
    {
        [Required]
        [StringLength(100)]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string LastName { get; set; } = string.Empty;

        [Required]
        [Phone]
        public string PhoneNumber { get; set; } = string.Empty;

        [EmailAddress]
        public string? Email { get; set; }

        public DateOnly DateOfBirth { get; set; }

        public int? GenderId { get; set; }

        public string? Address { get; set; }

        public int? CityId { get; set; }

        public long? InsuranceId { get; set; }

        public int? ComplementaryInsuranceId { get; set; }
    }
}
