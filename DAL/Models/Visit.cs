using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Table("Visits", Schema = "dbo")]
[Index("AppointmentId", Name = "IX_Visits_AppointmentId", IsUnique = true)]
[Index("ClinicBranchId", "VisitDateTime", Name = "IX_Visits_ClinicBranch_Date")]
[Index("MainPractitionerId", "VisitDateTime", Name = "IX_Visits_MainPractitionerId_VisitDate")]
[Index("PatientId", "VisitDateTime", Name = "IX_Visits_PatientId_VisitDate")]
[Index("RoomId", Name = "IX_Visits_RoomId")]
[Index("VisitDateTime", Name = "IX_Visits_VisitDate")]
[Index("VisitStatus", Name = "IX_Visits_VisitStatus")]
[Index("VisitTypeId", Name = "IX_Visits_VisitTypeId")]
public partial class Visit
{
    [Key]
    public long VisitId { get; set; }

    public long PatientId { get; set; }

    public long MainPractitionerId { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime VisitDateTime { get; set; }

    public string Description { get; set; } = null!;

    [StringLength(20)]
    public string? PrescriptionCode { get; set; }

    public string PrescriptionDetails { get; set; } = null!;

    public string AdditionalNotes { get; set; } = null!;

    public string ServicesReceivedSummary { get; set; } = null!;

    public long? AppointmentId { get; set; }

    public int VisitTypeId { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? ActualStartTime { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? ActualEndTime { get; set; }

    public int? VisitDuration { get; set; }

    [StringLength(20)]
    public string VisitStatus { get; set; } = null!;

    public long? RoomId { get; set; }

    public long? CreatedBy { get; set; }

    public long? UpdatedBy { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? UpdatedAt { get; set; }

    public int ClinicBranchId { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime CreatedAt { get; set; }

    public string Diagnosis { get; set; } = null!;

    public string Treatment { get; set; } = null!;

    [ForeignKey("AppointmentId")]
    [InverseProperty("Visit")]
    public virtual Appointment? Appointment { get; set; }

    [InverseProperty("Visit")]
    public virtual ICollection<Bill> Bills { get; set; } = new List<Bill>();

    [ForeignKey("MainPractitionerId")]
    [InverseProperty("Visits")]
    public virtual Employee MainPractitioner { get; set; } = null!;

    [InverseProperty("Visit")]
    public virtual ICollection<NotificationLog> NotificationLogs { get; set; } = new List<NotificationLog>();

    [ForeignKey("PatientId")]
    [InverseProperty("Visits")]
    public virtual Patient Patient { get; set; } = null!;

    [InverseProperty("Visit")]
    public virtual ICollection<PatientVisitService> PatientVisitServices { get; set; } = new List<PatientVisitService>();

    [ForeignKey("RoomId")]
    [InverseProperty("Visits")]
    public virtual Room? Room { get; set; }

    [ForeignKey("VisitTypeId")]
    [InverseProperty("Visits")]
    public virtual VisitType VisitType { get; set; } = null!;
}
