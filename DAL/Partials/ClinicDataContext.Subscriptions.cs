using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

public partial class ClinicDataContext
{
    public virtual DbSet<Plan> Plans { get; set; }

    public virtual DbSet<ClinicSubscription> ClinicSubscriptions { get; set; }

    public virtual DbSet<SchemaVersion> SchemaVersions { get; set; }

    private static void ConfigureSubscriptions(ModelBuilder modelBuilder) => modelBuilder.Entity<ClinicSubscription>(entity =>
    {
        entity.HasOne(s => s.Clinic).WithMany().HasForeignKey(s => s.ClinicId).OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(s => s.Plan).WithMany().HasForeignKey(s => s.PlanId).OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(s => s.OnlinePayment).WithMany().HasForeignKey(s => s.OnlinePaymentId).OnDelete(DeleteBehavior.Restrict);
    });
}
