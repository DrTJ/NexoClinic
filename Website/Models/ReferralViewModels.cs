using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Services;

namespace RoyaClinic.Website.Models
{
    public class ReferralListViewModel
    {
        public bool Sent { get; init; }
        public List<ReferralRow> Rows { get; init; } = new();

        /// <summary>Empty for a person without a clinic, who has nothing to switch on.</summary>
        public bool? AcceptsReferrals { get; init; }
    }

    /// <summary>Choosing documents of a patient, and new files. Used for sending and for answering.</summary>
    public class AttachmentsViewModel
    {
        public List<PatientDocument> Documents { get; init; } = new();
        public List<DocumentType> Types { get; init; } = new();
        public long[] Chosen { get; init; } = Array.Empty<long>();
        public int? DocumentTypeId { get; init; }
    }

    public class SendReferralViewModel
    {
        public Patient Patient { get; init; } = null!;

        /// <summary>Empty while the clinic is being chosen.</summary>
        public ClinicCard? Clinic { get; init; }
        public List<ClinicCard> Clinics { get; init; } = new();
        public string? Search { get; init; }

        public long? EmployeeId { get; init; }
        public string Text { get; init; } = "";
        public AttachmentsViewModel Attachments { get; init; } = new();
    }

    public class ReferralPageViewModel
    {
        public ReferralView View { get; init; } = null!;
        public AttachmentsViewModel? Attachments { get; init; }
    }
}
