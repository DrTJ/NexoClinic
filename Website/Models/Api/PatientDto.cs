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

    public class CreatePatientDto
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
