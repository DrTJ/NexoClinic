using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

public partial class ClinicDataContext
{
    public virtual DbSet<PatientAccount> PatientAccounts { get; set; }

    public virtual DbSet<PhoneCode> PhoneCodes { get; set; }

    private static void ConfigurePatientAccounts(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PatientAccount>().HasOne<AspNetUser>().WithOne().HasForeignKey<PatientAccount>(a => a.UserId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<PhoneCode>().HasOne<AspNetUser>().WithMany().HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
