using System.ComponentModel.DataAnnotations;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Services;
using ValidationResult = System.ComponentModel.DataAnnotations.ValidationResult;

namespace RoyaClinic.Website.Models
{
    /// <summary>What a patient enters about themselves, when signing up and later.</summary>
    public class PatientDetailsViewModel : IValidatableObject
    {
        [Required, StringLength(50)]
        public string FirstName { get; set; } = "";

        [Required, StringLength(50)]
        public string LastName { get; set; } = "";

        public IdentityType IdentityType { get; set; } = IdentityType.NationalCode;

        [Required, StringLength(20)]
        public string IdentityNumber { get; set; } = "";

        [Required, StringLength(20)]
        public string Mobile { get; set; } = "";

        [Required, StringLength(250)]
        public string Address { get; set; } = "";

        public IEnumerable<ValidationResult> Validate(ValidationContext context)
        {
            if (!Enum.IsDefined(IdentityType) || !PatientRegistry.IsValid(IdentityType, PatientRegistry.Normalize(IdentityNumber)))
            {
                yield return new ValidationResult(IdentityType == IdentityType.Passport ? "شماره گذرنامه درست نیست" : "کد ملی درست نیست", new[] { nameof(IdentityNumber) });
            }
            if (PatientAccountService.Mobile(Mobile) == null)
            {
                yield return new ValidationResult("شماره موبایل باید مانند 09121234567 باشد", new[] { nameof(Mobile) });
            }
        }

        public void CopyTo(PatientAccount account)
        {
            (account.FirstName, account.LastName, account.Address) = (FirstName.Trim(), LastName.Trim(), Address.Trim());
            (account.IdentityType, account.IdentityNumber) = (IdentityType, PatientRegistry.Normalize(IdentityNumber));
        }
    }

    public class PatientSignupViewModel : PatientDetailsViewModel
    {
        [Required, EmailAddress, StringLength(100)]
        public string Email { get; set; } = "";

        [Required, DataType(DataType.Password), StringLength(100)]
        public string Password { get; set; } = "";
    }

    public class MyHealthViewModel
    {
        public PatientAccess Access { get; init; } = null!;
        public List<MyAppointment> Upcoming { get; init; } = new();
        public List<MyRecord> Records { get; init; } = new();
        public List<MyReferral> Referrals { get; init; } = new();
        public int ConfidentialFiles { get; init; }
        public int? ClinicId { get; init; }
        public RecordKind? Kind { get; init; }
    }
}
