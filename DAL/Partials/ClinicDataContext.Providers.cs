using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace RoyaClinic.DAL.Models;

/// <summary>Adjusts the scaffolded SQL Server model so that the same code runs on PostgreSQL.</summary>
public partial class ClinicDataContext
{
    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        RemoveDuplicateIdentityTables(modelBuilder);

        // The scaffolded model expects the app to number these, but nothing ever did, so only the
        // first new record could be saved. The database numbers them now (script 20).
        modelBuilder.Entity<Visit>().Property(e => e.VisitId).ValueGeneratedOnAdd();
        modelBuilder.Entity<Department>().Property(e => e.DepartmentId).ValueGeneratedOnAdd();
        modelBuilder.Entity<Position>().Property(e => e.Id).ValueGeneratedOnAdd();
        modelBuilder.Entity<BankAccount>().Property(e => e.Id).ValueGeneratedOnAdd();

        ConfigureSubscriptions(modelBuilder);
        ConfigureInsuranceRules(modelBuilder);
        ConfigurePatientAccounts(modelBuilder);
        ConfigureReferrals(modelBuilder);
        ConfigureClinics(modelBuilder);

        modelBuilder.Entity<ServicePrice>(entity =>
        {
            // One price for each combination, counting "any clinic" and "any patient" as values.
            entity.HasIndex(e => new { e.ServiceId, e.ClinicId, e.PatientId }, "UQ_ServicePrices_Target")
                .IsUnique().HasFilter(null).AreNullsDistinct(false);
            entity.HasOne(e => e.Service).WithMany().OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.Clinic).WithMany().OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.Patient).WithMany().OnDelete(DeleteBehavior.Restrict);
        });

        if (Database.IsNpgsql())
        {
            ConfigurePostgreSql(modelBuilder);
        }
    }

    /// <summary>
    /// ASP.NET Identity already maps these tables. The scaffolded copies describe the same tables
    /// a second time, which makes it impossible to create a database from the model.
    /// </summary>
    private static void RemoveDuplicateIdentityTables(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AspNetUser>().Ignore(u => u.Roles);
        modelBuilder.Entity<AspNetRole>().Ignore(r => r.Users);
        if (modelBuilder.Model.FindEntityType("AspNetUserRole") is { } join)
        {
            modelBuilder.Model.RemoveEntityType(join);
        }
        modelBuilder.Ignore<AspNetUserClaim>();
        modelBuilder.Ignore<AspNetUserLogin>();
        modelBuilder.Ignore<AspNetUserToken>();
        modelBuilder.Ignore<AspNetRoleClaim>();
    }

    private static void ConfigurePostgreSql(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("dbo");

        // Text compares without regard to case, as it does on SQL Server.
        modelBuilder.HasPostgresExtension("public", "citext");

        foreach (var entity in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entity.GetProperties())
            {
                var type = property.ClrType;
                if (type == typeof(string))
                {
                    property.SetColumnType("citext");
                }
                else if (type == typeof(DateTime) || type == typeof(DateTime?))
                {
                    property.SetColumnType("timestamp without time zone");
                }
                else if (property.GetColumnType() == "money")
                {
                    property.SetColumnType("numeric(19,4)");
                }
                else if (property.GetColumnType() == "int")
                {
                    property.SetColumnType("integer");
                }

                switch (property.GetDefaultValueSql())
                {
                    case "(getdate())":
                        property.SetDefaultValueSql("LOCALTIMESTAMP");
                        break;
                    case "(getutcdate())":
                    case "(sysutcdatetime())":
                        property.SetDefaultValueSql("(now() AT TIME ZONE 'utc')");
                        break;
                }
            }

            foreach (var index in entity.GetIndexes())
            {
                if (index.GetFilter() is { } filter)
                {
                    index.SetFilter(Regex.Replace(filter, @"\[(\w+)\]", "\"$1\"")
                        .Replace("=(0)", " = false")
                        .Replace("=(1)", " = true"));
                }
            }
        }
    }
}
