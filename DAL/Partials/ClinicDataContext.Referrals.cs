using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

public partial class ClinicDataContext
{
    public virtual DbSet<Referral> Referrals { get; set; }

    public virtual DbSet<ReferralEntry> ReferralEntries { get; set; }

    public virtual DbSet<ReferralFile> ReferralFiles { get; set; }

    /// <summary>
    /// A referral belongs to two clinics. There are no links to the clinics, patients and documents themselves, because
    /// each of those is hidden from one of the two.
    /// </summary>
    private void ConfigureReferrals(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Referral>(entity =>
        {
            entity.HasQueryFilter(r => SeesAllClinics || r.FromClinicId == CurrentClinicId
                || r.ToClinicId == CurrentClinicId && r.Status != ReferralStatus.Withdrawn);
            entity.HasOne<Clinic>().WithMany().HasForeignKey(r => r.FromClinicId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Clinic>().WithMany().HasForeignKey(r => r.ToClinicId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Patient>().WithMany().HasForeignKey(r => r.PatientId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Patient>().WithMany().HasForeignKey(r => r.ReceivedPatientId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<ReferralEntry>(entity =>
        {
            entity.HasQueryFilter(e => SeesAllClinics || e.Referral.FromClinicId == CurrentClinicId
                || e.Referral.ToClinicId == CurrentClinicId && e.Referral.Status != ReferralStatus.Withdrawn);
            entity.HasOne(e => e.Referral).WithMany(r => r.Entries).HasForeignKey(e => e.ReferralId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<Clinic>().WithMany().HasForeignKey(e => e.ClinicId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<ReferralFile>(entity =>
        {
            entity.HasQueryFilter(f => SeesAllClinics || f.Entry.Referral.FromClinicId == CurrentClinicId
                || f.Entry.Referral.ToClinicId == CurrentClinicId && f.Entry.Referral.Status != ReferralStatus.Withdrawn);
            entity.HasOne(f => f.Entry).WithMany(e => e.Files).HasForeignKey(f => f.ReferralEntryId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<PatientDocument>().WithMany().HasForeignKey(f => f.PatientDocumentId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<PatientDocument>().WithMany().HasForeignKey(f => f.ReceivedDocumentId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
