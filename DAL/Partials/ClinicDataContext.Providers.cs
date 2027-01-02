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
