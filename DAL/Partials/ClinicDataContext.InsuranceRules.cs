using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

public partial class ClinicDataContext
{
    public virtual DbSet<InsuranceRule> InsuranceRules { get; set; }

    private static void ConfigureInsuranceRules(ModelBuilder modelBuilder) => modelBuilder.Entity<InsuranceRule>(entity =>
    {
        entity.HasOne(r => r.Insurance).WithMany().HasForeignKey(r => r.InsuranceId).OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(r => r.ComplementaryInsurance).WithMany().HasForeignKey(r => r.ComplementaryInsuranceId).OnDelete(DeleteBehavior.Restrict);
        // An exception for a service means nothing without the service.
        entity.HasOne(r => r.Service).WithMany().HasForeignKey(r => r.ServiceId).OnDelete(DeleteBehavior.Cascade);
    });
}
